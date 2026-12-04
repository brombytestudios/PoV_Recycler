// PoV Recycler: Bauteil "Recycler" mit eigenem Inventar (8x6). Was man hineinlegt, wird mit Path of Valheimans eigener
// Logik Stueck fuer Stueck zerlegt (Salvage) oder entzaubert (Disenchant); der Ertrag landet im Recycler.
// Wunsch des Nutzers vom 02.12.2026, Design: Tools\PoVRecycler\DESIGN.md.
// Gehoert auf den Server und zu allen Spielern (Jotunn prueft das beim Verbinden).
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\PoVRecycler\Build-PoVRecycler.ps1
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace Senfdeckel.PoVRecycler
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(PovGuid, BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(Jotunn.Main.ModGuid, BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(Bridge.ApiGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class PoVRecyclerPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povrecycler";
        public const string PluginName = "PoV Recycler";
        public const string PluginVersion = "1.2.0";
        const string PovGuid = "treextr.pathofvalheiman";

        internal static ManualLogSource Log;
        static ConfigEntry<float> cfgSeconds;
        static ConfigEntry<string> cfgModel;
        static ConfigEntry<bool> cfgNormals;
        static readonly HashSet<string> warned = new HashSet<string>();

        public static float SecondsPerItem
        {
            get { return cfgSeconds != null ? Mathf.Clamp(cfgSeconds.Value, 0.1f, 5f) : 0.5f; }
        }

        // true = eigenes Modell (ab 1.2.0 Entwurf A2), false = Truhe mit Anbauten wie in 1.0.0. Wirkt beim naechsten Spielstart.
        public static bool CustomModel
        {
            get { return cfgModel == null || !string.Equals(cfgModel.Value, "Chest", StringComparison.OrdinalIgnoreCase); }
        }

        // Normalmaps auf dem eigenen Modell (ab 1.2.0). Aus, falls Valheims Shader sie falsch zeigt. Wirkt nach Neustart.
        public static bool NormalMaps
        {
            get { return cfgNormals == null || cfgNormals.Value; }
        }

        void Awake()
        {
            Log = Logger;
            cfgNormals = Config.Bind("Model", "Normal maps", true,
                "Normalmaps (Relief von Brettern, Stein und Eisen) auf dem eigenen Modell. Ausschalten, falls die Oberflaeche im Spiel falsch beleuchtet wirkt. Wirkt nach Neustart.");
            cfgModel = Config.Bind("Model", "Style", "Custom",
                new ConfigDescription("Aussehen des Recyclers: Custom = eigenes Modell (Trichter-Zerleger), Chest = Truhe mit Amboss und Schraubstock wie in 1.0.0. Wirkt nach Neustart.",
                    new AcceptableValueList<string>("Custom", "Chest")));
            cfgSeconds = Config.Bind("Recycler", "Seconds per item", 0.5f,
                new ConfigDescription("Laufzeit je Gegenstand beim Recyceln (Fortschrittsbalken).", new AcceptableValueRange<float>(0.1f, 5f)));

            Harmony h = new Harmony(PluginGuid);
            if (PoV.Init())
            {
                HarmonyMethod pre1 = new HarmonyMethod(typeof(RecyclerWork), "AtStationPrefix");
                pre1.priority = Priority.First;
                h.Patch(PoV.AtStation, pre1);
                HarmonyMethod pre2 = new HarmonyMethod(typeof(RecyclerWork), "GivePrefix");
                pre2.priority = Priority.First;
                h.Patch(PoV.Give, pre2);
            }
            else
                Logger.LogError("PoV-Funktionen fehlen:" + PoV.Missing + ". Der Recycler laesst sich bauen, verarbeitet aber nichts.");

            var hover = AccessTools.Method(typeof(Container), "GetHoverText");
            if (hover != null) h.Patch(hover, null, new HarmonyMethod(typeof(PoVRecyclerPlugin), "HoverPostfix"));

            PrefabManager.OnVanillaPrefabsAvailable += RecyclerPiece.Register;
            Logger.LogInfo(PluginName + " " + PluginVersion + " aktiv: PoV " + (PoV.Ready ? "ok" : "FEHLT") +
                ", SeneaL API " + (Bridge.HasApi ? "da" : "nicht da") + ", " + SecondsPerItem + " s je Gegenstand, Modell " + (CustomModel ? "eigenes" : "Truhe") + ", Normalmaps " + (NormalMaps ? "an" : "aus"));
        }

        void Update()
        {
            if (Player.m_localPlayer == null) return;
            try
            {
                RecyclerBar.Tick();
                RecyclerWork.Tick(Time.deltaTime);
            }
            catch (Exception e)
            {
                WarnOnce("update", "Fehler im Recycler: " + e);
                RecyclerWork.Stop("error");
            }
        }

        static void HoverPostfix(Container __instance, ref string __result)
        {
            if (__instance == null || string.IsNullOrEmpty(__result)) return;
            RecyclerBox rb = __instance.GetComponent<RecyclerBox>();
            if (rb == null) return;
            __result += "\nMode: " + RecyclerWork.ModeName(rb.Mode);
        }

        internal static void WarnOnce(string key, string text)
        {
            if (!warned.Add(key)) return;
            if (Log != null) Log.LogWarning(text);
        }
    }
}
