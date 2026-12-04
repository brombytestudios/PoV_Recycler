// Verarbeitung im Recycler: laeuft beim Spieler, der ihn offen hat (nur dort gibt es PoVs Berufs-Stats).
// Der Oeffnende ist ZDO-Besitzer (Vanilla-Open; MultiUserChest per MUC_Ignore aus), also darf er das Inventar aendern.
// Verarbeitet wird nur, was beim Druck auf Recycle im Recycler lag (keine Ertraege, nichts spaeter Hineingelegtes).
// Je Schritt (Config, Standard 0,5 s) ein Gegenstand:
// - Disenchant: PoV Loot.Disenchant.Do(spieler, recyclerInv, item, Deliver).
// - Salvage: PoV CraftSalvage.Salvage(spieler, recyclerInv, item); nur waehrend des Aufrufs liefern die Prefixe
//   AtStation = true und leiten Give nach Deliver um. Werte, Berufs-Boni und Berufserfahrung bleiben PoVs eigene.
// Deliver: in den Recycler, passt es nicht: ins Spielerinventar, sonst vor den Recycler.
using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVRecycler
{
    static class RecyclerWork
    {
        public const int ModeSalvage = 0, ModeDisenchant = 1;

        sealed class Job
        {
            public Container Box;
            public int Mode;
            public int Total, Done, Failed;
            public float Timer;
            public HashSet<ItemDrop.ItemData> Skip = new HashSet<ItemDrop.ItemData>();
            // Nur was beim Druck auf Recycle im Recycler lag (Ertraege und spaeter Hineingelegtes nicht).
            public HashSet<ItemDrop.ItemData> Targets = new HashSet<ItemDrop.ItemData>();
        }

        static Job job;
        static bool redirect;
        static Inventory target;
        static Player targetPlayer;
        static Vector3 targetPos;
        static int toPlayer, toGround;
        static readonly System.Reflection.FieldInfo fCurrent = AccessTools.Field(typeof(InventoryGui), "m_currentContainer");
        static readonly System.Reflection.FieldInfo fDrag = AccessTools.Field(typeof(InventoryGui), "m_dragItem");

        public static bool Running { get { return job != null; } }
        public static Container RunningBox { get { return job != null ? job.Box : null; } }
        public static int RunningMode { get { return job != null ? job.Mode : -1; } }
        public static float Progress
        {
            get { return job == null || job.Total <= 0 ? 0f : Mathf.Clamp01((job.Done + job.Failed) / (float)job.Total); }
        }
        public static string ProgressText
        {
            get { return job == null ? "" : (job.Done + job.Failed) + " / " + job.Total; }
        }

        public static string ModeName(int mode) { return mode == ModeDisenchant ? "Disenchant" : "Salvage"; }
        static string ModePast(int mode) { return mode == ModeDisenchant ? "disenchanted" : "salvaged"; }

        public static Container OpenContainer()
        {
            InventoryGui g = InventoryGui.instance;
            if (g == null || !g.IsContainerOpen()) return null;
            return fCurrent != null ? fCurrent.GetValue(g) as Container : null;
        }

        public static bool Eligible(ItemDrop.ItemData it, int mode)
        {
            if (it == null || it.m_shared == null) return false;
            try { return mode == ModeDisenchant ? PoV.CanDisenchant(it) : PoV.CanSalvage(it); }
            catch (Exception e) { PoVRecyclerPlugin.WarnOnce("eligible", "Pruefung fehlgeschlagen: " + Inner(e)); return false; }
        }

        // Grund, warum ein Gegenstand eine Rueckfrage braucht, sonst null.
        public static string ValuableReason(ItemDrop.ItemData it)
        {
            int r = PoV.RarityOf(it);
            if (r >= PoV.Legendary) return "Legendary";
            if (r == PoV.Unique) return "Unique";
            if (it.m_customData != null)
            {
                if (it.m_customData.ContainsKey("senfdeckel.divine")) return "Divine enchant";
                if (it.m_customData.ContainsKey("senfdeckel.mirrored")) return "Mirrored";
            }
            if (PoV.SocketedSigils(it) > 0) return "Socketed sigils (destroyed)";
            return null;
        }

        // Zaehlt, was im Modus verarbeitet wuerde; fuer die Infozeile.
        public static void Count(Container box, int mode, out int eligible, out int other)
        {
            eligible = 0; other = 0;
            if (box == null) return;
            foreach (ItemDrop.ItemData it in box.GetInventory().GetAllItems())
            {
                if (Eligible(it, mode)) eligible++;
                else other++;
            }
        }

        public static void Start(Container box, int mode)
        {
            if (box == null || job != null) return;
            if (!PoV.Ready) { Say("Recycler: Path of Valheiman functions not found, nothing done."); return; }
            if (!box.IsOwner()) { Say("Recycler: still syncing, try again in a moment."); return; }
            List<ItemDrop.ItemData> all = new List<ItemDrop.ItemData>();
            List<ItemDrop.ItemData> valuable = new List<ItemDrop.ItemData>();
            Dictionary<string, int> reasons = new Dictionary<string, int>();
            foreach (ItemDrop.ItemData it in box.GetInventory().GetAllItems())
            {
                if (!Eligible(it, mode)) continue;
                all.Add(it);
                string why = ValuableReason(it);
                if (why == null) continue;
                valuable.Add(it);
                int n;
                reasons.TryGetValue(why, out n);
                reasons[why] = n + 1;
            }
            if (all.Count == 0)
            {
                Say(mode == ModeDisenchant
                    ? "Nothing in the recycler can be disenchanted (Magic or better, not stackable)."
                    : "Nothing in the recycler can be salvaged (equipment with a recipe).");
                return;
            }
            if (valuable.Count == 0) { Begin(box, mode, null); return; }

            StringBuilder sb = new StringBuilder();
            sb.Append(valuable.Count).Append(valuable.Count == 1 ? " valuable item is" : " valuable items are")
              .Append(" among the ").Append(all.Count).Append(" to ").Append(ModeName(mode).ToLowerInvariant()).Append(":\n");
            foreach (KeyValuePair<string, int> kv in reasons) sb.Append("\n- ").Append(kv.Value).Append(" x ").Append(kv.Key);
            sb.Append("\n\nThey are destroyed for good.");
            Container askedBox = box;
            Ask.Valuable("Recycler", sb.ToString(),
                delegate { if (OpenContainer() == askedBox) Begin(askedBox, mode, valuable); },
                delegate { if (OpenContainer() == askedBox) Begin(askedBox, mode, new List<ItemDrop.ItemData>()); });
        }

        // confirmed: null = es gab nichts Wertvolles; sonst die freigegebenen wertvollen Gegenstaende (leer = alle behalten).
        static void Begin(Container box, int mode, List<ItemDrop.ItemData> confirmed)
        {
            if (job != null || box == null) return;
            job = new Job { Box = box, Mode = mode, Timer = 0f };
            HashSet<ItemDrop.ItemData> ok = new HashSet<ItemDrop.ItemData>();
            if (confirmed != null) foreach (ItemDrop.ItemData it in confirmed) ok.Add(it);
            foreach (ItemDrop.ItemData it in box.GetInventory().GetAllItems())
                if (Eligible(it, mode) && (ValuableReason(it) == null || ok.Contains(it))) job.Targets.Add(it);
            toPlayer = 0; toGround = 0;
            job.Total = Remaining();
            if (job.Total == 0) { job = null; Say("Recycler: nothing left to " + ModeName(mode).ToLowerInvariant() + "."); }
            else RecyclerBox.MarkBusy(box);
        }

        public static void Stop(string why)
        {
            if (job == null) return;
            Job j = job;
            job = null;
            Summary(j, why);
        }

        static int Remaining()
        {
            int n = 0;
            ItemDrop.ItemData dragged = DragItem();
            foreach (ItemDrop.ItemData it in job.Box.GetInventory().GetAllItems())
                if (Wanted(it, dragged)) n++;
            return n;
        }

        static ItemDrop.ItemData DragItem()
        {
            InventoryGui g = InventoryGui.instance;
            return g != null && fDrag != null ? fDrag.GetValue(g) as ItemDrop.ItemData : null;
        }

        static bool Wanted(ItemDrop.ItemData it, ItemDrop.ItemData dragged)
        {
            if (it == null || it == dragged || job.Skip.Contains(it) || !job.Targets.Contains(it)) return false;
            return Eligible(it, job.Mode);
        }

        static bool StillValid()
        {
            Player p = Player.m_localPlayer;
            if (p == null || p.IsDead()) return false;
            if (job.Box == null || OpenContainer() != job.Box) return false;
            return job.Box.IsOwner();
        }

        public static void Tick(float dt)
        {
            if (job == null) return;
            if (!StillValid()) { Stop("stopped (recycler closed)"); return; }
            job.Timer += dt;
            if (job.Timer < PoVRecyclerPlugin.SecondsPerItem) return;
            job.Timer = 0f;

            ItemDrop.ItemData dragged = DragItem();
            ItemDrop.ItemData next = null;
            foreach (ItemDrop.ItemData it in job.Box.GetInventory().GetAllItems())
                if (Wanted(it, dragged)) { next = it; break; }
            if (next == null) { Stop(null); return; }

            if (ProcessOne(Player.m_localPlayer, job.Box, next, job.Mode)) job.Done++;
            else { job.Skip.Add(next); job.Failed++; }
            RecyclerBox.MarkBusy(job.Box); // Zahnraeder drehen sich bei allen, die den Recycler sehen
            int left = Remaining();
            job.Total = job.Done + job.Failed + left; // herausgenommene Gegenstaende zaehlen nicht mehr mit
            if (left == 0) Stop(null);
        }

        static bool ProcessOne(Player p, Container box, ItemDrop.ItemData it, int mode)
        {
            Inventory inv = box.GetInventory();
            string name = it.m_shared.m_name;
            target = inv;
            targetPlayer = p;
            targetPos = box.transform.position + box.transform.forward * 1.2f + Vector3.up;
            bool ok = false;
            try
            {
                if (mode == ModeDisenchant)
                {
                    ok = PoV.Disenchant(p, inv, it, Deliver);
                    if (ok) p.Message(MessageHud.MessageType.Center, Localization.instance.Localize("Disenchanted: " + name));
                }
                else
                {
                    redirect = true;
                    try { ok = PoV.Salvage(p, inv, it); }
                    finally { redirect = false; }
                }
            }
            catch (Exception e)
            {
                ok = !inv.ContainsItem(it);
                PoVRecyclerPlugin.Log.LogWarning(ModeName(mode) + " von " + name + " fehlgeschlagen: " + Inner(e));
            }
            finally
            {
                redirect = false;
                target = null;
                targetPlayer = null;
            }
            if (ok) RecyclerPiece.PlayEffect(box.transform);
            return ok;
        }

        // Ziel fuer PoVs Ertraege (Give bzw. Disenchant-Callback).
        static void Deliver(ItemDrop drop, int count)
        {
            if (drop == null || drop.m_itemData == null || count <= 0) return;
            int max = Math.Max(1, drop.m_itemData.m_shared.m_maxStackSize);
            while (count > 0)
            {
                int n = Math.Min(count, max);
                count -= n;
                ItemDrop.ItemData d = drop.m_itemData.Clone();
                d.m_dropPrefab = drop.gameObject;
                d.m_stack = n;
                d.m_worldLevel = (byte)Game.m_worldLevel;
                if (target != null && target.CanAddItem(d, -1) && target.AddItem(d)) continue;
                Inventory pi = targetPlayer != null ? targetPlayer.GetInventory() : null;
                if (pi != null && pi.CanAddItem(d, -1) && pi.AddItem(d)) { toPlayer++; continue; }
                ItemDrop.DropItem(d, n, targetPos, Quaternion.identity);
                toGround++;
            }
        }

        static void Summary(Job j, string why)
        {
            StringBuilder sb = new StringBuilder("Recycler: ");
            sb.Append(j.Done).Append(j.Done == 1 ? " item " : " items ").Append(ModePast(j.Mode));
            if (j.Failed > 0) sb.Append(", ").Append(j.Failed).Append(" refused");
            if (why != null) sb.Append(" - ").Append(why);
            if (toPlayer > 0) sb.Append(". Recycler full: ").Append(toPlayer).Append(" stacks went to your inventory");
            if (toGround > 0) sb.Append(". ").Append(toGround).Append(" stacks dropped in front of it");
            Say(sb.ToString());
            PoVRecyclerPlugin.Log.LogInfo(sb.ToString());
        }

        static void Say(string text)
        {
            Player p = Player.m_localPlayer;
            if (p != null) p.Message(MessageHud.MessageType.Center, text);
        }

        static string Inner(Exception e)
        {
            while (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + ": " + e.Message;
        }

        // Harmony: nur waehrend eines Recycler-Salvage aktiv.
        public static bool AtStationPrefix(ref bool __result)
        {
            if (!redirect) return true;
            __result = true;
            return false;
        }

        public static bool GivePrefix(ItemDrop res, int count)
        {
            if (!redirect) return true;
            Deliver(res, count);
            return false;
        }
    }
}
