using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "Fog Runners" (Harbour): on a foggy night smugglers land where the north breakwater meets the shore. Their
    /// lookouts fight; once they're down, their leader Ada Rook (an NPC, there from <see cref="Beaten"/>) shows the cargo —
    /// bread and salt fish for Lowtown, where nobody can pay the tax on bread. Turn her in (the Watch's bounty) or let her
    /// go (Lowtown remembers). Either ends the job. Added to the Vellmark manager at runtime.
    /// </summary>
    public class FogRunnersJob : MonoBehaviour
    {
        public const string Quest = "q_ch5_job_fog_runners";
        public const string Beaten = "ch5_fog_beaten", Resolved = "ch5_fog_resolved", TurnedIn = "ch5_fog_turned_in", LetGo = "ch5_fog_let_go", LowtownTrust = "ch5_lowtown_trust";
        public const string RunnerId = "enemy_c5_fog_runner", LandingSpot = "vm_fog_landing";
        public const string TurnInAction = "vm_fog_turn_in", LetGoAction = "vm_fog_let_go";
        public const int WatchBounty = 60;
        const float NightFrom = 21f, NightTo = 4f, Near = 32f;

        readonly List<EnemyAI> lookouts = new List<EnemyAI>();
        int nightSpawned = -1;
        float nextCheck;
        bool fogOn;

        static GameSession S => GameSession.Current;
        static bool IsNight(float h) => h >= NightFrom || h < NightTo;

        void OnEnable()
        {
            Dialogue.DialogueActions.Register(TurnInAction, () => Resolve(true));
            Dialogue.DialogueActions.Register(LetGoAction, () => Resolve(false));
        }

        void OnDisable()
        {
            Dialogue.DialogueActions.Unregister(TurnInAction);
            Dialogue.DialogueActions.Unregister(LetGoAction);
            if (fogOn) { DayNightLighting.StormFog = 0f; fogOn = false; }
        }

        static void Resolve(bool turnIn)
        {
            var s = S; if (s == null || s.Flags.Has(Resolved)) return;
            s.Flags.Set(turnIn ? TurnedIn : LetGo, true);
            if (turnIn) { GuildJobs.GiveGold(WatchBounty); UIMessageEvent.Show("The Harbour Watch pays " + WatchBounty + " gold for the names. Ada Rook doesn't look back.", new Color(0.9f, 0.8f, 0.6f)); }
            else { s.Flags.Set(LowtownTrust, true); UIMessageEvent.Show("The boat slides off into the fog. Somewhere in Lowtown, people will eat tonight.", new Color(0.75f, 0.85f, 0.95f)); }
            VellmarkStory.Mark(Resolved);
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var s = S; var hero = Hero.Current;
            if (s == null || s.Clock == null || hero == null) return;
            bool on = s.Quests.StateOf(Quest) == QuestState.Active && !s.Flags.Has(Beaten);
            var spot = Npc.NpcSpot.Find(LandingSpot);
            bool night = IsNight(s.Clock.Hour);
            bool near = spot != null && Vector3.Distance(hero.transform.position, spot.transform.position) < Near;
            // a sea fog rolls in over the landing on the nights they come
            bool wantFog = on && night && spot != null && Vector3.Distance(hero.transform.position, spot.transform.position) < Near * 2.5f;
            if (wantFog != fogOn) { fogOn = wantFog; DayNightLighting.StormFog = wantFog ? 0.55f : 0f; }
            if (!on) { Clear(); return; }
            if (!night) { Clear(); return; }   // they don't land by day; gone by morning
            if (lookouts.Count == 0 && near && nightSpawned != s.Clock.Day) Spawn(spot.transform, s.Clock.Day);
            if (lookouts.Count == 0) return;
            foreach (var e in lookouts) if (e != null && !e.IsDead) return;
            lookouts.Clear();
            VellmarkStory.Mark(Beaten);
            UIMessageEvent.Show("The last lookout goes down. Behind the crates a woman's voice: \"Enough! Enough — look at the cargo before you call the Watch.\"", new Color(0.85f, 0.85f, 0.75f));
        }

        void Spawn(Transform spot, int day)
        {
            var vm = VellmarkManager.Current;
            var def = vm != null ? vm.JobEnemy(RunnerId) : null;
            if (def == null || vm.enemyPrefab == null) { Debug.LogError("[FogRunners] missing " + RunnerId + " or the enemy prefab."); return; }
            nightSpawned = day;
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = spot.position + spot.rotation * new Vector3(-3f + i * 3f, 0f, 2.5f);
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
                var e = Dungeon.EnemyFactory.Spawn(vm.enemyPrefab, def, at, spot.eulerAngles.y + 180f, transform, transform);
                lookouts.Add(e);
            }
            UIMessageEvent.Show("Shapes in the fog by the breakwater — a boat, crates, and men with cudgels. \"Watch! Get {him}!\"", new Color(0.95f, 0.75f, 0.5f));
        }

        void Clear()
        {
            foreach (var e in lookouts) if (e != null && !e.IsDead) Destroy(e.gameObject);
            lookouts.Clear();
        }
    }
}
