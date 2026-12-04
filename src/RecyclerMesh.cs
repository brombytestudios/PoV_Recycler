// Eigenes Modell fuer den Recycler, zur Laufzeit gebaut. Ab 1.2.0 Entwurf A2 "Trichter-Zerleger" (Freigabe des Nutzers
// vom 03.12.2026: "Yes, build it in"):
// - Geometrie model\src\DesignA2.cs, Meshdaten model\src\MeshBuild.cs (x gespiegelt, Wicklung nach der Normalen, ein Teil
//   je Mesh, Untermesh je Material). Dieselben Dateien prueft die Vorschau (Huellenpruefung, Roentgen, Unity-Meshdaten).
//   Teile: "Body" (fest), "GearBig" und "GearSmall" (drehen sich beim Recyceln, siehe RecyclerBox).
// - Materialien: Kopie eines deckenden Materials des Truhenkoerpers (WearNTear.m_new) mit Valheims Shader und eigenen
//   Farb- und Normal-Texturen (model\src\Surfaces.cs). 1.1.0 nahm die Schnee-Auflage (Shader "Valheim/Snow Mesh") und war
//   deshalb von der Seite durchsichtig; die Auswahl folgt jetzt MaterialRule und steht mit allen Kandidaten im Log.
// - Kollision: fuenf Kaesten auf der Ebene der alten Truhen-Collider.
// - Die Truhen-Optik (Meshes, Collider, LOD, Snappoints, Deckel) wird entfernt. Container, WearNTear, Piece und ZNetView
//   bleiben, damit gebaute Recycler (Prefab senf_recycler) stehen bleiben und ihren Inhalt behalten.
using System;
using System.Collections.Generic;
using System.Text;
using Jotunn.Managers;
using RecyclerModel;
using UnityEngine;

namespace Senfdeckel.PoVRecycler
{
    static class RecyclerMesh
    {
        public const string RootName = "RecyclerModel", CollisionName = "RecyclerCollision",
            BigGearName = MeshBuild.BigGearName, SmallGearName = MeshBuild.SmallGearName;

        // Kollisionskaesten im Modellraum (A2): Mitte x, y, z, Groesse x, y, z.
        static readonly float[][] Boxes = {
            new[] { 0f, 0.19f, 0f, 2.10f, 0.38f, 1.50f },          // Steinsockel mit Deckplatten
            new[] { 0f, 0.855f, -0.05f, 1.61f, 0.95f, 1.21f },     // Korpus mit Pfosten und Deckel
            new[] { 0f, 1.74f, -0.08f, 1.30f, 0.80f, 1.10f },      // Trichter
            new[] { 0f, 0.165f, 1.12f, 0.76f, 0.33f, 0.50f },      // Ausgabekiste
            new[] { 0.96f, 0.985f, 0.10f, 0.30f, 1.17f, 1.20f }    // Zahnraeder mit Kurbel
        };
        // Rueckfall, falls die Truhe kein brauchbares Material hat: Vanilla-Holzteile.
        static readonly string[] FallbackPrefabs = { "woodwall", "wood_wall_half", "wood_floor", "piece_chest_wood" };

        static readonly string[] DropTex = { "bump", "normal", "metal", "gloss", "spec", "occlusion", "emission", "detail", "parallax", "height" };
        static readonly string[] DropKeywords = { "_NORMALMAP", "_METALLICGLOSSMAP", "_SPECGLOSSMAP", "_DETAIL_MULX2", "_PARALLAXMAP", "_EMISSION" };
        static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
        static int normalMapped;

        static Vector3 ToV(V3 v) { return new Vector3(v.X, v.Y, v.Z); }

