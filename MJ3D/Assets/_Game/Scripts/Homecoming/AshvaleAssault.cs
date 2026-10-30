using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// The government's army in Ashvale (Chapter IX, build plan step 7; the user's spec): about a hundred men come in
    /// by squads — soldiers in front, archers behind, battle mages on the flanks (<see cref="BattleMageSkills"/> mind
    /// their own men) — never more than <see cref="AliveCap"/> at once. Their commander holds the south gate with his
    /// guard (<see cref="CommanderSkills"/>); while he lives his men hit harder. Kill him and the lines lose heart; with
    /// him dead and <see cref="RetreatAt"/> of the army down, the far ones fall back and the near ones fight on until
    /// they're done. Vaelor fights at the hero's side. Dying: the assault starts over at the Hollow's mouth.
    /// </summary>
    public class AshvaleAssault : MonoBehaviour
    {
        public const int ArmySize = 100, AliveCap = 10, RetreatAt = 60;
        public const float SquadEvery = 5f, MinSpawnDistance = 24f, FallBackBeyond = 14f;
        /// <summary>The army's blows while the commander lives, and once he's down (balance, 2026-10-30: twenty at once at
        /// full strength killed a level-90 hero in 15 s).</summary>
        public const float Ordered = 0.45f, Broken = 0.35f;
        public static AshvaleAssault Current { get; private set; }
        public static bool InProgress => Current != null && (Current.state == State.Fight || Current.state == State.Retreat);

        enum State { Idle, Fight, Retreat, Over }
        State state;
        EnemyAI prefab;
        EnemyDefinition soldier, archer, mage, commanderDef;
        Vector3[] entries;
        Vector3 commanderSpot, restart;
        System.Action broke;
        readonly List<EnemyAI> army = new List<EnemyAI>();
        readonly Dictionary<EnemyAI, Vector3> leaving = new Dictionary<EnemyAI, Vector3>();
        EnemyAI commander;
        int sent, killed, squad;
        float nextSquad, nextCheck;
        bool commanderDead;

        public int Killed => killed;
        public bool CommanderDead => commanderDead;

        public void Configure(EnemyAI enemyPrefab, EnemyDefinition s, EnemyDefinition a, EnemyDefinition m, EnemyDefinition c,
                              Vector3[] entryPoints, Vector3 commanderAt, Vector3 restartAt, System.Action onBroken)
        {
            Current = this;
            prefab = enemyPrefab; soldier = s; archer = a; mage = m; commanderDef = c;
            entries = entryPoints; commanderSpot = commanderAt; restart = restartAt; broke = onBroken;
            var st = new GameObject("Spawn Staging"); st.SetActive(false); st.transform.SetParent(transform, false);
            staging = st.transform;
        }

        Transform staging;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            EnemyAI.GlobalDamageMultiplier = 1f;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
        }

        public void Begin()
        {
            Clear();
            sent = killed = squad = 0; commanderDead = false;
            state = State.Fight;
            EnemyAI.GlobalDamageMultiplier = Ordered;
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Assault;
            // the commander and his guard at the south gate, facing up the road into town
            commander = Spawn(commanderDef, commanderSpot, 0f);
            if (commander != null) commander.Damageable.Died += () =>
            {
                commanderDead = true;
                EnemyAI.GlobalDamageMultiplier = Broken;   // no clear orders: they fight worse
                UIMessageEvent.Warn("The commander is down! Their lines are breaking.");
            };
            for (int i = 0; i < 3; i++) Spawn(soldier, commanderSpot + new Vector3((i - 1) * 1.8f, 0f, 2.2f), 0f);
            nextSquad = Time.time + 1f;
        }

        EnemyAI Spawn(EnemyDefinition def, Vector3 at, float yaw)
        {
            if (def == null || prefab == null) return null;
            if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
            var e = Dungeon.EnemyFactory.Spawn(prefab, def, at, yaw, transform, staging);
            if (e == null) return null;
            e.Notice(true);
            army.Add(e);
            sent++;
            e.Damageable.Died += () => { killed++; army.Remove(e); };
            return e;
        }

        /// <summary>A squad from the way in farthest from the hero (but never right on him): three soldiers in front, an
        /// archer behind them, a mage on a flank every third squad.</summary>
        void SendSquad(Hero hero)
        {
            Vector3 best = entries[0]; float bd = -1f;
            for (int i = 0; i < entries.Length; i++)
            {
                var p = entries[(i + squad) % entries.Length];
                float d = (p - hero.transform.position).sqrMagnitude;
                if (d >= MinSpawnDistance * MinSpawnDistance) { best = p; bd = d; break; }
                if (d > bd) { bd = d; best = p; }
            }
            squad++;
            Vector3 fwd = hero.transform.position - best; fwd.y = 0f; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            int left = ArmySize - sent;
            for (int i = 0; i < 3 && left > 0; i++, left--) Spawn(soldier, best + fwd * 2f + side * ((i - 1) * 1.6f), yaw);
            if (left > 0) { Spawn(archer, best - fwd * 3f, yaw); left--; }
            if (left > 0 && squad % 3 == 0) Spawn(mage, best - fwd * 1f + side * (squad % 2 == 0 ? 4.5f : -4.5f), yaw);
        }

        void Update()
        {
            if (state != State.Fight && state != State.Retreat) return;
            var hero = Hero.Current;
            if (hero == null || Cinematics.Cutscene.Active) return;
            UI.BossBar.ScriptedOn = true;
            UI.BossBar.ScriptedValue = 1f - Mathf.Clamp01(killed / (float)ArmySize);
            UI.BossBar.ScriptedLabel = "The army  ·  " + killed + " of " + ArmySize + " down" + (commanderDead ? "" : "  ·  their commander holds the south gate");
            if (state == State.Fight)
            {
                if (sent < ArmySize && army.Count < AliveCap && Time.time >= nextSquad) { nextSquad = Time.time + SquadEvery; SendSquad(hero); }
                if (commanderDead && killed >= RetreatAt) Retreat(hero);
                return;
            }
            // falling back: the far ones walk off and are gone; the near ones fight to the end
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            foreach (var e in army.ToArray())
            {
                if (e == null) { army.Remove(e); continue; }
                if (leaving.TryGetValue(e, out var to))
                {
                    if ((e.transform.position - to).sqrMagnitude < 4f || (e.transform.position - hero.transform.position).sqrMagnitude > 45f * 45f) { army.Remove(e); leaving.Remove(e); Destroy(e.gameObject); }
                }
                else if ((e.transform.position - hero.transform.position).sqrMagnitude > FallBackBeyond * FallBackBeyond) LeaveBy(e, hero);
            }
            if (army.Count == 0) Over();
        }

        void Retreat(Hero hero)
        {
            state = State.Retreat;
            sent = ArmySize;
            UIMessageEvent.Warn("Horns sound the retreat! The army is falling back — cut your way clear of the ones still on you.");
            foreach (var e in army.ToArray()) if (e != null && (e.transform.position - hero.transform.position).sqrMagnitude > FallBackBeyond * FallBackBeyond) LeaveBy(e, hero);
        }

        void LeaveBy(EnemyAI e, Hero hero)
        {
            Vector3 far = entries[0]; float fd = -1f;
            foreach (var p in entries) { float d = (p - hero.transform.position).sqrMagnitude; if (d > fd) { fd = d; far = p; } }
            leaving[e] = far;
            e.SetHome(far);
            e.GiveUp();
            e.Passive = true;
        }

        void Over()
        {
            state = State.Over;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
            EnemyAI.GlobalDamageMultiplier = 1f;
            HomecomingStory.Mark(HomecomingStory.BrokeOut);
            broke?.Invoke();
        }

        void Clear()
        {
            foreach (var e in army) if (e != null) Destroy(e.gameObject);
            army.Clear(); leaving.Clear();
            if (commander != null) Destroy(commander.gameObject);
            commander = null;
        }

        /// <summary>The hero fell in the assault: it starts over at the Hollow's mouth (GameSession asks first).</summary>
        public static bool HandleDeath()
        {
            if (!InProgress) return false;
            Current.Restart();
            return true;
        }

        void Restart()
        {
            state = State.Idle;
            Clear();
            BurningHouse.DouseAll();
            var hero = Hero.Current;
            if (hero != null)
            {
                if (!hero.IsAlive) hero.Revive(restart); else GameSession.PlaceHero(restart, 200f);
                hero.RestoreAll();
            }
            if (VaelorCompanion.Current != null) VaelorCompanion.Current.Warp(restart + Vector3.right * 1.5f);
            UIMessageEvent.Warn("Again — from the Hollow's mouth. Their commander holds the south gate: kill him first.");
            Invoke(nameof(Begin), 3f);
        }
    }
}
