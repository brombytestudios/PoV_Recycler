// Leiste am Truhenfenster, solange ein Recycler offen ist: Tabs Salvage | Disenchant, Knopf Recycle/Stop,
// Fortschrittsbalken und Infozeile.
// Eltern: SeneaL UIs Truhenfenster (SeneaLUI.Patches.InventoryGuiPatches.Chest.Panel, per Reflection; SeneaL UI 1.2.10),
// sonst das Vanilla-Truhenfenster (InventoryGui.m_container). Aussehen aus der SeneaL API (Themes), sonst eigene Farben.
// Die Leiste haengt unter dem Fenster; reicht der Platz bis zum Bildschirmrand nicht, ueber dem Fenster.
using System;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Senfdeckel.PoVRecycler
{
    static class RecyclerBar
    {
        const float H = 92f, Gap = 6f;

        static GameObject root;
        static RectTransform rt;
        static Image bg, track, fill, tabSImg, tabDImg, goImg;
        static Button tabS, tabD, go;
        static TextMeshProUGUI tabSTxt, tabDTxt, goTxt, info;
        static bool styleDirty = true, themeHooked, themed, lookedUp;
        static float nextInfo;
        static string lastInfo = "";
        static Canvas canvas;
        static readonly Vector3[] corners = new Vector3[4];

        static FieldInfo fChest;
        static PropertyInfo pPanel, pShown;

        static Sprite sWindow, sTab, sTabOn, sTabHover, sPrimary, sPrimaryHover, sTrack;
        static Color cText, cMuted, cAccent, cOnPrimary;

        public static void Tick()
        {
            Container box = RecyclerWork.OpenContainer();
            RecyclerBox rb = box != null ? box.GetComponent<RecyclerBox>() : null;
            // Die Leiste ist ein Geschwister des Fensters (nicht sein Kind), damit Masken oder Layouts des Fensters sie nicht
            // abschneiden; sie folgt den Ecken des Fensters jedes Bild.
            RectTransform panel = rb != null ? FindPanel() : null;
            RectTransform parent = panel != null ? panel.parent as RectTransform : null;
            if (parent == null)
            {
                if (root != null && root.activeSelf) root.SetActive(false);
                return;
            }
            if (root == null) Build();
            if (rt.parent != parent)
            {
                rt.SetParent(parent, false);
                SetLayer(root.transform, parent.gameObject.layer);
                canvas = parent.GetComponentInParent<Canvas>();
                styleDirty = true;
            }
            if (!root.activeSelf)
            {
                root.SetActive(true);
                nextInfo = 0f;
                rb.EnsureIgnore();
            }
            if (rt.GetSiblingIndex() != parent.childCount - 1) rt.SetAsLastSibling();
            Place(panel, parent);
            if (styleDirty) ApplyStyle(parent);
            Refresh(rb, box);
        }

        static RectTransform FindPanel()
        {
            RectTransform p = SeneaLPanel();
            if (p != null) return p;
            InventoryGui g = InventoryGui.instance;
            return g != null ? g.m_container : null;
        }

        static RectTransform SeneaLPanel()
        {
            if (!lookedUp)
            {
                lookedUp = true;
                Type t = AccessTools.TypeByName("SeneaLUI.Patches.InventoryGuiPatches");
                Type cv = AccessTools.TypeByName("SeneaLUI.Inv.ContainerView");
                if (t != null) fChest = AccessTools.Field(t, "Chest");
                if (cv != null)
                {
                    pPanel = AccessTools.Property(cv, "Panel");
                    pShown = AccessTools.Property(cv, "Shown");
                }
                if (t != null || cv != null)
                    PoVRecyclerPlugin.Log.LogInfo("SeneaL UI Truhenfenster: " + (fChest != null && pPanel != null ? "gefunden" : "nicht gefunden, Leiste am Vanilla-Fenster"));
            }
            if (fChest == null || pPanel == null) return null;
            try
            {
                object view = fChest.GetValue(null);
                if (view == null) return null;
                if (pShown != null && !(bool)pShown.GetValue(view, null)) return null;
                RectTransform panel = pPanel.GetValue(view, null) as RectTransform;
                if (panel == null || !panel.gameObject.activeInHierarchy) return null;
                return panel;
            }
            catch (Exception e)
            {
                PoVRecyclerPlugin.WarnOnce("seneal-panel", "SeneaL-Truhenfenster nicht lesbar: " + e.Message);
                fChest = null;
                return null;
            }
        }

        static void Build()
        {
            root = new GameObject("PoVRecyclerBar", typeof(RectTransform));
            rt = root.GetComponent<RectTransform>();
            bg = root.AddComponent<Image>();
            bg.raycastTarget = true;
            root.AddComponent<LayoutElement>().ignoreLayout = true;

            tabS = MakeButton(rt, "TabSalvage", out tabSImg, out tabSTxt);
            Pin(tabS.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -10), new Vector2(120, 30));
            tabS.onClick.AddListener(OnSalvage);
            tabD = MakeButton(rt, "TabDisenchant", out tabDImg, out tabDTxt);
            Pin(tabD.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(134, -10), new Vector2(130, 30));
            tabD.onClick.AddListener(OnDisenchant);
            go = MakeButton(rt, "Recycle", out goImg, out goTxt);
            Pin(go.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(140, 30));
            go.onClick.AddListener(OnGo);
            tabSTxt.text = "Salvage";
            tabDTxt.text = "Disenchant";
            goTxt.text = "Recycle";

            track = MakeImage(rt, "Track");
            RectTransform tr = track.rectTransform;
            tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1);
            tr.offsetMin = new Vector2(10, -58); tr.offsetMax = new Vector2(-10, -48);
            fill = MakeImage(tr, "Fill");
            RectTransform fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0, 1);
            fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;

            info = MakeText(rt, "Info");
            RectTransform ir = info.rectTransform;
            ir.anchorMin = new Vector2(0, 0); ir.anchorMax = new Vector2(1, 0);
            ir.offsetMin = new Vector2(12, 8); ir.offsetMax = new Vector2(-12, 30);
            info.alignment = TextAlignmentOptions.MidlineLeft;
            info.fontSize = 15f;
            root.SetActive(false);
        }

        // Unter das Fenster (gleiche Breite); reicht der Bildschirm nach unten nicht, darueber.
        static void Place(RectTransform panel, RectTransform parent)
        {
            panel.GetWorldCorners(corners); // 0 unten links, 1 oben links, 2 oben rechts, 3 unten rechts
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 bottom = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            bool above = bottom.y - (H + Gap) * Mathf.Abs(parent.lossyScale.y) < 0f;
            Vector3 bl = parent.InverseTransformPoint(corners[0]);
            Vector3 tl = parent.InverseTransformPoint(corners[1]);
            Vector3 br = parent.InverseTransformPoint(corners[3]);
            Vector2 half = new Vector2(0.5f, 0.5f);
            if (rt.anchorMin != half) { rt.anchorMin = half; rt.anchorMax = half; }
            rt.pivot = new Vector2(0.5f, above ? 0f : 1f);
            rt.sizeDelta = new Vector2(Mathf.Max(300f, br.x - bl.x), H);
            rt.localPosition = new Vector3((bl.x + br.x) * 0.5f, above ? tl.y + Gap : bl.y - Gap, 0f);
        }

        static void ApplyStyle(RectTransform parent)
        {
            styleDirty = false;
            if (!themeHooked && Bridge.HasApi)
            {
                themeHooked = true;
                Bridge.OnThemeChanged(delegate { styleDirty = true; });
            }
            themed = Bridge.HasTheme;
            sWindow = themed ? Bridge.Part("Window") : null;
            sTab = themed ? Bridge.Part("Tab") : null;
            sTabOn = themed ? Bridge.Part("TabOn") : null;
            sTabHover = themed ? Bridge.Part("TabHover") : null;
            sPrimary = themed ? Bridge.Part("Primary") : null;
            sPrimaryHover = themed ? Bridge.Part("PrimaryHover") : null;
            sTrack = themed ? Bridge.Part("Track") : null;
            cText = new Color(0.93f, 0.88f, 0.78f);
            cMuted = new Color(0.66f, 0.62f, 0.55f);
            cAccent = new Color(0.95f, 0.62f, 0.2f);
            cOnPrimary = Color.white;
            if (themed)
            {
                Color c;
                if (Bridge.Color("Text", out c)) cText = c;
                if (Bridge.Color("Muted", out c)) cMuted = c;
                if (Bridge.Color("Accent", out c)) cAccent = c;
                if (Bridge.Color("OnPrimary", out c)) cOnPrimary = c;
            }

            float mult = 1f;
            if (themed && canvas != null && Bridge.PixelsPerUnit > 0f) mult = canvas.referencePixelsPerUnit / Bridge.PixelsPerUnit;

            TMP_FontAsset vanilla = VanillaFont();
            TMP_FontAsset body = themed ? Bridge.Font("Body") : null;
            TMP_FontAsset strong = themed ? Bridge.Font("Strong") : null;
            if (body == null) body = vanilla;
            if (strong == null) strong = body;

            Skin(bg, sWindow, mult, new Color(0.08f, 0.07f, 0.06f, 0.9f));
            Skin(track, sTrack, mult, new Color(0.04f, 0.04f, 0.04f, 0.9f));
            Skin(fill, sTrack, mult, cAccent);
            if (fill.sprite != null) fill.color = cAccent;
            Skin(goImg, sPrimary, mult, new Color(0.62f, 0.38f, 0.12f, 1f));
            Hover(go, sPrimaryHover);
            Hover(tabS, sTabHover);
            Hover(tabD, sTabHover);
            tabSImg.pixelsPerUnitMultiplier = mult;
            tabDImg.pixelsPerUnitMultiplier = mult;
            Font(tabSTxt, body, 18f);
            Font(tabDTxt, body, 18f);
            Font(goTxt, strong, 18f);
            Font(info, body, 15f);
            goTxt.color = cOnPrimary;
            info.color = cMuted;
            tabSImg.sprite = null; // Zustand setzt Refresh neu
            tabDImg.sprite = null;
            lastTabMode = -1;
        }

        static int lastTabMode = -1;

        static void Refresh(RecyclerBox rb, Container box)
        {
            bool running = RecyclerWork.Running;
            int mode = running ? RecyclerWork.RunningMode : rb.Mode;
            if (mode != lastTabMode)
            {
                lastTabMode = mode;
                Tab(tabSImg, tabSTxt, mode == RecyclerWork.ModeSalvage);
                Tab(tabDImg, tabDTxt, mode == RecyclerWork.ModeDisenchant);
                nextInfo = 0f;
            }
            if (tabS.interactable == running) { tabS.interactable = !running; tabD.interactable = !running; }
            string goText = running ? "Stop" : "Recycle";
            if (goTxt.text != goText) goTxt.text = goText;
            fill.rectTransform.anchorMax = new Vector2(running ? RecyclerWork.Progress : 0f, 1f);

            string text;
            if (running)
                text = (mode == RecyclerWork.ModeDisenchant ? "Disenchanting " : "Salvaging ") + RecyclerWork.ProgressText;
            else
            {
                if (Time.unscaledTime < nextInfo) return;
                nextInfo = Time.unscaledTime + 0.25f;
                int ok, other;
                RecyclerWork.Count(box, mode, out ok, out other);
                string past = mode == RecyclerWork.ModeDisenchant ? "disenchanted" : "salvaged";
                if (ok > 0)
                    text = ok + (ok == 1 ? " item" : " items") + " can be " + past + (other > 0 ? ", " + other + " other stay" : "");
                else if (other > 0)
                    text = "Nothing here can be " + past + ".";
                else
                    text = "Put loot in, choose a mode, then Recycle.";
            }
            if (text != lastInfo) { lastInfo = text; info.text = text; }
        }

        static void OnSalvage() { SetMode(RecyclerWork.ModeSalvage); }
        static void OnDisenchant() { SetMode(RecyclerWork.ModeDisenchant); }

        static void SetMode(int m)
        {
            if (RecyclerWork.Running) return;
            Container box = RecyclerWork.OpenContainer();
            RecyclerBox rb = box != null ? box.GetComponent<RecyclerBox>() : null;
            if (rb != null) rb.Mode = m;
        }

        static void OnGo()
        {
            if (RecyclerWork.Running) { RecyclerWork.Stop("stopped"); return; }
            Container box = RecyclerWork.OpenContainer();
            RecyclerBox rb = box != null ? box.GetComponent<RecyclerBox>() : null;
            if (rb != null) RecyclerWork.Start(box, rb.Mode);
        }

        // --- Bausteine ---

        static void Tab(Image img, TextMeshProUGUI txt, bool on)
        {
            Sprite s = on ? sTabOn : sTab;
            if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; img.color = Color.white; }
            else { img.sprite = null; img.color = on ? new Color(0.36f, 0.26f, 0.13f, 1f) : new Color(0.17f, 0.15f, 0.12f, 1f); }
            txt.color = on ? cText : cMuted;
        }

        static void Skin(Image img, Sprite s, float mult, Color fallback)
        {
            if (s != null)
            {
                img.sprite = s;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = mult;
                img.color = Color.white;
            }
            else
            {
                img.sprite = null;
                img.color = fallback;
            }
        }

        static void Hover(Button b, Sprite hover)
        {
            if (hover != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = new SpriteState();
                ss.highlightedSprite = hover;
                ss.pressedSprite = hover;
                b.spriteState = ss;
            }
            else
            {
                b.transition = Selectable.Transition.ColorTint;
                ColorBlock cb = ColorBlock.defaultColorBlock;
                cb.highlightedColor = new Color(1.2f, 1.15f, 1.05f, 1f);
                cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
                b.colors = cb;
            }
        }

        static void Font(TextMeshProUGUI t, TMP_FontAsset f, float size)
        {
            if (f != null) t.font = f;
            t.fontSize = size;
        }

        static TMP_FontAsset VanillaFont()
        {
            InventoryGui g = InventoryGui.instance;
            if (g != null && g.m_containerName != null && g.m_containerName.font != null) return g.m_containerName.font;
            return null;
        }

        static Button MakeButton(Transform parent, string name, out Image img, out TextMeshProUGUI txt)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            img = g.AddComponent<Image>();
            Button b = g.AddComponent<Button>();
            b.targetGraphic = img;
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            txt = MakeText(g.transform, "Text");
            RectTransform tr = txt.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(6, 0); tr.offsetMax = new Vector2(-6, 0);
            txt.alignment = TextAlignmentOptions.Center;
            return b;
        }

        static Image MakeImage(Transform parent, string name)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            Image img = g.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI MakeText(Transform parent, string name)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset f = VanillaFont();
            if (f != null) t.font = f;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.fontSize = 18f;
            return t;
        }

        static void Pin(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }
    }
}
