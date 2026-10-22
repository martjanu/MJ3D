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
    }

    /// <summary>Shared bits: the ship's crew as actors, fishmen actors, hiding the live people.</summary>
    public abstract class VoyageScene : StoryScene
    {
        protected static VoyageManager V => VoyageManager.Current;
        protected static VoyageAttack A => VoyageAttack.Current;
        protected const string Captain = "Captain Maren Holt", Mate = "Edda Strand", Jory = "Jory";
        protected static readonly Color CaptainCloth = new Color(0.15f, 0.2f, 0.42f), MateCloth = new Color(0.2f, 0.32f, 0.22f), JoryCloth = new Color(0.55f, 0.16f, 0.12f);
        Player.Hero hidden;

        protected Transform Sailor(string name, Vector3 at, Color cloth) => Villager(name, at, cloth, 1f);
        protected Vector3 Deck(Vector3 blender) => V != null ? V.OnDeck(blender) : Vector3.zero;
        protected Vector3 GhostDeck(Vector3 blender) => A != null && A.Ghost != null ? A.Ghost.transform.TransformPoint(ShipRig.B(blender.x, blender.y, blender.z)) : Vector3.zero;

        protected void HideLive(bool hide)
        {
            if (hide)
            {
                foreach (var n in Npc.NpcBrain.All.ToArray()) if (n != null) n.gameObject.SetActive(false);
                hidden = Player.Hero.Current;
                if (hidden != null) hidden.gameObject.SetActive(false);
                if (A != null) A.ShowBoarders(false);
            }
            else
            {
                foreach (var n in Object.FindObjectsByType<Npc.NpcBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)) n.gameObject.SetActive(true);
                if (hidden != null) hidden.gameObject.SetActive(true);
                foreach (var h in Object.FindObjectsByType<Player.Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None)) h.gameObject.SetActive(true);
                if (A != null) A.ShowBoarders(true);
            }
        }

        /// <summary>A fishman as an actor (the frenzied look: blue, glowing eyes), optionally bigger.</summary>
        protected Transform FishActor(Vector3 at, float scale = 1f)
        {
            var def = V != null ? (V.deepFishman ?? V.fishman) : null;
            var root = new GameObject("Fishman").transform;
            root.SetParent(actors, false);
            root.position = at;
            root.localScale = Vector3.one * (def != null ? def.scale : 1f) * scale;
            if (def != null && def.visualPrefab != null)
            {
                var vis = Instantiate(def.visualPrefab, root);
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity;
                CharacterVisual.Tint(vis, new Color(def.visualTint.r * 0.5f, def.visualTint.g * 0.75f, def.visualTint.b * 1.45f));
                var anim = root.gameObject.AddComponent<Player.CharacterAnimator>();
                anim.Bind(vis.GetComponentInChildren<Animator>());
            }
            FishmanBrain.MoonEyes(root);
            return root;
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
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            // on the quarterdeck: the captain at the wheel, the mate, Jory, and you
            var cap = Sailor(Captain, Deck(VoyageMap.Helm), CaptainCloth);
            var mate = Sailor(Mate, Deck(new Vector3(2.4f, 35.0f, 3f)), MateCloth);
            var jory = Sailor(Jory, Deck(new Vector3(-2.6f, 34.4f, 3f)), JoryCloth);
            var hero = HeroActor(Deck(new Vector3(-0.4f, 34.0f, 3f)));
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
            if (ghost != null) StartCoroutine(Glide(ghost, VoyageMap.GhostFar, VoyageMap.GhostPos, 11f));
            Vector3 low = VoyageMap.ShipPos + new Vector3(30f, 1.5f, -46f);
            yield return cs.Shot(() => low, () => low + new Vector3(-6f, 0.5f, 10f), () => ghost != null ? ghost.position + Vector3.up * 8f : VoyageMap.GhostPos, () => ghost != null ? ghost.position + Vector3.up * 8f : VoyageMap.GhostPos, 40f, 34f, 6.5f, 0.002f);
            yield return cs.Say(Jory, "A ship — there's a ship in the fog! No lights — no, green lights...!", Pitch("npc_crew_jory"), 1.2f);
            yield return Cutscene.Wait(3.2f);
            // she grinds alongside
            cs.Shake(0.8f);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.35f, VoyageMap.GhostPos);
            if (ghost != null) ghost.SetPositionAndRotation(VoyageMap.GhostPos, Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f));
            Vector3 between = VoyageMap.ShipPos + new Vector3(-1f, 7.5f, -10f);   // from the Kittiwake's deck, across to her
            // her deck: fishmen, glowing; one heaves a plank across
            var f = new Transform[6];
            for (int i = 0; i < f.Length; i++) { f[i] = FishActor(GhostDeck(VoyageMap.GhostDeck[i])); Face(f[i], VoyageMap.ShipPos); }
            var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(plank.GetComponent<Collider>());
            plank.transform.SetParent(actors, false);
            Vector3 pa = Deck(VoyageMap.PlankFoot), pb = GhostDeck(VoyageMap.GhostPlankFoot);
            plank.transform.localScale = new Vector3(2f, 0.14f, Vector3.Distance(pa, pb) + 2.6f);
            plank.GetComponent<Renderer>().material.color = new Color(0.2f, 0.19f, 0.16f);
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
        }

        protected override void Finish()
        {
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
            var boss = FishActor(top, 1.55f);
            Face(boss, VoyageMap.ShipPos);
            var hero = HeroActor(Deck(new Vector3(1.5f, 6.5f, 0f)));
            var mate = Sailor(Mate, Deck(new Vector3(3.2f, 5.0f, 0f)), MateCloth);
            Face(hero, top); Face(mate, top);
            Vector3 up = top + Vector3.up * 2.2f;
            yield return cs.Shot(() => up + new Vector3(-9f, 3.2f, -4f), () => up + new Vector3(-8f, 2.8f, -3.2f), () => up, () => up, 38f, 32f, 3f, 0.004f);
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.6f, top);
            cs.Shake(0.5f);
            VFX.SpellVfx.Burst(up, 2.2f, new Color(0.45f, 0.85f, 1f));
            yield return cs.Say("The Moonbound", "HRRRAAAAH—!", 0.55f, 0.9f);
            yield return cs.Say(Mate, "What in the drowned hells is that—", Pitch("npc_crew_mate"), 0.9f);
            // the leap
            StartCoroutine(Arc(boss, top, landing, 9f, 1.4f));
            Vector3 side = VoyageMap.ShipPos + new Vector3(-14f, 10f, -14f);
            yield return cs.Shot(() => side, () => side + new Vector3(1f, 0f, 2f), () => boss.position + Vector3.up * 1.5f, () => landing + Vector3.up * 1.5f, 46f, 42f, 1.4f, 0f);
            cs.Shake(1f);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.3f, landing);
            VFX.SpellVfx.Burst(landing + Vector3.up * 0.3f, 3f, new Color(0.45f, 0.85f, 1f));
            if (A != null && A.Wreck != null) A.Wreck.Splinters(landing + Vector3.up * 0.3f, 10);
            yield return cs.Shot(() => landing + new Vector3(4.5f, 2.6f, -5f), () => landing + new Vector3(4.0f, 2.3f, -4.4f), () => Head(boss, 2.2f), () => Head(boss, 2.2f), 40f, 36f, 1.6f, 0.004f);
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
            var boss = FishActor(bossAt, 1.55f);
            var hero = HeroActor(bossAt + new Vector3(-3.5f, 0f, -2.5f));
            var mate = Sailor(Mate, bossAt + new Vector3(-5f, 0f, 1.2f), MateCloth);
            Face(boss, hero.position); Face(hero, boss.position); Face(mate, boss.position);
            Vector3 two = (Head(boss, 2f) + Head(hero)) * 0.5f;
            yield return cs.Shot(() => two + new Vector3(-3f, 1.6f, -6f), () => two + new Vector3(-2.6f, 1.4f, -5.4f), () => two, () => two, 40f, 37f, 1.6f, 0.004f);
            // BOOM from below — she heels over toward the galleon
            cs.Shake(1f);
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.3f, VoyageMap.ShipPos);
            var ship = V != null && V.Ship != null ? V.Ship.transform : null;
            if (ship != null) { shipRot = ship.rotation; tilted = true; StartCoroutine(Heel(ship, 13f, 0.7f)); }
            yield return cs.Say(Mate, "What — what hit us?!", Pitch("npc_crew_mate"), 0.6f);
            // he slides down the sloping deck, catches the rail, and goes over
            Vector3 rail = new Vector3(VoyageMap.ShipPos.x + 8.6f, bossAt.y + 0.2f, bossAt.z);
            Vector3 water = new Vector3(rail.x + 2.6f, VoyageMap.SeaLevel - 0.5f, rail.z);
            StartCoroutine(SlideOver(boss, bossAt, rail, water));
            Vector3 cam = rail + new Vector3(-9f, 5f, -9f);
            yield return cs.Shot(() => cam, () => cam + new Vector3(1f, -0.5f, 1f), () => rail, () => water, 42f, 40f, 2.4f, 0.002f);
            // a moment of nothing — then an arm comes up out of the black water and takes him
            yield return Cutscene.Wait(0.8f);
            var arm = Tentacle.Make(actors, water + new Vector3(1.5f, 0f, 1f), -90f, 10f);
            arm.curl = 2.3f; arm.rise = 0f;
            StartCoroutine(Grab(arm, boss));
            Vector3 cam2 = water + new Vector3(-8f, 6f, -10f);
            yield return cs.Shot(() => cam2, () => cam2 + new Vector3(0f, 1f, -2f), () => water + Vector3.up * 3f, () => water + Vector3.up * 1f, 44f, 40f, 3.4f, 0.002f);
            yield return cs.Say(Mate, "...Gods. Gods, what was that?", Pitch("npc_crew_mate"), 1.1f);
            // they come up all round her
            if (ship != null) StartCoroutine(Heel(ship, 0f, 1.2f));
            if (A != null) A.PrepareKraken();
            Vector3 high = VoyageMap.ShipPos + new Vector3(-30f, 22f, -36f);
            yield return cs.Shot(() => high, () => high + new Vector3(-6f, 6f, -8f), () => VoyageMap.ShipPos + Vector3.up * 4f, () => VoyageMap.ShipPos + Vector3.up * 2f, 46f, 52f, 5f, 0.002f);
            yield return cs.Say(Captain, "KRAKEN! Hold on to something — HOLD ON!", Pitch("npc_crew_captain"), 1.2f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        IEnumerator Heel(Transform ship, float roll, float seconds)
        {
            Quaternion from = ship.rotation, to = Quaternion.Euler(0f, VoyageMap.ShipYaw, -roll);
            for (float x = 0f; x < 1f && ship != null; x += Time.deltaTime / seconds) { ship.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, x)); yield return null; }
            if (ship != null) ship.rotation = to;
        }

        IEnumerator SlideOver(Transform boss, Vector3 a, Vector3 rail, Vector3 water)
        {
            for (float x = 0f; x < 1f && boss != null; x += Time.deltaTime / 1.1f)
            {
                boss.position = Vector3.Lerp(a, rail, x * x);
                boss.rotation = Quaternion.Euler(0f, -90f, Mathf.Lerp(0f, 25f, x));
                yield return null;
            }
            for (float x = 0f; x < 1f && boss != null; x += Time.deltaTime / 0.9f)
            {
                boss.position = Vector3.Lerp(rail, water, x) + Vector3.up * Mathf.Sin(x * Mathf.PI) * 1.2f;
                boss.rotation = Quaternion.Euler(Mathf.Lerp(0f, 120f, x), -90f, 25f);
                yield return null;
            }
            VFX.SpellVfx.Burst(new Vector3(water.x, VoyageMap.SeaLevel + 0.2f, water.z), 2f, new Color(0.8f, 0.9f, 0.95f));
        }

        IEnumerator Grab(Tentacle arm, Transform boss)
        {
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.7f) { arm.rise = Mathf.Lerp(0f, 0.9f, x); yield return null; }
            arm.curl = 3.4f;
            yield return Cutscene.Wait(0.4f);
            Vector3 start = boss != null ? boss.position : Vector3.zero;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.4f)
            {
                arm.rise = Mathf.Lerp(0.9f, 0f, x);
                if (boss != null) boss.position = Vector3.Lerp(start, start + Vector3.down * 6f, x * x);
                yield return null;
            }
            if (boss != null) boss.gameObject.SetActive(false);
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
            if (sinking != null) StartCoroutine(GoDown(sinking, 12f));
            if (A != null && A.Kraken != null) A.Kraken.Calm(true);
            Transform s2 = null;
            if (survivor != null && survivor.Alive)
            {
                s2 = Sailor(survivor.DisplayName, Deck(VoyageMap.PlankFoot), survivor.index == 1 ? MateCloth : new Color(0.4f, 0.3f, 0.2f));
                StartCoroutine(Walk(s2, Deck(VoyageMap.PlankFoot), rail + new Vector3(0f, 0f, -1.4f), 2.2f));
            }
            Vector3 over = Head(hero) + new Vector3(1.2f, 0.4f, -2.6f);
            yield return cs.Shot(() => over, () => over + new Vector3(0.3f, 0f, -0.4f), () => VoyageMap.ShipPos + Vector3.up * 3f, () => VoyageMap.ShipPos + Vector3.up * 3f, 46f, 42f, 2.4f, 0.003f);
            // she goes: the arms wrap her and pull her down by the stern
            Vector3 low = VoyageMap.ShipPos + new Vector3(-30f, 4f, -34f);
            yield return cs.Shot(() => low, () => low + new Vector3(-6f, 3f, -6f), () => VoyageMap.ShipPos + Vector3.up * 6f, () => VoyageMap.ShipPos + Vector3.down * 2f, 44f, 40f, 7f, 0.002f);
            if (s2 != null) yield return cs.Say(survivor.DisplayName, "She's gone. The Kittiwake... all of them.", 1f, 1.4f);
            yield return cs.Say(heroName, "...", HeroPitch, 0.8f);
            // and the galleon slips back into the fog — with you aboard
            var ghost = A != null && A.Ghost != null ? A.Ghost.transform : null;
            if (ghost != null) { hero.SetParent(ghost, true); if (s2 != null) s2.SetParent(ghost, true); StartCoroutine(Away(ghost, 16f)); }
            Vector3 far = VoyageMap.GhostPos + new Vector3(-10f, 6f, -50f);
            yield return cs.Shot(() => far, () => far + new Vector3(0f, 2f, -10f), () => ghost != null ? ghost.position + Vector3.up * 6f : VoyageMap.GhostPos, () => ghost != null ? ghost.position + Vector3.up * 6f : VoyageMap.GhostPos, 40f, 34f, 8f, 0.002f);
            if (s2 != null) yield return cs.Say(survivor.DisplayName, "Where is this thing taking us?", 1f, 1.4f);
            yield return Cutscene.Wait(1.5f);
            yield return cs.Fade(Color.black, 1f, 2.4f);
        }

        IEnumerator GoDown(Transform ship, float seconds)
        {
            Vector3 p0 = ship.position;
            for (float x = 0f; x < 1f && ship != null; x += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, x);
                ship.position = p0 + Vector3.down * (22f * k);
                ship.rotation = Quaternion.Euler(-24f * k, VoyageMap.ShipYaw, 20f * k);
                if (Random.value < 0.08f) VFX.SpellVfx.Burst(new Vector3(p0.x + Random.Range(-8f, 8f), VoyageMap.SeaLevel + 0.2f, p0.z + Random.Range(-30f, 30f)), 1.6f, new Color(0.8f, 0.9f, 0.95f));
                yield return null;
            }
        }

        IEnumerator Away(Transform t, float seconds)
        {
            Vector3 from = t.position, to = from + new Vector3(30f, -0.4f, 120f);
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
            if (A != null) A.Finished();
            UI.StoryScreen.ShowChapterThreeEnd();
        }
    }
}
