using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Throne;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>The base of the epilogue's scenes: the Epilogue scene's places, and the callback that hands on.</summary>
    public abstract class EpilogueScene : WildScene
    {
        protected System.Action then;
        protected static EpilogueManager E => EpilogueManager.Current;
        protected static Vector3 At(Transform t, Vector3 fallback) => t != null ? t.position : fallback;
        protected float EzraPitch => Pitch(Ch4End.EzraId);

        // each place's own people (never the tinted mini-villager): the looks its own scenes use
        protected static readonly string[] VellmarkFolk = { "V5_commoner_m", "V5_commoner_f", "V5_merchant", "V5_lamplighter", "V5_bard", "V5_beggar" };
        protected static readonly string[] Rebels = { "V5_ww_volunteer", "V5_ww_tracker", "V5_ww_archer", "V5_ww_adventurer", "V5_ww_traveller" };
        protected static readonly string[] SaltreachFolk = { "V5_fisherman", "V5_sailor", "V5_commoner_f", "V5_fisherman", "V5_commoner_m", "V5_sailor", "V5_fisherman" };
        protected static readonly string[] EmberfallFolk = { "V5_commoner_f", "V5_mage_m", "V5_commoner_m", "V5_mage_f", "V5_merchant", "V5_rogue_f" };
        protected static readonly string[] Prisoners = { "V5_pr_worn_1", "V5_pr_beaten_2", "V5_pr_mad_3", "V5_pr_worn_4", "V5_pr_beaten_5", "V5_pr_mad_1" };
        protected static readonly string[] SunwellFolk = { "V5_c2_talo", "V5_c2_yara", "V5_c2_mesa", "V5_c2_pell" };

        /// <summary>One of a place's people, taken in turn from its looks, in their own colours.</summary>
        protected Transform Crowd(string[] looks, int i, string name, Vector3 at, Vector3 face, float scale = 1f)
        {
            var t = Actor(looks[i % looks.Length], name, at + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f)), Color.white, scale);
            Face(t, face);
            return t;
        }

        protected override void Finish()
        {
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>
    /// The news (design: the epilogue's montage, part 5): bells and riders carry it; in Vellmark the believers weep and
    /// Aurelian Vane's statue comes down; Saltreach and Emberfall come out into the streets; the Pit and the prisons open
    /// and the prisoners walk out; Sunwell in the desert hears it last; the rebels celebrate. Hopeful music, the Canopy's
    /// tune coming back.
    /// </summary>
    public class TheNewsScene : EpilogueScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheNewsScene>("The News"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Montage;
            if (E != null) E.Light(new Color(1f, 0.95f, 0.85f), 1.25f, 50f, 30f, new Color(0.6f, 0.75f, 0.92f));
            // 1 — the bells, the riders
            Vector3 v = At(E != null ? E.vellmark : null, new Vector3(0f, 0f, 0f));
            StartCoroutine(cs.Shot(() => v + new Vector3(-20f, 14f, -26f), () => v + new Vector3(-16f, 12f, -22f), () => v + Up(6f), () => v + Up(5f), 50f, 46f, 7f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 1.4f);
            for (int i = 0; i < 3; i++) { AudioDirector.Play(SfxKind.Bell, 0.9f, 0.75f, v + Up(10f)); yield return Cutscene.Wait(0.7f); }
            yield return cs.Say("", "By noon the bells had carried it from the Capital to the coast. By dusk, to every town that had a bell.", 1f, 0.6f);
            yield return cs.Say("", "The Crown Council was finished.", 1f, 0.8f);
            // 2 — Vellmark: the believers weep; the statue comes down
            var mourners = new List<Transform>();
            for (int i = 0; i < 6; i++) mourners.Add(Crowd(VellmarkFolk, i, "Townsfolk", v + new Vector3(-5f + i * 2f, 0f, -9f + (i % 2)), v));
            foreach (var m in mourners) Player.AnimCue.Fire(m, Player.CutsceneMoves.Cry, "Interact");   // weeping
            var pullers = new List<Transform>();
            for (int i = 0; i < 5; i++) pullers.Add(Crowd(Rebels, i, "Rebel", v + new Vector3(8f + i * 1.2f, 0f, 2f - i * 0.6f), v + Vector3.left * 20f));
            Transform statue = E != null && E.vellmark != null ? E.vellmark.Find("Vane Statue") : null;
            StartCoroutine(cs.Shot(() => v + new Vector3(-6f, 3f, -16f), () => v + new Vector3(-4f, 3.4f, -14f), () => v + Up(5f), () => v + Up(6f), 44f, 40f, 9f, 0.001f));
            yield return cs.Say("", "In Vellmark, those who had believed in it wept in the square.", 1f, 0.5f);
            foreach (var p in pullers) Player.AnimCue.Fire(p, "RopeTug", "Interact");   // hauling on the ropes
            AudioDirector.Play(SfxKind.TreeCreak, 0.9f, 0.6f, v + Up(6f));   // the stone straining on the ropes
            yield return Cutscene.Wait(1.2f);
            if (statue != null)
            {
                Quaternion r0 = statue.rotation; Vector3 axis = Vector3.forward;
                for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime) { float k = t / 1.6f; statue.rotation = Quaternion.AngleAxis(-85f * k * k, axis) * r0; yield return null; }
            }
            AudioDirector.Play(SfxKind.Collapse, 1f, 0.6f, v);
            cs.Shake(0.4f);
            VFX.SpellVfx.Burst(v + Vector3.right * 6f + Up(1f), 4f, new Color(0.6f, 0.58f, 0.55f));
            yield return cs.Say("", "And someone brought rope for Aurelian Vane.", 1f, 0.8f);
            // 3 — Saltreach and Emberfall
            yield return cs.Fade(Color.black, 1f, 0.6f);
            Vector3 sr = At(E != null ? E.saltreach : null, v + new Vector3(0f, 0f, 120f));
            for (int i = 0; i < 7; i++) { var c = Crowd(SaltreachFolk, i, "Saltreach folk", sr + new Vector3(-6f + i * 2f, 0f, Random.Range(-2f, 2f)), sr + Vector3.forward * 10f); var a = Anim(c); if (a != null) a.SetTrigger("Attack"); }
            StartCoroutine(cs.Shot(() => sr + new Vector3(4f, 3f, -10f), () => sr + new Vector3(2f, 2.6f, -8f), () => sr + Up(1.5f), () => sr + Up(1.5f), 44f, 40f, 6f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            AudioDirector.Play(SfxKind.Splash, 0.5f, 1f, sr + Vector3.forward * 8f);
            yield return cs.Say("", "Saltreach's fishermen heard it on the quay.", 1f, 0.5f);
            yield return cs.Fade(Color.black, 1f, 0.5f);
            Vector3 ef = At(E != null ? E.emberfall : null, v + new Vector3(120f, 0f, 120f));
            for (int i = 0; i < 6; i++) Crowd(EmberfallFolk, i, "Emberfall folk", ef + new Vector3(-5f + i * 2f, 0f, Random.Range(-1.5f, 1.5f)), ef + Vector3.forward * 6f);
            StartCoroutine(cs.Shot(() => ef + new Vector3(-6f, 4f, -9f), () => ef + new Vector3(-4f, 3.4f, -7f), () => ef + Up(1.5f), () => ef + Up(1.5f), 44f, 40f, 6f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            yield return cs.Say("", "Up in Emberfall, in the snow, the mages' refugees opened their doors.", 1f, 0.5f);
            // 4 — the Pit and the prisons
            yield return cs.Fade(Color.black, 1f, 0.5f);
            Vector3 pt = At(E != null ? E.pit : null, v + new Vector3(240f, 0f, 0f));
            var walkers = new List<Transform>();
            for (int i = 0; i < 6; i++) walkers.Add(Crowd(Prisoners, i, "Prisoner", pt + new Vector3(-2f + (i % 3) * 2f, 0f, -2f - (i / 3) * 2f), pt + Vector3.forward * 20f));
            StartCoroutine(cs.Shot(() => pt + new Vector3(5f, 2.6f, 10f), () => pt + new Vector3(4f, 2.4f, 8f), () => pt + Up(1.5f), () => pt + Vector3.forward * 4f + Up(1.5f), 42f, 38f, 8f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            AudioDirector.Play(SfxKind.ChainRattle, 0.8f, 0.7f, pt);
            AudioDirector.Play(SfxKind.DoorOpen, 0.8f, 0.6f, pt);
            foreach (var w in walkers) StartCoroutine(Walk(w, w.position, w.position + Vector3.forward * 9f, 6f));
            yield return cs.Say("", "The Pit gave up its prisoners. They walked out into the light, blinking, the way you once did.", 1f, 0.6f);
            // 5 — Sunwell
            yield return cs.Fade(Color.black, 1f, 0.5f);
            Vector3 sw = At(E != null ? E.sunwell : null, v + new Vector3(240f, 0f, 120f));
            for (int i = 0; i < 5; i++) Crowd(SunwellFolk, i, "Sunwell folk", sw + new Vector3(-4f + i * 2f, 0f, Random.Range(-1f, 1f)), sw + Vector3.forward * 6f);
            StartCoroutine(cs.Shot(() => sw + new Vector3(-8f, 3f, -8f), () => sw + new Vector3(-6f, 2.8f, -6f), () => sw + Up(1.5f), () => sw + Up(2f), 46f, 42f, 6f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            yield return cs.Say("", "Far out in the Sunscar, Sunwell heard it last, and danced longest.", 1f, 0.6f);
            // 6 — the rebels
            yield return cs.Fade(Color.black, 1f, 0.5f);
            Vector3 rb = At(E != null ? E.rebels : null, v + new Vector3(360f, 0f, 0f));
            string[] looks = { "V5_c10_kip", "V5_c10_fenn", "V5_c10_aldren" };   // the named survivors, then the rest
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = rb + new Vector3(-6f + i * 1.7f, 0f, Random.Range(-1f, 1f));
                var r = i < looks.Length ? Actor(looks[i], "Rebel", p, Color.white) : Crowd(Rebels, i, "Rebel", p, rb);
                Face(r, rb + Vector3.forward * 3f);
                var a = Anim(r); if (a != null) a.SetTrigger("Attack");
            }
            Canopy.CanopyFire.Add(actors, rb + Vector3.forward * 3f, 0.6f, 0.9f, true, true);
            StartCoroutine(cs.Shot(() => rb + new Vector3(0f, 3f, -9f), () => rb + new Vector3(0f, 2.6f, -7f), () => rb + Vector3.forward * 2f + Up(1.4f), () => rb + Vector3.forward * 2f + Up(1.4f), 44f, 40f, 7f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            yield return cs.Say("", "And the rebels who were left built a fire nobody had to hide, and sang until it was light.", 1f, 1.2f);
            yield return cs.Fade(Color.black, 1f, 1.6f);
        }
    }

    /// <summary>
    /// The cemetery (design: the last scenes): many plain graves — the rebels, the dead from the prisons — and the named
    /// ones; the two walk past them toward the horizon. At the end, apart but side by side, Ezra's and Vaelor's; Wren at
    /// her brother's. Flowers. Nyx just stands there; the hero takes her hand and holds her, and she cries. They walk out.
    /// </summary>
    public class TheCemeteryScene : EpilogueScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheCemeteryScene>("The Cemetery"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Cemetery;
            if (E != null) E.Light(new Color(0.9f, 0.88f, 0.86f), 1.05f, 32f, 200f, new Color(0.68f, 0.7f, 0.76f));
            Vector3 gate = At(E != null ? E.cemeteryGate : null, new Vector3(0f, 0f, 400f));
            Vector3 ez = At(E != null ? E.ezraGrave : null, gate + Vector3.forward * 40f);
            Vector3 va = At(E != null ? E.vaelorGrave : null, ez + Vector3.right * 2.4f);
            Vector3 hz = At(E != null ? E.horizon : null, ez + Vector3.forward * 30f);
            Vector3 fwd = ez - gate; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var s = GameSession.Current;
            var named = EpilogueGraves.Named(f => s != null && s.Flags.Has(f), KeepCrewmate.Name);
            Labels(named);
            var hero = HeroActor(gate);
            ThroneProps.Wear(hero.GetChild(0), ThroneProps.Crown);
            var nyx = Actor(ThroneLooks.NyxScarred, "Nyx", gate + right * 1.2f, Color.white);
            var wren = Actor(ThroneLooks.Wren, "Wren", At(E != null ? E.wrenAt : null, va + right * 1.2f - fwd * 0.6f), Color.white);
            Face(hero, ez); Face(nyx, ez); Face(wren, va);
            yield return null;
            // the many graves
            StartCoroutine(cs.Shot(() => gate + Up(8f) - fwd * 6f, () => gate + Up(7f) + fwd * 4f, () => gate + fwd * 20f, () => gate + fwd * 26f, 50f, 46f, 9f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 2.0f);
            AudioDirector.Play(SfxKind.Birdcall, 0.3f, 0.8f, gate + fwd * 20f);
            yield return cs.Say("", "So many. Rebels. Prisoners who never walked out. Names nobody will know.", 1f, 0.8f);
            StartCoroutine(Walk(hero, hero.position, ez - fwd * 3f - right * 0.6f, 9f));
            StartCoroutine(Walk(nyx, nyx.position, ez - fwd * 3f + right * 0.8f, 9f));
            // the named ones, one by one as they pass
            if (E != null && E.cemeteryPath != null)
            {
                int i = 0;
                foreach (Transform g in E.cemeteryPath)
                {
                    if (i >= named.Count) break;
                    Vector3 p = g.position;
                    StartCoroutine(cs.Shot(() => p - fwd * 2f + Up(1.2f) + right * 1.4f, () => p - fwd * 1.6f + Up(1.1f) + right * 1.1f, () => p + Up(0.6f), () => p + Up(0.6f), 34f, 30f, 1.4f, 0.001f));
                    yield return Cutscene.Wait(1.4f);
                    i++;
                }
            }
            else yield return Cutscene.Wait(8f);
            AudioDirector.Play(SfxKind.StepGrass, 0.5f, 0.9f, ez);
            // Ezra and Vaelor, apart, side by side; Wren already there
            StartCoroutine(cs.Shot(() => ez - fwd * 6f + Up(2.2f) - right * 3f, () => ez - fwd * 5f + Up(2f) - right * 2.4f, () => (ez + va) / 2f + Up(0.8f), () => (ez + va) / 2f + Up(0.8f), 40f, 36f, 9f, 0.001f));
            yield return cs.Say("Wren", "He wrote once a year. Always the same three words. 'Still alive. Don't wait up.'", Pitch("npc_wren"), 0.6f);
            yield return cs.Say("Wren", "He'd have hated the flowers.", Pitch("npc_wren"), 0.4f);
            yield return cs.Say("Nyx", "He'd have folded them somewhere else.", NyxPitch, 0.8f);
            // the flowers
            Player.AnimCue.Fire(hero, "PickUp", "Interact");   // bends to lay them
            AudioDirector.Play(SfxKind.Place, 0.5f, 1.2f, ez);
            Flowers(ez - fwd * 0.6f);
            yield return Cutscene.Wait(0.8f);
            Player.AnimCue.Fire(nyx, "PickUp", "Interact");
            AudioDirector.Play(SfxKind.Place, 0.5f, 1.25f, va);
            Flowers(va - fwd * 0.6f);
            yield return Cutscene.Wait(0.6f);
            yield return cs.Say(heroName, "Thank you. Both of you.", HeroPitch, 0.8f);
            // the horizon; she just stands there
            foreach (var a in new[] { hero, nyx }) StartCoroutine(TurnTo(a, hz, 1.2f));
            StartCoroutine(cs.Shot(() => ez - fwd * 4f + Up(1.6f) + right * 0.2f, () => ez - fwd * 3.4f + Up(1.6f) + right * 0.2f, () => hz + Up(4f), () => hz + Up(4f), 40f, 36f, 6f, 0.001f));
            yield return Cutscene.Wait(3f);
            // he takes her hand; she cries and leans into him
            yield return Walk(hero, hero.position, nyx.position - right * 0.55f, 0.8f);
            Face(hero, nyx.position); Face(nyx, hero.position);
            Player.AnimCue.Fire(hero, Player.CutsceneMoves.TakeHand, "Interact");
            Vector3 two = (hero.position + nyx.position) / 2f;
            // (a step back and to the side: the hug brings their big heads together, and a close camera ended up inside them)
            StartCoroutine(cs.Shot(() => two + fwd * 4.6f + Up(1.9f) + right * 1.6f, () => two + fwd * 4f + Up(1.8f) + right * 1.3f, () => two + Up(1.2f), () => two + Up(1.2f), 40f, 36f, 10f, 0.001f));
            yield return cs.Say("Nyx", "I'm fine.", NyxPitch * 0.97f, 0.5f);
            // she cries and leans into him; he holds her
            Player.AnimCue.Fire(nyx, Player.CutsceneMoves.Hug, "Interact");
            Player.AnimCue.Fire(hero, Player.CutsceneMoves.Hug, "Interact");
            yield return cs.Say(heroName, "I know.", HeroPitch, 2.4f);
            AudioDirector.Play(SfxKind.Cough, 0.25f, 1.5f, two);   // a breath caught
            yield return Cutscene.Wait(2f);
            // they walk out
            Player.AnimCue.Fire(nyx, "Stand"); Player.AnimCue.Fire(hero, "Stand");
            StartCoroutine(cs.Shot(() => two - fwd * 10f + Up(4f), () => two - fwd * 14f + Up(6f), () => two, () => gate, 46f, 44f, 8f, 0.001f));
            yield return cs.Say("Nyx", "So. A whole land to fix.", NyxPitch, 0.4f);
            yield return cs.Say(heroName, N("{Epithet} and the Shadow. It has a ring to it."), HeroPitch, 0.3f);
            yield return cs.Say("Nyx", "Don't.", NyxPitch, 0.5f);
            StartCoroutine(Walk(hero, hero.position, gate, 7f));
            StartCoroutine(Walk(nyx, nyx.position, gate + right * 0.6f, 7f));
            yield return Cutscene.Wait(4f);
            yield return cs.Fade(Color.black, 1f, 2f);
        }

        /// <summary>The names cut into the headstones along the path (TextMesh on each stone; the empty one too).</summary>
        void Labels(List<EpilogueGraves.Grave> named)
        {
            if (E == null) return;
            int i = 0;
            if (E.cemeteryPath != null) foreach (Transform g in E.cemeteryPath) { if (i < named.Count) Carve(g, named[i].name, named[i].line); i++; }
            if (E.ezraGrave != null) Carve(E.ezraGrave, EpilogueGraves.Ezra.name, EpilogueGraves.Ezra.line);
            if (E.vaelorGrave != null) Carve(E.vaelorGrave, EpilogueGraves.Vaelor.name, EpilogueGraves.Vaelor.line);
        }

        void Carve(Transform stone, string name, string line)
        {
            var g = new GameObject("Carving: " + name);
            g.transform.SetParent(actors, false);
            g.transform.position = stone.position + Up(0.62f) - stone.forward * 0.13f;
            g.transform.rotation = Quaternion.LookRotation(stone.forward);
            var t = g.AddComponent<TextMesh>();
            t.text = name.ToUpperInvariant() + "\n<size=24>" + line + "</size>";
            t.richText = true;
            t.font = UI.MenuStyle.Display;
            t.fontSize = 40; t.characterSize = 0.012f; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
            t.color = new Color(0.22f, 0.2f, 0.18f);
            var r = g.GetComponent<MeshRenderer>(); if (r != null && t.font != null) r.sharedMaterial = t.font.material;
        }

        void Flowers(Vector3 at)
        {
            var src = Resources.Load<GameObject>("ThroneProps/TP_Bouquet");
            if (src != null) Instantiate(src, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), actors);
        }
    }

    /// <summary>The very last scene (design): the two of them on a rock, a cliff in the mountains, at sunset, leaning on
    /// each other, warm light over the land. The credits start over it.</summary>
    public class TheCliffScene : EpilogueScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheCliffScene>("The Cliff"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.FinalTheme;
            AudioDirector.AmbienceOverride = AmbienceKind.DesertWind;
            if (E != null) E.Light(new Color(1f, 0.62f, 0.35f), 1.5f, 7f, 180f, new Color(0.98f, 0.62f, 0.42f));
            RenderSettings.fogStartDistance = 150f; RenderSettings.fogEndDistance = 1800f;   // the land far below, not lost in the haze
            Vector3 c = At(E != null ? E.cliff : null, new Vector3(0f, 30f, 800f));
            Vector3 view = At(E != null ? E.cliffView : null, c + Vector3.forward * 200f);
            Vector3 fwd = view - c; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(c - right * 0.32f);
            ThroneProps.Wear(hero.GetChild(0), ThroneProps.Crown);
            var nyx = Actor(ThroneLooks.NyxScarred, "Nyx", c + right * 0.32f, Color.white);
            Face(hero, view); Face(nyx, view);
            hero.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 6f, 0f);
            nyx.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, -10f, 3f);   // leaning in
            yield return null;
            // behind them, wide: the two small against the sun, the land below
            StartCoroutine(cs.Shot(() => c - fwd * 7f + Up(2.4f) + right * 1.4f, () => c - fwd * 5f + Up(1.9f) + right * 0.8f, () => view + Up(10f), () => view + Up(6f), 44f, 38f, 12f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 3f);
            yield return Cutscene.Wait(4f);
            yield return cs.Say("Nyx", "Stay a while?", NyxPitch, 0.6f);
            yield return cs.Say(heroName, "A while.", HeroPitch, 1.4f);
            StartCoroutine(cs.Shot(() => c - fwd * 4f + Up(1.4f), () => c - fwd * 18f + Up(9f), () => c + Up(1f), () => view + Up(4f), 40f, 50f, 14f, 0.001f));
            yield return Cutscene.Wait(9f);
            // the credits roll over the last of the light
            roll = UI.CreditsRoll.Show();
            while (roll != null && !roll.Done) yield return null;
            yield return cs.Fade(Color.black, 1f, 2f);
        }

        UI.CreditsRoll roll;

        protected override void Finish()
        {
            if (roll != null) { Destroy(roll.gameObject); roll = null; }
            AudioDirector.AmbienceOverride = null;
            base.Finish();
        }
    }
}
