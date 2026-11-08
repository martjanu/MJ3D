using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.City;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Shared staging for the Ruler's Day scenes in Vellmark (Chapter V, Act 3): places in the real city and
    /// a crowd of townsfolk, with the city's own people stepped off stage while it plays.</summary>
    public abstract class RulersDayScene : StoryScene
    {
        protected readonly List<GameObject> hiddenNpcs = new List<GameObject>();
        readonly List<GameObject> hiddenProps = new List<GameObject>();
        Player.Hero hidden;

        protected static readonly string[] Townsfolk = { "V5_commoner_m", "V5_commoner_f", "V5_merchant", "V5_noble_m", "V5_noble_f", "V5_sailor", "V5_fisherman", "V5_commoner_m", "V5_commoner_f", "V5_smith" };

        protected static Vector3 Ground(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            return UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
        }

        protected static Vector3 StatueAt => Ground(new Vector3(VellmarkMap.Statue.x, 0f, VellmarkMap.Statue.y));

        /// <summary>The arena (the Guild Quarter's ring of wall): its one way in is the gap in the north side (the duels put
        /// the opponent on that side). Not "Spot vm_arena_gate", which stands outside the west wall.</summary>
        protected static Vector3 ArenaGateDir => Vector3.forward;

        /// <summary>A place on the top of the arena's wall, toward <paramref name="dir"/> from the middle: no stands are
        /// built, so the Governor's box is up there, where the cameras inside the ring can see it (2026-10-28: at 13 m out it
        /// stood behind the wall, on the street).</summary>
        protected static Vector3 ArenaWallTop(Vector3 dir)
        {
            var c = City.Duels.ArenaCenter;
            dir.y = 0f; dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.back;
            float top = 5.8f;
            var arena = GameObject.Find("Arena");
            if (arena != null) { var r = arena.GetComponentInChildren<Renderer>(); if (r != null) top = r.bounds.max.y; }
            return new Vector3(c.x, top, c.z) + dir * 9.9f;
        }

        /// <summary>Hide the real hero and the city's people within <paramref name="radius"/> of <paramref name="at"/>.</summary>
        protected void ClearStage(Vector3 at, float radius)
        {
            hidden = Player.Hero.Current;
            if (hidden != null) hidden.gameObject.SetActive(false);
            foreach (var n in Npc.NpcBrain.All.ToArray())
                if (n != null && n.gameObject.activeSelf && Vector3.Distance(n.transform.position, at) < radius) { n.gameObject.SetActive(false); hiddenNpcs.Add(n.gameObject); }
        }

        /// <summary>Street lamps within <paramref name="radius"/> of <paramref name="at"/> step aside too (a post in front
        /// of a close-up); back with the rest of the stage.</summary>
        protected void ClearLamps(Vector3 at, float radius)
        {
            var lamps = GameObject.Find("Street Lamps");
            if (lamps == null) return;
            foreach (Transform t in lamps.transform)
            {
                Vector3 d = t.position - at; d.y = 0f;
                if (t.gameObject.activeSelf && d.magnitude < radius) { t.gameObject.SetActive(false); hiddenProps.Add(t.gameObject); }
            }
        }

        protected void RestoreStage()
        {
            foreach (var n in hiddenNpcs) if (n != null) n.SetActive(true);
            hiddenNpcs.Clear();
            foreach (var g in hiddenProps) if (g != null) g.SetActive(true);
            hiddenProps.Clear();
            if (hidden != null && !hidden.gameObject.activeSelf) hidden.gameObject.SetActive(true);
        }

        /// <summary>A crowd in an arc facing <paramref name="look"/>, each a townsperson in their own look.</summary>
        protected List<Transform> Crowd(Vector3 center, Vector3 look, int n, float radius, float span, int seed)
        {
            var rng = new System.Random(seed);
            var list = new List<Transform>();
            Vector3 toLook = look - center; toLook.y = 0f; float baseDeg = Mathf.Atan2(toLook.x, toLook.z) * Mathf.Rad2Deg + 180f;
            for (int i = 0; i < n; i++)
            {
                float a = (baseDeg - span / 2f + span * (i + 0.5f) / n + (float)(rng.NextDouble() * 8.0 - 4.0)) * Mathf.Deg2Rad;
                float r = radius + (float)(rng.NextDouble() * 3.0 - 1.5);
                var p = Ground(center + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r));
                var t = Actor(Townsfolk[rng.Next(Townsfolk.Length)], "Townsperson " + i, p, Color.white);
                Face(t, look);
                list.Add(t);
            }
            return list;
        }
    }

    /// <summary>
    /// "The Governor's Speech" (Ruler's Day, Day 1 at noon): the parade has reached the Market Square; Lady Seraphine
    /// Dorr speaks under Aurelian Vane's statue. The hero listens from the crowd. The text was agreed with the user
    /// (ashvale-chapter5-story.md): the Sword sealed under the sea, the Shadow in chains, the Traveller still free with
    /// the reward doubled, and taxes as the price of order. One quiet voice in Lowtown asks who pays it.
    /// </summary>
    public class GovernorSpeechCutscene : RulersDayScene
    {
        public const string Governor = "Lady Seraphine Dorr";
        public static void Play() => Launch<GovernorSpeechCutscene>("The Governor's Speech");

        /// <summary>From the city's clock: once, at noon on Day 1.</summary>
        public static void PlayOnce()
        {
            if (Cutscene.Active || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameSession.VellmarkScene) return;
            Play();
        }

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 s = StatueAt;
            // she speaks just outside the fountain's south rim (the basin is 28 m across), the crowd in an arc before her
            Vector3 gov = Ground(s + new Vector3(0f, 0f, -15.4f));
            Vector3 crowdC = Ground(s + new Vector3(0f, 0f, -22.6f));   // the middle of the crowd
            ClearStage(s, 40f);
            ClearLamps(gov, 4f);   // a lamp post stands in front of her close-ups
            cs.Letterbox(true);
            cs.SetVeil(Color.black, 1f);
            AudioDirector.MusicOverride = MusicKind.TitleVellmark;

            var lady = Actor("V5_governor", Governor, gov, Color.white);
            Face(lady, crowdC);
            var guards = new List<Transform>();
            foreach (float x in new[] { -2.4f, 2.4f, -4.2f, 4.2f })
            {
                var g = Actor("V5_guard", "City Guard", Ground(gov + new Vector3(x, 0f, Mathf.Abs(x) > 3f ? 1.2f : 0.4f)), Color.white);
                Face(g, crowdC); guards.Add(g);
            }
            var crowd = Crowd(gov, gov, 18, 7.2f, 110f, 51);   // an arc facing her, short of the stalls
            Vector3 heroAt = Ground(crowdC + new Vector3(0.8f, 0f, 1.6f));   // in the front row
            var hero = HeroActor(heroAt); Face(hero, gov);
            Vector3 lowAt = Ground(crowdC + new Vector3(-5.5f, 0f, -2.2f));
            var lowman = Actor("V5_beggar", "A man from Lowtown", lowAt, Color.white); Face(lowman, gov);
            float lp = Pitch("npc_c5_governor");

            yield return cs.Title("Ruler's Day", "The Market Square, noon", 2.2f);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.6f));
            // wide over the square: the crowd, the statue, the cathedral behind
            yield return cs.Shot(() => s + new Vector3(-13f, 9f, -21f), () => s + new Vector3(-9f, 8f, -22f),
                                 () => s + Vector3.up * 5f, () => s + Vector3.up * 4f, 50f, 46f, 4f, 0.002f);
            // she steps out under the statue
            StartCoroutine(cs.Shot(() => gov + new Vector3(0.4f, 1.7f, -3.2f), () => gov + new Vector3(0.3f, 1.6f, -2.7f),
                                   () => Head(lady, 1.5f), () => Head(lady, 1.55f), 38f, 34f, 12f, 0.002f));
            yield return cs.Say(Governor, "People of Vellmark — and every guest who has crossed the sea to stand with us — welcome to Ruler's Day!", lp, 1.2f);
            yield return cs.Say(Governor, "Look around you. Full stalls. Safe streets. A guild that answers to the law. This is what order built.", lp, 1.2f);
            // the crowd cheers
            StartCoroutine(cs.Shot(() => crowdC + new Vector3(4f, 2.2f, 6f), () => crowdC + new Vector3(2f, 2f, 6.5f),
                                   () => crowdC + Vector3.up * 1.4f, () => crowdC + Vector3.up * 1.3f, 44f, 40f, 4f, 0.003f));
            AudioDirector.Play(SfxKind.Victory, 0.4f, 0.8f);
            yield return Cutscene.Wait(1.6f);
            StartCoroutine(cs.Shot(() => gov + new Vector3(-0.5f, 1.6f, -3.3f), () => gov + new Vector3(-0.4f, 1.6f, -2.8f),
                                   () => Head(lady, 1.5f), () => Head(lady, 1.55f), 36f, 32f, 20f, 0.002f));
            yield return cs.Say(Governor, "Some of you are old enough to remember the years of the Three. The Sword, the Traveller and the Dagger. Murderers who called themselves liberators — who burned villages and blamed us for the smoke.", lp, 1.4f);
            yield return cs.Say(Governor, "Today I can promise you this: the Sword lies sealed in iron at the bottom of the sea, and he will never see daylight again.", lp, 1.0f);
            // the hero, who freed him
            StartCoroutine(cs.Shot(() => Head(hero, 1.3f) + new Vector3(1.3f, 0.2f, 2.3f), () => Head(hero, 1.3f) + new Vector3(1.0f, 0.15f, 1.9f),
                                   () => Head(hero, 1.15f), () => Head(hero, 1.15f), 36f, 32f, 3f, 0.002f));
            yield return Cutscene.Wait(2.4f);
            StartCoroutine(cs.Shot(() => gov + new Vector3(0.6f, 1.8f, -3.0f), () => gov + new Vector3(0.5f, 1.7f, -2.5f),
                                   () => Head(lady, 1.5f), () => Head(lady, 1.55f), 36f, 32f, 16f, 0.002f));
            yield return cs.Say(Governor, "The Dagger — the one they called the Shadow — is in chains, where every traitor belongs.", lp, 1.0f);
            yield return cs.Say(Governor, "Only the Traveller still runs. Vaelor Morne — who steps from one city to the next in the flash of a circle. As of this morning, the reward for him is doubled.", lp, 1.3f);
            yield return cs.Say(Governor, "Your taxes keep these walls manned and these roads safe. Order has a price — and Vellmark pays it gladly.", lp, 1.2f);
            // one quiet voice at the back, and a guard turning to look
            StartCoroutine(cs.Shot(() => lowAt + new Vector3(1.4f, 1.7f, 2.4f), () => lowAt + new Vector3(1.1f, 1.6f, 2.0f),
                                   () => Head(lowman), () => Head(lowman), 36f, 32f, 4f, 0.002f));
            yield return cs.Say("A man from Lowtown", "...and who pays it?", 0.85f, 1.0f);
            var g0 = guards[2];
            StartCoroutine(TurnTo(g0, lowAt, 0.6f));
            StartCoroutine(cs.Shot(() => Head(g0, 1.6f) + (gov - lowAt).normalized * -2.5f + Vector3.up * 0.3f, () => Head(g0, 1.6f) + (gov - lowAt).normalized * -2.2f + Vector3.up * 0.3f,
                                   () => Head(g0), () => Head(g0), 38f, 36f, 2.4f, 0.002f));
            yield return Cutscene.Wait(2.2f);
            // the end of it: the cheer, wide again
            StartCoroutine(cs.Shot(() => gov + new Vector3(0f, 4.2f, -6.5f), () => gov + new Vector3(0f, 5f, -8.5f),
                                   () => Head(lady, 1.6f), () => s + Vector3.up * 6f, 40f, 46f, 6f, 0.002f));
            yield return cs.Say(Governor, "Long live the Ruler! Long live Vellmark!", lp, 0.8f);
            AudioDirector.Play(SfxKind.Victory, 0.6f, 0.9f);
            yield return Cutscene.Wait(2.2f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            RestoreStage();
            if (!CutsceneGallery.Testing) RulersDay.SpeechHeard();
        }
    }
    /// <summary>
    /// Before every tournament fight (the first try): the herald on the sand calls the opponent in. They walk out of
    /// their gate doing their own thing (Otto beats his shield, Mordecai traces frost runes in the sand, Kael waves to
    /// his fans, Rennick raises his father's sword), their name card comes up, and they have a line for the hero. The
    /// final's also shows the Governor taking her seat high in the stands. The fight starts when it ends (or on a skip).
    /// </summary>
    public class OpponentIntroCutscene : RulersDayScene
    {
        City.DuelSpec spec; string look; Vector3 heroAt, oppAt, center; System.Action then;
        public const string Herald = "Barnaby Quill";

        public static void Play(City.DuelSpec spec, string look, Vector3 heroAt, Vector3 oppAt, Vector3 center, System.Action then)
        {
            var sc = Launch<OpponentIntroCutscene>(spec.title);
            sc.spec = spec; sc.look = look; sc.heroAt = heroAt; sc.oppAt = oppAt; sc.center = center; sc.then = then;
        }

        protected override IEnumerator Run()
        {
            yield return null;
            ClearStage(center, 0f);
            cs.Letterbox(true);
            Vector3 toOpp = oppAt - heroAt; toOpp.y = 0f; toOpp.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toOpp);
            // the way in: the arena's own gate (beyond it, out of sight, the opponent waits); on the sand just inside it
            Vector3 gateDir = ArenaGateDir;
            Vector3 outside = Ground(center + gateDir * 10.4f);   // in the gap, out of the light
            Vector3 inGate = Ground(center + gateDir * 8.2f);
            var hero = HeroActor(heroAt); Face(hero, inGate);
            var herald = Actor("V5_herald", Herald, Ground(center - side * 3.2f), Color.white); Face(herald, hero.position);
            var opp = Actor(look, spec.opponentName, outside, Color.white); Face(opp, center);
            float hp = Pitch("npc_c5_herald"), op = Pitch(spec.definitionId);
            bool final = spec.stopAtRatio > 0f;
            string round = spec.title.Contains("·") ? spec.title.Substring(spec.title.IndexOf('·') + 1).Trim() : spec.title;

            // 1 — he stands alone on the sand, the stands roaring, and watches the gate: who is it?
            StartCoroutine(cs.Shot(() => heroAt - (inGate - heroAt).normalized * 2.8f + side * 0.9f + Vector3.up * 2.0f, () => heroAt - (inGate - heroAt).normalized * 2.3f + side * 0.7f + Vector3.up * 1.8f,
                                   () => inGate + Vector3.up * 1.4f, () => inGate + Vector3.up * 1.3f, 46f, 42f, 4.5f, 0.003f));
            AudioDirector.Play(SfxKind.Victory, 0.3f, 0.7f);
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, final ? "The final. I know who it'll be." : round == "Round One" ? "Round one. Let's see who they've put against me." : "Who is it this time...?", HeroPitch, 0.5f);

            // 2 — the herald, arms wide, to the stands
            StartCoroutine(cs.Shot(() => Head(herald, 1.4f) - side * 2.6f + toOpp * 1.2f + Vector3.up * 0.2f, () => Head(herald, 1.4f) - side * 2.2f + toOpp * 1.6f,
                                   () => Head(herald), () => Head(herald) + toOpp * 2f, 40f, 36f, 4f, 0.002f));
            yield return cs.Say(Herald, final ? "My lady Governor — people of Vellmark — the FINAL of Ruler's Day!" : "People of Vellmark! The " + round.ToLowerInvariant() + " of Ruler's Day!", hp, 0.6f);
            if (final)
            {
                // the Governor takes her seat at the top of the stands
                Vector3 box = ArenaWallTop(-gateDir);
                var lady = Actor("V5_governor", GovernorSpeechCutscene.Governor, box, Color.white); Face(lady, center);
                foreach (float x in new[] { -1.4f, 1.4f }) { var g = Actor("V5_guard", "City Guard", box + side * x + (box - new Vector3(center.x, box.y, center.z)).normalized * 0.5f, Color.white); Face(g, center); }
                StartCoroutine(cs.Shot(() => box + (center - box).normalized * 6f + Vector3.up * 1.6f, () => box + (center - box).normalized * 5f + Vector3.up * 1.4f,
                                       () => Head(lady), () => Head(lady), 40f, 36f, 3f, 0.002f));
                yield return Cutscene.Wait(2.6f);
            }

            // 3 — someone in the gate: over his shoulder, the opponent walks in out of the dark of the passage
            StartCoroutine(Walk(opp, outside, inGate, 2.4f));
            StartCoroutine(cs.Shot(() => OverShoulder(hero, opp, 1.3f, 3.0f, 2.0f), () => OverShoulder(hero, opp, 1.2f, 2.7f, 1.9f),
                                   () => Head(opp), () => Head(opp), 42f, 38f, 2.6f, 0.003f));
            yield return Cutscene.Wait(1.8f);
            StartCoroutine(cs.Title(spec.opponentName, spec.introTitle, 1.8f));
            yield return cs.Say(Herald, "From the " + (spec.definitionId == "enemy_duel_otto" ? "High Ward" : spec.definitionId == "enemy_duel_mordecai" ? "Lantern Gardens" : spec.definitionId == "enemy_duel_kael" ? "Guild Quarter" : "Avenue of Heroes") + " — " + spec.opponentName.ToUpperInvariant() + "!", hp, 0.4f);
            AudioDirector.Play(SfxKind.Victory, 0.35f, 0.75f);
            // across the sand to his mark
            StartCoroutine(Walk(opp, inGate, oppAt, 2.6f));
            StartCoroutine(cs.Shot(() => center - side * 5.5f + toOpp * 1.5f + Vector3.up * 2.2f, () => center - side * 4.8f + toOpp * 2.5f + Vector3.up * 1.9f,
                                   () => Head(opp), () => Head(opp), 44f, 38f, 2.8f, 0.003f));
            yield return Cutscene.Wait(2.7f);
            Face(opp, heroAt);
            yield return Beat(opp, spec.introBeat);

            // 4 — a few words, each way
            StartCoroutine(cs.Shot(() => Head(opp, 1.3f) - toOpp * 3.6f + side * 1.1f, () => Head(opp, 1.3f) - toOpp * 3.1f + side * 0.9f,
                                   () => Head(opp, 1.0f), () => Head(opp, 1.0f), 44f, 40f, 4f, 0.002f));
            yield return cs.Say(spec.opponentName, spec.introLine, op, 0.8f);
            StartCoroutine(cs.Shot(() => Head(hero, 1.3f) + toOpp * 3.2f + side * 0.9f, () => Head(hero, 1.3f) + toOpp * 2.8f + side * 0.8f,
                                   () => Head(hero, 1.0f), () => Head(hero, 1.0f), 42f, 38f, 3f, 0.002f));
            yield return cs.Say(heroName, Reply(spec.definitionId), HeroPitch, 0.8f);

            // 5 — the two of them, the stands behind: begin
            StartCoroutine(cs.Shot(() => Vector3.Lerp(heroAt, oppAt, 0.5f) + side * 6.5f + Vector3.up * 3f, () => Vector3.Lerp(heroAt, oppAt, 0.5f) + side * 5.8f + Vector3.up * 2.6f,
                                   () => Vector3.Lerp(heroAt, oppAt, 0.5f) + Vector3.up, () => Vector3.Lerp(heroAt, oppAt, 0.5f) + Vector3.up, 46f, 42f, 3f, 0.002f));
            yield return cs.Say(Herald, "Fighters — BEGIN!", hp, 0.6f);
        }

        /// <summary>What the hero says back.</summary>
        static string Reply(string definitionId)
        {
            switch (definitionId)
            {
                case "enemy_duel_otto": return "Then may the better one win, Sir Otto.";
                case "enemy_duel_mordecai": return "I'll try not to keep you long.";
                case "enemy_duel_kael": return "You can try. They're watching either way.";
                case "enemy_duel_rennick": return "Then let's give them a final.";
                default: return "Let's begin.";
            }
        }

        IEnumerator Beat(Transform opp, string beat)
        {
            Vector3 c = opp.position;
            switch (beat)
            {
                case "shield":
                    for (int i = 0; i < 3; i++) { VFX.SpellVfx.Burst(c + Vector3.up * 1.1f + opp.forward * 0.5f, 0.5f, new Color(0.55f, 0.75f, 1f)); AudioDirector.Play(SfxKind.Thud, 0.9f, 1.2f); yield return Cutscene.Wait(0.45f); }
                    break;
                case "runes":
                    for (int i = 0; i < 5; i++) { float a = i * 72f * Mathf.Deg2Rad; VFX.SpellVfx.Burst(c + new Vector3(Mathf.Sin(a), 0.1f, Mathf.Cos(a)) * 1.4f, 0.6f, new Color(0.6f, 0.85f, 1f)); yield return Cutscene.Wait(0.3f); }
                    AI.BossTelegraphs.Patch(c, 1.6f, new Color(0.6f, 0.85f, 1f) * 0.6f, 2.5f);
                    break;
                case "wave":
                    Vector3 stands = c + (c - center).normalized * 6f + Vector3.up * 3f;
                    yield return TurnTo(opp, stands, 0.4f);
                    AudioDirector.Play(SfxKind.Victory, 0.5f, 1.1f);
                    yield return Cutscene.Wait(1.2f);
                    break;
                case "sword":
                    VFX.SpellVfx.Burst(c + Vector3.up * 2.1f, 1.2f, new Color(1f, 0.9f, 0.6f));
                    AudioDirector.Play(SfxKind.Swing, 1f, 0.8f);
                    yield return Cutscene.Wait(1.0f);
                    break;
                default: yield return Cutscene.Wait(0.6f); break;
            }
        }

        /// <summary>A point at the top of the stands: straight down onto whatever is there.</summary>
        static Vector3 Stand(Vector3 p) => Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : Ground(p);

        protected override void Finish()
        {
            RestoreStage();
            var t = then; then = null;
            t?.Invoke();
        }
    }

    /// <summary>Ruler's Day, Day 1, after the speech: Kael Draven finds the hero in the festival crowd.</summary>
    public class KaelTauntCutscene : RulersDayScene
    {
        public const string Kael = "Kael Draven";
        public static void Play() => Launch<KaelTauntCutscene>("Kael");

        protected override IEnumerator Run()
        {
            yield return null;
            var real = Player.Hero.Current;
            Vector3 at = real != null ? Ground(real.transform.position) : StatueAt;
            float yaw = real != null ? real.transform.eulerAngles.y : 0f;
            ClearStage(at, 10f);
            cs.Letterbox(true);
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var hero = HeroActor(at); Face(hero, at + fwd);
            Vector3 from = Ground(at + fwd * 7f + Vector3.Cross(Vector3.up, fwd) * 3f), stop = Ground(at + fwd * 1.8f);
            var kael = Actor("V5_kael", Kael, from, Color.white);
            float kp = Pitch("npc_c5_kael");
            StartCoroutine(Walk(kael, from, stop, 2.2f));
            yield return cs.Shot(() => OverShoulder(hero, kael, 1.0f, 2.2f, 1.7f), () => OverShoulder(hero, kael, 0.9f, 1.9f, 1.6f),
                                 () => Head(kael, 1.1f), () => Head(kael, 1.1f), 42f, 38f, 2.4f, 0.002f);
            Face(hero, kael.position); Face(kael, hero.position);
            // on his face, from beside the hero (it stood behind Kael and filled the frame with his hood, 2026-11-08)
            StartCoroutine(cs.Shot(() => Head(kael, 1.2f) - fwd * 3.2f + Vector3.Cross(Vector3.up, fwd) * 1.8f, () => Head(kael, 1.2f) - fwd * 2.9f + Vector3.Cross(Vector3.up, fwd) * 1.6f,
                                   () => Head(kael, 1.15f), () => Head(kael, 1.15f), 36f, 32f, 9f, 0.002f));
            yield return cs.Say(Kael, "There you are. Enjoying the speeches? I hate them. All that talk about order, and not one word about who the crowd actually came to see.", kp, 1.0f);
            yield return cs.Say(Kael, "See you in the semi. This time I won't hold back.", kp, 1.0f);
            yield return cs.Say(heroName, "...You held back last time?", HeroPitch, 0.8f);
            yield return cs.Say(Kael, "Ha! Keep that up. They love a comedian — right up until he loses.", kp, 1.0f);
            StartCoroutine(Walk(kael, kael.position, from, 2.2f));
            yield return Cutscene.Wait(1.6f);
        }

        protected override void Finish() { RestoreStage(); if (!CutsceneGallery.Testing) City.VellmarkStory.Mark(City.RulersDay.KaelTauntFlag); }
    }

    /// <summary>
    /// Ruler's Day, Day 2, after the semi-final, outside the arena gate: Rennick Hale about his father, Corwin, who went into
    /// a hole in the ground in the west and never came back. He leaves the hero a door open: if you know anything, find
    /// him at the statue before the final (his talk there lets the hero tell what they know from Chapter I).
    /// </summary>
    public class RennickTalkCutscene : RulersDayScene
    {
        public const string Rennick = "Rennick Hale";
        public static void Play() => Launch<RennickTalkCutscene>("Rennick");

        protected override IEnumerator Run()
        {
            yield return null;
            // just outside the arena's gate (its west side), the stands' wall behind them
            Vector3 c = City.Duels.ArenaCenter;
            var spot = GameObject.Find("Spot vm_arena_gate");
            Vector3 gate = Ground(spot != null ? spot.transform.position : c + new Vector3(-15f, 0f, -1.7f));
            Vector3 outward = gate - c; outward.y = 0f; outward.Normalize();
            Vector3 along = Vector3.Cross(Vector3.up, outward);
            Vector3 stand = Ground(gate + outward * 2.5f);
            ClearStage(stand, 8f);
            cs.Letterbox(true);
            cs.SetVeil(Color.black, 1f);
            var hero = HeroActor(Ground(stand - along * 1.25f));
            var ren = Actor("V5_rennick", Rennick, Ground(stand + along * 1.25f), Color.white);
            Face(hero, ren.position); Face(ren, hero.position);
            float rp = Pitch("npc_c5_rennick");
            Vector3 two = Vector3.Lerp(hero.position, ren.position, 0.5f);
            yield return cs.Title("The arena gate", "After the semi-final", 1.6f);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            StartCoroutine(cs.Shot(() => two + outward * 4.2f + along * 1.2f + Vector3.up * 1.7f, () => two + outward * 3.6f + along * 1f + Vector3.up * 1.5f, () => two + Vector3.up * 1.1f, () => two + Vector3.up * 1.1f, 40f, 36f, 20f, 0.002f));
            yield return cs.Say(Rennick, "So it's you and me tomorrow. Good. I'd hoped it would be.", rp, 0.9f);
            yield return cs.Say(Rennick, "You came over the sea from the west, they say. My father went west, years back. A village with a cave under a hill — he swore something was waking down there.", rp, 1.1f);
            yield return cs.Say(Rennick, "He never came back. Corwin Hale. They gave him a statue instead.", rp, 1.2f);
            StartCoroutine(cs.Shot(() => Head(hero, 1.3f) + (ren.position - hero.position).normalized * -2.2f + Vector3.up * 0.1f, () => Head(hero, 1.3f) + (ren.position - hero.position).normalized * -1.9f,
                                   () => Head(hero, 1.15f), () => Head(hero, 1.15f), 36f, 32f, 3f, 0.002f));
            yield return cs.Say(heroName, "...", HeroPitch, 1.2f);
            StartCoroutine(cs.Shot(() => Head(ren, 1.3f) + (hero.position - ren.position).normalized * -2.2f, () => Head(ren, 1.3f) + (hero.position - ren.position).normalized * -1.9f,
                                   () => Head(ren, 1.15f), () => Head(ren, 1.15f), 36f, 32f, 8f, 0.002f));
            yield return cs.Say(Rennick, "That look. You know something. ...Not here — not tonight, not with half the guild listening at the door.", rp, 1.0f);
            yield return cs.Say(Rennick, "Find me at his statue on Lantern Way before the final. Please.", rp, 1.2f);
            yield return cs.Fade(Color.black, 1f, 1.0f);
        }

        protected override void Finish() { RestoreStage(); if (!CutsceneGallery.Testing) City.VellmarkStory.Mark(City.RulersDay.RennickTalkFlag); }
    }
    /// <summary>
    /// "Ruler's Day" (Day 1, the morning): the festival opens. Bunting over Lantern Way and visitors pouring in, the
    /// stalls round the Market Square, the archery butts and Hob's table on the festival ground, and the herald ringing
    /// his bell under the statue: the Governor speaks at noon, the lists open tomorrow. Ends on the arena's banners.
    /// The city's own people stay where they are: it's their festival.
    /// </summary>
    public class FestivalOpeningCutscene : RulersDayScene
    {
        public static void Play() => Launch<FestivalOpeningCutscene>("Ruler's Day");

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 sq = StatueAt;
            Vector3 herald = Ground(sq + new Vector3(4f, 0f, -15.5f));
            ClearStage(herald, 4f);   // a little room round the herald; the rest of the city goes on with its festival
            cs.Letterbox(true);
            cs.SetVeil(Color.black, 1f);
            AudioDirector.MusicOverride = MusicKind.TitleVellmark;
            var h = Actor("V5_herald", OpponentIntroCutscene.Herald, herald, Color.white); Face(h, Ground(sq + new Vector3(4f, 0f, -4f)));   // to the camera, the square behind him
            var lantern = City.VellmarkMap.MainStreets[0];
            Vector3 street = Ground(new Vector3(lantern[1].x, 0f, lantern[1].y));
            Vector3 games = GameObject.Find("Spot vm_fest_archery") is GameObject g ? g.transform.position : sq + new Vector3(24f, 0f, 16f);
            Vector3 arena = City.Duels.ArenaCenter;
            // the festival's people (2026-11-04: the streets read empty, in the gallery most of all): folk coming up
            // Lantern Way from the harbour, a crowd round the square's stalls, another at the games
            Vector3 harbourEnd = Ground(new Vector3(lantern[0].x, 0f, lantern[0].y));
            Vector3 up = street - harbourEnd; up.y = 0f; float len = up.magnitude; up = len > 0.01f ? up / len : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, up);
            var rng = new System.Random(5);
            for (int i = 0; i < 16; i++)
            {
                float along = len * (0.35f + 0.6f * (float)rng.NextDouble()), off = ((float)rng.NextDouble() * 2f - 1f) * 3.2f;
                Vector3 from = Ground(harbourEnd + up * along + across * off), to = Ground(from + up * 9f);
                var walker = Actor(Townsfolk[rng.Next(Townsfolk.Length)], "Townsperson " + (100 + i), from, Color.white);
                StartCoroutine(Walk(walker, from, to, 9f + (float)rng.NextDouble() * 3f));
            }
            Crowd(sq + new Vector3(0f, 0f, 14f), sq + new Vector3(0f, 0f, 20f), 18, 8f, 320f, 11);
            Crowd(games, games + new Vector3(4f, 0f, 0f), 10, 6f, 200f, 12);

            yield return cs.Title("Ruler's Day", "Vellmark, the first morning", 2.4f);
            StartCoroutine(cs.Fade(Color.black, 0f, 2f));
            // over Lantern Way: bunting, banners, people coming up from the harbour
            yield return cs.Shot(() => street + new Vector3(-12f, 7f, 0f), () => street + new Vector3(-2f, 6.5f, 0f),   // down the middle of the street
                                 () => sq + Vector3.up * 3f, () => sq + Vector3.up * 2f, 50f, 46f, 5f, 0.002f);
            // the square: the stalls, the smoke off the griddle
            yield return cs.Shot(() => sq + new Vector3(-16f, 10f, -4f), () => sq + new Vector3(-10f, 9f, 6f),
                                 () => sq + new Vector3(0f, 1f, 18f), () => sq + new Vector3(4f, 1f, 22f), 48f, 44f, 5f, 0.002f);
            // the festival ground: the butts and Hob's table
            yield return cs.Shot(() => games + new Vector3(-10f, 6f, -10f), () => games + new Vector3(-7f, 5f, -11f),
                                 () => games + Vector3.up, () => games + new Vector3(4f, 1f, 0f), 46f, 42f, 4.5f, 0.002f);
            // the herald and his bell
            StartCoroutine(cs.Shot(() => herald + new Vector3(0.6f, 1.7f, 3.0f), () => herald + new Vector3(0.5f, 1.6f, 2.5f),   // from the fountain's side
                                   () => Head(h, 1.2f), () => Head(h, 1.2f), 42f, 38f, 9f, 0.002f));
            for (int i = 0; i < 3; i++) { AudioDirector.Play(SfxKind.Bell, 0.9f, 1f, herald); yield return Cutscene.Wait(0.55f); }
            float hp = Pitch("npc_c5_herald");
            yield return cs.Say(OpponentIntroCutscene.Herald, "Hear ye, hear ye! Ruler's Day is come! Three days of feast and festival, by the grace of the Ruler and the order of the Governor!", hp, 0.8f);
            yield return cs.Say(OpponentIntroCutscene.Herald, "At noon, the Lady Governor speaks beneath the statue of Aurelian Vane! Tomorrow, the lists — sixteen fighters, and the city's only rank S at the end of it!", hp, 0.8f);
            AudioDirector.Play(SfxKind.Bell, 0.9f, 1f, herald);
            // the arena, its banners up
            yield return cs.Shot(() => arena + new Vector3(2f, 16f, -26f), () => arena + new Vector3(0f, 17f, -22f),   // over the roofs south of it
                                 () => arena + Vector3.up * 4f, () => arena + Vector3.up * 6f, 46f, 42f, 4f, 0.002f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            RestoreStage();
            if (!CutsceneGallery.Testing) City.VellmarkStory.Mark(City.RulersDay.OpeningFlag);
        }
    }
}