        // Baut das Modell an "go" und entfernt die Truhen-Optik. Rueckgabe: Bericht fuers Log.
        // Wirft bei einem Fehler, bevor etwas an der Truhe entfernt wurde (der Aufrufer faellt dann auf die Truhe zurueck).
        public static string Apply(GameObject go)
        {
            // 1. Vorlage und Ebenen der Truhe merken.
            StringBuilder cand = new StringBuilder();
            int visLayer = go.layer;
            Material template = PickTemplate(go, cand, ref visLayer);
            if (template == null)
                foreach (string name in FallbackPrefabs)
                {
                    GameObject fb = PrefabManager.Instance.GetPrefab(name);
                    if (fb == null) continue;
                    cand.Append(" | Rueckfall ").Append(name).Append(':');
                    int dummy = visLayer;
                    template = PickTemplate(fb, cand, ref dummy);
                    if (template != null) break;
                }
            if (template == null) throw new InvalidOperationException("kein deckendes Vorlagenmaterial gefunden; Kandidaten:" + cand);
            int colLayer = -1;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) { colLayer = c.gameObject.layer; break; }
            if (colLayer < 0) colLayer = LayerMask.NameToLayer("piece");
            if (colLayer < 0) colLayer = go.layer;
            List<Transform> oldChildren = new List<Transform>();
            foreach (Transform t in go.transform) oldChildren.Add(t);

            // 2. Modell bauen (noch nichts entfernt).
            Model model = Designs.HopperGrinder2();
            List<PartMesh> parts = MeshBuild.Build(model, Designs.BigPivot, Designs.SmallPivot);
            bool gfx = !GUIManager.IsHeadless();
            GameObject root = new GameObject(RootName);
            root.layer = visLayer;
            root.transform.SetParent(go.transform, false);
            int verts = 0;
            try
            {
                foreach (PartMesh pm in parts)
                {
                    GameObject g = new GameObject(pm.Name);
                    g.layer = visLayer;
                    g.transform.SetParent(root.transform, false);
                    g.transform.localPosition = ToV(pm.Pivot);
                    Mesh mesh = ToMesh("senf_recycler_" + pm.Name, pm);
                    verts += mesh.vertexCount;
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    Material[] arr = new Material[pm.Mats.Count];
                    for (int i = 0; i < pm.Mats.Count; i++) arr[i] = MaterialFor(pm.Mats[i], template, gfx);
                    g.AddComponent<MeshRenderer>().sharedMaterials = arr;
                }
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }

            // 3. Kollision.
            GameObject col = new GameObject(CollisionName);
            col.layer = colLayer;
            col.transform.SetParent(go.transform, false);
            foreach (float[] b in Boxes)
            {
                BoxCollider bc = col.AddComponent<BoxCollider>();
                bc.center = new Vector3(-b[0], b[1], b[2]);
                bc.size = new Vector3(b[3], b[4], b[5]);
            }

            // 4. Truhen-Optik entfernen (alle Verweise darauf sind in Valheim 1.0.32 null-geprueft, per Cecil nachgesehen).
            Container cont = go.GetComponent<Container>();
            if (cont != null) { cont.m_open = null; cont.m_closed = null; }
            WearNTear wnt = go.GetComponent<WearNTear>();
            if (wnt != null)
            {
                wnt.m_new = null; wnt.m_worn = null; wnt.m_broken = null; wnt.m_wet = null;
                wnt.m_snow = null; wnt.m_snowWorn = null; wnt.m_snowBroken = null;
                wnt.m_fragmentRoots = null;
                wnt.m_nonSolidRenderers = new List<Renderer>();
            }
            Piece piece = go.GetComponent<Piece>();
            if (piece != null && piece.m_comfortObject != null && piece.m_comfortObject.transform.IsChildOf(go.transform)) piece.m_comfortObject = null;
            int removed = 0;
            foreach (Transform t in oldChildren)
                if (t != null) { UnityEngine.Object.DestroyImmediate(t.gameObject); removed++; }
            foreach (LODGroup c in go.GetComponents<LODGroup>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (MeshRenderer c in go.GetComponents<MeshRenderer>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (MeshFilter c in go.GetComponents<MeshFilter>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (Collider c in go.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);

            StringBuilder sb = new StringBuilder();
            sb.Append("eigenes Modell (A2): ").Append(model.Tris.Count).Append(" Dreiecke, ").Append(verts).Append(" Ecken, ")
              .Append(parts.Count).Append(" Teile, ").Append(Boxes.Length).Append(" Kollisionskaesten (Ebene ").Append(LayerMask.LayerToName(colLayer))
              .Append("), ").Append(removed).Append(" Truhen-Objekte entfernt; Vorlage ").Append(template.name)
              .Append(" (Shader ").Append(template.shader != null ? template.shader.name : "?").Append(", Queue ").Append(template.renderQueue)
              .Append(", Texturen ").Append(string.Join(" ", template.GetTexturePropertyNames())).Append(')');
            if (gfx) sb.Append("; ").Append(materials.Count).Append(" Materialien mit eigenen Texturen, Normalmaps ")
                .Append(PoVRecyclerPlugin.NormalMaps ? normalMapped + " von " + materials.Count : "aus (Config)");
            sb.Append("; Kandidaten:").Append(cand);
            return sb.ToString();
        }

        // Erstes Material mit der besten Wertung (MaterialRule): zuerst die Renderer des Truhenkoerpers (WearNTear.m_new),
        // dann alle uebrigen; Schnee-Renderer (m_snow*) nie. Jeder Kandidat kommt in "log".
        static Material PickTemplate(GameObject go, StringBuilder log, ref int visLayer)
        {
            WearNTear wnt = go.GetComponent<WearNTear>();
            HashSet<Renderer> snow = new HashSet<Renderer>();
            List<MeshRenderer> order = new List<MeshRenderer>();
            if (wnt != null)
            {
                if (wnt.m_snow != null) snow.Add(wnt.m_snow);
                if (wnt.m_snowWorn != null) snow.Add(wnt.m_snowWorn);
                if (wnt.m_snowBroken != null) snow.Add(wnt.m_snowBroken);
                if (wnt.m_new != null) order.AddRange(wnt.m_new.GetComponentsInChildren<MeshRenderer>(true));
            }
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true)) if (!order.Contains(r)) order.Add(r);
            Material best = null;
            int bestScore = 0;
            foreach (MeshRenderer r in order)
                foreach (Material mt in r.sharedMaterials)
                {
                    if (mt == null) continue;
                    string sh = mt.shader != null ? mt.shader.name : "";
                    int score = MaterialRule.Score(sh, mt.renderQueue, snow.Contains(r));
                    bool take = score > bestScore;
                    log.Append(' ').Append(r.name).Append('=').Append(sh).Append('/').Append(mt.renderQueue)
                       .Append(snow.Contains(r) ? "/Schnee" : "").Append(take ? "*" : "");
                    if (take) { best = mt; bestScore = score; visLayer = r.gameObject.layer; }
                }
            return best;
        }

