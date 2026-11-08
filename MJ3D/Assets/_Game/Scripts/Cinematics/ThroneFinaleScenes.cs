using System.Collections;
using Ashvale.Audio;
using Ashvale.Throne;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Where the finale's scenes stand: in the Throne Hall, round where she fought.</summary>
    static class FinaleSpots
    {
        public static Vector3 Her
        {
            get
            {
                var h = ShadowHost.Current;
                if (h != null && h.Morwen != null) return h.Morwen.transform.position;
                return h != null ? h.MorwenPosition : (KeepManager.Current != null && KeepManager.Current.vaneAt != null ? KeepManager.Current.vaneAt.position - Vector3.forward * 6f : new Vector3(1100f, 0f, 30f));
            }
        }
        /// <summary>The hall's long axis (the throne's way, north).</summary>
        public static Vector3 North
        {
            get
            {
                var k = KeepManager.Current;
                if (k != null && k.vaneAt != null && k.sanctumDoor != null) { var d = k.sanctumDoor.position - k.vaneAt.position; d.y = 0f; if (d.sqrMagnitude > 0.1f) return d.normalized; }
                return Vector3.forward;
            }
        }
    }

    /// <summary>The last pillar down: she takes the Ember of Night at her throat, and becomes somewhat monstrous (design
    /// phase 2): black fire pours out of the amulet, she grows, the robe burns black, violet crystal through her hands.</summary>
    public class EmberOfNightScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<EmberOfNightScene>("The Ember of Night"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 c = FinaleSpots.Her, n = FinaleSpots.North, right = Vector3.Cross(Vector3.up, n);
            var her = Actor(ThroneLooks.Morwen, "Morwen Aldane", c, Color.white, 1.04f);
            var hero = HeroActor(c - n * 7f);
            var ezra = Ezra(c - n * 7.5f - right * 2.2f);
            var nyx = Nyx(c - n * 7.2f + right * 2.2f);
            Face(her, hero.position); foreach (var a in new[] { hero, ezra, nyx }) Face(a, c);
            var ember = ThroneProps.Wear(her, ThroneProps.Ember);
            yield return null;
            StartCoroutine(cs.Shot(() => c - n * 3.2f + Up(1.7f) + right * 1.4f, () => c - n * 2.8f + Up(1.7f) + right * 1.1f, () => c + Up(1.6f), () => c + Up(1.6f), 32f, 28f, 8f, 0.001f));
            yield return cs.Say("Morwen Aldane", "Ten of them. You broke ten of them.", 0.9f, 0.4f);
            yield return cs.Say("Morwen Aldane", "I hoped never to wear this. It doesn't let go once it has you.", 0.9f, 0.4f);
            // the amulet wakes
            AudioDirector.Play(SfxKind.FireRoar, 1f, 0.6f, c);
            AudioDirector.Play(SfxKind.Rumble, 0.9f, 0.7f, c);
            ShadowForm.Burst(c + Up(1.4f), 2.4f);
            var flames = ShadowForm.BlackFlames(her, Vector3.up * 0.2f, 0.6f, 1.6f, 70f);
            cs.Shake(0.4f);
            StartCoroutine(cs.Shot(() => c - n * 8f + Up(3f) + right * 3f, () => c - n * 7f + Up(3.6f) + right * 2.4f, () => c + Up(2.2f), () => c + Up(2.8f), 44f, 40f, 6f, 0.001f));
            // she grows; the plain woman goes, the monstrous form stays (its own model when approved)
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime) { her.localScale = Vector3.one * Mathf.Lerp(1.04f, 1.38f, t / 1.6f); yield return null; }
            var mon = Resources.Load<GameObject>("Visuals/" + ThroneLooks.MorwenMonstrous);
            if (mon != null && ThroneLooks.MorwenMonstrous != ThroneLooks.Morwen)
            {
                foreach (Transform ch in her) if (ch.GetComponentInChildren<Animator>() != null) { ch.gameObject.SetActive(false); break; }
                var v = Instantiate(mon, her); v.transform.localPosition = Vector3.zero; Player.KayKitRig.Ensure(v);
            }
            ThroneProps.CrystalSpike(c + right * 1.2f, 2f); ThroneProps.CrystalSpike(c - right * 1.2f, 2f);
            yield return Cutscene.Wait(0.8f);
            yield return cs.Say("Ezra", "...That's new.", EzraPitch, 0.3f);
            yield return cs.Say("Nyx", "Everything about her is new. Spread out.", NyxPitch, 0.6f);
            yield return cs.Fade(Color.black, 1f, 0.4f);
            yield return cs.Fade(Color.black, 0f, 0.3f);
        }
    }

    /// <summary>
    /// "The Opening" (the user's revision): Nyx's shadow strike draws her; she hurts her, the ruler counters at once and
    /// catches only the eye — Nyx jumps back, one eye lost. Ezra jumps her from behind and holds her arms with all his
    /// strength while the black flames burn him. Gravesong, the sword with a will of its own that she never tamed, lies at
    /// her feet; it accepts the hero. The mash (<see cref="GravesongMash"/>): the blade through the Ember of Night and
    /// through her, and all her magic is cancelled. Then her hand on his head: her past, the crown, Ezra.
    /// </summary>
    public class TheOpeningScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheOpeningScene>("The Opening"); s.then = next; }

        GravesongMash mash;
        bool chained;

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 c = FinaleSpots.Her, n = FinaleSpots.North, right = Vector3.Cross(Vector3.up, n);
            var her = Actor(ThroneLooks.MorwenMonstrous, "Morwen Aldane", c, Color.white, ThroneLooks.MorwenMonstrous == ThroneLooks.Morwen ? 1.38f : 1f);
            ShadowForm.BlackFlames(her, Vector3.up * 0.2f, 0.6f, 1.4f, 50f);
            ThroneProps.Wear(her, ThroneProps.Ember);
            var hero = HeroActor(c - n * 6f);
            var ezra = Ezra(c - n * 5f - right * 4f);
            var nyx = Nyx(c - n * 4f + right * 4f);
            Face(her, hero.position); foreach (var a in new[] { hero, ezra, nyx }) Face(a, c);
            yield return null;
            // 1 — the shadow strike
            StartCoroutine(cs.Shot(() => c - n * 7f + Up(2.6f) + right * 5f, () => c - n * 6f + Up(2.4f) + right * 4.2f, () => c + Up(1.6f), () => c + Up(1.6f), 42f, 38f, 6f, 0.002f));
            yield return cs.Say("Nyx", "Hey. Over here.", NyxPitch, 0.1f);
            VFX.SpellVfx.Burst(nyx.position + Up(1f), 1.2f, new Color(0.08f, 0.08f, 0.1f));
            AudioDirector.Play(SfxKind.Whisper, 0.7f, 1.5f, nyx.position);
            nyx.position = c + n * 1.2f + right * 0.8f; Face(nyx, c);
            var na = Anim(nyx); if (na != null) na.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.HitCrit, 1f, 1.2f, c);
            VFX.SpellVfx.Impact(c + Up(1.6f), Combat.DamageType.Necrotic, 1f, new Color(0.4f, 0.9f, 0.4f));
            yield return Cutscene.Wait(0.3f);
            Face(her, nyx.position);
            AudioDirector.Play(SfxKind.Wail, 0.6f, 0.7f, c);
            // 2 — the counter: the eye
            StartCoroutine(cs.Shot(() => nyx.position - n * 2f + Up(1.7f) + right * 1.6f, () => nyx.position - n * 1.7f + Up(1.7f) + right * 1.3f, () => nyx.position + Up(1.6f), () => nyx.position + Up(1.6f), 30f, 28f, 4f, 0.001f));
            var ha = Anim(her); if (ha != null) ha.SetTrigger("Attack");
            yield return Cutscene.Wait(0.25f);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.8f, nyx.position);
            AudioDirector.Play(SfxKind.HurtHero, 0.9f, 1.4f, nyx.position);
            cs.Shake(0.25f);
            yield return Walk(nyx, nyx.position, nyx.position + right * 2.4f + n * 0.4f, 0.3f);   // she jumps back
            ThroneStory.Mark(ThroneStory.EyeLost);
            var scarred = Nyx(nyx.position, true); scarred.rotation = nyx.rotation; nyx.gameObject.SetActive(false); nyx = scarred;
            Player.AnimCue.Fire(nyx, Player.CutsceneMoves.HandOverEye, "Interact");   // her hand over the lost eye
            yield return Cutscene.Wait(0.6f);
            // 3 — Ezra, from behind
            StartCoroutine(cs.Shot(() => c - n * 5f + Up(2.2f) - right * 3f, () => c - n * 4f + Up(2f) - right * 2.4f, () => c + Up(1.6f), () => c + Up(1.6f), 40f, 36f, 8f, 0.002f));
            yield return Walk(ezra, ezra.position, c - Vector3.Cross(Vector3.up, her.forward) * 0f - her.forward * 0.8f, 0.45f);
            Face(ezra, c);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.6f, c);
            Player.AnimCue.Fire(ezra, Player.CutsceneMoves.HoldBehind, "Interact");   // his arms locked round her from behind
            yield return cs.Say("Ezra", "Got you. GOT you.", EzraPitch, 0.2f);
            // 4 — the black flames on him
            var burn = ShadowForm.BlackFlames(ezra, Vector3.up * 0.4f, 0.5f, 1.4f, 80f);
            AudioDirector.Play(SfxKind.FireRoar, 1f, 0.8f, c);
            AudioDirector.Play(SfxKind.HurtHero, 0.8f, 0.6f, c);
            cs.Shake(0.3f);
            yield return cs.Say("Ezra", "NOW! Whatever you've got — NOW!", EzraPitch, 0.2f);
            // 5 — the sword at her feet; it wants him
            Vector3 swordAt = c - n * 2.6f + right * 0.6f;
            var sword = Resources.Load<GameObject>("HeldWeapons/" + ThroneStory.Gravesong);
            Transform blade = null;
            if (sword != null) { blade = Instantiate(sword, swordAt + Up(0.15f), Quaternion.Euler(90f, 30f, 0f), actors).transform; }
            AudioDirector.Play(SfxKind.Place, 0.7f, 0.6f, swordAt);
            var hum = new GameObject("Gravesong Hum").AddComponent<Light>();
            hum.transform.SetParent(actors, false); hum.transform.position = swordAt + Up(0.4f);
            hum.type = LightType.Point; hum.range = 4f; hum.intensity = 2.5f; hum.color = new Color(0.55f, 0.75f, 1f); hum.shadows = LightShadows.None;
            StartCoroutine(cs.Shot(() => swordAt - n * 2f + Up(1.2f) + right * 1f, () => swordAt - n * 1.6f + Up(1f) + right * 0.8f, () => swordAt, () => swordAt + Up(0.2f), 32f, 28f, 5f, 0.001f));
            AudioDirector.Play(SfxKind.Whisper, 0.9f, 0.5f, swordAt);
            yield return cs.Say("", "Gravesong. She never tamed it. It hums in your hand like it has been waiting.", 1f, 0.6f);
            yield return Walk(hero, hero.position, swordAt - n * 0.6f, 0.6f);
            if (blade != null) blade.gameObject.SetActive(false);
            Player.HeldGear.Dress(hero.GetChild(0).gameObject, ThroneStory.Gravesong, null);
            Face(hero, c);
            // 6 — the mash: the blade into the amulet
            StartCoroutine(Walk(hero, hero.position, c - n * 1.1f, 0.5f));
            StartCoroutine(cs.Shot(() => c - n * 3.4f + Up(1.8f) + right * 1.8f, () => c - n * 2.6f + Up(1.7f) + right * 1.3f, () => c + Up(1.4f), () => c + Up(1.4f), 34f, 30f, 12f, 0.001f));
            mash = GravesongMash.Show();
            float pushBack = 0f, autoClick = 0f;
            while (!mash.Done)
            {
                // the gallery clicks for you, so the scene (and "Play all") runs through (2026-11-04)
                if (CutsceneGallery.Active && (autoClick += Time.unscaledDeltaTime) >= 0.14f) { autoClick = 0f; mash.Logic.Click(); AudioDirector.Play(SfxKind.HitPhysical, 0.5f, 0.6f + mash.Logic.Progress * 0.5f); }
                // she pushes back: the camera breathes with it
                pushBack = Mathf.Lerp(pushBack, mash.Logic.Progress, 0.2f);
                var ha2 = Anim(hero); if (ha2 != null && Random.value < 0.02f) ha2.SetTrigger("Attack");
                yield return null;
            }
            // 7 — through the Ember of Night: every spell of hers goes out
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.5f, c);
            AudioDirector.Play(SfxKind.Collapse, 0.8f, 1.8f, c);   // the amulet shattering
            ShadowForm.Burst(c + Up(1.4f), 3f);
            VFX.SpellVfx.Burst(c + Up(1.4f), 4f, new Color(0.9f, 0.85f, 1f));
            cs.Shake(0.6f);
            foreach (var ps in her.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (burn != null) foreach (var ps in burn.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            ThroneStory.Mark(ThroneStory.LastMove);
            yield return Cutscene.Wait(1.2f);
            // 8 — pierced, she lifts her hand to his head
            StartCoroutine(cs.Shot(() => c - n * 1.6f + Up(1.8f) + right * 0.9f, () => c - n * 1.3f + Up(1.75f) + right * 0.7f, () => c + Up(1.7f), () => c + Up(1.7f), 26f, 24f, 6f, 0.001f));
            for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) { her.localScale = Vector3.Lerp(her.localScale, Vector3.one * 1.04f, 0.05f); yield return null; }
            yield return cs.Say("Morwen Aldane", "...So it chose you.", 0.86f, 0.6f);
            AudioDirector.Play(SfxKind.Whisper, 0.8f, 0.4f, c);
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 1f, 1.6f);
        }

        protected override void Finish()
        {
            if (mash != null) { mash.Finish(); Destroy(mash.gameObject); mash = null; }
            if (!CutsceneGallery.Active) { ThroneStory.Mark(ThroneStory.EyeLost); ThroneStory.Mark(ThroneStory.LastMove); }
            // her past, her death and the crown, then Ezra (in order, each its own gallery scene)
            var t = then; then = null;
            if (CutsceneGallery.Active || chained) return;
            chained = true;
            MorwenPastScene.Play(() => CrownScene.Play(() => EzraScene.Play(t)));
        }
    }

    /// <summary>
    /// Her past (the design: "a historical scene about her", played out in 3D; the tone: her intentions were good, but she
    /// took the wrong paths). The sets stand off to one side of the Keep: the half-ruined palace of the House of Aldane, a
    /// village losing its winter bread, the old crypts, the violet mine, and this same Throne Hall the night of the coup.
    /// Her voice over all of it.
    /// </summary>
    public class MorwenPastScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<MorwenPastScene>("Morwen"); s.then = next; }

        const float Hp = 0.9f;

        Transform Girl(Vector3 at) => Actor(ThroneLooks.Of("V5_c12_morwen_girl", ThroneLooks.Morwen), "Morwen (a girl)", at, Color.white, 0.72f);   // a child: smaller
        Transform Young(Vector3 at) => Actor(ThroneLooks.Of("V5_c12_morwen_young", ThroneLooks.Morwen), "Morwen (young)", at, Color.white);
        Transform Forty(Vector3 at) => Actor(ThroneLooks.Of("V5_c12_morwen_forty", ThroneLooks.Morwen), "Morwen", at, Color.white);

        protected override IEnumerator Run()
        {
            cs.SetVeil(new Color(0.55f, 0.35f, 0.9f), 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.MorwenPast;
            ambientWas = RenderSettings.ambientLight; ambientModeWas = RenderSettings.ambientMode; touched = true;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.36f, 0.5f);   // a memory: soft, violet-grey, whatever hour it is
            var k = K;
            Vector3 palace = At(k != null ? k.historyPalace : null, new Vector3(2000f, 0f, 0f));
            Vector3 village = At(k != null ? k.historyVillage : null, palace + new Vector3(0f, 0f, 120f));
            Vector3 crypt = At(k != null ? k.historyCrypt : null, palace + new Vector3(200f, 0f, 0f));
            Vector3 mine = At(k != null ? k.historyMine : null, palace + new Vector3(400f, 0f, 0f));
            Vector3 hall = At(k != null ? k.vaneAt : null, new Vector3(1100f, 0f, 40f));

            // 1 — the palace
            var girl = Girl(palace);
            Face(girl, palace + Vector3.forward * 10f);
            StartCoroutine(Walk(girl, palace - Vector3.forward * 3f, palace + Vector3.forward * 4f, 9f));
            StartCoroutine(cs.Shot(() => palace + new Vector3(2.5f, 5f, -11f), () => palace + new Vector3(1.5f, 4f, -7f), () => girl.position + Up(1f), () => girl.position + Up(1f), 44f, 40f, 9f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.6f);
            yield return cs.Say("Morwen Aldane", "I was born in what was left of a palace. The House of Aldane had been kings, once. By my time we were a name the tax-rolls spelled wrong.", Hp, 0.8f);
            yield return cs.Say("Morwen Aldane", "My mother kept one thing from those days. A crown nobody was allowed to wear.", Hp, 0.6f);
            yield return Fade();
            // 2 — the village
            girl.position = village - Vector3.right * 6f; Face(girl, village);
            var taxman = Actor("V5_official", "Tax Collector", village + Vector3.forward * 1.2f, Color.white);
            var farmer = Actor("V5_commoner_m", "Farmer", village - Vector3.forward * 1f, Color.white);
            var child = Actor("V5_commoner_f", "Child", village - Vector3.forward * 1.8f + Vector3.right * 1f, Color.white, 0.7f);   // a child: smaller, as Morwen the girl is
            Face(taxman, farmer.position); Face(farmer, taxman.position); Face(child, farmer.position);
            StartCoroutine(cs.Shot(() => village + new Vector3(-8f, 2.6f, -5f), () => village + new Vector3(-7f, 2.4f, -4f), () => village + Up(1f), () => village + Up(1f), 42f, 38f, 9f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.0f);
            var ta = Anim(taxman); if (ta != null) ta.SetTrigger("Interact");
            AudioDirector.Play(SfxKind.Place, 0.6f, 0.8f, village);
            yield return cs.Say("Morwen Aldane", "Every autumn the old council's men came for a village's winter bread. Every spring there were fewer children to count.", Hp, 0.8f);
            yield return Fade();
            // 3 — the carvings: what one land could be
            var young = Young(palace + Vector3.right * 4f);
            girl.gameObject.SetActive(false); taxman.gameObject.SetActive(false); farmer.gameObject.SetActive(false); child.gameObject.SetActive(false);
            Face(young, palace + Vector3.right * 8f);
            StartCoroutine(cs.Shot(() => young.position + new Vector3(-2.4f, 1.8f, -2f), () => young.position + new Vector3(-2f, 1.7f, -1.6f), () => young.position + Vector3.right * 3f + Up(1.6f), () => young.position + Vector3.right * 3f + Up(1.6f), 38f, 34f, 9f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.0f);
            yield return cs.Say("Morwen Aldane", "I learned the old carvings. One land, one law, nobody hungry. My people had done it once. I meant to do it again.", Hp, 0.8f);
            yield return Fade();
            // 4 — the crypts: borrowed bones
            young.position = crypt; Face(young, crypt + Vector3.forward * 5f);
            var bones = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 4; i++) { var b = Actor(i % 2 == 0 ? "V5_skeleton_warrior" : "V5_skeleton_archer", "Old Bones", crypt + Vector3.forward * 4f + Vector3.right * (-3f + i * 2f), Color.white); Face(b, young.position); bones.Add(b); }
            StartCoroutine(cs.Shot(() => crypt + new Vector3(4f, 2.2f, -3f), () => crypt + new Vector3(3.4f, 2f, -2.4f), () => crypt + Vector3.forward * 3f + Up(1f), () => crypt + Vector3.forward * 3f + Up(1f), 42f, 38f, 9f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.0f);
            VFX.SpellVfx.CastCharge(young, Combat.DamageType.Necrotic, 1.2f);
            AudioDirector.Play(SfxKind.Whisper, 0.7f, 0.6f, crypt);
            yield return cs.Say("Morwen Aldane", "I had no army, so I borrowed one from the crypts. Old bones, weak magic.", Hp, 0.3f);
            int bi = 0; foreach (var b in bones) { Player.AnimCue.Fire(b, Player.CutsceneMoves.Death(bi++ + 2), "Die"); AudioDirector.Play(SfxKind.Collapse, 0.3f, 1.8f, b.position); yield return Cutscene.Wait(0.25f); }
            yield return cs.Say("Morwen Aldane", "They fell apart in the first rain.", Hp, 0.6f);
            yield return Fade();
            // 5 — the crystals
            foreach (var b in bones) b.gameObject.SetActive(false);
            young.position = mine; Face(young, mine + Vector3.forward * 3f);
            StartCoroutine(cs.Shot(() => mine + new Vector3(-3f, 1.8f, -2.6f), () => mine + new Vector3(-2.4f, 1.7f, -2f), () => mine + Vector3.forward * 2.4f + Up(1.2f), () => mine + Vector3.forward * 2.4f + Up(1.4f), 40f, 34f, 10f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.0f);
            var ya = Anim(young); if (ya != null) ya.SetTrigger("Interact");
            yield return cs.Say("Morwen Aldane", "Then the crystals. Under the mountain, light that had been waiting a thousand years.", Hp, 0.3f);
            for (int i = 0; i < 3; i++) { Vector3 p = mine + Vector3.forward * (3f + i) + Vector3.right * (i - 1) * 2f; ShadowForm.Burst(p, 1.6f); AudioDirector.Play(SfxKind.FireRoar, 0.4f, 0.7f, p); yield return Cutscene.Wait(0.4f); }
            yield return cs.Say("Morwen Aldane", "With them, the dead didn't crumble any more. They became something else. Shadows.", Hp, 0.7f);
            yield return Fade();
            // 6 — the coup, in this same hall
            young.gameObject.SetActive(false);
            var her40 = Forty(hall - Vector3.forward * 4f);
            var vane = Actor(ThroneLooks.Vane, "Aurelian Vane", hall - Vector3.forward * 2f + Vector3.right * 1.6f, Color.white);
            var council = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 4; i++) { var c = Actor(i % 2 == 0 ? "V5_council" : (i == 1 ? "V5_noble_m" : "V5_noble_f"), "The Old Council", hall - Vector3.forward * (9f + i) + Vector3.right * (-3f + i * 2f), Color.white); Face(c, her40.position); council.Add(c); }
            Face(her40, council[0].position);
            StartCoroutine(cs.Shot(() => hall - Vector3.forward * 16f + Up(6f) + Vector3.right * 6f, () => hall - Vector3.forward * 14f + Up(5f) + Vector3.right * 4f, () => hall - Vector3.forward * 6f + Up(1.4f), () => hall - Vector3.forward * 5f + Up(1.4f), 46f, 42f, 10f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.0f);
            int ci = 0; foreach (var c in council) { ShadowForm.Burst(c.position + Up(0.8f), 1.4f); Player.AnimCue.Fire(c, Player.CutsceneMoves.Death(ci++), "Die"); AudioDirector.Play(SfxKind.Wail, 0.35f, 0.8f, c.position); yield return Cutscene.Wait(0.3f); }
            yield return cs.Say("Morwen Aldane", "The old council ended in this hall, in one night. I put a pleasant man on the throne to smile for the coins, and I kept my hand on every mind I needed.", Hp, 0.8f);
            yield return Fade();
            // 7 — the wrong paths
            foreach (var c in council) c.gameObject.SetActive(false);
            vane.gameObject.SetActive(false);
            StartCoroutine(cs.Shot(() => hall + Up(14f) - Vector3.forward * 4f, () => hall + Up(12f) - Vector3.forward * 2f, () => hall, () => hall, 50f, 46f, 9f, 0.001f));
            yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 0f, 1.0f);
            yield return cs.Say("Morwen Aldane", "The Pit. The bounties. Ashvale. Every one of them a step toward the land I wanted.", Hp, 0.5f);
            yield return cs.Say("Morwen Aldane", "Somewhere I stopped seeing the people for the land.", Hp, 0.8f);
            yield return cs.Say("Morwen Aldane", "I wanted no one hungry. No one afraid. I made them hungry and afraid to get there.", Hp * 0.97f, 0.6f);
            yield return cs.Say("Morwen Aldane", "...Do better than I did.", Hp * 0.95f, 1.2f);
            ThroneStory.Mark(ThroneStory.HistorySeen);
            yield return cs.Fade(Color.white, 1f, 1.4f);
            AudioDirector.MusicOverride = MusicKind.None;
        }

        IEnumerator Fade() { yield return cs.Fade(new Color(0.55f, 0.35f, 0.9f), 1f, 0.9f); }

        Color ambientWas; UnityEngine.Rendering.AmbientMode ambientModeWas; bool touched;

        protected override void Finish()
        {
            if (touched) { RenderSettings.ambientLight = ambientWas; RenderSettings.ambientMode = ambientModeWas; touched = false; }
            if (!CutsceneGallery.Active) ThroneStory.Mark(ThroneStory.HistorySeen);
            if (AudioDirector.MusicOverride == MusicKind.MorwenPast) AudioDirector.MusicOverride = MusicKind.None;
            base.Finish();
        }
    }

    /// <summary>Back in the hall: she falls and dies. The crown she never wore rolls out of her robe; the hero picks it up
    /// and puts it on (design: "Okay. It's time for us to do all this: to change this life, our land"). Ezra smiles at it.</summary>
    public class CrownScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<CrownScene>("The Crown"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.white, 1f);
            cs.Letterbox(true);
            Vector3 c = FinaleSpots.Her, n = FinaleSpots.North, right = Vector3.Cross(Vector3.up, n);
            var her = Actor(ThroneLooks.Morwen, "Morwen Aldane", c, Color.white, 1.04f);
            var hero = HeroActor(c - n * 1.2f);
            Player.HeldGear.Dress(hero.GetChild(0).gameObject, ThroneStory.Gravesong, null);
            var ezra = Ezra(c - n * 4f - right * 2.6f);
            var nyx = Nyx(c - n * 3.4f + right * 2.6f, true);
            Face(her, hero.position); Face(hero, c); Face(ezra, c); Face(nyx, c);
            ShadowForm.BlackFlames(ezra, Vector3.up * 0.6f, 0.4f, 0.6f, 6f);   // smoke still coming off him
            yield return null;
            StartCoroutine(cs.Shot(() => c - n * 3f + Up(1.6f) + right * 2f, () => c - n * 2.6f + Up(1.5f) + right * 1.7f, () => c + Up(1f), () => c + Up(0.6f), 36f, 32f, 6f, 0.001f));
            yield return cs.Fade(Color.white, 0f, 1.6f);
            Player.AnimCue.Fire(her, Player.CutsceneMoves.DeathKnees, "Die");
            AudioDirector.Play(SfxKind.Thud, 0.6f, 0.9f, c);
            yield return Cutscene.Wait(1.6f);
            // the crown rolls out of her robe
            Vector3 crownAt = c - n * 0.4f + right * 1.4f;
            var src = Resources.Load<GameObject>("ThroneProps/" + ThroneProps.Crown);
            Transform crown = null;
            if (src != null) crown = Instantiate(src, c + Up(0.2f), Quaternion.Euler(80f, 0f, 0f), actors).transform;
            AudioDirector.Play(SfxKind.Coin, 0.9f, 0.6f, c);
            StartCoroutine(cs.Shot(() => crownAt - n * 1.6f + Up(0.9f) + right * 0.8f, () => crownAt - n * 1.3f + Up(0.7f) + right * 0.6f, () => crownAt, () => crownAt, 30f, 26f, 4f, 0.001f));
            for (float t = 0f; t < 1.1f && crown != null; t += Time.unscaledDeltaTime) { crown.position = Vector3.Lerp(c + Up(0.2f), crownAt + Up(0.12f), t / 1.1f); crown.Rotate(Vector3.right, 360f * Time.unscaledDeltaTime, Space.Self); yield return null; }
            AudioDirector.Play(SfxKind.Coin, 0.7f, 0.5f, crownAt);
            yield return cs.Say("Nyx", "She never wore it.", NyxPitch, 0.6f);
            // from the side: the low crown shot stood where the hero walks in to pick it up (the camera ended up inside him)
            StartCoroutine(cs.Shot(() => crownAt + right * 2.6f - n * 0.6f + Up(1.3f), () => crownAt + right * 2.3f - n * 0.5f + Up(1.2f), () => crownAt - n * 0.3f + Up(0.6f), () => crownAt - n * 0.3f + Up(0.7f), 38f, 34f, 2.2f, 0.001f));
            yield return Walk(hero, hero.position, crownAt - n * 0.5f, 0.8f);
            Player.AnimCue.Fire(hero, "PickUp", "Interact");   // the crown, off the floor
            yield return Cutscene.Wait(0.6f);
            if (crown != null) crown.gameObject.SetActive(false);
            ThroneProps.Wear(hero.GetChild(0), ThroneProps.Crown);
            StartCoroutine(cs.Shot(() => hero.position + n * 2.2f + Up(1.8f) + right * 0.6f, () => hero.position + n * 1.9f + Up(1.8f) + right * 0.5f, () => hero.position + Up(1.7f), () => hero.position + Up(1.75f), 32f, 28f, 8f, 0.001f));
            yield return cs.Say(heroName, "Okay.", HeroPitch, 0.5f);
            yield return cs.Say(heroName, "It's time for us to do all this. To change this life. Our land.", HeroPitch, 1.0f);
            ThroneStory.Mark(ThroneStory.Crown);
            StartCoroutine(cs.Shot(() => ezra.position + n * 2f + Up(1.7f) - right * 0.6f, () => ezra.position + n * 1.7f + Up(1.7f) - right * 0.5f, () => ezra.position + Up(1.6f), () => ezra.position + Up(1.6f), 32f, 28f, 4f, 0.001f));
            yield return cs.Say("Ezra", "Ha. Suits you.", EzraPitch, 0.8f);
        }

        protected override void Finish()
        {
            if (!CutsceneGallery.Active) ThroneStory.Mark(ThroneStory.Crown);
            base.Finish();
        }
    }

    /// <summary>Ezra's death (the user's revision): burned through by the black flames he held her in, coughing; he smiles
    /// at the crown, stumbles and falls on his side; his last words, thanks for the whole road, and go on. Only Nyx and
    /// the hero are left standing.</summary>
    public class EzraScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<EzraScene>("Ezra"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.EzraFarewell;
            Vector3 c = FinaleSpots.Her, n = FinaleSpots.North, right = Vector3.Cross(Vector3.up, n);
            Vector3 ez = c - n * 4f - right * 2.6f;
            var ezra = Ezra(ez);
            var hero = HeroActor(c - n * 1.6f + right * 0.6f);
            ThroneProps.Wear(hero.GetChild(0), ThroneProps.Crown);
            var nyx = Nyx(c - n * 3.4f + right * 2.6f, true);
            Face(ezra, hero.position); Face(hero, ezra.position); Face(nyx, ezra.position);
            ShadowForm.BlackFlames(ezra, Vector3.up * 0.6f, 0.4f, 0.6f, 6f);
            yield return null;
            Vector3 toHero = hero.position - ez; toHero.y = 0f; toHero.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toHero);
            StartCoroutine(cs.Shot(() => ez + toHero * 3.2f + side * 1.6f + Up(1.8f), () => ez + toHero * 2.7f + side * 1.3f + Up(1.7f), () => ez + Up(1.5f), () => ez + Up(1.3f), 34f, 30f, 9f, 0.001f));
            AudioDirector.Play(SfxKind.Cough, 0.8f, 0.7f, ez);
            yield return Cutscene.Wait(0.8f);
            AudioDirector.Play(SfxKind.Cough, 0.9f, 0.65f, ez);
            yield return cs.Say("Ezra", "...Huh. That fire went all the way through.", EzraPitch * 0.95f, 0.5f);
            // he stumbles and goes down on his side
            yield return Walk(ezra, ezra.position, ezra.position + n * 0.8f, 0.6f);
            Player.AnimCue.Fire(ezra, Player.CutsceneMoves.DeathSide, "Die");
            AudioDirector.Play(SfxKind.Thud, 0.8f, 0.7f, ezra.position);
            yield return Cutscene.Wait(1.4f);   // until he is down: the fall carries his body off where he stood
            Vector3 lies = Body(ezra);
            StartCoroutine(Walk(hero, hero.position, lies + right * 1.1f, 0.7f));
            StartCoroutine(Walk(nyx, nyx.position, lies - right * 1.1f + n * 0.3f, 0.8f));
            yield return Cutscene.Wait(0.9f);
            Face(hero, lies); Face(nyx, lies);
            Player.AnimCue.Fire(hero, "SitFloor", "Interact");   // down beside him
            Vector3 low = lies + Up(0.4f);
            StartCoroutine(cs.Shot(() => low - side * 2.6f + toHero * 0.6f + Up(1.6f), () => low - side * 2.2f + toHero * 0.5f + Up(1.4f), () => low, () => low, 34f, 30f, 30f, 0.001f));
            yield return cs.Say(heroName, "Ezra. Stay with me. Ezra.", HeroPitch, 0.4f);
            yield return cs.Say("Ezra", "Hey. Listen. Thank you.", EzraPitch * 0.93f, 0.6f);
            yield return cs.Say("Ezra", "For the whole stupid road. A ghost ship. A city that hated us. A hole in the ground, a mountain, a jungle... I got to be a person again.", EzraPitch * 0.93f, 0.8f);
            yield return cs.Say("Ezra", "We did it. We actually did it.", EzraPitch * 0.92f, 0.7f);
            yield return cs.Say("Ezra", "Now go on. Both of you. Don't you dare stop here.", EzraPitch * 0.9f, 1.6f);
            yield return Cutscene.Wait(1.4f);
            ThroneStory.Mark(ThroneStory.EzraFell);
            var na = Anim(nyx); if (na != null) na.SetTrigger("Interact");
            yield return cs.Say("Nyx", "...Sword.", NyxPitch * 0.95f, 2.0f);
            StartCoroutine(cs.Shot(() => low + Up(9f) - n * 2f, () => low + Up(12f) - n * 3f, () => low, () => low, 46f, 42f, 7f, 0.001f));
            yield return Cutscene.Wait(4f);
            yield return cs.Fade(Color.black, 1f, 2.4f);
        }

        protected override void Finish()
        {
            if (!CutsceneGallery.Active) ThroneStory.Mark(ThroneStory.EzraFell);
            base.Finish();
        }
    }
}
