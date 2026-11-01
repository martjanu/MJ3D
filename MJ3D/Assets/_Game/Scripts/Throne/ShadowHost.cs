using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// Morwen Aldane's fight in the Throne Hall (design: "The final fight"; build plan §7c–§7e). Phase 1: the Sceptre of
    /// Shades has raised ten bosses from earlier chapters as shadows, all at once, each tied to a pillar of black flame
    /// along the hall's columns; while any pillar stands she is shielded, one notch per pillar (<see cref="ShadowHostLogic"/>).
    /// Phase 2: the last pillar down, she wakes the Ember of Night and becomes monstrous (<see cref="MorwenBoss"/>), a hard
    /// fight against all three. At a fixed mark the scripted opening comes (Nyx's strike and her eye; Ezra holding her in the
    /// black flames), then Gravesong's mash, her past, her death, the crown, Ezra. The player controls only the hero; Ezra
    /// and Nyx fight beside him (<see cref="KeepAlly"/>). The hero falling starts the phase again where it began (not a
    /// save: the save holds the fight's start).
    /// </summary>
    public class ShadowHost : MonoBehaviour
    {
        public static ShadowHost Current { get; private set; }
        public enum FightPhase { None, Shadows, Ember, Ending }

        public EnemyAI enemyPrefab;
        /// <summary>The ten shadows in pillar order (<see cref="ShadowKind"/>); the apprentice has her two faces.</summary>
        public EnemyDefinition[] shadows = new EnemyDefinition[ShadowHostLogic.Count];
        public EnemyDefinition apprenticeLira;
        public EnemyDefinition morwen;
        public Transform[] spawnAt = new Transform[ShadowHostLogic.Count];
        public ShadowPillar[] pillars = new ShadowPillar[ShadowHostLogic.Count];
        public Transform morwenAt, heroStart, ezraStart, nyxStart;
        /// <summary>Phase 2's mark: at this share of her health the opening comes (never left to chance).</summary>
        [Range(0.05f, 0.4f)] public float openingAt = 0.15f;

        public FightPhase Phase { get; private set; }
        public ShadowHostLogic Logic { get; private set; } = new ShadowHostLogic();
        public MorwenBoss Morwen { get; private set; }
        public KeepAlly Ezra { get; private set; }
        public KeepAlly Nyx { get; private set; }
        public event System.Action Ended;

        readonly EnemyAI[] alive = new EnemyAI[ShadowHostLogic.Count];
        GameObject shield, sceptreActor;
        bool restarting, opening;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; UI.BossBar.ScriptedOn = false; Audio.AudioDirector.MusicOverride = null; }

        /// <summary>Ezra and Nyx for the fight (the Keep's own pair, handed over by the manager).</summary>
        public void UseAllies(KeepAlly ezra, KeepAlly nyx) { Ezra = ezra; Nyx = nyx; }

        // ================================================================= phase 1

        /// <summary>The shadows come out: the pillars stand (risen in "The Clerk", or at once on a retry), her shield is up.</summary>
        public void BeginShadows()
        {
            Phase = FightPhase.Shadows;
            Logic = new ShadowHostLogic();
            opening = false;
            var hero = Hero.Current;
            if (hero != null) { hero.RestoreAll(); hero.Damageable.HealthFloor = 0f; }
            for (int i = 0; i < pillars.Length; i++) if (pillars[i] != null && !pillars[i].Raised) pillars[i].SetRaised(true);
            for (int i = 0; i < ShadowHostLogic.Count; i++) Spawn(i);
            MorwenShielded();
            foreach (var a in new[] { Ezra, Nyx }) if (a != null) { a.Heal(); a.Held = false; a.Target = null; }
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.ShadowHost;
            UI.BossBar.ScriptedLabel = "MORWEN ALDANE  ·  TEN SHADOWS, TEN PILLARS";
            UI.BossBar.ScriptedValue = 1f;
            UI.BossBar.ScriptedOn = true;
            UIMessageEvent.Show("Ten pillars, ten shadows. Every shadow that falls brings its pillar down — and her shield with it.", new Color(0.82f, 0.7f, 1f));
        }

        void Spawn(int i)
        {
            var def = shadows[i];
            if (i == (int)ShadowKind.Apprentice && Cinematics.Romance.IsLira && apprenticeLira != null) def = apprenticeLira;
            if (def == null || enemyPrefab == null) return;
            Vector3 at = spawnAt[i] != null ? spawnAt[i].position : transform.position;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, def, at, spawnAt[i] != null ? spawnAt[i].eulerAngles.y : 0f, transform, null);
            if (e == null) return;
            var sb = e.gameObject.AddComponent<ShadowBoss>();
            sb.kind = (ShadowKind)i; sb.index = i; sb.host = this;
            e.Notice(false);
            alive[i] = e;
            VFX.SpellVfx.Burst(at + Vector3.up * 0.5f, 2f, ShadowForm.Rim);
        }

        /// <summary>Her in phase 1: the plain, elegant woman with the sceptre, behind a shell of violet light.</summary>
        void MorwenShielded()
        {
            if (sceptreActor == null)
            {
                var src = Resources.Load<GameObject>("Visuals/" + ThroneLooks.Morwen);
                sceptreActor = new GameObject("Morwen Aldane (shielded)");
                sceptreActor.transform.SetParent(transform, false);
                if (src != null) { var v = Instantiate(src, sceptreActor.transform); v.transform.localPosition = Vector3.zero; foreach (var c in v.GetComponentsInChildren<Collider>()) Destroy(c); KayKitRig.Ensure(v); }
                ThroneProps.Hold(sceptreActor.transform, ThroneProps.Sceptre);
            }
            sceptreActor.SetActive(true);
            if (morwenAt != null) { sceptreActor.transform.position = morwenAt.position; sceptreActor.transform.rotation = morwenAt.rotation; }
            if (shield == null) shield = ThroneProps.Shield(sceptreActor.transform, 1.8f);
            shield.SetActive(true);
            StartCoroutine(MindFlashes());
        }

        /// <summary>Phase 1: now and then her mind closes on Ezra or Nyx, and they stand dazed for a moment.</summary>
        IEnumerator MindFlashes()
        {
            yield return new WaitForSeconds(14f);
            while (Phase == FightPhase.Shadows)
            {
                var who = Random.value < 0.5f ? Ezra : Nyx;
                if (who != null && !who.Down && !Cinematics.Cutscene.Active)
                {
                    VFX.SpellVfx.Bolt(sceptreActor.transform.position + Vector3.up * 2f, who.transform.position + Vector3.up * 1.6f, ShadowForm.Rim, false);
                    Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 0.7f, 0.8f, who.transform.position);
                    who.Held = true;
                    UIMessageEvent.Show((who == Ezra ? "Ezra" : "Nyx") + " stops dead, eyes empty — her mind is on them.", new Color(0.8f, 0.65f, 1f));
                    yield return new WaitForSeconds(2.2f);
                    if (who != null) who.Held = false;
                }
                yield return new WaitForSeconds(Random.Range(11f, 16f));
            }
        }

        void Update()
        {
            if (restarting) return;
            if (Phase == FightPhase.Shadows)
            {
                for (int i = 0; i < alive.Length; i++)
                {
                    if (alive[i] == null || !alive[i].IsDead || !Logic.IsStanding(i)) continue;
                    if (Logic.Fell(i))
                    {
                        if (pillars[i] != null) pillars[i].Collapse();
                        UIMessageEvent.Show(Logic.Standing > 0 ? "A pillar comes down. " + Logic.Standing + " left — her shield thins." : "The last pillar falls. Her shield is gone.", new Color(0.82f, 0.7f, 1f));
                    }
                }
                UI.BossBar.ScriptedValue = Logic.Shield01;
                if (!Logic.Shielded) StartCoroutine(ToEmber());
            }
            else if (Phase == FightPhase.Ember && Morwen != null && !opening)
            {
                var d = Morwen.AI != null ? Morwen.AI.Damageable : null;
                if (d != null)
                {
                    UI.BossBar.ScriptedValue = d.Health.Ratio;
                    if (d.Health.Ratio <= openingAt) { opening = true; StartCoroutine(ToEnding()); }
                }
            }
        }

        // ================================================================= phase 2

        IEnumerator ToEmber()
        {
            Phase = FightPhase.None;
            ThroneStory.Mark(ThroneStory.ShadowsDown);
            if (!ThroneStory.Has(ThroneStory.ShadowsFell)) ThroneStory.Mark(ThroneStory.TenShadows);   // ("Ten Shadows": no fall in phase 1)
            yield return new WaitForSeconds(1.6f);
            UI.BossBar.ScriptedOn = false;
            bool done = false;
            Cinematics.EmberOfNightScene.Play(() => done = true);
            while (!done) yield return null;
            BeginEmber();
        }

        /// <summary>Phase 2 (also a retry's start): she is monstrous, the Ember of Night blazing at her throat.</summary>
        public void BeginEmber()
        {
            Phase = FightPhase.Ember;
            opening = false;
            ThroneStory.Mark(ThroneStory.Amulet);
            if (shield != null) shield.SetActive(false);
            if (sceptreActor != null) sceptreActor.SetActive(false);
            if (Morwen != null) Destroy(Morwen.gameObject);
            Vector3 at = morwenAt != null ? morwenAt.position : transform.position;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, morwen, at, morwenAt != null ? morwenAt.eulerAngles.y : 180f, transform, null);
            if (e != null)
            {
                Morwen = e.gameObject.AddComponent<MorwenBoss>();
                Morwen.host = this;
                e.Notice(false);
            }
            foreach (var a in new[] { Ezra, Nyx }) if (a != null) { a.Heal(); a.Held = false; a.Target = e; }
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Morwen;
            UI.BossBar.ScriptedLabel = "MORWEN ALDANE  ·  THE EMBER OF NIGHT";
            UI.BossBar.ScriptedValue = 1f;
            UI.BossBar.ScriptedOn = true;
        }

        // ================================================================= the ending

        IEnumerator ToEnding()
        {
            Phase = FightPhase.Ending;
            UI.BossBar.ScriptedOn = false;
            if (Morwen != null) Morwen.Stop();
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.None;   // silence at the last move
            foreach (var a in new[] { Ezra, Nyx }) if (a != null) a.Held = true;
            yield return new WaitForSeconds(0.6f);
            // the opening, the mash, the blade, her past, her death, the crown, Ezra (each scene hands on to the next)
            bool done = false;
            Cinematics.TheOpeningScene.Play(() => done = true);
            while (!done) yield return null;
            if (Morwen != null) Destroy(Morwen.gameObject);
            Ended?.Invoke();
        }

        /// <summary>The hero fell: the phase starts again where it began (the shadows back at their pillars, or her whole).</summary>
        public static bool HandleDeath()
        {
            if (Current == null || Current.Phase == FightPhase.None || Current.Phase == FightPhase.Ending) return false;
            Current.StartCoroutine(Current.Lost());
            return true;
        }

        IEnumerator Lost()
        {
            if (restarting) yield break;
            restarting = true;
            var phase = Phase;
            if (phase == FightPhase.Shadows) ThroneStory.Mark(ThroneStory.ShadowsFell);
            UIMessageEvent.Show(phase == FightPhase.Shadows ? "You fall. The shadows close over you... Again." : "You fall. The black fire roars over you... Again.", new Color(1f, 0.6f, 0.5f));
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.5f);
            Clear();
            var hero = Hero.Current;
            if (hero != null && heroStart != null)
            {
                if (!hero.IsAlive) hero.Revive(heroStart.position);
                hero.RestoreAll();
                GameSession.PlaceHero(heroStart.position, heroStart.eulerAngles.y);
            }
            if (Ezra != null && ezraStart != null) Ezra.Warp(ezraStart.position);
            if (Nyx != null && nyxStart != null) Nyx.Warp(nyxStart.position);
            if (phase == FightPhase.Shadows)
            {
                for (int i = 0; i < pillars.Length; i++) if (pillars[i] != null) { pillars[i].StopAllCoroutines(); pillars[i].SetRaised(false); pillars[i].SetRaised(true); }
                BeginShadows();
            }
            else BeginEmber();
            EventBus.Publish(new FadeRequestEvent { dark = false });
            restarting = false;
        }

        void Clear()
        {
            for (int i = 0; i < alive.Length; i++) { if (alive[i] != null) Destroy(alive[i].gameObject); alive[i] = null; }
            if (Morwen != null) { Destroy(Morwen.gameObject); Morwen = null; }
            UI.BossBar.ScriptedOn = false;
        }

        /// <summary>The fight's places for the cutscenes (she stands at the Sanctum's door, before the throne).</summary>
        public Vector3 MorwenPosition => morwenAt != null ? morwenAt.position : transform.position;
        public Vector3 PillarPosition(int i) => pillars != null && i >= 0 && i < pillars.Length && pillars[i] != null ? pillars[i].transform.position : transform.position;
        public IEnumerator RisePillars(float seconds)
        {
            for (int i = 0; i < pillars.Length; i++)
            {
                if (pillars[i] == null) continue;
                pillars[i].StartCoroutine(pillars[i].Rise(seconds));
                yield return Cinematics.Cutscene.Wait(0.18f);
            }
            yield return Cinematics.Cutscene.Wait(seconds);
        }
    }
}
