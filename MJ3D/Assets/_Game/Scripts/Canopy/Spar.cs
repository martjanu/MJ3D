using System.Collections;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's side activity (the user): ask one of the Three for a spar. They don't always say yes: each needs the
    /// right time (Ezra by day when he's not eating; Nyx only after dark, once you've been here a while; Vaelor once his
    /// flame is tried), and each spars once a day. On a yes they walk to the training ring at their own pace; when they
    /// get there "Prepare yourself" shows, and 15 s later they attack. It ends when someone has lost half their health,
    /// the hero or them; nobody dies. A win is worth some XP and a flag (all three: an achievement).
    /// </summary>
    public static class Spar
    {
        public const float PrepareSeconds = 15f, Half = 0.5f;
        public const int WinXp = 2500;

        /// <summary>A spar is on (walking to the ring, waiting, or fighting).</summary>
        public static bool Running { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Running = false;

        static string Short(string npc) => npc.Substring("npc_c10_".Length);

        /// <summary>Why <paramref name="npc"/> won't spar right now (null: they will). <paramref name="hour"/> is the clock,
        /// <paramref name="day"/> the game day, <paramref name="lastDay"/> the day they last sparred (0 = never).</summary>
        public static string Refusal(string npc, float hour, int day, int lastDay, int phase, bool emberTried)
        {
            if (lastDay == day) return npc == CanopyStory.Ezra ? "Ezra: “Once a day, farm {boy}. My knees aren't what they were. Tomorrow.”"
                                     : npc == CanopyStory.Nyx ? "Nyx: “Tomorrow.”" : "Vaelor: “Once is enough for one day. Tomorrow.”";
            if (npc == CanopyStory.Ezra)
            {
                bool eating = (hour >= 12f && hour < 13f) || (hour >= 19f && hour < 21f);
                if (hour < 8f || hour >= 18f) return "Ezra: “In the dark? I'd hit a recruit. In the morning.”";
                if (eating) return "Ezra: “I'm eating. Ask me again when I'm not eating. Which is rarely.”";
                return null;
            }
            if (npc == CanopyStory.Nyx)
            {
                if (phase < 2) return "Nyx: “You've been here a day. No.”";
                bool dark = hour >= 19f || hour < 5f;
                return dark ? null : "Nyx: “Not in daylight. Everyone watches.”";
            }
            if (npc == CanopyStory.Vaelor) return emberTried ? null : "Vaelor: “Not until you've tried what I'm making you. Then, gladly.”";
            return "No.";
        }

        public static void Ask(string npc)
        {
            var s = GameSession.Current; var m = CanopyManager.Current; var hero = Hero.Current;
            if (s == null || m == null || hero == null) return;
            if (Running) { UIMessageEvent.Show("One spar at a time."); return; }
            int day = s.Clock.Day;
            string no = Refusal(npc, s.Clock.Hour, day, s.Flags.Number(CanopyStory.SparDayPrefix + Short(npc)), CanopyStory.Phase, CanopyStory.Has(CanopyStory.EmberTested));
            if (no != null) { UIMessageEvent.Show(no, new Color(0.9f, 0.85f, 0.7f)); return; }
            var def = m.SparDef(npc);
            if (def == null || m.EnemyPrefab == null) return;
            s.Flags.SetNumber(CanopyStory.SparDayPrefix + Short(npc), day);
            m.StartCoroutine(Run(npc, def, m, hero));
        }

        static NpcBrain Find(string npc)
        {
            foreach (var b in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None))
                if (b != null && b.Definition != null && b.Definition.id == npc) return b;
            return null;
        }

        static IEnumerator Run(string npc, EnemyDefinition def, CanopyManager m, Hero hero)
        {
            Running = true;
            var brain = Find(npc);
            string name = def.displayName;
            Vector3 from = brain != null ? brain.transform.position : CanopyMap.SparRing;
            if (brain != null) brain.gameObject.SetActive(false);
            var e = m.Spawn(def, from, 0f);
            if (e == null) { End(brain, null, hero); yield break; }
            e.enabled = false;
            var agent = e.GetComponent<NavMeshAgent>();
            LinkJumper.Ensure(e.gameObject);
            Vector3 spot = CanopyMap.SparRing + Vector3.forward * 3f;
            UIMessageEvent.Show(name + ": “The ring, then. I'll meet you there.”", new Color(0.95f, 0.85f, 0.6f));
            // they walk there at their own pace
            if (agent != null && agent.isOnNavMesh) { agent.isStopped = false; agent.speed = 2.4f; agent.SetDestination(spot); }
            float giveUp = Time.time + 180f;
            while (e != null && agent != null && agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > 1.2f) && Time.time < giveUp) yield return null;
            if (e == null) { End(brain, null, hero); yield break; }
            if (agent != null && agent.isOnNavMesh) agent.Warp(spot);
            // "Prepare yourself", and 15 s later they come
            for (float left = PrepareSeconds; left > 0f; left -= Time.deltaTime)
            {
                UI.BossBar.ScriptedOn = true; UI.BossBar.ScriptedValue = 1f;
                UI.BossBar.ScriptedLabel = "Prepare yourself  ·  " + Mathf.CeilToInt(left);
                yield return null;
            }
            hero.RestoreAll();
            float heroFloor = hero.Damageable.Health.Max * Half, foeFloor = e.Damageable.Health.Max * Half;
            hero.Damageable.HealthFloor = heroFloor;
            e.Damageable.HealthFloor = foeFloor;
            if (npc == CanopyStory.Vaelor) { var sk = e.gameObject.AddComponent<TravellerSkills>(); sk.arenaCenter = CanopyMap.SparRing; sk.arenaRadius = 9f; }
            e.enabled = true; e.Notice(false);
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.7f, 0.9f, e.transform.position);
            bool won = false;
            while (e != null && hero != null)
            {
                float hp = e.Damageable.Health.Current, max = e.Damageable.Health.Max;
                UI.BossBar.ScriptedValue = Mathf.Clamp01((hp - foeFloor) / (max - foeFloor));
                UI.BossBar.ScriptedLabel = "A spar with " + name;
                if (hp <= foeFloor + 0.5f) { won = true; break; }
                if (hero.Damageable.Health.Current <= heroFloor + 0.5f) break;
                if (!hero.IsAlive) break;
                yield return null;
            }
            if (won)
            {
                UIMessageEvent.Show(WinLine(npc), new Color(0.95f, 0.85f, 0.6f));
                hero.Stats.AddXp(WinXp);
                CanopyStory.Mark(CanopyStory.SparWonPrefix + Short(npc));
                CanopyStory.Mark(CanopyStory.SparWonAny);
                if (CanopyStory.Has(CanopyStory.SparWonPrefix + "ezra") && CanopyStory.Has(CanopyStory.SparWonPrefix + "nyx") && CanopyStory.Has(CanopyStory.SparWonPrefix + "vaelor"))
                    CanopyStory.Mark(CanopyStory.SparredAll);
                Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.7f, 1f, Vector3.zero);
            }
            else UIMessageEvent.Show(LoseLine(npc), new Color(0.9f, 0.8f, 0.7f));
            End(brain, e, hero);
        }

        static string WinLine(string npc) => npc == CanopyStory.Ezra ? "Ezra: “Ha! HA. All right, you've got me. Don't tell the recruits.”"
                                         : npc == CanopyStory.Nyx ? "Nyx: “...Better than I thought. Don't let it go to your head.”"
                                         : "Vaelor: “Enough. Enough! You've learnt more than I taught you.”";

        static string LoseLine(string npc) => npc == CanopyStory.Ezra ? "Ezra: “And down you go. Up! Again tomorrow.”"
                                          : npc == CanopyStory.Nyx ? "Nyx: “You watch my hands. Watch my feet.”"
                                          : "Vaelor: “You stood still. Never stand still.”";

        static void End(NpcBrain brain, EnemyAI e, Hero hero)
        {
            if (e != null) Object.Destroy(e.gameObject);
            if (brain != null) brain.gameObject.SetActive(true);
            if (hero != null) { hero.Damageable.HealthFloor = 0f; }
            UI.BossBar.ScriptedOn = false;
            Running = false;
        }
    }
}
