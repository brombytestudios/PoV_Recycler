// SeneaL API 1.2.0 (weiche Abhaengigkeit "seneaL.valheim.api"). Alles, was SeneaL-Typen beruehrt, steht in SeneaLApi
// und wird nur aufgerufen, wenn das Plugin geladen ist; so laedt der Recycler auch ohne SeneaL.
// Theme: Themes.Sprite(ThemePart), Themes.Font(ThemeFont), Themes.TryColor(ThemeColor), Themes.PixelsPerUnit, Themes.Changed.
// Dialog: Dialogs.Choose(title, text, DialogButton[]) (Feature "dialogs.choice"), sonst Dialogs.Confirm.
using System;
using BepInEx.Bootstrap;
using SeneaL.API;
using TMPro;
using UnityEngine;

namespace Senfdeckel.PoVRecycler
{
    static class Bridge
    {
        public const string ApiGuid = "seneaL.valheim.api";
        static int has = -1;

        public static bool HasApi
        {
            get
            {
                if (has < 0) has = Chainloader.PluginInfos.ContainsKey(ApiGuid) ? 1 : 0;
                return has == 1;
            }
        }

        public static bool HasTheme
        {
            get
            {
                if (!HasApi) return false;
                try { return SeneaLApi.HasTheme(); }
                catch (Exception e) { PoVRecyclerPlugin.WarnOnce("theme", "SeneaL-Theme nicht lesbar: " + e.Message); return false; }
            }
        }

        public static Sprite Part(string name)
        {
            if (!HasApi) return null;
            try { return SeneaLApi.Part(name); } catch { return null; }
        }

        public static TMP_FontAsset Font(string name)
        {
            if (!HasApi) return null;
            try { return SeneaLApi.Font(name); } catch { return null; }
        }

        public static bool Color(string name, out Color c)
        {
            c = UnityEngine.Color.white;
            if (!HasApi) return false;
            try { return SeneaLApi.TryColor(name, out c); } catch { return false; }
        }

        public static float PixelsPerUnit
        {
            get
            {
                if (!HasApi) return 100f;
                try { return SeneaLApi.Ppu(); } catch { return 100f; }
            }
        }

        public static void OnThemeChanged(Action a)
        {
            if (!HasApi) return;
            try { SeneaLApi.OnChanged(a); } catch { }
        }
    }

    // Rueckfrage bei wertvollen Gegenstaenden. all = alles verarbeiten, keep = Wertvolles liegen lassen.
    static class Ask
    {
        public static void Valuable(string title, string text, Action all, Action keep)
        {
            if (Bridge.HasApi)
            {
                try { if (SeneaLApi.AskValuable(title, text, all, keep)) return; }
                catch (Exception e) { PoVRecyclerPlugin.WarnOnce("dialog", "SeneaL-Dialog fehlgeschlagen: " + e.Message); }
            }
            // Vanilla (wird von SeneaL ebenfalls umgeleitet, falls dessen Bruecke aktiv ist): Ja = alles, Nein = Wertvolles behalten.
            string body = text + "\n\nYes: recycle all.  No: keep the valuable ones.";
            UnifiedPopup.Push(new YesNoPopup(title, body,
                delegate { UnifiedPopup.Pop(); all(); },
                delegate { UnifiedPopup.Pop(); keep(); },
                false, true));
        }
    }

    static class SeneaLApi
    {
        public static bool HasTheme() { return Api.Has("theme") && Themes.HasProvider; }

        public static Sprite Part(string name) { return Themes.Sprite((ThemePart)Enum.Parse(typeof(ThemePart), name)); }

        public static TMP_FontAsset Font(string name) { return Themes.Font((ThemeFont)Enum.Parse(typeof(ThemeFont), name)); }

        public static bool TryColor(string name, out Color c) { return Themes.TryColor((ThemeColor)Enum.Parse(typeof(ThemeColor), name), out c); }

        public static float Ppu() { return Themes.PixelsPerUnit; }

        public static void OnChanged(Action a) { Themes.Changed += a; }

        public static bool AskValuable(string title, string text, Action all, Action keep)
        {
            if (Api.Has("dialogs.choice"))
            {
                Dialogs.Choose(title, text, new DialogButton[] {
                    new DialogButton("Recycle all", all, true),
                    new DialogButton("Keep valuable", keep, false),
                    new DialogButton("Cancel", delegate { }, false) });
                return true;
            }
            if (Api.Has("dialogs"))
            {
                Dialogs.Confirm(title, text + "\n\nYes: recycle all.  No: keep the valuable ones.", all, keep, "Recycle all", "Keep valuable");
                return true;
            }
            return false;
        }
    }
}