        static Mesh ToMesh(string name, PartMesh pm)
        {
            int n = pm.Pos.Count;
            List<Vector3> pos = new List<Vector3>(n), nrm = new List<Vector3>(n);
            List<Vector2> uv = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                pos.Add(ToV(pm.Pos[i]));
                nrm.Add(ToV(pm.Nrm[i]));
                uv.Add(new Vector2(pm.U[i], pm.V[i]));
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(pos);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = pm.Subs.Count;
            for (int i = 0; i < pm.Subs.Count; i++) mesh.SetTriangles(pm.Subs[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        static Material MaterialFor(int mat, Material template, bool gfx)
        {
            Material m;
            if (materials.TryGetValue(mat, out m)) return m;
            m = new Material(template);
            m.name = "senf_recycler_" + Surfaces.Name(mat);
            foreach (string p in m.GetTexturePropertyNames())
            {
                if (p == "_MainTex") continue;
                string l = p.ToLowerInvariant();
                foreach (string d in DropTex)
                    if (l.Contains(d)) { m.SetTexture(p, null); break; }
            }
            foreach (string k in DropKeywords) m.DisableKeyword(k);
            Texture2D color = null, normal = null;
            if (gfx) RecyclerTextures.Make(mat, PoVRecyclerPlugin.NormalMaps, out color, out normal);
            if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", color);
                m.SetTextureScale("_MainTex", Vector2.one);
                m.SetTextureOffset("_MainTex", Vector2.zero);
            }
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", Vector2.one);
                m.SetTextureOffset("_BumpMap", Vector2.zero);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
                normalMapped++;
            }
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            bool metal = mat == M.Iron || mat == M.Bronze || mat == M.Scrap;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal ? 0.5f : 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", metal ? 0.4f : 0.1f);
            if (m.HasProperty("_EmissionColor"))
            {
                if (mat == M.Azure || mat == M.Ember || mat == M.Dust)
                {
                    V3 b = Surfaces.Base(mat);
                    m.SetColor("_EmissionColor", new Color(b.X, b.Y, b.Z) * (mat == M.Dust ? 0.8f : 1.6f));
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else m.SetColor("_EmissionColor", Color.black);
            }
            materials[mat] = m;
            return m;
        }
    }
}
