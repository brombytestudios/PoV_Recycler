// Zugriff auf Path of Valheiman 6.0.16 (Namespace PassiveTree) per Reflection. Geprueft mit Mono.Cecil am 02.12.2026:
// - CraftSalvage.Allowed(ItemData) / Salvage(Player, Inventory, ItemData) (private static), AtStation(Player p, Recipe r)
//   und Give(Player p, ItemDrop res, int count) (private static, werden fuer den Recycler kurz umgeleitet).
// - Loot.Disenchant.Can(ItemData) / Do(Player, Inventory, ItemData, Action<ItemDrop,int>) (public static).
// - Rarity.Of(ItemData) -> ItemRarity (Common 0, Magic 1, Rare 2, Unique 3, Legendary 4).
// - Loot.ItemSockets.Contents(ItemData) -> string[] (belegte Sockel = Sigille, gehen beim Zerlegen verloren).
using System;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVRecycler
{
    static class PoV
    {
        public const int Common = 0, Magic = 1, Rare = 2, Unique = 3, Legendary = 4;

        static MethodInfo mAllowed, mSalvage, mCan, mDo, mRarity, mSockets;
        public static MethodInfo AtStation, Give;
        public static bool Ready;
        public static string Missing = "";

        public static bool Init()
        {
            Type salvage = AccessTools.TypeByName("PassiveTree.CraftSalvage");
            Type dis = AccessTools.TypeByName("PassiveTree.Loot.Disenchant");
            Type rarity = AccessTools.TypeByName("PassiveTree.Rarity");
            Type sockets = AccessTools.TypeByName("PassiveTree.Loot.ItemSockets");
            if (salvage != null)
            {
                mAllowed = AccessTools.Method(salvage, "Allowed", new[] { typeof(ItemDrop.ItemData) });
                mSalvage = AccessTools.Method(salvage, "Salvage", new[] { typeof(Player), typeof(Inventory), typeof(ItemDrop.ItemData) });
                AtStation = AccessTools.Method(salvage, "AtStation", new[] { typeof(Player), typeof(Recipe) });
                Give = AccessTools.Method(salvage, "Give", new[] { typeof(Player), typeof(ItemDrop), typeof(int) });
            }
            if (dis != null)
            {
                mCan = AccessTools.Method(dis, "Can", new[] { typeof(ItemDrop.ItemData) });
                mDo = AccessTools.Method(dis, "Do", new[] { typeof(Player), typeof(Inventory), typeof(ItemDrop.ItemData), typeof(Action<ItemDrop, int>) });
            }
            if (rarity != null) mRarity = AccessTools.Method(rarity, "Of", new[] { typeof(ItemDrop.ItemData) });
            if (sockets != null) mSockets = AccessTools.Method(sockets, "Contents", new[] { typeof(ItemDrop.ItemData) });

            Missing = "";
            if (mAllowed == null) Missing += " CraftSalvage.Allowed";
            if (mSalvage == null) Missing += " CraftSalvage.Salvage";
            if (AtStation == null) Missing += " CraftSalvage.AtStation";
            if (Give == null) Missing += " CraftSalvage.Give";
            if (mCan == null) Missing += " Loot.Disenchant.Can";
            if (mDo == null) Missing += " Loot.Disenchant.Do";
            if (mRarity == null) Missing += " Rarity.Of";
            if (mSockets == null) Missing += " Loot.ItemSockets.Contents";
            Ready = mAllowed != null && mSalvage != null && AtStation != null && Give != null && mCan != null && mDo != null;
            return Ready;
        }

        public static bool CanSalvage(ItemDrop.ItemData it)
        {
            if (!Ready || it == null) return false;
            return (bool)mAllowed.Invoke(null, new object[] { it });
        }

        public static bool CanDisenchant(ItemDrop.ItemData it)
        {
            if (!Ready || it == null) return false;
            return (bool)mCan.Invoke(null, new object[] { it });
        }

        public static bool Salvage(Player p, Inventory inv, ItemDrop.ItemData it)
        {
            return (bool)mSalvage.Invoke(null, new object[] { p, inv, it });
        }

        public static bool Disenchant(Player p, Inventory inv, ItemDrop.ItemData it, Action<ItemDrop, int> give)
        {
            return (bool)mDo.Invoke(null, new object[] { p, inv, it, give });
        }

        public static int RarityOf(ItemDrop.ItemData it)
        {
            if (mRarity == null || it == null) return Common;
            try { return Convert.ToInt32(mRarity.Invoke(null, new object[] { it })); }
            catch { return Common; }
        }

        public static int SocketedSigils(ItemDrop.ItemData it)
        {
            if (mSockets == null || it == null) return 0;
            try
            {
                string[] c = mSockets.Invoke(null, new object[] { it }) as string[];
                if (c == null) return 0;
                int n = 0;
                foreach (string s in c) if (!string.IsNullOrEmpty(s)) n++;
                return n;
            }
            catch { return 0; }
        }
    }
}
