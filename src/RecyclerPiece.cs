// Bauteil "Recycler" (Prefab senf_recycler) ueber Jotunn:
// - Klon der Schwarzmetall-Truhe (piece_chest_blackmetal; Ersatz: piece_chest) mit Container 8x6, Ward-Pruefung.
// - Aussehen ab 1.1.0: eigenes Modell statt der Truhe (1.2.0: Entwurf A2 "Trichter-Zerleger", RecyclerMesh; Shader-Fix gegen
//   die durchsichtige Schnee-Auflage von 1.1.0). Konfig [Model] Style = Chest
//   schaltet zurueck auf die Truhe von 1.0.0 mit angebautem Amboss (forge_ext2, rechts) und Schraubstock
//   (blackforge_ext2_vise, links), nur sichtbar (ohne Collider/Skripte). Prefab-Name und GUID bleiben in beiden Faellen.
// - Hammer, Kategorie Crafting, Schmiede in Reichweite, 10 Eisen + 10 Feinholz (Wunsch des Nutzers, 02.12.2026).
// - Icon aus dem fertigen Modell (Jotunn RenderManager), nur mit Grafik (nicht auf dem dedizierten Server).
// - Effekt je verarbeitetem Gegenstand: m_craftItemEffects der Schmiede.
using System;
using System.Collections.Generic;
using System.Text;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using RecyclerModel;
using UnityEngine;

namespace Senfdeckel.PoVRecycler
{
    static class RecyclerPiece
    {
        public const string PrefabName = "senf_recycler";
        static readonly string[] Bases = { "piece_chest_blackmetal", "piece_chest" };
        const string AnvilSource = "forge_ext2";            // Schmiede-Erweiterung mit dem Amboss (Meshes "anvil…")
        const string ViseSource = "blackforge_ext2_vise";   // Schraubstock der Schwarzmetall-Schmiede
        static EffectList craftFx;

        public static void Register()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            try
            {
                string baseName = null;
                foreach (string b in Bases) if (PrefabManager.Instance.GetPrefab(b) != null) { baseName = b; break; }
                if (baseName == null) { PoVRecyclerPlugin.Log.LogError("Keine Truhe als Vorlage gefunden (" + string.Join(", ", Bases) + "). Recycler fehlt."); return; }

                PieceConfig cfg = new PieceConfig();
                cfg.Name = "Recycler";
                cfg.Description = "Salvages or disenchants everything you put inside, with Path of Valheiman's own rules. Choose the mode, then press Recycle.";
                cfg.PieceTable = "Hammer";
                cfg.Category = "Crafting";
                cfg.CraftingStation = "forge";
                cfg.Requirements = new RequirementConfig[] {
                    new RequirementConfig("Iron", 10, 0, true),
                    new RequirementConfig("FineWood", 10, 0, true) };
                CustomPiece cp = new CustomPiece(PrefabName, baseName, cfg);
                GameObject go = cp.PiecePrefab;
                if (go == null) { PoVRecyclerPlugin.Log.LogError("Jotunn hat den Recycler nicht angelegt."); return; }

                Container c = go.GetComponent<Container>();
                if (c == null) { PoVRecyclerPlugin.Log.LogError(baseName + " hat keinen Container. Recycler fehlt."); return; }
                c.m_name = "Recycler";
                c.m_width = 8;
                c.m_height = 6;
                c.m_checkGuardStone = true;
                c.m_privacy = Container.PrivacySetting.Public;
                c.m_autoDestroyEmpty = false;
                go.AddComponent<RecyclerBox>();

                string parts = null;
                if (PoVRecyclerPlugin.CustomModel)
                {
                    try { parts = RecyclerMesh.Apply(go); }
                    catch (Exception e) { PoVRecyclerPlugin.Log.LogError("Eigenes Modell nicht gebaut, der Recycler bleibt eine Truhe: " + e); }
                }
                if (parts == null) parts = "Truhe mit Anbauten: " + AttachParts(go);
                GameObject forge = PrefabManager.Instance.GetPrefab("forge");
                CraftingStation fs = forge != null ? forge.GetComponent<CraftingStation>() : null;
                craftFx = fs != null ? fs.m_craftItemEffects : null;

                if (!GUIManager.IsHeadless())
                {
                    try
                    {
                        Sprite icon = RenderManager.Instance.Render(go, RenderManager.IsometricRotation);
                        Piece piece = go.GetComponent<Piece>();
                        if (icon != null) cfg.Icon = icon;
                        if (icon != null && piece != null) piece.m_icon = icon;
                        else PoVRecyclerPlugin.Log.LogWarning("Icon nicht gerendert, Recycler zeigt das Truhen-Icon.");
                    }
                    catch (Exception e) { PoVRecyclerPlugin.Log.LogWarning("Icon nicht gerendert (" + e.Message + "), Recycler zeigt das Truhen-Icon."); }
                }

                PieceManager.Instance.AddPiece(cp);
                PoVRecyclerPlugin.Log.LogInfo("Recycler registriert: " + PrefabName + " aus " + baseName + ", Inventar 8x6, Hammer/Crafting, Schmiede, Iron 10 + FineWood 10; " + parts);
            }
            catch (Exception e)
            {
                PoVRecyclerPlugin.Log.LogError("Recycler nicht registriert: " + e);
            }
        }

