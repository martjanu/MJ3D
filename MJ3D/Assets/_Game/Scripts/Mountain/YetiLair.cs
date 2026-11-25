using Ashvale.AI;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The yeti's lair on the High Crossing (Chapter VIII; the user, 2026-11-24: "make it always be there; the NPC who makes
    /// clothes can say it's in region 4; when it dies it comes back after 5 days"; "the first time it's killed it drops enough
    /// fur for the yeti trousers"). One yeti, always here: killed, the day is kept (<see cref="KilledDayKey"/>) and another
    /// is back <see cref="RespawnDays"/> days later, never appearing in front of him. The first one's body holds at least
    /// <see cref="FirstFur"/> furs (Hilde wants four).
    /// </summary>
    public class YetiLair : MonoBehaviour
    {
        public EnemyDefinition yeti;
        public EnemyAI enemyPrefab;

        public const string KilledDayKey = "ch8_yeti_killed_day", FirstKillFlag = "ch8_yeti_first_kill";
        /// <summary>A kill not yet carried home: 1 = it was the first one, 2 = a later one. It only counts once he's back inside
        /// Emberfall alive (the user, 2026-11-24: "if I kill it but die on the way, what was killed must come back, here the
        /// yeti"): die before that and the yeti is in its lair again (<see cref="UndoUnsafeKill"/>).</summary>
        public const string PendingKey = "ch8_yeti_kill_pending";
        public const int RespawnDays = 5, FirstFur = 4;
        /// <summary>He never sees it appear: not while he's this close.</summary>
        const float NotInSight = 40f;

        EnemyAI live;
        Transform staging;
        float nextLook;

        /// <summary>Is the yeti back by <paramref name="today"/> (killed on <paramref name="killedDay"/>; 0 = never killed)?</summary>
        public static bool Back(int killedDay, int today) => killedDay <= 0 || today >= killedDay + RespawnDays;

        /// <summary>How many furs to add to the first one's body so it holds <see cref="FirstFur"/>.</summary>
        public static int FurToAdd(bool firstKill, int inBody) => firstKill ? Mathf.Max(0, FirstFur - inBody) : 0;

        void Awake()
        {
            var st = new GameObject("Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 1f;
            var s = GameSession.Current;
            if (s == null || s.Clock == null || yeti == null || enemyPrefab == null) return;
            if (live != null)
            {
                if (!live.IsDead) return;
                bool first = !s.Flags.Has(FirstKillFlag);
                s.Flags.SetNumber(KilledDayKey, Mathf.Max(1, s.Clock.Day));
                s.Flags.SetNumber(PendingKey, first ? 1 : 2);
                FillFirstBody(s, live);
                live = null;
                return;
            }
            if (!Back(s.Flags.Number(KilledDayKey, 0), s.Clock.Day)) return;
            var hero = Hero.Current;
            if (hero != null && Vector3.Distance(hero.transform.position, transform.position) < NotInSight && !justArrived) return;
            justArrived = false;
            live = Dungeon.EnemyFactory.Spawn(enemyPrefab, yeti, transform.position, transform.eulerAngles.y, transform, staging);
            if (live != null) live.SetHome(transform.position);
        }

        bool justArrived = true;   // (on the region's first look it may stand in its lair even if he's near: he's only just come)
        void OnEnable() { justArrived = true; nextLook = 0f; }

        /// <summary>Back inside Emberfall alive: the kill stands.</summary>
        public static void KillCarriedHome(Dialogue.StoryFlags flags) { if (flags != null && flags.HasNumber(PendingKey)) flags.SetNumber(PendingKey, 0); }

        /// <summary>He died out there with a kill not carried home: the yeti is back in its lair (and if that was the first,
        /// the first one's full body of fur comes again too).</summary>
        public static void UndoUnsafeKill(Dialogue.StoryFlags flags)
        {
            if (flags == null) return;
            int pending = flags.Number(PendingKey, 0);
            if (pending <= 0) return;
            flags.SetNumber(KilledDayKey, 0);
            if (pending == 1) flags.Set(FirstKillFlag, false);
            flags.SetNumber(PendingKey, 0);
        }

        static void FillFirstBody(GameSession s, EnemyAI body)
        {
            bool first = !s.Flags.Has(FirstKillFlag);
            s.Flags.Set(FirstKillFlag, true);
            if (!first || body == null || !body.TryGetComponent(out Interaction.Corpse corpse)) return;
            if (!Core.Services.TryGet(out Items.GameDatabase db)) return;
            var fur = db.FindItem(EmberfallCrafts.YetiFur);
            if (fur == null) return;
            int inBody = 0;
            foreach (var it in corpse.Items) if (it != null && it.Definition == fur) inBody += it.Count;
            int add = FurToAdd(true, inBody);
            if (add > 0) corpse.AddItem(new Items.ItemInstance(fur, add));
        }
    }
}
