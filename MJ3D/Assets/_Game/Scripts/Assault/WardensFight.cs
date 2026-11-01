using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashvale.Assault
{
    /// <summary>
    /// The three wardens of the Golden Gate, three against three (design §8; Vaelor died at the Iron Gate, the user's
    /// change of 2026-10-31): no clock; the player switches between the three with 1 (the hero) 2 (Ezra) 3 (Nyx) or Tab
    /// (the next), and the others fight on their own (<see cref="PartyBody"/>), each going for their best match. One shared bar over the three. The Three go
    /// down and get up again; the hero falling loses it (the fight starts over). All three dead: each drops its piece of
    /// the new tier, boss-sized XP, and the Golden Gate.
    /// <para>Switching swaps bodies: the hero's own body takes the member's kit and model (<see cref="PartyControl"/>),
    /// and the AI body that wore the member takes whoever the player was. Health goes with whoever it belongs to.</para>
    /// </summary>
    public class WardensFight : MonoBehaviour
    {
        public static WardensFight Current { get; private set; }

        public EnemyAI enemyPrefab;
        public EnemyDefinition knight, mage, archer;
        public Transform knightAt, mageAt, archerAt;
        public Vector3[] magePosts = new Vector3[0], archerPosts = new Vector3[0];
        public Transform[] bodySpots = new Transform[4];
        public PartyBody bodyPrefab;
        public string[] rewards = new string[0];
        public int rewardXp = 60000;

        public const float WardenHealth = 34000f;   // 42,000 with four; Vaelor's share gone (2026-10-31)
        public static readonly PartyMember[] Order = { PartyMember.Hero, PartyMember.Ezra, PartyMember.Nyx };

        public bool Running { get; private set; }
        public event System.Action Won;

        readonly List<EnemyAI> wardens = new List<EnemyAI>();
        readonly Dictionary<PartyMember, PartyBody> bodyOf = new Dictionary<PartyMember, PartyBody>();
        readonly List<PartyBody> bodies = new List<PartyBody>();
        bool restarting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; GameInput.PartySwitching = false; UI.BossBar.ScriptedOn = false; }

        /// <summary>An AI body's blow, by who wears it (a share of a warden's health: about a minute each with all four).</summary>
        public static float BodyHit(PartyMember m) => WardenHealth * (m == PartyMember.Ezra ? 0.012f : m == PartyMember.Nyx ? 0.007f : m == PartyMember.Vaelor ? 0.011f : 0.009f);

        public void Begin()
        {
            Running = true;
            GameInput.PartySwitching = true;
            if (PartyControl.Lent) PartyControl.ReturnToHero();
            var hero = Hero.Current;
            if (hero != null) { hero.RestoreAll(); hero.Damageable.HealthFloor = 0f; }
            Spawn(knight, knightAt, WardenSkills.Kind.Knight, null);
            Spawn(mage, mageAt, WardenSkills.Kind.Mage, magePosts);
            Spawn(archer, archerAt, WardenSkills.Kind.Archer, archerPosts);
            PartyMember[] three = { PartyMember.Ezra, PartyMember.Nyx };
            for (int i = 0; i < three.Length; i++)
            {
                var b = Instantiate(bodyPrefab, transform);
                b.gameObject.SetActive(true);
                b.Dress(three[i]);
                b.Warp(bodySpots != null && i + 1 < bodySpots.Length && bodySpots[i + 1] != null ? bodySpots[i + 1].position : transform.position);
                b.Health01 = 1f;
                bodies.Add(b); bodyOf[three[i]] = b;
            }
            Match();
            UI.BossBar.ScriptedLabel = "THE WARDENS OF THE GOLDEN GATE";
            UI.BossBar.ScriptedOn = true;
            UIMessageEvent.Show("1 you  ·  2 Ezra  ·  3 Nyx  ·  Tab the next. The others fight on their own.", new Color(0.95f, 0.85f, 0.55f));
        }

        void Spawn(EnemyDefinition def, Transform at, WardenSkills.Kind kind, Vector3[] posts)
        {
            if (def == null || at == null) return;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, def, at.position, at.eulerAngles.y, transform, null);
            if (e == null) return;
            var s = e.gameObject.AddComponent<WardenSkills>();
            s.kind = kind; s.posts = posts ?? new Vector3[0];
            e.Notice(false);
            wardens.Add(e);
        }

        /// <summary>Who each AI body goes for: Ezra the knight, Nyx the archer, and the hero's own body (when the player is in
        /// someone else) the mage; and the wardens at them.</summary>
        void Match()
        {
            foreach (var b in bodies)
            {
                if (b == null) continue;
                b.Target = b.identity == PartyMember.Ezra ? Alive(0) : b.identity == PartyMember.Nyx ? Alive(2) : b.identity == PartyMember.Hero ? Alive(1) : null;
            }
            for (int i = 0; i < wardens.Count; i++)
            {
                var w = wardens[i];
                if (w == null || w.IsDead) continue;
                var match = i == 0 ? PartyMember.Ezra : i == 1 ? PartyMember.Hero : PartyMember.Nyx;
                w.AltTarget = bodyOf.TryGetValue(match, out var b) && b != null && !b.Down ? b.Body : null;
            }
        }

        EnemyAI Alive(int i) => i < wardens.Count && wardens[i] != null && !wardens[i].IsDead ? wardens[i] : null;

        void Update()
        {
            if (!Running || restarting) return;
            var hero = Hero.Current;
            if (hero == null) return;
            // the shared bar
            float hp = 0f, max = 0f;
            foreach (var w in wardens) if (w != null) { max += w.Damageable.Health.Max; hp += w.IsDead ? 0f : w.Damageable.Health.Current; }
            UI.BossBar.ScriptedValue = max > 0f ? hp / max : 0f;
            if (max > 0f && hp <= 0f) { StartCoroutine(Win()); return; }
            // switching
            var k = Keyboard.current;
            if (k != null && !Cinematics.Cutscene.Active)
            {
                if (k.digit1Key.wasPressedThisFrame) SwitchTo(PartyMember.Hero);
                else if (k.digit2Key.wasPressedThisFrame) SwitchTo(PartyMember.Ezra);
                else if (k.digit3Key.wasPressedThisFrame) SwitchTo(PartyMember.Nyx);
                else if (k.tabKey.wasPressedThisFrame) SwitchTo(NextUp(PartyControl.Playing));
            }
            // a member played by the player, beaten down: they drop, and the player is the hero again
            if (PartyControl.Playing != PartyMember.Hero && hero.Damageable.Health.Current <= 1.5f)
            {
                var downed = PartyControl.Playing;
                SwitchTo(PartyMember.Hero, true);
                if (bodyOf.TryGetValue(downed, out var b) && b != null) { b.Health01 = 0f; b.GoDown(); }
            }
            if (Time.frameCount % 30 == 0) Match();
        }

        PartyMember NextUp(PartyMember from)
        {
            int i = System.Array.IndexOf(Order, from);
            for (int k = 1; k <= Order.Length; k++)
            {
                var m = Order[(i + k) % Order.Length];
                if (m == PartyMember.Hero || (bodyOf.TryGetValue(m, out var b) && b != null && !b.Down)) return m;
            }
            return from;
        }

        /// <summary>The player takes over <paramref name="m"/>: the hero's body and that one's AI body swap places and
        /// who they are; each keeps its own health.</summary>
        public void SwitchTo(PartyMember m, bool force = false)
        {
            var hero = Hero.Current;
            var cur = PartyControl.Playing;
            if (hero == null || m == cur || !bodyOf.TryGetValue(m, out var body) || body == null) return;
            if (body.Down && !force) { UIMessageEvent.Show(m + " is down — a few seconds.", new Color(0.9f, 0.75f, 0.6f)); return; }
            float curHp = hero.Damageable.Health.Ratio, newHp = body.Down ? 0.5f : body.Health01;
            Vector3 hp = hero.transform.position, bp = body.transform.position;
            float hy = hero.transform.eulerAngles.y;
            if (m == PartyMember.Hero) PartyControl.ReturnToHero(); else PartyControl.Become(m);
            hero.Damageable.HealthFloor = m == PartyMember.Hero ? 0f : 1f;
            hero.Damageable.Health.SetCurrent(Mathf.Max(1f, newHp * hero.Damageable.Health.Max));
            GameSession.PlaceHero(bp, body.transform.eulerAngles.y);
            body.StandUp();
            body.Dress(cur);
            body.Warp(hp);
            body.transform.rotation = Quaternion.Euler(0f, hy, 0f);
            body.Health01 = curHp;
            bodyOf.Remove(m);
            bodyOf[cur] = body;
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.Target = hero.transform;
            Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.5f, 1.1f);
            Match();
        }

        /// <summary>An AI body went down: if it's the hero's, the fight is lost.</summary>
        public void BodyDown(PartyBody b)
        {
            if (b == null || !Running) return;
            if (b.identity == PartyMember.Hero) StartCoroutine(Lost());
            else Match();
        }

        /// <summary>The hero fell (played, or as an AI body): everyone back to their places, the wardens whole, again.</summary>
        public static bool HandleDeath()
        {
            if (Current == null || !Current.Running) return false;
            Current.StartCoroutine(Current.Lost());
            return true;
        }

        IEnumerator Lost()
        {
            if (restarting) yield break;
            restarting = true;
            UIMessageEvent.Show("You fall. The wardens stand over you... Again.", new Color(1f, 0.6f, 0.5f));
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.5f);
            Clear();
            var hero = Hero.Current;
            if (hero != null)
            {
                if (!hero.IsAlive) hero.Revive(bodySpots[0].position);
                hero.RestoreAll();
                GameSession.PlaceHero(bodySpots[0].position, bodySpots[0].eulerAngles.y);
            }
            Begin();
            EventBus.Publish(new FadeRequestEvent { dark = false });
            restarting = false;
        }

        void Clear()
        {
            if (PartyControl.Lent) PartyControl.ReturnToHero();
            foreach (var w in wardens) if (w != null) Destroy(w.gameObject);
            foreach (var b in bodies) if (b != null) Destroy(b.gameObject);
            wardens.Clear(); bodies.Clear(); bodyOf.Clear();
            UI.BossBar.ScriptedOn = false;
        }

        IEnumerator Win()
        {
            Running = false;
            GameInput.PartySwitching = false;
            UI.BossBar.ScriptedOn = false;
            var hero = Hero.Current;
            float hp = 1f;
            if (PartyControl.Playing != PartyMember.Hero && bodyOf.TryGetValue(PartyMember.Hero, out var hb) && hb != null)
            {
                hp = hb.Health01;
                hero.transform.position = hb.transform.position;
            }
            else if (hero != null) hp = hero.Damageable.Health.Ratio;
            if (PartyControl.Lent) PartyControl.ReturnToHero();
            if (hero != null) hero.Damageable.Health.SetCurrent(Mathf.Max(1f, hp * hero.Damageable.Health.Max));
            foreach (var b in bodies) if (b != null) Destroy(b.gameObject);
            bodies.Clear(); bodyOf.Clear();
            // boss-sized XP (kills made in a lent body don't stay), and each warden's piece of the new tier
            if (hero != null && hero.TryGetComponent(out HeroProgression prog)) prog.GiveXp(rewardXp, hero.transform.position);
            foreach (var id in rewards) JungleManager.Give(id);
            AssaultStory.Mark(AssaultStory.WardensWon);
            yield return new WaitForSeconds(2f);
            Won?.Invoke();
        }
    }
}
