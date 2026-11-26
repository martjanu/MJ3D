using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// The Hollow's collapsed fifth level in Chapter IX: the one who digs at the bottom. The hero walks into the old
    /// arena: the Traveller turns on him (<see cref="Cinematics.TravellerIntroScene"/>) and the fight begins
    /// (<see cref="TravellerSkills"/>). When he has lost <see cref="MedallionShare"/> of his health the medallion falls
    /// out of the hero's pack and the fight stops (<see cref="Cinematics.MedallionScene"/>); after that Vaelor stands
    /// there to be talked to (the main quest; his spellbook). Dying against him: back at the arena's mouth, "Prepare
    /// yourself", a minute to get ready, then the fight again.
    /// </summary>
    public class TravellerFight : MonoBehaviour
    {
        public const float MedallionShare = 0.3f, ReadySeconds = 60f;
        public const string VaelorNpc = "npc_c9_vaelor";

        public static TravellerFight Current { get; private set; }
        /// <summary>The fight is on (or counting down to it): a death here restarts it.</summary>
        public static bool InProgress => Current != null && (Current.state == State.Fight || Current.state == State.Ready);

        enum State { Waiting, Intro, Ready, Fight, Over }
        State state;
        EnemyAI boss;
        TravellerSkills skills;
        NpcDefinition vaelorDef;
        /// <summary>Vaelor standing in the hall after the medallion (to talk to), until he falls in behind the hero.</summary>
        NpcBrain vaelorHere;
        Vector3 home, entry, center;
        float radius, readyUntil;
        int shownSeconds = -1;

        public EnemyAI Boss => boss;
        public Vector3 Home => home;
        public Vector3 Entry => entry;
        public Vector3 Center => center;

        /// <summary>Set up on the floor's build: the boss where he digs (or Vaelor, if the medallion has fallen).</summary>
        public void Configure(EnemyAI prefab, EnemyDefinition def, NpcDefinition vaelor, Vector3 at, Vector3 arenaEntry, Vector3 arenaCenter, float arenaRadius, Transform parent, Transform staging)
        {
            Current = this;
            vaelorDef = vaelor; home = at; entry = arenaEntry; center = arenaCenter; radius = arenaRadius;
            if (HomecomingStory.Has(HomecomingStory.MedallionFell)) { SpawnVaelor(); state = State.Over; return; }
            boss = Dungeon.EnemyFactory.Spawn(prefab, def, at, 180f, parent, staging);
            skills = boss.gameObject.AddComponent<TravellerSkills>();
            skills.arenaCenter = center; skills.arenaRadius = radius;
            boss.Damageable.HealthFloor = boss.Damageable.Health.Max * (1f - MedallionShare);
            boss.Damageable.Damaged += (r, i) => { if (state == State.Fight && boss.Damageable.Health.Current <= boss.Damageable.HealthFloor + 0.5f) Medallion(); };
            Hold(true);
            state = State.Waiting;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
        }

        /// <summary>The boss stands still and takes no harm (before the fight, in the countdown, after it).</summary>
        void Hold(bool hold)
        {
            if (boss == null) return;
            if (hold && skills != null) skills.Stand();
            boss.enabled = !hold;
            if (skills != null) skills.enabled = !hold;
            boss.Damageable.Invulnerable = hold;
            var ag = boss.Agent;
            if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = hold;
        }

        void Update()
        {
            var hero = Hero.Current;
            // the talk done, he goes up with the hero ("Lead the way — I'm right behind you"; the user, 2026-11-26)
            if (state == State.Over && vaelorHere != null && !vaelorHere.Talking && !Cinematics.Cutscene.Active && WalksUp
                && vaelorHere.GetComponent<VaelorCompanion>() == null)
                vaelorHere.gameObject.AddComponent<VaelorCompanion>();
            switch (state)
            {
                case State.Waiting:
                    if (hero == null || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing) return;
                    if ((hero.transform.position - center).sqrMagnitude > (radius + 1f) * (radius + 1f)) return;
                    state = State.Intro;
                    HomecomingStory.Mark(HomecomingStory.SawTraveller);
                    Cinematics.TravellerIntroScene.Play();
                    break;
                case State.Ready:
                    int left = Mathf.CeilToInt(readyUntil - Time.time);
                    UI.BossBar.ScriptedOn = true;
                    UI.BossBar.ScriptedValue = Mathf.Clamp01((readyUntil - Time.time) / ReadySeconds);
                    if (left != shownSeconds) { shownSeconds = left; UI.BossBar.ScriptedLabel = "Prepare yourself  ·  " + (left / 60) + ":" + (left % 60).ToString("00"); }
                    if (Time.time >= readyUntil) Begin();
                    break;
                case State.Fight:
                    if (boss == null) return;
                    float hp = boss.Damageable.Health.Current, max = boss.Damageable.Health.Max;
                    float sh = skills != null ? skills.Shield : 0f;
                    UI.BossBar.ScriptedOn = true;
                    UI.BossBar.ScriptedValue = sh > 0f ? (hp + sh) / (max + TravellerSkills.ShieldStrength) : hp / max;
                    string label = boss.Definition.displayName + (sh > 0f ? "  ·  shield " + Mathf.CeilToInt(sh).ToString("N0") : "");
                    if (UI.BossBar.ScriptedLabel != label) UI.BossBar.ScriptedLabel = label;
                    break;
            }
        }

        /// <summary>The intro is over (or a countdown ran out): the fight starts.</summary>
        public void Begin()
        {
            if (state == State.Over || boss == null) return;
            state = State.Fight;
            Hold(false);
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Assault;
        }

        void Medallion()
        {
            if (state != State.Fight) return;
            state = State.Over;
            Hold(true);
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
            HomecomingStory.Mark(HomecomingStory.MedallionFell);
            Cinematics.MedallionScene.Play();
        }

        /// <summary>After his talk and until the betrayal at the top, Vaelor walks with the hero, floor by floor.</summary>
        public static bool WalksUp => HomecomingStory.Has(HomecomingStory.TalkedToVaelor) && !HomecomingStory.Has(HomecomingStory.Betrayed);

        /// <summary>The medallion scene's end: the boss gives way to Vaelor, who can be talked to.</summary>
        public void BecomeVaelor()
        {
            if (boss != null) { home = boss.transform.position; Destroy(boss.gameObject); boss = null; }
            SpawnVaelor();
            var s = GameSession.Current;
            if (s != null && !Cinematics.CutsceneGallery.Testing && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
        }

        void SpawnVaelor()
        {
            if (vaelorDef == null) return;
            var npc = NpcSpawner.Spawn(vaelorDef, transform, home, false);
            if (npc == null) return;
            vaelorHere = npc;
            Vector3 look = entry - home; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) npc.transform.rotation = Quaternion.LookRotation(look);
        }

        /// <summary>The hero fell in this fight: back to the arena's mouth, the Traveller where he stood, and a minute to
        /// get ready (GameSession asks before its own death handling).</summary>
        public static bool HandleDeath()
        {
            if (!InProgress) return false;
            Current.Restart();
            return true;
        }

        void Restart()
        {
            Hold(true);
            if (boss != null)
            {
                boss.Damageable.Health.Fill();
                if (boss.Agent != null && boss.Agent.isOnNavMesh) boss.Agent.Warp(home); else boss.transform.position = home;
            }
            var hero = Hero.Current;
            if (hero != null)
            {
                if (!hero.IsAlive) hero.Revive(entry); else GameSession.PlaceHero(entry, 0f);
                hero.RestoreAll();
            }
            UIMessageEvent.Warn("“Prepare yourself.” A minute: change your gear, set your spells. Then he comes.");
            state = State.Ready;
            readyUntil = Time.time + ReadySeconds;
            shownSeconds = -1;
            Audio.AudioDirector.MusicOverride = null;
        }
    }
}
