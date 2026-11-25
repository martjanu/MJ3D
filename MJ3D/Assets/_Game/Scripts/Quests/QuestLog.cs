using System;
using System.Collections.Generic;

namespace Ashvale.Quests
{
    public enum QuestState { Unavailable = 0, Available = 1, Active = 2, Complete = 3, TurnedIn = 4 }

    /// <summary>Adventurer ranks. Chapter 1 goes F → E.</summary>
    public enum Rank { F = 0, E = 1, D = 2, C = 3, B = 4, A = 5, S = 6 }

    /// <summary>Progress of one active quest: a counter per objective (Collect counters are checked live against the bag).</summary>
    public class QuestProgress
    {
        public QuestDefinition Def;
        public QuestState State;
        public int[] Counts;
    }

    /// <summary>
    /// The hero's quests: which are active, how far along, and the adventurer rank. Advances objectives
    /// from game events (fed by the bridge component) and tells when a quest can be turned in.
    /// Plain C#, unit-tested, saved by the save system.
    /// </summary>
    public class QuestLog
    {
        /// <summary>Rank points needed to reach each rank (index = rank). F → E = 100.</summary>
        public static readonly int[] RankThresholds = { 0, 100, 300, 700, 1500, 3000, 6000 };

        readonly Dictionary<string, QuestProgress> quests = new Dictionary<string, QuestProgress>();

        /// <summary>The quests as they are now, for loops that raise <see cref="Changed"/>: a handler may hand a quest in
        /// and start the next one (the Chapter 0 chain does), which would break a loop over the dictionary itself.</summary>
        QuestProgress[] Snapshot()
        {
            var a = new QuestProgress[quests.Count];
            quests.Values.CopyTo(a, 0);
            return a;
        }
        readonly Func<string, int> itemCount;

        public int RankPoints { get; private set; }
        /// <summary>
        /// Rank earned where no Adventurers' Guild can witness it (Chapter II quests): written down, not yet counted.
        /// A guild in a later chapter verifies them (<see cref="ClaimPendingRank"/>).
        /// </summary>
        public int PendingRankPoints { get; set; }
        /// <summary>Quests whose rank reward can't be verified where they're done (no guild): banked instead.</summary>
        public static bool IsUnverified(QuestDefinition d) => d != null && d.id != null && d.id.StartsWith("q_ch2");

        /// <summary>A guild verifies what you did abroad: pending rank points count now.</summary>
        public void ClaimPendingRank()
        {
            if (PendingRankPoints <= 0) return;
            var before = CurrentRank;
            RankPoints += PendingRankPoints; PendingRankPoints = 0;
            if (CurrentRank != before) RankedUp?.Invoke(CurrentRank);
        }
        /// <summary>The guild sets a rank by its own judgement (Vellmark: registered → E, the trial won → C): at least
        /// <paramref name="rank"/>, never lowered.</summary>
        public void RaiseRankTo(Rank rank)
        {
            int need = RankThresholds[(int)rank];
            if (RankPoints >= need) return;
            var before = CurrentRank;
            RankPoints = need;
            if (CurrentRank != before) RankedUp?.Invoke(CurrentRank);
        }
        /// <summary>A guild that recognises no other guild's papers (Vellmark's registration): exactly <paramref name="rank"/>,
        /// up or down. Banked <see cref="PendingRankPoints"/> are left as they are.</summary>
        public void SetRank(Rank rank)
        {
            var before = CurrentRank;
            RankPoints = RankThresholds[(int)rank];
            if (CurrentRank > before) RankedUp?.Invoke(CurrentRank);
        }
        public Rank CurrentRank
        {
            get { var r = Rank.F; for (int i = 1; i < RankThresholds.Length; i++) if (RankPoints >= RankThresholds[i]) r = (Rank)i; return r; }
        }
        public int PointsToNextRank => (int)CurrentRank + 1 < RankThresholds.Length ? RankThresholds[(int)CurrentRank + 1] - RankPoints : 0;

        /// <summary>(quest, objective index) when a counter changed; (quest, -1) on state changes.</summary>
        public event Action<QuestProgress, int> Changed;
        public event Action<Rank> RankedUp;

        public IEnumerable<QuestProgress> All => quests.Values;

        public QuestLog(Func<string, int> itemCount) { this.itemCount = itemCount ?? (_ => 0); }

        /// <summary>Story flags already set: Flag objectives reached before the quest was taken count at once.</summary>
        public Func<string, bool> FlagIsSet { get; set; }

        public QuestState StateOf(string id) => id != null && quests.TryGetValue(id, out var q) ? q.State : QuestState.Unavailable;
        public QuestProgress Get(string id) => id != null && quests.TryGetValue(id, out var q) ? q : null;

        public bool Start(QuestDefinition def)
        {
            if (def == null) return false;
            var q = Get(def.id);
            if (q != null && q.State >= QuestState.Active) return false;
            q = new QuestProgress { Def = def, State = QuestState.Active, Counts = new int[def.objectives != null ? def.objectives.Length : 0] };
            if (FlagIsSet != null)
                for (int i = 0; i < q.Counts.Length; i++)
                    if (def.objectives[i].kind == ObjectiveKind.Flag && FlagIsSet(def.objectives[i].key)) q.Counts[i] = 1;   // done before it was asked
            quests[def.id] = q;
            Refresh(q);
            Changed?.Invoke(q, -1);
            return true;
        }

