using System.Collections;
using Ashvale.Audio;
using Ashvale.Coast;
using Ashvale.Core;
using Ashvale.Voyage;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>The cutscenes of the crossing: the ghost ship comes, its champion leaps aboard, the kraken, the end.</summary>
    public static class VoyageCutscenes
    {
        public static void PlayGhostShip() => GhostShipCutscene.Play();
        public static void PlayBossLeap() => BossLeapCutscene.Play();
        public static void PlayKraken() => KrakenCutscene.Play();
        public static void PlaySinking() => SinkingCutscene.Play();
        public static void PlayAbandon() => AbandonCutscene.Play();
        public static void PlayDrowned() => DrownedCutscene.Play();
    }

    /// <summary>Shared bits: the ship's crew as actors, fishmen actors, hiding the live people.</summary>
    public abstract class VoyageScene : StoryScene
    {
        protected static VoyageManager V => VoyageManager.Current;
        protected static VoyageAttack A => VoyageAttack.Current;
        protected const string Captain = "Captain Maren Holt", Mate = "Edda Strand", Jory = "Jory";
        protected static readonly Color CaptainCloth = new Color(0.15f, 0.2f, 0.42f), MateCloth = new Color(0.2f, 0.32f, 0.22f), JoryCloth = new Color(0.55f, 0.16f, 0.12f);
        Player.Hero hidden;
        readonly System.Collections.Generic.List<GameObject> hiddenNpcs = new System.Collections.Generic.List<GameObject>();

        protected Transform Sailor(string name, Vector3 at, Color cloth) => Villager(name, at, cloth, 1f);

        static readonly Color[] CrewCloth =
        {
            new Color(0.15f, 0.2f, 0.42f), new Color(0.2f, 0.32f, 0.22f), new Color(0.42f, 0.3f, 0.18f), new Color(0.55f, 0.16f, 0.12f), new Color(0.3f, 0.22f, 0.36f),
            new Color(0.4f, 0.3f, 0.2f), new Color(0.22f, 0.3f, 0.38f), new Color(0.35f, 0.33f, 0.25f), new Color(0.45f, 0.4f, 0.32f), new Color(0.38f, 0.18f, 0.3f),
        };
        /// <summary>One of the Kittiwake's crew as an actor: their own colours, and their weapon (or the staff of a caster).</summary>
        protected Transform CrewActor(CrewMember cm, Vector3 at)
        {
            var t = Sailor(cm.DisplayName, at, CrewCloth[cm.index % CrewCloth.Length]);
            Player.HeldGear.Dress(t.gameObject, cm.Caster ? "item_apprentice_staff" : CrewMember.Weapons[cm.index % CrewMember.Weapons.Length], "");
            return t;
        }
        protected Vector3 Deck(Vector3 blender) => V != null ? V.OnDeck(blender) : Vector3.zero;
        protected Vector3 GhostDeck(Vector3 blender) => A != null && A.Ghost != null ? A.Ghost.transform.TransformPoint(ShipRig.B(blender.x, blender.y, blender.z)) : Vector3.zero;

        /// <summary>Where the hero stands on the Kittiwake's quarterdeck in the night scenes (Blender coordinates).</summary>
        protected static readonly Vector3 HeroStand = new Vector3(-0.4f, 34.0f, 3f);

        protected void HideLive(bool hide)
        {
            if (hide)
            {
                hiddenNpcs.Clear();
                foreach (var n in Npc.NpcBrain.All.ToArray()) if (n != null && n.gameObject.activeSelf) { hiddenNpcs.Add(n.gameObject); n.gameObject.SetActive(false); }
                hidden = Player.Hero.Current;
                if (hidden != null) hidden.gameObject.SetActive(false);
                if (A != null) A.ShowBoarders(false);
            }
            else
            {
                // only the ones this scene hid (the sailors already lost stay gone)
                // (anyone with no deck left under them went down with her: they stay gone, not woken off the NavMesh)
                foreach (var g in hiddenNpcs) if (g != null && UnityEngine.AI.NavMesh.SamplePosition(g.transform.position, out _, 3f, UnityEngine.AI.NavMesh.AllAreas)) g.SetActive(true);
                hiddenNpcs.Clear();
                if (hidden != null) WakeHero(hidden);
                foreach (var h in Object.FindObjectsByType<Player.Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!h.gameObject.activeSelf) WakeHero(h);
                if (A != null) A.ShowBoarders(true);
            }
        }

        /// <summary>
        /// Switch the hidden hero back on standing somewhere: a hero who stood nowhere on her deck (the gallery's
        /// arrival, out at sea) comes back on the quarterdeck; with no deck left at all (taken down with her) his agent
        /// stays off until PlaceHero. Switched on where he was, the agent woke off the NavMesh ("Failed to create agent").
        /// </summary>
        void WakeHero(Player.Hero h)
        {
            if (!UnityEngine.AI.NavMesh.SamplePosition(h.transform.position, out _, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                if (V != null && UnityEngine.AI.NavMesh.SamplePosition(Deck(HeroStand), out var deck, 3f, UnityEngine.AI.NavMesh.AllAreas))
                    h.transform.position = deck.position;
                else if (h.Movement != null && h.Movement.Agent != null)
                    h.Movement.Agent.enabled = false;
            }
            h.gameObject.SetActive(true);
        }

        /// <summary>A fishman as an actor (the frenzied look: blue, glowing all over), optionally bigger.</summary>
        protected Transform FishActor(Vector3 at, float scale = 1f) => FishActor(at, scale, null);

        /// <summary>The Moonbound as an actor: the anglerfish brute at his full size.</summary>
        protected Transform BossActor(Vector3 at)
        {
            var def = V != null ? (V.deepFishman ?? V.fishman) : null;
            float s = FishmanBoss.Scale / (def != null && def.scale > 0.01f ? def.scale : 1f);
            var t = FishActor(at, s, FishmanBoss.Visual);
            t.name = "Moonbound";
            FishmanBoss.Light(t);
            return t;
        }

        /// <summary>A plain fishman as an actor (the first boarders: no glow, the ordinary colours).</summary>
        protected Transform PlainFishActor(Vector3 at) => FishActor(at, 1f, null, false);

        protected Transform FishActor(Vector3 at, float scale, GameObject visual, bool frenzied = true)
        {
            var def = V != null ? (frenzied ? (V.deepFishman ?? V.fishman) : V.fishman) : null;
            var root = new GameObject("Fishman").transform;
            root.SetParent(actors, false);
            root.position = at;
            root.localScale = Vector3.one * (def != null ? def.scale : 1f) * scale;
            var prefab = visual != null ? visual : def != null ? def.visualPrefab : null;
            if (prefab != null)
            {
                var vis = Instantiate(prefab, root);
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity;
                Player.TalkingMouth.Attach(vis);
                var tint = def != null ? def.visualTint : Color.white;
                CharacterVisual.Tint(vis, frenzied ? new Color(tint.r * 0.5f, tint.g * 0.75f, tint.b * 1.45f) : tint);
                var anim = root.gameObject.AddComponent<Player.CharacterAnimator>();
                anim.Bind(vis.GetComponentInChildren<Animator>());
            }
            if (frenzied) { FishmanBrain.MoonGlow(root); FishmanBrain.MoonEyes(root); }
            return root;
        }

        protected static void Attack(Transform actor)
        {
            var a = actor != null ? actor.GetComponent<Player.CharacterAnimator>() : null;
            if (a != null && a.Animator != null) a.Animator.SetTrigger("Attack");
        }

        /// <summary>The Kittiwake goes under: down by the stern, rolling, foam all along her.</summary>
        protected IEnumerator GoDown(Transform ship, float seconds, float delay)
        {
            yield return Cutscene.Wait(delay);
            if (ship == null) yield break;
            Vector3 p0 = ship.position;
            AudioDirector.Play(SfxKind.Creak, 1f, 0.55f, p0);    // her back breaking
            AudioDirector.Play(SfxKind.Rumble, 0.8f, 1.1f, p0);  // the sea rushing in
            float nextSplash = 0f;
            for (float x = 0f; x < 1f && ship != null; x += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, x);
                ship.position = p0 + Vector3.down * (22f * k);
                ship.rotation = Quaternion.Euler(-24f * k, VoyageMap.ShipYaw, 20f * k);
                if (Random.value < 0.08f)
                {
                    Vector3 sp = new Vector3(p0.x + Random.Range(-8f, 8f), VoyageMap.SeaLevel + 0.2f, p0.z + Random.Range(-30f, 30f));
                    VFX.SpellVfx.Burst(sp, 1.6f, new Color(0.8f, 0.9f, 0.95f));
                    if (x >= nextSplash) { AudioDirector.Play(SfxKind.Splash, 0.6f, Random.Range(0.7f, 1f), sp); nextSplash = x + 0.08f; }
                }
                yield return null;
            }
        }

        protected IEnumerator Arc(Transform t, Vector3 from, Vector3 to, float height, float seconds)
        {
            Face(t, to);
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / seconds)
            {
                t.position = Vector3.Lerp(from, to, x) + Vector3.up * Mathf.Sin(x * Mathf.PI) * height;
                yield return null;
            }
            if (t != null) t.position = to;
        }
    }

    // =====================================================================================================
    /// <summary>The fourth night: the moon, the fog, and the galleon grinding alongside. The plank comes down.</summary>
    public class GhostShipCutscene : VoyageScene
    {
        public static void Play() => Launch<GhostShipCutscene>("The Ghost Ship");

        protected override IEnumerator Run()
        {
            yield return null;
            HideLive(true);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.SeaNight;
            if (V != null) V.SetSailing(false);   // a dead-calm night under the full moon: the water barely moves past her
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            // on the quarterdeck: the captain at the wheel, the mate, Jory, and you
            var cap = Sailor(Captain, Deck(VoyageMap.Helm), CaptainCloth);
            var mate = Sailor(Mate, Deck(new Vector3(2.4f, 35.0f, 3f)), MateCloth);
            var jory = Sailor(Jory, Deck(new Vector3(-2.6f, 34.4f, 3f)), JoryCloth);
            var hero = HeroActor(Deck(HeroStand));
            Vector3 moon = A != null ? A.MoonPosition : new Vector3(-180f, 120f, 300f);
            foreach (var t in new[] { cap, mate, jory, hero }) Face(t, moon);
            Vector3 qd = Head(hero);
            // in front of them (between them and the mizzen), low, looking past their heads and up at the moon astern
            yield return cs.Shot(() => qd + new Vector3(3.6f, -0.4f, 2.4f), () => qd + new Vector3(3.3f, -0.6f, 2.0f), () => qd + Vector3.up * 0.4f, () => moon, 46f, 42f, 4.5f, 0.003f);
            yield return cs.Say(Jory, "Captain... look at it. Full. Not a cloud in the sky.", Pitch("npc_crew_jory"), 1.3f);
            yield return cs.Say(Captain, "I see it, lad. Steady at the wheel. Two more days and we're in Port Vell.", Pitch("npc_crew_captain"), 1.4f);
            // the fog comes in over the water, and the wind dies
            if (A != null) A.FogIn();
            if (V != null) V.SetSailing(false);
            Vector3 wide = VoyageMap.ShipPos + new Vector3(-34f, 22f, -40f);
            yield return cs.Shot(() => wide, () => wide + new Vector3(4f, 2f, -6f), () => VoyageMap.ShipPos + Vector3.up * 4f, () => VoyageMap.ShipPos + Vector3.up * 4f, 44f, 40f, 4f, 0.002f);
            yield return cs.Say(Mate, "Fog. Out of nowhere... and the wind's gone. The sails are hanging like washing.", Pitch("npc_crew_mate"), 1.4f);
            // something in the fog, astern — sliding up alongside
            var ghost = A != null && A.Ghost != null ? A.Ghost.transform : null;
            // her deck is crewed the whole way in: fishmen (the first wave — plain ones; the glowing frenzied come last)
            // stand at her rail as she comes out of the fog, riding with her, one ready to heave the plank across
            var f = new Transform[6];
            if (ghost != null) ghost.SetPositionAndRotation(VoyageMap.GhostPos, Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f));
            for (int i = 0; i < f.Length; i++)
            {
                f[i] = PlainFishActor(GhostDeck(VoyageMap.GhostDeck[i])); Face(f[i], VoyageMap.ShipPos);
                if (ghost != null) { f[i].SetParent(ghost, true); onGhost.Add(f[i].gameObject); }
            }
            if (ghost != null) StartCoroutine(Glide(ghost, VoyageMap.GhostFar, VoyageMap.GhostPos, 11f));
            // far out to starboard, well clear of both hulls (she is ~90 m long and swings as she comes): she slides up
            // out of the fog and lays herself alongside the Kittiwake, both in the frame
            Vector3 low = VoyageMap.ShipPos + new Vector3(72f, 12f, -30f);
            yield return cs.Shot(() => low, () => low + new Vector3(-6f, 1f, 8f), () => VoyageMap.ShipPos + new Vector3(42f, 7f, -78f), () => VoyageMap.ShipPos + new Vector3(13f, 6f, -4f), 40f, 36f, 6.5f, 0.002f);
            // (the camera settles on the berth beside the Kittiwake; she glides on into that frame and stops)
            yield return cs.Say(Jory, "A ship — there's a ship in the fog! No lights — no, green lights...!", Pitch("npc_crew_jory"), 1.2f);
            yield return Cutscene.Wait(3.2f);
            // she grinds alongside
            cs.Shake(0.8f);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.35f, VoyageMap.GhostPos);
            if (ghost != null) ghost.SetPositionAndRotation(VoyageMap.GhostPos, Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f));
            Vector3 between = VoyageMap.ShipPos + new Vector3(-1f, 7.5f, -10f);   // from the Kittiwake's deck, across to her
            AudioDirector.Play(SfxKind.Creak, 1f, 0.7f, VoyageMap.GhostPos);   // two hulls grinding together
            AudioDirector.Play(SfxKind.Thud, 1f, 0.55f, VoyageMap.GhostPos);
            // one of them heaves a plank across
            Vector3 pa = Deck(VoyageMap.PlankFoot), pb = GhostDeck(VoyageMap.GhostPlankFoot);
            var plank = new GameObject("Boarding Plank");
            plank.transform.SetParent(actors, false);
            if (CutsceneProps.Plank(plank.transform, Vector3.Distance(pa, pb) + 2.6f) == null)
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(board.GetComponent<Collider>());
                board.transform.SetParent(plank.transform, false);
                board.transform.localScale = new Vector3(2f, 0.14f, Vector3.Distance(pa, pb) + 2.6f);
                board.GetComponent<Renderer>().material.color = new Color(0.2f, 0.19f, 0.16f);
            }
            StartCoroutine(Drop(plank.transform, pa, pb, 1.6f, 1.8f));
            yield return cs.Shot(() => between, () => between + new Vector3(1f, -1f, 2f), () => (pa + pb) * 0.5f + Vector3.up * 1.2f, () => (pa + pb) * 0.5f, 40f, 36f, 3.4f, 0.004f);
            cs.Shake(0.4f);
            yield return cs.Say(Captain, "Boarders! All hands — arms! Drop those lanterns and take up steel!", Pitch("npc_crew_captain"), 1.2f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        IEnumerator Glide(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, x);
                t.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(Time.time * 0.6f) * 0.12f;
                t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.4f) * 1.2f, VoyageMap.ShipYaw + (1f - k) * -14f, Mathf.Sin(Time.time * 0.5f) * 1.6f);
                yield return null;
            }
        }

        IEnumerator Drop(Transform plank, Vector3 a, Vector3 b, float delay, float seconds)
        {
            Vector3 mid = (a + b) * 0.5f + Vector3.up * 0.45f;
            Quaternion flat = Quaternion.LookRotation((b - a).normalized);
            plank.position = b + Vector3.up * 2.4f;
            plank.rotation = Quaternion.LookRotation(Vector3.up, a - b);
            yield return Cutscene.Wait(delay);
            Vector3 p0 = plank.position; Quaternion r0 = plank.rotation;
            for (float x = 0f; x < 1f && plank != null; x += Time.deltaTime / seconds)
            {
                float k = x * x;
                plank.position = Vector3.Lerp(p0, mid, k);
                plank.rotation = Quaternion.Slerp(r0, flat, k);
                yield return null;
            }
            if (plank != null) { plank.position = mid; plank.rotation = flat; }
            cs.Shake(0.3f);
            AudioDirector.Play(SfxKind.Plank, 1f, 0.85f, a);   // the plank slamming down on the Kittiwake's rail
            AudioDirector.Play(SfxKind.Thud, 0.7f, 0.9f, a);
        }

        readonly System.Collections.Generic.List<GameObject> onGhost = new System.Collections.Generic.List<GameObject>();

        protected override void Finish()
        {
            foreach (var g in onGhost) if (g != null) Destroy(g);   // they rode in on her deck, not under the scene's actors
            onGhost.Clear();
            HideLive(false);
            AudioDirector.MusicOverride = null;
            AudioDirector.AmbienceOverride = null;
            if (A != null) { A.SetTheStage(false); A.StartWaves(); }
        }
    }

    // =====================================================================================================
    /// <summary>Full night: their champion stands up on the galleon's stern castle, howls, and leaps across.</summary>
    public class BossLeapCutscene : VoyageScene
    {
        public static void Play() => Launch<BossLeapCutscene>("The Moonbound");
        Vector3 landing;

        protected override IEnumerator Run()
        {
            yield return null;
            HideLive(true);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            StartCoroutine(cs.Fade(Color.black, 0f, 0.8f));
            landing = Deck(new Vector3(-2.0f, 2.0f, 0f));
            Vector3 top = GhostDeck(VoyageMap.GhostPoop);
            var boss = BossActor(top);
            Face(boss, VoyageMap.ShipPos);
            var hero = HeroActor(Deck(new Vector3(1.5f, 6.5f, 0f)));
            var mate = Sailor(Mate, Deck(new Vector3(3.2f, 5.0f, 0f)), MateCloth);
            Face(hero, top); Face(mate, top);
            Vector3 up = top + Vector3.up * 4.2f;
            yield return cs.Shot(() => up + new Vector3(-16f, 4f, -8f), () => up + new Vector3(-14.5f, 3.6f, -7f), () => up, () => up, 38f, 33f, 3f, 0.004f);
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.6f, top);
            cs.Shake(0.5f);
            VFX.SpellVfx.Burst(up, 3.2f, new Color(0.45f, 0.85f, 1f));
            yield return cs.Say("The Moonbound", "HRRRAAAAH—!", 0.55f, 0.9f);
            yield return cs.Say(Mate, "What in the drowned hells is that—", Pitch("npc_crew_mate"), 0.9f);
            // the leap
            StartCoroutine(Arc(boss, top, landing, 9f, 1.4f));
            AudioDirector.Play(SfxKind.Creak, 0.8f, 1.2f, top);    // the galleon's rail as he kicks off it
            AudioDirector.Play(SfxKind.Swing, 1f, 0.45f, top);     // a huge body through the air
            Vector3 side = VoyageMap.ShipPos + new Vector3(-14f, 10f, -14f);
            yield return cs.Shot(() => side, () => side + new Vector3(1f, 0f, 2f), () => boss.position + Vector3.up * 1.5f, () => landing + Vector3.up * 1.5f, 46f, 42f, 1.4f, 0f);
            cs.Shake(1f);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.3f, landing);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.5f, landing);    // he lands on her deck
            AudioDirector.Play(SfxKind.Plank, 1f, 0.6f, landing);   // the boards splintering under him
            VFX.SpellVfx.Burst(landing + Vector3.up * 0.3f, 3f, new Color(0.45f, 0.85f, 1f));
            if (A != null && A.Wreck != null) A.Wreck.Splinters(landing + Vector3.up * 0.3f, 10);
            yield return cs.Shot(() => landing + new Vector3(9f, 4.2f, -10f), () => landing + new Vector3(8f, 3.8f, -9f), () => Head(boss, 3.6f), () => Head(boss, 3.6f), 40f, 36f, 1.6f, 0.004f);
            yield return cs.Fade(Color.black, 1f, 0.5f);
        }

        protected override void Finish()
        {
            HideLive(false);
            AudioDirector.MusicOverride = null;
            if (A != null) A.BossLanded(landing.sqrMagnitude > 0.01f ? landing : Deck(new Vector3(-2.0f, 2.0f, 0f)));
        }
    }

    // =====================================================================================================
    /// <summary>
    /// The champion beaten to his knees — and the Kittiwake is struck from below. She heels over toward the galleon,
    /// he slides, catches on the rail, goes over; an arm comes out of the sea and takes him down. Then they rise all round.
    /// </summary>
    public class KrakenCutscene : VoyageScene
    {
        public static void Play() => Launch<KrakenCutscene>("The Kraken");
        Quaternion shipRot; bool tilted;

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 bossAt = A != null && A.Boss != null ? A.Boss.transform.position : Deck(new Vector3(-2f, 2f, 0f));
            HideLive(true);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            StartCoroutine(cs.Fade(Color.black, 0f, 0.5f));
            var boss = BossActor(bossAt);
            var hero = HeroActor(bossAt + new Vector3(-5.5f, 0f, -3f));
            var mate = Sailor(Mate, bossAt + new Vector3(-7f, 0f, 1.5f), MateCloth);
            Face(boss, hero.position); Face(hero, boss.position); Face(mate, boss.position);
            Vector3 two = (Head(boss, 4f) + Head(hero)) * 0.5f;
            yield return cs.Shot(() => two + new Vector3(-6f, 3f, -12f), () => two + new Vector3(-5.4f, 2.8f, -11f), () => two, () => two, 42f, 39f, 1.6f, 0.004f);
            // BOOM from below — and she starts, slowly, to heel over toward the galleon
            cs.Shake(1f);
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.3f, VoyageMap.ShipPos);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.45f, VoyageMap.ShipPos);    // the blow on her keel
            AudioDirector.Play(SfxKind.Creak, 1f, 0.6f, VoyageMap.ShipPos);    // her timbers groaning as she heels
            var ship = V != null && V.Ship != null ? V.Ship.transform : null;
            if (ship != null)
            {
                shipRot = ship.rotation; tilted = true;
                // everyone on her deck goes over with her
                Carry(boss, ship); Carry(hero, ship); Carry(mate, ship);
                StartCoroutine(Heel(ship, 17f, 6.5f));
                StartCoroutine(SlideOver(ship, boss));
            }
            Vector3 wide = VoyageMap.ShipPos + new Vector3(-17f, 11f, bossAt.z - VoyageMap.ShipPos.z - 13f);
            Vector3 railW = new Vector3(VoyageMap.ShipPos.x + 7.4f, bossAt.y, bossAt.z);
            StartCoroutine(cs.Say(Mate, "What — what hit us?! She's going over!", Pitch("npc_crew_mate"), 0.6f));
            yield return cs.Shot(() => wide, () => wide + new Vector3(1.5f, -1f, 1f), () => Vector3.Lerp(bossAt, railW, 0.4f) + Vector3.up * 2f, () => railW + Vector3.up, 46f, 42f, 6.2f, 0.003f);
            // over the rail he goes, into the black water between the hulls
            Vector3 water = new Vector3(VoyageMap.ShipPos.x + 11.5f, VoyageMap.SeaLevel, bossAt.z);
            // looking down the black gap between the two hulls, from astern: he goes over into it
            Vector3 gapLook = water + new Vector3(-0.5f, 2.5f, 0f);
            Vector3 cam = water + new Vector3(-1.5f, 11f, -26f);
            yield return cs.Shot(() => cam, () => cam + new Vector3(0f, -0.5f, 1.5f), () => gapLook, () => gapLook, 46f, 44f, 2.6f, 0.002f);
            for (float g = 0f; !overboard && g < 4f; g += Time.deltaTime) yield return null;
            // he flounders, waist-deep in the black water... then an arm bursts up right beside him, curls over,
            // plucks him out of the sea, holds him up kicking — and drags him down
            var arm = Tentacle.Make(actors, water + new Vector3(0f, 0f, 3.5f), 180f, 30f);
            arm.curl = 0.2f; arm.rise = 0f;
            StartCoroutine(Grab(arm, boss));
            Vector3 cam2 = water + new Vector3(-2.5f, 13f, -31f);
            yield return cs.Shot(() => cam2, () => cam2 + new Vector3(0f, 1f, -2f), () => water + Vector3.up * 5f, () => water + Vector3.up * 8f, 42f, 40f, 5.2f, 0.002f);
            yield return cs.Say(Mate, "...Gods. Gods, what was that?", Pitch("npc_crew_mate"), 1.1f);
            // they come up all round her
            if (ship != null) StartCoroutine(Heel(ship, 0f, 2.5f));
            if (A != null) A.PrepareKraken();
            Vector3 high = VoyageMap.ShipPos + new Vector3(-55f, 38f, -70f);
            yield return cs.Shot(() => high, () => high + new Vector3(-8f, 8f, -10f), () => VoyageMap.ShipPos + Vector3.up * 12f, () => VoyageMap.ShipPos + Vector3.up * 8f, 50f, 56f, 5.5f, 0.002f);
            yield return cs.Say(Captain, "KRAKEN! Hold on to something — HOLD ON!", Pitch("npc_crew_captain"), 1.2f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        float roll;
        /// <summary>She rolls over slowly — a creak, a lurch, then the long lean — and settles (with a little wallow).</summary>
        IEnumerator Heel(Transform ship, float to, float seconds)
        {
            float from = roll;
            for (float x = 0f; x < 1f && ship != null; x += Time.deltaTime / seconds)
            {
                float e = to > from ? x * x * (3f - 2f * x) * (0.6f + 0.4f * x) + 0f : Mathf.SmoothStep(0f, 1f, x);
                roll = Mathf.Lerp(from, to, Mathf.Clamp01(e)) + Mathf.Sin(x * 9f) * 0.6f * (1f - x);
                ship.rotation = Quaternion.Euler(0f, VoyageMap.ShipYaw, -roll);
                yield return null;
            }
            roll = to;
            if (ship != null) ship.rotation = Quaternion.Euler(0f, VoyageMap.ShipYaw, -roll);
        }

        /// <summary>
        /// The champion, on his knees, starts to slide as the deck tips: slowly at first, faster the steeper she leans,
        /// until he fetches up against her rail — and as she goes on over, he topples across it and falls into the sea.
        /// </summary>
        IEnumerator SlideOver(Transform ship, Transform boss)
        {
            Vector3 l = boss.localPosition;
            float railX = 7.4f - 0.9f;                       // ship-local: her starboard rail, less his bulk
            float vel = 0f;
            Quaternion r0 = boss.localRotation;
            Quaternion side = Quaternion.LookRotation(Vector3.right);
            while (boss != null && l.x < railX)
            {
                float slope = Mathf.Sin(roll * Mathf.Deg2Rad);
                float acc = 9.8f * slope - 1.1f;              // friction holds him until she's leaning ~7°
                if (acc > 0f) vel += acc * Time.deltaTime; else vel = Mathf.Max(0f, vel - 2f * Time.deltaTime);
                l.x = Mathf.Min(railX, l.x + vel * Time.deltaTime);
                boss.localPosition = l;
                // he twists round, clawing at the deck, and leans back against the slope
                boss.localRotation = Quaternion.Slerp(r0, side * Quaternion.Euler(0f, 0f, 0f), Mathf.Clamp01(vel / 3f)) * Quaternion.Euler(-roll * 0.6f, 0f, 0f);
                yield return null;
            }
            if (boss == null) yield break;
            cs.Shake(0.4f);
            AudioDirector.Play(SfxKind.HitCrit, 0.9f, 0.4f, boss.position);
            if (A != null && A.Wreck != null) A.Wreck.Splinters(boss.position + Vector3.up, 8);
            // caught on the rail for a heartbeat...
            yield return Cutscene.Wait(0.5f);
            // ...then over: he pivots across the rail and drops
            Vector3 pivot = ship.TransformPoint(new Vector3(7.4f, l.y + 1.1f, l.z));
            boss.SetParent(actors, true);
            Vector3 p0 = boss.position; Quaternion q0 = boss.rotation;
            Vector3 axis = ship.forward;   // he tips outward, toward the galleon
            for (float x = 0f; x < 1f && boss != null; x += Time.deltaTime / 0.9f)
            {
                float e = x * x;
                var q = Quaternion.AngleAxis(-100f * e, axis);
                boss.position = pivot + q * (p0 - pivot);
                boss.rotation = q * q0;
                yield return null;
            }
            Vector3 drop0 = boss.position;
            Vector3 water = new Vector3(VoyageMap.ShipPos.x + 11.5f, VoyageMap.SeaLevel - 1.5f, drop0.z);
            Quaternion qd = boss.rotation;
            for (float x = 0f; x < 1f && boss != null; x += Time.deltaTime / 0.8f)
            {
                boss.position = Vector3.Lerp(drop0, water, x * x);
                boss.rotation = Quaternion.AngleAxis(-60f * x, axis) * qd;
                yield return null;
            }
            VFX.SpellVfx.Burst(new Vector3(water.x, VoyageMap.SeaLevel + 0.2f, water.z), 4f, new Color(0.8f, 0.9f, 0.95f));
            AudioDirector.Play(SfxKind.Splash, 1f, 0.6f, water);   // a huge body into the sea
            cs.Shake(0.5f);
            overboard = true;
        }
        bool overboard;

        IEnumerator Grab(Tentacle arm, Transform boss)
        {
            // a beat of him floundering, waist-deep, facing us
            Vector3 start = boss != null ? boss.position : Vector3.zero;
            if (boss != null) boss.rotation = Quaternion.LookRotation(Vector3.back);
            for (float x = 0f; x < 0.7f; x += Time.deltaTime)
            {
                if (boss != null) boss.position = start + Vector3.up * Mathf.Sin(x * 9f) * 0.25f;
                yield return null;
            }
            // a column of flesh bursts up out of the sea right behind him
            arm.Striking = true; arm.Hold = 0.2f;
            Vector3 b = arm.transform.position;
            VFX.SpellVfx.Burst(new Vector3(b.x, VoyageMap.SeaLevel + 0.2f, b.z), 6f, new Color(0.8f, 0.9f, 0.95f));
            AudioDirector.Play(SfxKind.Splash, 1f, 0.5f, b);       // the arm bursting out of the water
            AudioDirector.Play(SfxKind.Rumble, 0.7f, 1.2f, b);
            cs.Shake(0.6f);
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.6f)
            {
                arm.rise = Mathf.Lerp(0f, 0.6f, Mathf.SmoothStep(0f, 1f, x));
                if (boss != null) boss.position = start + Vector3.up * Mathf.Sin(x * 12f) * 0.3f;
                yield return null;
            }
            // it coils round him and snatches him up out of the water
            var grip = arm.Joint(11);
            Vector3 front = Vector3.back * 1.4f;
            AudioDirector.Play(SfxKind.BossRoar, 0.9f, 0.5f, start);
            Vector3 from = boss != null ? boss.position : start;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.3f)
            {
                if (boss != null) boss.position = Vector3.Lerp(from, grip.position + front - Vector3.up * 2f, x * x);
                yield return null;
            }
            // up into the air, kicking, the arm rearing back with him
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.1f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                arm.rise = Mathf.Lerp(0.6f, 0.85f, e);
                arm.curl = Mathf.Lerp(0.2f, -0.35f, e);
                if (boss != null)
                {
                    boss.position = grip.position + front - Vector3.up * 2f;
                    boss.rotation = Quaternion.Euler(Mathf.Sin(x * 20f) * 22f, 180f, Mathf.Cos(x * 17f) * 18f);
                }
                yield return null;
            }
            // and down, all of it, into the black water
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.2f)
            {
                arm.rise = Mathf.Lerp(0.85f, 0f, x * x);
                if (boss != null) boss.position = grip.position + front - Vector3.up * 2f;
                yield return null;
            }
            VFX.SpellVfx.Burst(new Vector3(b.x, VoyageMap.SeaLevel + 0.2f, b.z), 6f, new Color(0.8f, 0.9f, 0.95f));
            AudioDirector.Play(SfxKind.Splash, 1f, 0.55f, b);      // dragged under
            cs.Shake(0.4f);
            if (boss != null) boss.gameObject.SetActive(false);
            arm.gameObject.SetActive(false);
        }

        protected override void Finish()
        {
            if (tilted && V != null && V.Ship != null) V.Ship.transform.rotation = Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f);
            HideLive(false);
            AudioDirector.MusicOverride = null;
            if (A != null) { A.PrepareKraken(); A.KrakenRisen(); }
        }
    }

    // =====================================================================================================
    /// <summary>Across the plank: the Kittiwake goes down in the arms of the kraken, and the galleon slips back into the fog.</summary>
    public class SinkingCutscene : VoyageScene
    {
        public static void Play() => Launch<SinkingCutscene>("The Kittiwake Goes Down");

        protected override IEnumerator Run()
        {
            yield return null;
            var survivor = A != null ? A.Survivor : null;
            bool survivorThere = survivor != null && (A.SurvivorAcross || survivor.Alive);
            HideLive(true);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.SeaNight;
            StartCoroutine(cs.Fade(Color.black, 0f, 0.6f));
            Vector3 rail = GhostDeck(new Vector3(6.0f, 2.0f, 1.65f));
            var hero = HeroActor(rail);
            Face(hero, VoyageMap.ShipPos);
            var sinking = V != null && V.Ship != null ? V.Ship.transform : null;
            if (A != null && A.Plank != null) A.Plank.gameObject.SetActive(false);
            // every arm comes down across her at once — and she goes, wrapped in them
            if (sinking != null && A != null && A.Kraken != null) A.Kraken.Engulf(sinking, 1.2f, 11f);
            if (sinking != null) StartCoroutine(GoDown(sinking, 11f, 1.6f));
            cs.Shake(0.8f);
            // the captain at her wheel — he goes down with her
            if (sinking != null) { var cap = Sailor(Captain, Deck(VoyageMap.Helm), CaptainCloth); Carry(cap, sinking); Face(cap, VoyageMap.ShipPos + Vector3.forward * 40f); }
            Transform s2 = null;
            if (survivorThere)
            {
                // he's been on the galleon since the captain sent him: at the rail beside you
                s2 = CrewActor(survivor, GhostDeck(new Vector3(6.0f, 3.4f, 1.65f)));
                Face(s2, VoyageMap.ShipPos);
            }
            Vector3 over = Head(hero) + new Vector3(1.2f, 0.4f, -2.6f);
            yield return cs.Shot(() => over, () => over + new Vector3(0.3f, 0f, -0.4f), () => VoyageMap.ShipPos + Vector3.up * 3f, () => VoyageMap.ShipPos + Vector3.up * 3f, 46f, 42f, 2.4f, 0.003f);
            // she goes: the arms wrap her and pull her down by the stern
            Vector3 low = VoyageMap.ShipPos + new Vector3(-30f, 4f, -34f);
            yield return cs.Shot(() => low, () => low + new Vector3(-6f, 3f, -6f), () => VoyageMap.ShipPos + Vector3.up * 6f, () => VoyageMap.ShipPos + Vector3.down * 2f, 44f, 40f, 7f, 0.002f);
            if (s2 != null) yield return cs.Say(survivor.DisplayName, "The captain — he never let go of the wheel...", 1f, 1.2f);
            if (s2 != null) yield return cs.Say(survivor.DisplayName, "She's gone. The Kittiwake... all of them.", 1f, 1.4f);
            if (s2 != null) yield return cs.Say(survivor.DisplayName, "It's just the two of us now.", 1f, 1.2f);
            yield return cs.Say(heroName, "...", HeroPitch, 0.8f);
            // and the galleon slips away into the fog — with you aboard, at her stern rail, watching the place she went down
            var ghost = A != null && A.Ghost != null ? A.Ghost.transform : null;
            if (ghost != null)
            {
                // on her main deck at the rail (where you came across), watching the place she went down fall behind
                hero.position = GhostDeck(new Vector3(6.0f, 5.0f, 1.65f));
                Carry(hero, ghost);
                StartCoroutine(KeepFacing(hero, VoyageMap.ShipPos));
                if (s2 != null) { s2.position = GhostDeck(new Vector3(5.6f, 6.6f, 1.65f)); Carry(s2, ghost); StartCoroutine(KeepFacing(s2, VoyageMap.ShipPos)); }
                var lg = new GameObject("Deck Lantern").AddComponent<Light>();
                lg.transform.SetParent(hero, false); lg.transform.localPosition = new Vector3(0.6f, 2.6f, 0.8f);
                lg.type = LightType.Point; lg.range = 9f; lg.intensity = 3f; lg.color = new Color(0.55f, 1f, 0.75f); lg.shadows = LightShadows.None;
                StartCoroutine(Away(ghost, 26f));
            }
            fogged = true;
            oldFog = DayNightLighting.StormFog; oldView = DayNightLighting.StormViewDistance; oldColor = DayNightLighting.StormColor;
            DayNightLighting.StormColor = new Color(0.62f, 0.7f, 0.8f);
            DayNightLighting.StormViewDistance = 40f;
            StartCoroutine(FogRolls(0.55f, 6f));
            // over the hero's shoulder at the rail: the place she went down, falling behind as the galleon gathers way
            System.Func<Vector3> wreck = () => VoyageMap.ShipPos + Vector3.up * 1.5f;
            // just outboard of the rail beside him, a little above head height: inboard is the galleon's deckhouse and
            // her yards and sails, and a camera back there ends up inside them — out here there's only air and sea
            // (outboard is the galleon's own −x — he stands at her port rail — not "toward the wreck", which by now lies astern)
            System.Func<Vector3> shoulder = () =>
            {
                Vector3 h = Head(hero);
                Vector3 outboard = ghost != null ? -ghost.right : Vector3.Cross(Vector3.up, (VoyageMap.ShipPos - h).normalized);
                Vector3 along = ghost != null ? ghost.forward : Vector3.forward;
                return h + outboard * 2.8f - along * 1.6f + Vector3.up * 0.9f;
            };
            System.Func<Vector3> past = () => Head(hero) + (VoyageMap.ShipPos + Vector3.up * 1.5f - Head(hero)).normalized * 1.2f - Vector3.up * 0.2f;   // him at the rail, the sea she went down in beyond
            if (s2 != null) StartCoroutine(cs.Say(survivor.DisplayName, "Where is this thing taking us?", 1f, 1.4f));
            yield return cs.Shot(shoulder, shoulder, past, past, 40f, 36f, 6f, 0f);
            // then the camera stays where the Kittiwake went down, and the galleon goes on into the fog until she's gone
            Vector3 stay = ghost != null ? ghost.TransformPoint(new Vector3(-10f, 13f, -74f)) : VoyageMap.GhostPos + new Vector3(-10f, 13f, -74f);
            DayNightLighting.StormViewDistance = 60f;   // (the clamp's top: she fades out over the next hundred metres)
            StartCoroutine(FogRolls(1f, 5f));
            System.Func<Vector3> at = () => ghost != null ? ghost.position + Vector3.up * 7f : VoyageMap.GhostPos;
            yield return cs.Shot(() => stay, () => stay + new Vector3(0f, 1.5f, 2f), at, at, 40f, 30f, 11f, 0.001f);
            yield return Cutscene.Wait(1f);
            yield return cs.Fade(Color.black, 1f, 2.4f);
        }

        bool fogged; float oldFog, oldView; Color oldColor;

        /// <summary>Stands at the rail looking at one spot of sea while the ship carries them on.</summary>
        IEnumerator KeepFacing(Transform t, Vector3 at)
        {
            while (t != null) { Face(t, at); yield return null; }
        }
        IEnumerator FogRolls(float to, float seconds)
        {
            float from = DayNightLighting.StormFog;
            for (float x = 0f; x < 1f; x += Time.deltaTime / seconds) { DayNightLighting.StormFog = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, x)); yield return null; }
            DayNightLighting.StormFog = to;
        }

        IEnumerator Away(Transform t, float seconds)
        {
            Vector3 from = t.position, to = from + new Vector3(24f, -0.4f, 130f);
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / seconds)
            {
                t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, x));
                t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.5f) * 1.5f, VoyageMap.ShipYaw + 10f * x, Mathf.Sin(Time.time * 0.4f) * 2f);
                yield return null;
            }
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            AudioDirector.AmbienceOverride = null;
            if (fogged) { DayNightLighting.StormFog = oldFog; DayNightLighting.StormViewDistance = oldView; DayNightLighting.StormColor = oldColor; }
            if (A != null) A.Finished();
            UI.StoryScreen.ShowChapterThreeEnd();
        }
    }

    // =====================================================================================================
    /// <summary>The minute is up and she's held — just. The captain calls it: she's going down, get across to the galleon.
    /// He won't come: she's his ship.</summary>
    public class AbandonCutscene : VoyageScene
    {
        public static void Play() => Launch<AbandonCutscene>("Abandon Ship");
        Vector3 svWait, svFace;
        bool svAcross;

        protected override IEnumerator Run()
        {
            yield return null;
            var survivor = A != null ? A.Survivor : null;
            bool svAlive = survivor != null && survivor.Alive && !survivor.Captain;
            // where everyone really is when the minute runs out
            var liveHero = Player.Hero.Current;
            Vector3 heroAt = liveHero != null ? liveHero.transform.position : Deck(VoyageMap.PlankFoot + new Vector3(2.6f, 3.2f, 0f));
            Vector3 svAt = svAlive ? survivor.transform.position : Vector3.zero;
            var pc = A != null && A.Plank != null ? A.Plank.GetComponent<PlankCrossing>() : null;
            Vector3 onKitt = pc != null ? pc.onKittiwake : Deck(VoyageMap.PlankFoot);
            Vector3 onGhost = pc != null ? pc.onGhost : GhostDeck(VoyageMap.GhostPlankFoot);
            HideLive(true);
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.5f));
            // the arms don't stop: they go on smashing at her all through it, and she shudders under every blow
            if (A != null && A.Kraken != null) { A.Kraken.Rampage = true; Kraken.Impacted += Shudder; }
            Vector3 capSpot = Deck(VoyageMap.Helm + new Vector3(1.4f, -0.8f, 0f));   // a step out beside his wheel, so we see his face
            var hero = HeroActor(heroAt);
            var cap = Sailor(Captain, capSpot, CaptainCloth);
            Player.HeldGear.Dress(cap.gameObject, CrewMember.Weapons[0], "");
            Face(hero, capSpot); Face(cap, heroAt);
            var glow = new GameObject("Helm Lantern").AddComponent<Light>();
            glow.transform.SetParent(actors, false);
            glow.transform.position = capSpot + cap.forward * 1.6f + Vector3.up * 2.2f;   // a lantern held up before him: lights his face
            glow.type = LightType.Point; glow.range = 8f; glow.intensity = 3.4f; glow.color = new Color(1f, 0.72f, 0.42f); glow.shadows = LightShadows.None;
            System.Func<Transform, float, float, Vector3> front = (t, dist, side) => Head(t) + t.forward * dist + t.right * side + Vector3.up * 0.25f;

            // 1 — the last of her crew still on his feet, still fighting: hacking at an arm across the deck
            Transform sv = null;
            if (svAlive)
            {
                sv = CrewActor(survivor, svAt);
                var arm = A != null && A.Kraken != null ? Kraken.NearestStuck(svAt, 14f) : null;
                Vector3 foe = arm != null && arm.Body != null ? arm.Body.transform.position : svAt + (VoyageMap.ShipPos - svAt).normalized * -3f;
                Face(sv, foe);
                var lamp = new GameObject("Survivor Light").AddComponent<Light>();
                lamp.transform.SetParent(sv, false); lamp.transform.localPosition = new Vector3(0.8f, 2.6f, 1.6f);
                lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 2f; lamp.color = new Color(0.75f, 0.85f, 1f); lamp.shadows = LightShadows.None;
                StartCoroutine(Hack(sv, 3.4f));
                Vector3 svHead = Head(sv);
                // from the side of the fight, a little above: him and the arm he's hacking at in one frame
                Vector3 line = foe - svAt; line.y = 0f; line = line.sqrMagnitude > 0.01f ? line.normalized : sv.forward;
                Vector3 perp = Vector3.Cross(Vector3.up, line);
                if (Vector3.Dot(perp, svAt - VoyageMap.ShipPos) < 0f) perp = -perp;   // from the open side, over the rail
                Vector3 focus = Vector3.Lerp(svHead, foe + Vector3.up * 0.8f, 0.35f);
                Vector3 cam = focus + perp * 7.5f - line * 2.0f + Vector3.up * 3.2f;
                cs.Shake(0.4f);
                yield return cs.Shot(() => cam, () => cam + perp * -0.8f, () => focus, () => focus, 46f, 42f, 1.4f, 0.004f);
                yield return cs.Say(survivor.DisplayName, "Back! Get back, damn you!", 1f, 0.9f);
            }

            // 2 — the captain at his wheel calls it, to all of them
            Vector3 capHead = Head(cap);
            // (the wheel stands right in front of him: the camera looks in from his side, a little ahead and above)
            float away = Vector3.Dot(cap.right, Deck(VoyageMap.Helm) - capSpot) > 0f ? -1f : 1f;   // the side away from the wheel
            System.Func<float, Vector3> capCam = d => capHead + cap.forward * d + cap.right * (d * 0.35f * away) + Vector3.up * 0.5f;   // in front of him
            yield return cs.Shot(() => capCam(4.6f), () => capCam(4.1f), () => capHead, () => capHead, 36f, 32f, 0.6f, 0.004f);
            yield return cs.Say(Captain, "Enough! She's broken her back — she's going down, and nothing we do will stop it now!", Pitch("npc_crew_captain"), 0.9f);
            yield return cs.Say(Captain, "Abandon ship! Over the plank to the galleon — both of you, NOW!", Pitch("npc_crew_captain"), 0.9f);
            if (sv != null)
            {
                Face(sv, capSpot);
                Vector3 svHead = Head(sv);
                yield return cs.Shot(() => front(sv, 4.6f, -1.4f), () => front(sv, 4.2f, -1.3f), () => svHead, () => svHead, 34f, 32f, 0.5f, 0.004f);
                yield return cs.Say(survivor.DisplayName, "Captain — come with us! You can't stay!", 1f, 0.8f);
            }
            yield return cs.Shot(() => capCam(3.8f), () => capCam(3.4f), () => capHead, () => capHead, 32f, 30f, 0.5f, 0.004f);
            yield return cs.Say(Captain, "No. She's my ship — twenty years I've sailed her, and I'll not leave her now. GO!", Pitch("npc_crew_captain"), 1.0f);

            // 3 — he runs for it: across her deck, up onto the plank, over to the galleon
            if (sv != null)
            {
                var path = new System.Collections.Generic.List<Vector3> { svAt };
                var nav = new UnityEngine.AI.NavMeshPath();
                if (UnityEngine.AI.NavMesh.CalculatePath(svAt, onKitt, UnityEngine.AI.NavMesh.AllAreas & ~(1 << VoyageAttack.PlankArea), nav) && nav.corners.Length > 1)
                    for (int i = 1; i < nav.corners.Length; i++) path.Add(nav.corners[i]);
                path.Add(onKitt);
                svFace = onKitt;
                Vector3 across = onGhost - onKitt; across.y = 0f;
                svWait = onGhost + across.normalized * 1.6f;
                bool done = false;
                StartCoroutine(RunAcross(sv, path, onKitt, onGhost, svWait, () => done = true));
                // the camera rides along beside him
                System.Func<Vector3> eye = () => Head(sv) + new Vector3(0f, 5.5f, 0f) - FlatDir(sv) * 6.5f + Vector3.Cross(Vector3.up, FlatDir(sv)) * 3.2f;
                System.Func<Vector3> look = () => Head(sv);
                StartCoroutine(SayAfter(0.6f, survivor.DisplayName, "Aye, Captain...!", 1f, 0.8f));
                float t0 = Time.time;
                while (!done && Time.time - t0 < 12f) { yield return cs.Shot(eye, eye, look, look, 40f, 40f, 0.25f, 0f); }
                // on the galleon's deck: he turns back for you
                Face(sv, heroAt);
                Vector3 h2 = Head(sv);
                yield return cs.Shot(() => front(sv, 4.4f, 1.2f), () => front(sv, 4.0f, 1.1f), () => h2, () => h2, 36f, 34f, 0.4f, 0.004f);
                yield return cs.Say(survivor.DisplayName, N("{name}! Across — now! She's going under!"), 1f, 0.9f);
                svAcross = true;
            }
            else
            {
                Face(hero, onKitt);
                yield return cs.Say(heroName, "...", HeroPitch, 0.5f);
            }
            yield return cs.Fade(Color.black, 1f, 0.4f);
        }

        static Vector3 FlatDir(Transform t) { Vector3 f = t.forward; f.y = 0f; return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward; }

        IEnumerator Hack(Transform t, float seconds)
        {
            for (float e = 0f; e < seconds && t != null; e += 0.75f)
            {
                Attack(t);
                AudioDirector.Play(SfxKind.Swing, 0.8f, Random.Range(0.95f, 1.1f), t.position);
                yield return Cutscene.Wait(0.3f);
                if (t != null) AudioDirector.Play(SfxKind.HitPhysical, 0.9f, Random.Range(0.7f, 0.85f), t.position + t.forward * 1.5f);   // steel into the arm
                yield return Cutscene.Wait(0.45f);
            }
        }

        IEnumerator RunAcross(Transform t, System.Collections.Generic.List<Vector3> path, Vector3 onKitt, Vector3 onGhost, Vector3 wait, System.Action done)
        {
            const float speed = 5.6f;
            for (int i = 1; i < path.Count && t != null; i++)
            {
                Vector3 a = t.position, b = path[i];
                float dur = Vector3.Distance(a, b) / speed;
                if (dur < 0.02f) continue;
                Face(t, b);
                for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / dur) { t.position = Vector3.Lerp(a, b, x); yield return null; }
            }
            if (t == null) { done(); yield break; }
            // a jump up onto the plank, and a sprint across it
            Vector3 mid = (onKitt + onGhost) * 0.5f + Vector3.up * 0.55f;
            yield return Arc(t, t.position, Vector3.Lerp(onKitt, mid, 0.25f), 0.7f, 0.35f);
            Vector3 p0 = t.position;
            float len = Vector3.Distance(p0, mid) + Vector3.Distance(mid, onGhost);
            float d2 = Mathf.Max(0.6f, len / speed);
            Face(t, onGhost);
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / d2)
            {
                Vector3 p = x < 0.5f ? Vector3.Lerp(p0, mid, x * 2f) : Vector3.Lerp(mid, onGhost, (x - 0.5f) * 2f);
                p.y += Mathf.Abs(Mathf.Sin(x * Mathf.PI * 6f)) * 0.08f;
                t.position = p;
                yield return null;
            }
            if (t != null) yield return Walk(t, onGhost, wait, 0.45f);
            done();
        }

        void Shudder() { if (cs != null) cs.Shake(0.45f); }

        protected override void Finish()
        {
            Kraken.Impacted -= Shudder;
            HideLive(false);
            if (A != null && A.Kraken != null) A.Kraken.Rampage = false;
            // the survivor waits on the galleon; the captain goes back to his wheel and stays there
            if (A != null && A.Survivor != null && !A.Survivor.Captain && (svAcross || A.Survivor.Alive))
            {
                if (svWait.sqrMagnitude < 0.01f)
                {
                    var pc = A.Plank != null ? A.Plank.GetComponent<PlankCrossing>() : null;
                    svWait = pc != null ? pc.onGhost : GhostDeck(VoyageMap.GhostPlankFoot);
                    svFace = pc != null ? pc.onKittiwake : Deck(VoyageMap.PlankFoot);
                }
                A.SurvivorCrossed(svWait, svFace);
            }
            if (V != null)
                foreach (var n in V.Crew)
                {
                    var cm = n != null ? n.GetComponent<CrewMember>() : null;
                    if (cm != null && cm.Captain && cm.Alive)
                    {
                        cm.Fight(false, 0f);
                        var ag = cm.GetComponent<UnityEngine.AI.NavMeshAgent>();
                        if (ag != null && ag.enabled) ag.Warp(Deck(VoyageMap.Helm));
                        n.GetComponent<Npc.NpcBrain>().BusyMessage = "\"She's my ship. Go!\"";
                    }
                }
            if (A != null) A.EscapeBegins();
        }
    }

    // =====================================================================================================
    /// <summary>Too late: twenty seconds and you never made the plank. The arms wrap her and drag her under — with you on her deck.</summary>
    public class DrownedCutscene : VoyageScene
    {
        public static void Play() => Launch<DrownedCutscene>("Taken Down With Her");

        protected override IEnumerator Run()
        {
            yield return null;
            var survivor = A != null ? A.Survivor : null;
            bool svThere = survivor != null && A.SurvivorAcross;
            var liveHero = Player.Hero.Current;
            Vector3 heroAt = liveHero != null ? liveHero.transform.position : Deck(new Vector3(0f, 0f, 0f));
            HideLive(true);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.SeaNight;
            StartCoroutine(cs.Fade(Color.black, 0f, 0.4f));
            var ship = V != null && V.Ship != null ? V.Ship.transform : null;
            if (A != null && A.Plank != null) A.Plank.gameObject.SetActive(false);
            var hero = HeroActor(heroAt);
            if (ship != null) Carry(hero, ship);
            Face(hero, VoyageMap.GhostPos);
            if (ship != null) { var cap = Sailor(Captain, Deck(VoyageMap.Helm), CaptainCloth); Carry(cap, ship); Face(cap, VoyageMap.ShipPos + Vector3.forward * 40f); }
            Transform sv = svThere ? CrewActor(survivor, GhostDeck(new Vector3(6.0f, 3.4f, 1.65f))) : null;
            if (sv != null) Face(sv, heroAt);
            // every arm comes down across her at once — and she goes, with you on her
            if (ship != null && A != null && A.Kraken != null) A.Kraken.Engulf(ship, 0.4f, 9f);
            if (ship != null) StartCoroutine(GoDown(ship, 9f, 1.0f));
            cs.Shake(0.9f);
            // close on you as the deck heaves and the arms close round
            System.Func<Vector3> eye = () => Head(hero) + new Vector3(0f, 4.2f, 0f) - FlatDir(hero) * 5.5f;
            System.Func<Vector3> look = () => Head(hero);
            yield return cs.Shot(eye, eye, look, look, 42f, 38f, 2.6f, 0.006f);
            if (sv != null)
            {
                Vector3 h2 = Head(sv);
                StartCoroutine(cs.Say(survivor.DisplayName, N("{name}! NO —!"), 1f, 1.0f));
                yield return cs.Shot(() => h2 + sv.forward * 4.2f + Vector3.up * 0.3f, () => h2 + sv.forward * 3.8f + Vector3.up * 0.3f, () => h2, () => h2, 36f, 34f, 1.8f, 0.004f);
            }
            // she goes: the arms wrap her and pull her down by the stern — and you with her
            Vector3 low = VoyageMap.ShipPos + new Vector3(-52f, 16f, -58f);   // well out, above the arms ringing her
            yield return cs.Shot(() => low, () => low + new Vector3(-4f, -2f, -4f), () => VoyageMap.ShipPos + Vector3.up * 3f, () => VoyageMap.ShipPos + Vector3.down * 3f, 44f, 40f, 5.5f, 0.002f);
            UIMessageEvent.Warn("The sea closes over the Kittiwake — and over you.");
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        static Vector3 FlatDir(Transform t) { Vector3 f = t.forward; f.y = 0f; return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward; }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            AudioDirector.AmbienceOverride = null;
            HideLive(false);
            if (A != null) A.DrownedEnds();
        }
    }
}