        public static void PlayEffect(Transform t)
        {
            if (craftFx == null || t == null) return;
            try { craftFx.Create(t.position, t.rotation, null, 1f, -1, default(ZDOID)); }
            catch (Exception e) { PoVRecyclerPlugin.WarnOnce("fx", "Effekt fehlgeschlagen: " + e.Message); }
        }

        // --- Modell aus Valheim-Teilen ---

        static string AttachParts(GameObject go)
        {
            StringBuilder report = new StringBuilder();
            Bounds chest;
            if (!LocalBounds(go.transform, go.transform, out chest))
            {
                report.Append("keine (Truhen-Mesh nicht gefunden)");
                return report.ToString();
            }

            AttachNamed(go, AnvilSource, chest, true, report);
            AttachNamed(go, ViseSource, chest, false, report);
            report.Append("; Truhe ").Append(chest.size.ToString("F2"));
            return report.ToString();
        }

        static void AttachNamed(GameObject go, string source, Bounds chest, bool right, StringBuilder report)
        {
            GameObject src = PrefabManager.Instance.GetPrefab(source);
            bool ok = src != null && Attach(go, src, chest, right);
            if (report.Length > 0) report.Append(", ");
            report.Append(source).Append(ok ? (right ? " rechts" : " links") : " fehlt").Append(" (").Append(src != null ? MeshNames(src) : "kein Prefab").Append(')');
        }

        static bool Attach(GameObject go, GameObject src, Bounds chest, bool right)
        {
            GameObject holder = new GameObject("RecyclerPart_" + src.name);
            holder.transform.SetParent(go.transform, false);
            int copied = 0;
            if (src.GetComponent<MeshRenderer>() != null && src.GetComponent<MeshFilter>() != null)
            {
                GameObject m = new GameObject("Mesh");
                m.transform.SetParent(holder.transform, false);
                m.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
                m.AddComponent<MeshRenderer>().sharedMaterials = src.GetComponent<MeshRenderer>().sharedMaterials;
                copied++;
            }
            foreach (Transform child in src.transform)
            {
                if (!child.gameObject.activeSelf || Skip(child.name) || !HasMesh(child)) continue;
                GameObject copy = UnityEngine.Object.Instantiate(child.gameObject, holder.transform, false);
                copy.name = child.name;
                Strip(copy);
                copied++;
            }
            Bounds part;
            if (copied == 0 || !LocalBounds(holder.transform, go.transform, out part))
            {
                UnityEngine.Object.DestroyImmediate(holder);
                return false;
            }
            // Nicht hoeher als 1,4 x die Truhe.
            float maxH = chest.size.y * 1.4f;
            if (part.size.y > maxH && part.size.y > 0.01f)
            {
                float s = maxH / part.size.y;
                holder.transform.localScale = Vector3.one * s;
                LocalBounds(holder.transform, go.transform, out part);
            }
            float x = right ? chest.max.x - part.min.x + 0.05f : chest.min.x - part.max.x - 0.05f;
            holder.transform.localPosition += new Vector3(x, chest.min.y - part.min.y, chest.center.z - part.center.z);
            return true;
        }

        static bool Skip(string name)
        {
            string n = name.ToLowerInvariant();
            return n.Contains("destruct") || n.Contains("broken") || n.Contains("worn") || n.Contains("collider") || n.Contains("snap")
                || n.Contains("ghost") || n.Contains("effect") || n.Contains("fx") || n.Contains("particle") || n.Contains("light");
        }

        static bool HasMesh(Transform t)
        {
            foreach (MeshFilter mf in t.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.GetComponent<MeshRenderer>() != null) return true;
            return false;
        }