        /// <summary>Drop every quest the filter matches from the log (a new chapter starts with a clean log). Rank stays.</summary>
        public int RemoveWhere(Func<string, bool> match)
        {
            var gone = new List<string>();
            foreach (var kv in quests) if (match(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone) quests.Remove(id);
            return gone.Count;
        }

        // ---------------- events ----------------

        public void OnKill(string enemyId)
        {
            foreach (var q in Snapshot())
            {
                if (q.State != QuestState.Active) continue;
                for (int i = 0; i < q.Counts.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    bool match = (o.kind == ObjectiveKind.Kill && (string.IsNullOrEmpty(o.key) || o.key == enemyId)) || (o.kind == ObjectiveKind.KillBoss && o.key == enemyId);
                    if (match && q.Counts[i] < Math.Max(1, o.count)) { q.Counts[i]++; Changed?.Invoke(q, i); }
                }
                Refresh(q);
            }
        }

        public void OnFloorReached(int floor)
        {
            foreach (var q in Snapshot())
            {
                if (q.State != QuestState.Active) continue;
                for (int i = 0; i < q.Counts.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    if (o.kind == ObjectiveKind.ReachFloor && floor >= o.count && q.Counts[i] < 1) { q.Counts[i] = 1; Changed?.Invoke(q, i); }
                }
                Refresh(q);
            }
        }

        /// <summary>Talk / Flag objectives: key matched exactly.</summary>
        public void OnKeyEvent(ObjectiveKind kind, string key)
        {
            foreach (var q in Snapshot())
            {
                if (q.State != QuestState.Active) continue;
                for (int i = 0; i < q.Counts.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    if (o.kind == kind && o.key == key && q.Counts[i] < 1) { q.Counts[i] = 1; Changed?.Invoke(q, i); }
                }
                Refresh(q);
            }
        }

        /// <summary>A Flag objective undone again (Bram's list: a thing on it sold or dropped, 2026-11-24): its line opens again,
        /// and a quest that was complete goes back to active.</summary>
        public void OnKeyCleared(ObjectiveKind kind, string key)
        {
            foreach (var q in Snapshot())
            {
                if (q.State != QuestState.Active && q.State != QuestState.Complete) continue;
                for (int i = 0; i < q.Counts.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    if (o.kind == kind && o.key == key && q.Counts[i] > 0) { q.Counts[i] = 0; Changed?.Invoke(q, i); }
                }
                Refresh(q);
            }
        }

        /// <summary>Items changed: re-check Collect objectives.</summary>
        public void OnInventoryChanged() { foreach (var q in Snapshot()) if (q.State == QuestState.Active || q.State == QuestState.Complete) Refresh(q); }

        // ---------------- progress ----------------

        public int Progress(QuestProgress q, int i)
        {
            var o = q.Def.objectives[i];
            return o.kind == ObjectiveKind.Collect ? Math.Min(itemCount(o.key), Required(o)) : q.Counts[i];
        }

        public static int Required(QuestObjective o)
            => o.kind == ObjectiveKind.ReachFloor || o.kind == ObjectiveKind.Talk || o.kind == ObjectiveKind.Flag ? 1 : Math.Max(1, o.count);

        public bool ObjectiveDone(QuestProgress q, int i) => Progress(q, i) >= Required(q.Def.objectives[i]);

        public bool AllDone(QuestProgress q)
        {
            for (int i = 0; i < q.Counts.Length; i++) if (!ObjectiveDone(q, i)) return false;
            return true;
        }

        void Refresh(QuestProgress q)
        {
            if (q.State != QuestState.Active && q.State != QuestState.Complete) return;
            var want = AllDone(q) ? QuestState.Complete : QuestState.Active;
            if (want != q.State) { q.State = want; Changed?.Invoke(q, -1); }
        }

        /// <summary>Turn in: requires Complete. Collect items are consumed by the caller via <paramref name="takeItems"/>.</summary>
        public bool TurnIn(string id, Action<string, int> takeItems)
        {
            var q = Get(id);
            if (q == null || q.State != QuestState.Complete || !AllDone(q)) return false;   // the items may have gone since
            if (q.Def.objectives != null)
                foreach (var o in q.Def.objectives)
                    if (o.kind == ObjectiveKind.Collect && takeItems != null) takeItems(o.key, Required(o));
            q.State = QuestState.TurnedIn;
            var before = CurrentRank;
            if (IsUnverified(q.Def)) PendingRankPoints += Math.Max(0, q.Def.reward.rankPoints);
            else RankPoints += Math.Max(0, q.Def.reward.rankPoints);
            Changed?.Invoke(q, -1);
            if (CurrentRank != before) RankedUp?.Invoke(CurrentRank);
            return true;
        }

        // ---------------- save ----------------

        public void Capture(List<string> ids, List<int> states, List<string> counts, out int rankPoints)
        {
            ids.Clear(); states.Clear(); counts.Clear();
            foreach (var q in quests.Values)
            {
                ids.Add(q.Def.id);
                states.Add((int)q.State);
                counts.Add(string.Join(",", Array.ConvertAll(q.Counts, c => c.ToString())));
            }
            rankPoints = RankPoints;
        }

        public void Restore(List<string> ids, List<int> states, List<string> counts, int rankPoints, Func<string, QuestDefinition> find)
        {
            quests.Clear();
            RankPoints = Math.Max(0, rankPoints);
            if (ids == null) return;
            for (int i = 0; i < ids.Count; i++)
            {
                var def = find(ids[i]);
                if (def == null) continue;
                int n = def.objectives != null ? def.objectives.Length : 0;
                var q = new QuestProgress { Def = def, State = (QuestState)states[i], Counts = new int[n] };
                if (counts != null && i < counts.Count && !string.IsNullOrEmpty(counts[i]))
                {
                    var parts = counts[i].Split(',');
                    for (int k = 0; k < n && k < parts.Length; k++) int.TryParse(parts[k], out q.Counts[k]);
                }
                quests[def.id] = q;
            }
        }
    }
}
