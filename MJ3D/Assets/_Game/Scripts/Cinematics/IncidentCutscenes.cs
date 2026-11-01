using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// After the Blue Flame Rune: slow motion, a low orbit around the Queen burning blue, her death scream and
    /// collapse, the cave shaking and the ceiling coming down, then (seen wide, from above) a circle of cold fire
    /// burns open under the hero — he has no such magic — spins faster and faster, and a white flash takes him. Ends by travelling to Ashvale for the teleport incident.
    /// Skip = same end (she dies, the hero is taken to town).
    /// </summary>
    public class QueenDeathCutscene : StoryScene
    {
        public const string IncidentArrival = "incident";
        public const string QueenDead = "queen_dead";
        SpiderQueen queen;
        Transform hero;
        readonly List<Transform> rocks = new List<Transform>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook() { SpiderQueen.RuneVictory -= OnVictory; SpiderQueen.RuneVictory += OnVictory; }

        static void OnVictory(SpiderQueen q)
        {
            var s = Launch<QueenDeathCutscene>("Queen Death");
            s.queen = q;
        }

        protected override IEnumerator Run()
        {
            yield return null;   // queen is assigned right after Launch
            var h = Hero.Current;
            Vector3 hp = h != null ? h.transform.position : Vector3.zero;
            Vector3 qp = queen != null ? queen.transform.position : hp + Vector3.forward * 6f;
            hero = HeroActor(hp);
            Face(hero, qp);
            AudioDirector.MusicOverride = MusicKind.Boss;
            cs.Letterbox(true);
            cs.SetVeil(Color.black, 0f);   // straight from the fight: no fade
            Time.timeScale = 0.35f;

            // 1 — low orbit around the burning Queen
            yield return cs.Orbit(() => qp, 200f, 260f, 9f, 8f, 0.9f, 1.4f, Vector3.up * 2.2f, 46f, 40f, 4.5f);
            // 2 — she screams and dies
            Audio.AudioDirector.Play(SfxKind.BossRoar, 1f, 0.55f);
            cs.Shake(0.5f);
            if (queen != null) queen.DieScripted();
            SpellVfx.BlueWildfire(qp, 6f);
            Time.timeScale = 1f;
            yield return cs.Shot(() => qp + new Vector3(5.5f, 2.2f, -6.5f), () => qp + new Vector3(4.5f, 1.6f, -5.5f),
                                 () => qp + Vector3.up * 1.6f, () => qp + Vector3.up * 0.6f, 44f, 40f, 2.6f, 0.04f);
            // 3 — the cave shakes, the ceiling comes down
            StartCoroutine(RockFall(hp, qp));
            StartCoroutine(SayAfter(0.4f, heroName, "The whole cave is coming down!", HeroPitch, 0.8f));
            for (int i = 0; i < 8; i++) { cs.Shake(0.25f); yield return Cutscene.Wait(0.35f); }
            yield return cs.Shot(() => hp + new Vector3(-9f, 9f, -9f), () => hp + new Vector3(-6f, 6.5f, -6f),
                                 () => hp + Vector3.up, () => hp + Vector3.up, 50f, 46f, 2.4f, 0.06f);
            // 4 — wide, from above: a circle of cold fire burns open in the floor under the hero, grows and starts to turn
            var circle = VioletCircle(actors, hp, 0.4f);
            var cm = circle.GetComponent<Renderer>().material;
            cm.SetColor("_BaseColor", new Color(1.2f, 2.4f, 3.2f, 1f));   // the rune's cyan first
            SpellVfx.Burst(hp + Vector3.up * 0.4f, 2.5f, new Color(0.45f, 0.85f, 1f));
            StartCoroutine(Grow(circle.transform, 0.4f, 7.5f, 1.8f));
            StartCoroutine(SpinUp(circle.transform, cm, 30f, 520f, 6.5f));
            yield return cs.Shot(() => hp + new Vector3(-7.5f, 9f, -7.5f), () => hp + new Vector3(-6f, 7.5f, -6f),
                                 () => hp + Vector3.up * 0.5f, () => hp + Vector3.up * 0.8f, 50f, 46f, 2.4f, 0.03f);
            // he has no such magic
            StartCoroutine(TurnTo(hero, hp + new Vector3(1f, 0f, -1f), 0.5f));
            StartCoroutine(cs.Shot(() => hp + new Vector3(2.4f, 1.5f, -2.8f), () => hp + new Vector3(1.8f, 1.5f, -2.1f),
                                   () => hp + Vector3.up * 1.3f, () => hp + Vector3.up * 1.4f, 40f, 34f, 2.4f, 0.03f));
            yield return cs.Say(heroName, "What... this isn't mine. Who's doing this?!", HeroPitch, 0.5f);
            // back out wide: it spins faster and faster, a column of light, and he's gone
            StartCoroutine(cs.Shot(() => hp + new Vector3(-6f, 7.5f, -6f), () => hp + new Vector3(-8f, 9.5f, -8f),
                                   () => hp + Vector3.up * 0.8f, () => hp + Vector3.up * 1.5f, 46f, 50f, 2.4f, 0.04f));
            for (int i = 0; i < 6; i++) { SpellVfx.Burst(hp + Vector3.up * (0.4f + i * 0.7f), 1.8f, new Color(0.7f, 0.45f, 1f)); cs.Shake(0.12f); yield return Cutscene.Wait(0.22f); }
            SpellVfx.Burst(hp + Vector3.up, 4f, new Color(0.95f, 0.9f, 1f));
            if (hero != null) hero.gameObject.SetActive(false);
            cs.SetVeil(Color.white, 1f);   // the teleport: a full white flash
            yield return Cutscene.Wait(0.7f);
        }

        /// <summary>The teleport circle turns faster and faster, cyan cooling to violet, its light swelling.</summary>
        IEnumerator SpinUp(Transform t, Material m, float fromDeg, float toDeg, float seconds)
        {
            var l = t != null ? t.GetComponentInChildren<Light>() : null;
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                float k = e / seconds;
                t.Rotate(0f, 0f, Mathf.Lerp(fromDeg, toDeg, k * k) * Time.unscaledDeltaTime, Space.Self);
                if (m != null) m.SetColor("_BaseColor", Color.Lerp(new Color(1.2f, 2.4f, 3.2f, 1f), new Color(2.2f, 0.9f, 3.6f, 1f), k) * (1f + k * 0.8f));
                if (l != null) { l.intensity = Mathf.Lerp(3f, 9f, k); l.range = Mathf.Lerp(8f, 14f, k); }
                yield return null;
            }
        }

        IEnumerator Grow(Transform t, float from, float to, float seconds)
        {
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                t.localScale = Vector3.one * Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, e / seconds));
                yield return null;
            }
        }

        IEnumerator RockFall(Vector3 hp, Vector3 qp)
        {
            var rock = new Material(Core.ShaderLibrary.Lit);
            rock.SetColor("_BaseColor", new Color(0.3f, 0.28f, 0.26f));
            for (int i = 0; i < 26; i++)
            {
                Vector3 c = Vector3.Lerp(hp, qp, Random.value) + new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-9f, 9f));
                var r = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(r.GetComponent<Collider>());
                r.transform.SetParent(actors, false);
                r.transform.localScale = new Vector3(Random.Range(0.5f, 1.4f), Random.Range(0.4f, 1f), Random.Range(0.5f, 1.4f));
                r.GetComponent<Renderer>().sharedMaterial = rock;
                StartCoroutine(Drop(r.transform, c + Vector3.up * 12f, c + Vector3.up * 0.3f, Random.Range(0.45f, 0.75f)));
                yield return Cutscene.Wait(Random.Range(0.05f, 0.18f));
            }
        }

        IEnumerator Drop(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                float k = e / seconds;
                t.position = Vector3.Lerp(from, to, k * k);
                t.Rotate(200f * Time.unscaledDeltaTime, 90f * Time.unscaledDeltaTime, 0f);
                yield return null;
            }
            if (t == null) yield break;
            t.position = to;
            SpellVfx.Burst(to, 1.4f, new Color(0.45f, 0.4f, 0.35f));
        }

        protected override void Finish()
        {
            Time.timeScale = 1f;
            if (queen != null && !queen.IsDead) queen.DieScripted();
            var h = Hero.Current;
            if (h != null) { h.Damageable.Invulnerable = false; h.RestoreAll(); }
            var s = GameSession.Current;
            if (s != null)
            {
                s.Flags.Set(QueenDead, true);
                if (!CutsceneGallery.Testing) s.Travel(GameSession.TownScene, IncidentArrival);   // the gallery plays each scene on its own
            }
        }
    }

    /// <summary>
    /// The teleportation incident. The hero lands by the well, dazed; everyone is out by the cave yard staring up
    /// at the orb, which now spits lightning. Panic. {love} finds him in the crowd. The orb bursts: lightning
    /// strikes the ground, the shockwave rushes into the camera, the villagers dissolve into violet light one by
    /// one — she is the last he sees. White-out, then the end of Chapter I.
    /// </summary>
    public class IncidentCutscene : StoryScene
    {
        /// <summary>Set when the incident happened in daylight (the chapter-end card words it the same way; older saves: night).</summary>
        public const string DayFlag = "incident_by_day";
        public static string Subtitle => GameSession.Current != null && GameSession.Current.Flags.Has(DayFlag)
            ? "Ashvale, the day everyone was scattered" : "Ashvale, the night everyone was scattered";
        public const string IncidentDone = "incident_done";
        static readonly Vector3 Landing = new Vector3(2.5f, 0f, -2.5f);
        Transform hero, love;
        Vector3 crowdC, stop;
        static Vector3 G(Vector3 p) => Desert.Sandworm.Ground(p);
        readonly List<Transform> crowd = new List<Transform>();

        public static void Play()
        {
            var s = Launch<IncidentCutscene>("Incident");
            if (Cutscene.Current != null) Cutscene.Current.SetVeil(Color.white, 1f);
        }

        protected override IEnumerator Run()
        {
            var orb = SkyOrb.Current;
            Vector3 orbPos = SkyOrb.Anchor;
            // everything is staged around the orb's spot over the Hollow path: the crowd gathers on the village
            // side of it, the hero comes running from the well and stops behind them
            Vector3 orbG = G(new Vector3(orbPos.x, 0f, orbPos.z));
            Vector3 toVillage = Landing - orbG; toVillage.y = 0f; toVillage.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toVillage);
            float baseDeg = Mathf.Atan2(toVillage.x, toVillage.z) * Mathf.Rad2Deg;
            crowdC = G(orbG + toVillage * 8f);
            stop = G(orbG + toVillage * 12.5f + side * 1.2f);
            hero = HeroActor(Landing);
            Face(hero, orbPos);
            Color[] cloth = { new Color(0.55f, 0.36f, 0.3f), new Color(0.35f, 0.45f, 0.6f), new Color(0.5f, 0.55f, 0.35f), new Color(0.65f, 0.55f, 0.4f),
                              new Color(0.45f, 0.35f, 0.55f), new Color(0.6f, 0.5f, 0.45f), new Color(0.4f, 0.5f, 0.5f), new Color(0.75f, 0.4f, 0.35f),
                              new Color(0.35f, 0.35f, 0.4f), new Color(0.85f, 0.85f, 0.8f), new Color(0.55f, 0.5f, 0.45f) };
            string[] names = { "Hobb", "Odo", "Tobin", "Pip", "Selwyn", "Brannoc", "Ahrin", "Marta", "Garrick", "Sister Elowen", "Old Fennick" };   // Ashvale's own people, each in their own model
            var spots = Ring(orbG, names.Length, 7.2f, baseDeg - 65f, 130f);
            for (int i = 0; i < names.Length; i++)
            {
                float back = (i % 2) * 1.6f;   // two loose rows
                var v = Villager(names[i], G(spots[i] + toVillage * back + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f))), cloth[i], Random.Range(0.92f, 1.06f));
                Face(v, orbPos);
                crowd.Add(v);
            }
            love = Villager(Romance.Name, G(crowdC + side * 3.6f + toVillage * 1.5f), Romance.Cloth, 0.95f);
            Face(love, orbPos);

            if (GameSession.Current != null) GameSession.Current.Flags.Set(DayFlag, !IsNight);
            var fill = new GameObject("Orb Fill").AddComponent<Light>();
            fill.transform.SetParent(actors, false); fill.transform.position = orbPos + toVillage * 4f + Vector3.up * 1.5f;
            fill.type = LightType.Point; fill.color = new Color(0.62f, 0.4f, 1f); fill.range = 30f; fill.intensity = 2.2f; fill.shadows = LightShadows.None;
            AudioDirector.MusicOverride = MusicKind.Boss;
            AudioDirector.AmbienceOverride = IsNight ? AmbienceKind.Night : AmbienceKind.Village;
            if (orb != null) { orb.Crackle = 0.45f; orb.GrowRate = 0.12f; orb.ReplayGrowth(SkyOrb.StageRadius(3)); }   // since the Queen it swells to its full size
            cs.Letterbox(true);

            // 1 — out of the white: the hero by the well, dazed
            StartCoroutine(cs.Fade(Color.white, 0f, 2.2f));
            yield return cs.Shot(() => Landing + new Vector3(2.2f, 1.2f, -2.6f), () => Landing + new Vector3(1.6f, 1.4f, -1.9f),
                                 () => Landing + Vector3.up * 1.3f, () => Landing + Vector3.up * 1.5f, 40f, 34f, 3f, 0.04f);
            yield return cs.Say(heroName, "Ashvale...? I was in the Hollow. How did I...", HeroPitch, 0.8f);
            StartCoroutine(SayAfter(0.2f, "Voices", "It's growing! It's GROWING!", 1.15f, 0.6f));
            StartCoroutine(TurnTo(hero, orbPos, 0.8f));
            // 2 — he runs toward the shouting
            StartCoroutine(Walk(hero, Landing, stop, 5.5f));
            yield return cs.Shot(() => Landing - toVillage * 2f - side * 3.5f + Vector3.up * 2.4f, () => stop + toVillage * 5f - side * 3f + Vector3.up * 2.6f,
                                 () => hero.position + Vector3.up * 1.2f, () => orbPos, 44f, 46f, 5.5f, 0.03f);
            // 3 — the yard: everyone staring up at the crackling orb
            if (orb != null) orb.Crackle = 0.7f;
            Vector3 lookUp = (orbPos - crowdC) * 0.55f;
            yield return cs.Orbit(() => crowdC, baseDeg - 25f, baseDeg + 15f, 9f, 8f, 1.2f, 1.6f, lookUp, 50f, 46f, 4f);
            StartCoroutine(SayAfter(0f, "Marta", "Get the children inside! INSIDE!", Pitch("npc_marta"), 0.4f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say("Sister Elowen", "Pray with me. Please, everyone, pray!", Pitch("npc_elowen"), 0.4f);
            // 4 — she finds him
            StartCoroutine(Walk(love, love.position, stop + new Vector3(0.8f, 0f, 0.9f), 1.6f));
            StartCoroutine(TurnTo(hero, love.position + Vector3.forward, 0.4f, 1.2f));
            yield return Cutscene.Wait(1.2f);
            StartCoroutine(cs.Shot(() => OverShoulder(hero, love, 1.0f, 2.5f, 1.95f), () => OverShoulder(hero, love, 0.9f, 2.1f, 1.9f),
                                   () => Head(love, 1.35f), () => Head(love, 1.4f), 36f, 30f, 5f, 0.03f));
            Face(love, hero.position);
            yield return cs.Say(Romance.Name, N("{name}! You're alive! We heard the hill scream and then that thing started... What is it?!"), Pitch(Romance.NpcId), 0.5f);
            yield return cs.Say(heroName, "I don't know. Stay behind me. Everyone, get back from the yard!", HeroPitch, 0.4f);
            // 5 — behind the hero, toward the orb: it swells and bursts
            if (orb != null) orb.Crackle = 1f;
            Vector3 behind = stop + toVillage * 3f - side * 0.9f + Vector3.up * 1.6f;
            StartCoroutine(cs.Shot(() => behind, () => behind + new Vector3(0.6f, 0.2f, 0.7f), () => orbPos + Vector3.down * 2f, () => orbPos, 50f, 44f, 3.2f, 0.04f));
            for (int i = 0; i < 6; i++)
            {
                Vector2 r = Random.insideUnitCircle * 5f;
                Vector3 g = G(orbG + new Vector3(r.x, 0f, r.y)) + Vector3.up * 0.1f;
                SpellVfx.Bolt(orbPos + Random.onUnitSphere * 2f, g, new Color(0.75f, 0.5f, 1f), true);
                cs.Shake(0.25f);
                yield return Cutscene.Wait(0.45f);
            }
            // the burst: lightning into the ground, then the shockwave rushes at us
            SpellVfx.Bolt(orbPos, orbG + Vector3.up * 0.1f, new Color(0.85f, 0.65f, 1f), true);
            SpellVfx.Burst(orbG + Vector3.up * 0.5f, 6f, new Color(0.65f, 0.35f, 1f));
            if (orb != null) StartCoroutine(Collapse(orb));
            cs.Shake(1f);
            Audio.AudioDirector.Play(SfxKind.BossRoar, 1f, 0.4f);
            StartCoroutine(Shockwave(orbG, behind));
            yield return cs.Fade(new Color(0.85f, 0.75f, 1f), 0.65f, 0.5f);
            Time.timeScale = 0.4f;
            yield return cs.Fade(new Color(0.85f, 0.75f, 1f), 0.1f, 0.6f);
            // 6 — they vanish one by one; she is the last
            StartCoroutine(cs.Shot(() => OverShoulder(hero, love, 1.0f, 2.7f, 1.95f), () => OverShoulder(hero, love, 0.9f, 2.1f, 1.9f),
                                   () => Head(love, 1.3f), () => Head(love, 1.4f), 40f, 30f, 6f, 0.03f));
            foreach (var v in crowd) { StartCoroutine(Vanish(v, Random.Range(0f, 1.6f))); }
            StartCoroutine(SayAfter(0.6f, Romance.Name, N("{name}!"), Pitch(Romance.NpcId), 0.3f));
            yield return Cutscene.Wait(1.4f);
            yield return cs.Say(heroName, N("{love}! Take my hand... hold on!"), HeroPitch, 0.2f);
            yield return Vanish(love, 0f, true);
            yield return Cutscene.Wait(0.7f);
            // the hero is taken last: a full white-out that doesn't come back
            SpellVfx.Burst(hero.position + Vector3.up, 2.2f, new Color(1f, 0.95f, 1f));
            cs.SetVeil(Color.white, 1f);
            if (hero != null) hero.gameObject.SetActive(false);
            Time.timeScale = 1f;
            yield return Cutscene.Wait(1.2f);
            yield return cs.Title("THE TELEPORTATION INCIDENT", Subtitle, 2.2f);
        }

        IEnumerator Collapse(SkyOrb orb)
        {
            for (float e = 0f; e < 0.6f; e += Time.unscaledDeltaTime) { if (orb == null) yield break; orb.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.2f, e / 0.6f); yield return null; }
            if (orb != null) orb.gameObject.SetActive(false);
        }

        IEnumerator Shockwave(Vector3 from, Vector3 cameraPos)
        {
            // a ring of violet light racing along the ground toward the camera
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(actors, false);
            q.transform.position = from + Vector3.up * 0.4f;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var m = new Material(VfxAssets.Mat(VfxAssets.Ring, VfxBlend.Additive, 1f));
            m.SetColor("_BaseColor", new Color(2.2f, 1.2f, 4f, 1f));
            AI.BossTelegraphs.NoSoft(m);
            q.GetComponent<Renderer>().sharedMaterial = m;
            float dist = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(cameraPos.x, 0f, cameraPos.z)) + 6f;
            for (float e = 0f; e < 0.7f; e += Time.unscaledDeltaTime)
            {
                if (q == null) yield break;
                q.transform.localScale = Vector3.one * Mathf.Lerp(1f, dist * 2.4f, e / 0.7f);
                q.transform.position = from + Vector3.up * Mathf.Lerp(0.4f, 1.6f, e / 0.7f);
                yield return null;
            }
            if (q != null) Destroy(q);
        }

        IEnumerator Vanish(Transform t, float delay, bool fullFlash = false)
        {
            yield return Cutscene.Wait(delay);
            if (t == null) yield break;
            SpellVfx.Burst(t.position + Vector3.up, 1.3f, new Color(0.65f, 0.35f, 1f));
            SpellVfx.Burst(t.position + Vector3.up, 2.2f, new Color(1f, 0.95f, 1f));
            StartCoroutine(FlashLight(t.position + Vector3.up * 1.2f));
            if (fullFlash) StartCoroutine(WhiteFlash());
            Vector3 s = t.localScale;
            for (float e = 0f; e < 0.45f; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                float k = e / 0.45f;
                t.localScale = new Vector3(s.x * (1f - k), s.y * (1f + k * 0.6f), s.z * (1f - k));
                t.position += Vector3.up * Time.unscaledDeltaTime * 2f;
                yield return null;
            }
            if (t != null) t.gameObject.SetActive(false);
        }

        /// <summary>The teleport takes someone: a burst of white light where they stood.</summary>
        IEnumerator FlashLight(Vector3 at)
        {
            var go = new GameObject("Teleport Flash"); go.transform.SetParent(actors, false); go.transform.position = at;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.95f, 0.9f, 1f); l.range = 9f; l.shadows = LightShadows.None;
            for (float e = 0f; e < 0.5f; e += Time.unscaledDeltaTime) { if (l == null) yield break; l.intensity = Mathf.Lerp(9f, 0f, e / 0.5f); yield return null; }
            if (go != null) Destroy(go);
        }

        /// <summary>The whole screen goes white for an instant (she, then the hero, are taken).</summary>
        IEnumerator WhiteFlash()
        {
            cs.SetVeil(Color.white, 1f);
            yield return Cutscene.Wait(0.12f);
            yield return cs.Fade(Color.white, 0f, 0.4f);
        }

        protected override void Finish()
        {
            Time.timeScale = 1f;
            var orb0 = SkyOrb.Current; if (orb0 != null) orb0.GrowRate = 0.6f;
            var s = GameSession.Current;
            if (s == null) return;
            s.Flags.Set(IncidentDone, true);
            s.Flags.Set(Dialogue.StoryFlags.ChapterDone, true);
            var orb = SkyOrb.Current; if (orb != null) orb.gameObject.SetActive(false);
            if (CutsceneGallery.Testing) return;   // no quest hand-in / ending screen when only watching
            // the Queen's quest is complete: rewards land in the pack (Brannoc is... somewhere)
            var def = Quests.HeroQuests.Find("q_main_queen");
            if (def != null && s.Quests.StateOf(def.id) == Quests.QuestState.Complete) s.CompleteQuest(def.id);
            else EventBus.Publish(new ChapterEndedEvent { chapter = 1 });
        }
    }
}