        // Nur Sichtbares behalten: Transform, MeshFilter, MeshRenderer, LODGroup. Abhaengige Komponenten zuerst entfernen.
        static void Strip(GameObject g)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                foreach (Component c in g.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer || c is LODGroup) continue;
                    string t = c.GetType().Name;
                    bool now;
                    if (pass == 0) now = c is MonoBehaviour;
                    else if (pass == 1) now = t.Contains("Joint");
                    else if (pass == 2) now = t != "ParticleSystem" && t != "Rigidbody";
                    else now = true;
                    if (now) UnityEngine.Object.DestroyImmediate(c);
                }
            }
            // Leere Zweige ohne Mesh entfernen.
            List<GameObject> empty = new List<GameObject>();
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                if (t != g.transform && !HasMesh(t)) empty.Add(t.gameObject);
            foreach (GameObject e in empty) if (e != null) UnityEngine.Object.DestroyImmediate(e);
        }

        static string MeshNames(GameObject p)
        {
            StringBuilder sb = new StringBuilder();
            HashSet<string> seen = new HashSet<string>();
            foreach (MeshFilter mf in p.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                string n = mf.sharedMesh.name.ToLowerInvariant();
                if (!seen.Add(n)) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(n);
            }
            return sb.Length > 0 ? sb.ToString() : "(keine Meshes)";
        }

        // Grenzen aller aktiven Meshes unter "under" im Koordinatensystem von "space" (funktioniert auch inaktiv).
        static bool LocalBounds(Transform under, Transform space, out Bounds result)
        {
            result = new Bounds();
            bool any = false;
            Matrix4x4 toSpace = space.worldToLocalMatrix;
            foreach (MeshFilter mf in under.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                if (!ActiveBelow(mf.transform, space)) continue;
                if (under == space && InPart(mf.transform, space)) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 m = toSpace * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                    else result.Encapsulate(p);
                }
            }
            return any;
        }

        static bool ActiveBelow(Transform t, Transform top)
        {
            for (Transform x = t; x != null && x != top; x = x.parent)
            {
                if (!x.gameObject.activeSelf) return false;
                string n = x.name.ToLowerInvariant();
                if (n.Contains("destruct") || n.Contains("broken") || n.Contains("worn")) return false;
            }
            return true;
        }

        static bool InPart(Transform t, Transform top)
        {
            for (Transform x = t; x != null && x != top; x = x.parent)
                if (x.name.StartsWith("RecyclerPart_")) return true;
            return false;
        }
    }

    // Am Recycler-Prefab. Modus im ZDO; schaltet MultiUserChest fuer diesen Container ab (nur ein Spieler gleichzeitig).
    // Eigenes Modell: dreht die Zahnraeder, solange der Recycler arbeitet (ZDO-Zeitstempel BusyKey, bei allen Spielern sichtbar).
    public class RecyclerBox : MonoBehaviour
    {
        public const string ModeKey = "senf.recycler.mode";
        public const string MucIgnoreKey = "MUC_Ignore";
        public const string BusyKey = "senf.recycler.busy";
        const float BusySeconds = 2f, BigDegPerSecond = 50f;
        ZNetView nview;
        int localMode;
        Transform bigGear, smallGear;
        float spin, angle, check;
        bool busy;

        void Awake()
        {
            nview = GetComponent<ZNetView>();
            EnsureIgnore();
            Transform model = transform.Find(RecyclerMesh.RootName);
            if (model != null)
            {
                bigGear = model.Find(RecyclerMesh.BigGearName);
                smallGear = model.Find(RecyclerMesh.SmallGearName);
            }
            if ((bigGear == null && smallGear == null) || GUIManager.IsHeadless()) enabled = false;
        }

        public void EnsureIgnore()
        {
            if (nview == null || !nview.IsValid() || !nview.IsOwner()) return;
            ZDO zdo = nview.GetZDO();
            if (!zdo.GetBool(MucIgnoreKey, false)) zdo.Set(MucIgnoreKey, true);
        }

        public int Mode
        {
            get
            {
                if (nview == null || !nview.IsValid()) return localMode;
                return nview.GetZDO().GetInt(ModeKey, RecyclerWork.ModeSalvage) == RecyclerWork.ModeDisenchant ? RecyclerWork.ModeDisenchant : RecyclerWork.ModeSalvage;
            }
            set
            {
                localMode = value;
                if (nview != null && nview.IsValid() && nview.IsOwner()) nview.GetZDO().Set(ModeKey, value);
            }
        }

        // Vom arbeitenden Spieler (ZDO-Besitzer) je Gegenstand aufgerufen.
        public static void MarkBusy(Container box)
        {
            if (box == null || ZNet.instance == null) return;
            ZNetView nv = box.GetComponent<ZNetView>();
            if (nv == null || !nv.IsValid() || !nv.IsOwner()) return;
            nv.GetZDO().Set(BusyKey, ZNet.instance.GetTime().Ticks);
        }

        bool IsBusy()
        {
            if (nview == null || !nview.IsValid() || ZNet.instance == null) return false;
            long t = nview.GetZDO().GetLong(BusyKey, 0L);
            if (t == 0L) return false;
            long age = ZNet.instance.GetTime().Ticks - t;
            return age > -TimeSpan.TicksPerSecond && age < (long)(BusySeconds * TimeSpan.TicksPerSecond);
        }

        void Update()
        {
            check -= Time.deltaTime;
            if (check <= 0f) { check = 0.25f; busy = IsBusy(); }
            spin = Mathf.MoveTowards(spin, busy ? 1f : 0f, Time.deltaTime * 1.5f);
            if (spin <= 0f) return;
            angle = Mathf.Repeat(angle + BigDegPerSecond * spin * Time.deltaTime, 360f * 8f);
            // 14 : 8 Zaehne, gegenlaeufig; Achse x (siehe DesignA.cs)
            if (bigGear != null) bigGear.localRotation = Quaternion.AngleAxis(angle, Vector3.right);
            if (smallGear != null) smallGear.localRotation = Quaternion.AngleAxis(-angle * Designs.BigTeeth / Designs.SmallTeeth, Vector3.right);
        }
    }
}
