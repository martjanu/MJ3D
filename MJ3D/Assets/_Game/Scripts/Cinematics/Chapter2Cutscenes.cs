using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Desert;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Shared bits for the Chapter II story scenes (village spots, terrain heights, sand, worms).</summary>
    public abstract class SunscarScene : StoryScene
    {
        protected override bool DesertPeople => true;

        protected static readonly Color SandColor = new Color(0.82f, 0.66f, 0.42f);
        protected static readonly Color ElderCloth = new Color(0.86f, 0.82f, 0.74f);
        protected static readonly Color[] Cloths =
        {
            new Color(0.75f, 0.42f, 0.25f), new Color(0.35f, 0.5f, 0.62f), new Color(0.7f, 0.62f, 0.35f),
            new Color(0.55f, 0.3f, 0.4f), new Color(0.45f, 0.55f, 0.35f), new Color(0.8f, 0.72f, 0.6f),
        };
        protected const string Elder = "Elder Oshane";
        protected static float ElderPitch => Pitch("npc_oshane");

        protected static Vector3 Village => DesertClimate.Current != null ? DesertClimate.Current.villageCenter : Vector3.zero;
        protected static Vector3 G(Vector3 p) => Sandworm.Ground(p);
        protected static Vector3 G(float x, float z) => Sandworm.Ground(new Vector3(x, 0f, z));

        /// <summary>Terrain height only (far out in the dunes, past the walkable sand).</summary>
        protected static Vector3 T(float x, float z)
        {
            var t = Terrain.activeTerrain;
            float y = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
            return new Vector3(x, y, z);
        }

        protected IEnumerator Puffs(Vector3 at, float radius, float seconds, float every = 0.12f)
        {
            for (float t = 0f; t < seconds; t += every)
            {
                VFX.SpellVfx.Burst(at + Random.insideUnitSphere * radius + Vector3.up * 0.2f, 1.2f, SandColor);
                yield return Cutscene.Wait(every);
            }
        }

        protected IEnumerator Rumble(float seconds, float strength, float pitch = 0.3f)
        {
            AudioDirector.Play(SfxKind.BossRoar, Mathf.Clamp01(0.35f + strength * 0.5f), pitch);
            float nextHeave = 0f;
            for (float t = 0f; t < seconds; t += 0.25f)
            {
                if (t >= nextHeave) { AudioDirector.Play(SfxKind.Rumble, Mathf.Clamp01(0.55f + strength * 0.35f), Random.Range(0.8f, 1f)); nextHeave = t + 2.2f; }   // the ground itself
                cs.Shake(strength * 0.35f);
                yield return Cutscene.Wait(0.25f);
            }
        }

        /// <summary>A worm breaching: out of the sand at <paramref name="at"/> in a great arc toward <paramref name="faceTo"/>
        /// and back in, the tail following it down (<paramref name="stay"/> stretches the arc a little).</summary>
        protected IEnumerator WormBurst(Vector3 at, Vector3 faceTo, float stay, float delay = 0f)
        {
            yield return Cutscene.Wait(delay);
            at = Chapter2Story.FlatGround(at);
            Vector3 dir = faceTo - at; dir.y = 0f; if (dir.sqrMagnitude < 0.5f) dir = Random.insideUnitSphere; dir.y = 0f; dir.Normalize();
            Vector3 to = Chapter2Story.FlatGround(at + dir * Random.Range(13f, 19f) * (0.85f + stay * 0.1f));
            var w = Chapter2Story.DecorWorm(at);
            w.transform.SetParent(actors, true);
            cs.Shake(0.3f);
            yield return w.Breach(at, to, Random.Range(7f, 10f), Random.Range(14f, 18f));
            if (w != null) Destroy(w.gameObject);
        }

        /// <summary>A worm rearing straight up (to snatch someone, or to show itself), alive, then plunging forward.</summary>
        protected IEnumerator WormRear(Vector3 at, Vector3 faceTo, float stay, float delay = 0f)
        {
            yield return Cutscene.Wait(delay);
            at = Chapter2Story.FlatGround(at);
            var w = Chapter2Story.DecorWorm(at);
            w.transform.SetParent(actors, true);
            cs.Shake(0.4f);
            yield return w.Emerge(at, faceTo, stay, true);
            if (w != null) Destroy(w.gameObject);
        }

        /// <summary>A villager caught by a worm: dust, and they're gone.</summary>
        protected IEnumerator Taken(Transform v, float delay)
        {
            yield return Cutscene.Wait(delay);
            yield return Eaten(v, 0.4f);
        }

        /// <summary>Swallowed whole: the sand boils under them, the worm comes straight up and they're flung into its jaws. Nothing is left.</summary>
        protected IEnumerator Eaten(Transform v, float boil = 0.7f)
        {
            if (v == null) yield break;
            Vector3 at = Chapter2Story.FlatGround(v.position);
            for (float t = 0f; t < boil; t += 0.1f)
            {
                VFX.SpellVfx.Burst(at + Random.insideUnitSphere * 1.2f + Vector3.up * 0.1f, 1f, SandColor);
                cs.Shake(0.05f);
                yield return Cutscene.Wait(0.1f);
            }
            AudioDirector.Play(SfxKind.VoiceE, 0.9f, 1.85f, at);
            StartCoroutine(WormRear(at, at + v.forward * 2f, 1.6f));   // straight up under them: swallowed in the air
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                if (v == null) yield break;
                float k = t / 0.6f;
                v.position = at + Vector3.up * Mathf.Lerp(0f, 7.5f, Mathf.Sqrt(k));
                v.Rotate(Time.unscaledDeltaTime * 420f, Time.unscaledDeltaTime * 700f, 0f);
                yield return null;
            }
            if (v != null)
            {
                AudioDirector.Play(SfxKind.Eat, 1f, 0.5f, v.position);
                VFX.SpellVfx.Burst(v.position, 1.2f, new Color(0.55f, 0.08f, 0.06f));
                v.gameObject.SetActive(false);
            }
        }

        protected IEnumerator StormTo(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                DesertClimate.CinematicStorm = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            DesertClimate.CinematicStorm = to;
        }

        protected Transform Bundle(Transform carrier)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(b.GetComponent<Collider>());
            b.name = "Rolled Tent";
            b.transform.SetParent(carrier, false);
            b.transform.localPosition = new Vector3(0f, 1.05f, 0.32f);
            b.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            b.transform.localScale = new Vector3(0.32f, 0.45f, 0.32f);
            var m = new Material(Core.ShaderLibrary.Lit); m.SetColor("_BaseColor", new Color(0.55f, 0.38f, 0.22f));
            b.GetComponent<Renderer>().sharedMaterial = m;
            return b.transform;
        }

        /// <summary>A side-on spot looking at two actors talking (between their heads, a few metres out).</summary>
        protected static Vector3 TwoShot(Transform a, Transform b, float dist)
        {
            Vector3 d = b.position - a.position; d.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward);
            return Mid(a, b) + side * dist + Vector3.up * 0.3f;
        }

        protected static Vector3 Mid(Transform a, Transform b) => (a.position + b.position) * 0.5f + Vector3.up * 1.25f;

        /// <summary>A camera spot in front of an actor's face (a little to one side).</summary>
        protected static Vector3 Front(Transform t, float dist, float side = 0.8f, float h = 1.5f)
            => t.position + t.forward * dist + t.right * side + Vector3.up * h;

        protected void Attack(Transform actor)
        {
            var a = actor != null ? actor.GetComponent<Player.CharacterAnimator>() : null;
            if (a != null && a.Animator != null) a.Animator.SetTrigger("Attack");
        }
    }

    // ======================================================================================================

    /// <summary>"The Lay of the Land" handed in: a wall of sand rolls in from the south and settles over the Sunscar.</summary>
    public class StormRollsIn : SunscarScene
    {
        public static void Play() { if (!Cutscene.Active) Launch<StormRollsIn>("Storm Rolls In"); }

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 v = Village;
            var hero = HeroActor(Player.Hero.Current != null ? Player.Hero.Current.transform.position : G(v + new Vector3(0f, 0f, 20f)));
            var a = Villager("Goatherd", G(v + new Vector3(4f, 0f, -14f)), Cloths[0]);
            var b = Villager("Weaver", G(v + new Vector3(-3f, 0f, -16f)), Cloths[1]);
            Face(a, v + new Vector3(0f, 0f, -80f)); Face(b, v + new Vector3(0f, 0f, -80f));
            DesertClimate.CinematicStorm = 0f;
            DesertClimate.CinematicWall = true;   // the storm closes round Sunwell, just past its walls
            AudioDirector.MusicOverride = MusicKind.DesertNight;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.6f));

            // 1 — two villagers at the south gate, staring
            Vector3 gate = v + new Vector3(0f, 0f, -44f);
            StartCoroutine(cs.Shot(() => G(v + new Vector3(2f, 0f, -6f)) + Vector3.up * 2.2f, () => G(v + new Vector3(1f, 0f, -9f)) + Vector3.up * 2f,
                                   () => Head(a), () => gate + Vector3.up * 3f, 46f, 42f, 3.2f, 0.01f));
            yield return Cutscene.Wait(1f);
            yield return cs.Say("Goatherd", "Look — the south! The whole sky is coming!", 1.15f, 1f);

            // 2 — over the wall: the storm rolls in
            StartCoroutine(StormTo(0f, 0.85f, 6f));
            StartCoroutine(Rumble(2.5f, 0.25f, 0.6f));
            StartCoroutine(cs.Shot(() => gate + new Vector3(-6f, 6f, 10f), () => gate + new Vector3(-4f, 8f, 6f),
                                   () => gate + new Vector3(0f, 6f, -60f), () => gate + new Vector3(0f, 10f, -40f), 50f, 56f, 5.5f, 0.02f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say(Elder, "Get the goats inside! Cover the wells!", ElderPitch, 1.4f);

            // 3 — the hero and the villagers as the sand blows through
            StartCoroutine(Walk(a, a.position, G(v + new Vector3(10f, 0f, 2f)), 3f));
            StartCoroutine(Walk(b, b.position, G(v + new Vector3(-12f, 0f, 0f)), 3.2f));
            Face(hero, gate);
            StartCoroutine(cs.Shot(() => Front(hero, 3.2f, 1f, 1.7f), () => Front(hero, 2.6f, 0.8f, 1.6f),
                                   () => Head(hero), () => Head(hero), 40f, 36f, 4f, 0.02f));
            yield return cs.Say(heroName, "Is it always like this out here?", HeroPitch, 1.1f);
            yield return cs.Say(Elder, "No, child. This one smells wrong. It won't blow over in a day... maybe not in a season.", ElderPitch, 1.6f);
        }

        protected override void Finish()
        {
            DesertClimate.CinematicStorm = null;
            DesertClimate.CinematicWall = false;
            Core.UIMessageEvent.Show("A great sandstorm settles over the Sunscar. Out in the dunes, goggles help.", new Color(1f, 0.85f, 0.55f));
        }
    }

    // ======================================================================================================

    /// <summary>
    /// A boss handed in: the ground shakes. Small (after the Mummy Priest): the villagers don't know what to make of it.
    /// Big (after the Serpent): the storm thickens, the whole village shakes, and something huge rises in the haze.
    /// </summary>
    public class Tremor : SunscarScene
    {
        bool big;

        public static void Play(bool big)
        {
            if (Cutscene.Active) return;
            var s = Launch<Tremor>(big ? "Great Quake" : "Tremor");
            s.big = big;
        }

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 v = Village;
            var h = Player.Hero.Current;
            Vector3 hp = h != null ? h.transform.position : G(v + new Vector3(0f, 0f, 20f));
            var hero = HeroActor(hp);
            DesertClimate.CinematicStorm = big ? 0.7f : 0.5f;
            DesertClimate.CinematicWall = true;
            AudioDirector.MusicOverride = MusicKind.DesertNight;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.5f));

            // 1 — on the hero: the sand starts to shiver
            StartCoroutine(cs.Shot(() => Front(hero, 3.4f, 1.2f, 1.8f), () => Front(hero, 2.8f, 1f, 1.6f),
                                   () => Head(hero, 1f), () => Head(hero, 1.2f), 42f, 38f, 3.5f, 0.02f));
            StartCoroutine(Rumble(big ? 3.4f : 2.2f, big ? 1.4f : 0.85f, big ? 0.22f : 0.3f));
            StartCoroutine(Puffs(hp, 5f, big ? 3f : 2f, 0.1f));
            yield return Cutscene.Wait(1f);
            yield return cs.Say(heroName, big ? "Again — and harder!" : "...The ground is moving?", HeroPitch, 1f);

            // 2 — Sunwell's plaza: villagers stumble
            var vs = new List<Transform>();
            var spots = Ring(v + new Vector3(0f, 0f, 6f), 4, 10f, 120f, 120f);
            for (int i = 0; i < spots.Count; i++) { var t = Villager("Villager " + i, G(spots[i]), Cloths[i % Cloths.Length]); Face(t, v); vs.Add(t); }
            StartCoroutine(cs.Shot(() => G(v + new Vector3(-14f, 0f, -12f)) + Vector3.up * 5f, () => G(v + new Vector3(-10f, 0f, -10f)) + Vector3.up * 4f,
                                   () => v + new Vector3(0f, 1.2f, 4f), () => v + new Vector3(0f, 1.4f, 6f), 48f, 44f, big ? 7f : 5.5f, 0.03f));
            StartCoroutine(Rumble(big ? 3f : 1.8f, big ? 1.3f : 0.75f, 0.26f));
            StartCoroutine(TopplesTotem(big ? 0.6f : 0.9f));
            StartCoroutine(Puffs(v + new Vector3(0f, 0f, 6f), 12f, big ? 3f : 1.5f, 0.08f));
            for (int i = 0; i < vs.Count; i++) StartCoroutine(TurnTo(vs[i], vs[i].position + Random.insideUnitSphere * 5f, 0.4f, 0.2f * i));
            yield return Cutscene.Wait(0.8f);
            if (!big)
            {
                yield return cs.Say("Villager", "Did you feel that?!", 1.2f, 0.9f);
                yield return cs.Say("Villager", "The sand doesn't shake. Not in my whole life, it hasn't.", 0.9f, 1.1f);
                yield return cs.Say(Elder, "The old songs say the Sunscar sleeps on top of things that should stay asleep...", ElderPitch, 1.6f);
                yield return cs.Say(Elder, "...Old songs. Back to work, all of you.", ElderPitch, 1.1f);
            }
            else
            {
                // 3 — in the storm beyond the wall: something huge rises
                StartCoroutine(StormTo(0.7f, 0.9f, 3f));
                Vector3 far = G(v + new Vector3(-7f, 0f, -51f));   // at the edge of the storm wall: a shape you can just make out
                StartCoroutine(WormRear(far, v, 2.4f));
                StartCoroutine(cs.Shot(() => G(v + new Vector3(4f, 0f, -30f)) + Vector3.up * 3.5f, () => G(v + new Vector3(3f, 0f, -34f)) + Vector3.up * 3f,
                                       () => far + Vector3.up * 4f, () => far + Vector3.up * 9f, 46f, 40f, 4.5f, 0.04f));
                yield return Cutscene.Wait(1.2f);
                yield return cs.Say("Villager", "There! In the storm — something huge!", 1.25f, 1f);
                yield return Cutscene.Wait(1f);
                StartCoroutine(cs.Shot(() => Front(hero, 3f, 1f, 1.7f), () => Front(hero, 2.5f, 0.8f, 1.6f),
                                       () => Head(hero), () => Head(hero), 38f, 35f, 6f, 0.02f));
                yield return cs.Say(Elder, "That was no quake. Something is waking under the dunes, and it is hungry.", ElderPitch, 1.4f);
                yield return cs.Say(Elder, "Finish what you must, child. Gather what you need for the crossing — and come to me.", ElderPitch, 1.5f);
                yield return cs.Say(heroName, "...I won't leave you to that thing.", HeroPitch, 1.2f);
            }
        }

        Transform fallen;
        Quaternion fallenRot;

        /// <summary>One of the plaza's carved totems (the winged one that looks like a cross) shakes and crashes down.</summary>
        IEnumerator TopplesTotem(float delay)
        {
            yield return Cutscene.Wait(delay);
            var village = GameObject.Find("Sunwell Village");
            if (village == null) yield break;
            var totems = new List<Transform>();
            foreach (Transform t in village.transform) if (t.name == "Totem") totems.Add(t);
            if (totems.Count == 0) yield break;
            // the one the camera is looking at right now
            Transform pick = totems[0];
            var cam = Camera.main;
            if (cam != null)
            {
                float best = -2f;
                foreach (var t in totems)
                {
                    Vector3 to = (t.position + Vector3.up * 2.5f - cam.transform.position).normalized;
                    float d = Vector3.Dot(cam.transform.forward, to);
                    if (d > best) { best = d; pick = t; }
                }
            }
            fallen = pick; fallenRot = pick.rotation;
            Quaternion r0 = pick.rotation;
            for (float e = 0f; e < 0.9f; e += Time.unscaledDeltaTime)   // it rocks on its base
            {
                if (pick == null) yield break;
                pick.rotation = r0 * Quaternion.Euler(Mathf.Sin(e * 30f) * 4f, 0f, Mathf.Cos(e * 26f) * 4f);
                yield return null;
            }
            Vector3 dir = Vector3.Cross(Vector3.up, (Village - pick.position).normalized);   // falls across the plaza edge
            Quaternion target = Quaternion.AngleAxis(84f, dir) * r0;
            for (float e = 0f; e < 1f; e += Time.unscaledDeltaTime / 0.75f)
            {
                if (pick == null) yield break;
                pick.rotation = Quaternion.Slerp(r0, target, e * e);   // slow, then crashing down
                yield return null;
            }
            if (pick == null) yield break;
            pick.rotation = target;
            cs.Shake(0.6f);
            AudioDirector.Play(SfxKind.TrapSpikes, 0.9f, 0.5f, pick.position);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.75f, pick.position);   // the carved stone landing
            Vector3 head = pick.position + (target * Vector3.up) * 4f;
            for (int i = 0; i < 4; i++) VFX.SpellVfx.Burst(Vector3.Lerp(pick.position, head, i / 3f) + Vector3.up * 0.3f, 1.6f, SandColor);
        }

        protected override void Finish()
        {
            DesertClimate.CinematicStorm = null;
            DesertClimate.CinematicWall = false;
            if (fallen != null) fallen.rotation = fallenRot;   // the village is put right again
            Core.UIMessageEvent.Show(big ? "Something is moving beneath the Sunscar. Gather your outfit and speak with Elder Oshane."
                                         : "A tremor shook the Sunscar. Nobody in Sunwell knows why.", new Color(1f, 0.85f, 0.55f));
        }
    }

    // ======================================================================================================

    /// <summary>The Elder digs for her tent — and the worms come out of the storm on every side. The stand begins.</summary>
    public class SiegeOpening : SunscarScene
    {
        protected override bool TravelOutfit => true;
        Transform elder;

        public static void Play(Transform elder)
        {
            var s = Launch<SiegeOpening>("Siege");
            s.elder = elder;
        }

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 v = Village;
            Vector3 hs = G(VillageSiege.HeroSpot), es = G(VillageSiege.ElderSpot);
            var hero = HeroActor(hs);
            Face(hero, es);
            if (elder != null) { elder.position = es; Face(elder, es + new Vector3(1f, 0f, 1f)); }
            DesertClimate.CinematicStorm = 0.55f;
            AudioDirector.MusicOverride = MusicKind.DesertNight;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.5f));

            // 1 — the Elder at her chest
            StartCoroutine(cs.Shot(() => es + new Vector3(3.4f, 1.8f, -0.8f), () => es + new Vector3(2.8f, 1.7f, -0.4f),
                                   () => Head(elder, 1.1f), () => Head(elder, 1.2f), 40f, 36f, 3.5f, 0.01f));
            var helper = Villager("Kesh", G(es + new Vector3(-3.6f, 0f, -2.6f)), Cloths[3]);
            Face(helper, es);
            yield return cs.Say(Elder, "The tent is in here somewhere, under forty years of rugs and—", ElderPitch, 0.5f);
            yield return cs.Say("Kesh", "Let me help you lift that, Elder—", 1.1f, 0.3f);

            // 1b — the ground boils under Kesh; the hero turns and sees him taken
            StartCoroutine(Rumble(1.6f, 0.5f, 0.28f));
            StartCoroutine(TurnTo(hero, helper.position, 0.35f, 0.2f));
            Vector3 kp = helper.position;
            // wide and from the side: the hero in front, Kesh beyond, room above him for the worm
            Vector3 hk = kp - hs; hk.y = 0f; hk.Normalize();
            Vector3 sideK = Vector3.Cross(Vector3.up, hk);
            Vector3 camK = (hs + kp) * 0.5f - sideK * 9f - hk * 2f + Vector3.up * 2.6f;
            StartCoroutine(cs.Shot(() => camK, () => camK - sideK * 1.5f + Vector3.up * 1.2f,
                                   () => kp + Vector3.up * 1.6f, () => kp + Vector3.up * 5f, 50f, 54f, 2.8f, 0.04f));
            yield return Eaten(helper, 0.8f);
            yield return Cutscene.Wait(0.7f);
            StartCoroutine(cs.Shot(() => Front(elder, 2.6f, -0.6f, 1.6f), () => Front(elder, 2.3f, -0.5f, 1.55f),
                                   () => Head(elder), () => Head(elder), 38f, 35f, 1.6f, 0.03f));
            Face(elder, kp);
            yield return cs.Say(Elder, "KESH!", ElderPitch, 0.5f);

            // 2 — the roar; worms burst out of the storm all round the village
            AudioDirector.MusicOverride = MusicKind.Siege;
            StartCoroutine(Rumble(4f, 1f, 0.25f));
            var runners = new List<Transform>();
            for (int i = 0; i < 5; i++)
            {
                Vector3 from = G(v + new Vector3(-16f + i * 8f, 0f, -36f + (i % 2) * 6f));
                var r = Villager("Villager " + i, from, Cloths[i % Cloths.Length]);
                runners.Add(r);
                StartCoroutine(Walk(r, from, G(v + new Vector3(-10f + i * 5f, 0f, 14f)), 4.5f + i * 0.3f));
            }
            StartCoroutine(WormBurst(G(v + new Vector3(-30f, 0f, -40f)), v, 2.2f, 0.2f));
            StartCoroutine(WormBurst(G(v + new Vector3(36f, 0f, -26f)), v, 2.2f, 1.1f));
            StartCoroutine(WormBurst(G(v + new Vector3(4f, 0f, -56f)), v, 2.6f, 1.8f));
            StartCoroutine(WormBurst(G(v + new Vector3(-44f, 0f, 14f)), v, 2f, 2.6f));
            StartCoroutine(Taken(runners[0], 3.2f));
            StartCoroutine(cs.Shot(() => v + new Vector3(12f, 16f, 30f), () => v + new Vector3(8f, 13f, 22f),
                                   () => v + new Vector3(0f, 2f, -20f), () => v + new Vector3(0f, 4f, -30f), 54f, 58f, 5f, 0.05f));
            yield return Cutscene.Wait(1.4f);
            yield return cs.Say("Villager", "Worms! WORMS! Out of the storm!", 1.3f, 1f);
            yield return Cutscene.Wait(1.2f);

            // 3 — the two of them
            Face(elder, hero.position);
            StartCoroutine(cs.Shot(() => Front(elder, 3.2f, -0.9f, 1.7f), () => Front(elder, 2.7f, -0.7f, 1.6f),
                                   () => Head(elder), () => Head(elder), 40f, 37f, 4f, 0.03f));
            yield return cs.Say(Elder, "From every side... They've come for Sunwell.", ElderPitch, 1.1f);
            Attack(hero);
            StartCoroutine(cs.Shot(() => Front(hero, 3.4f, 0.9f, 1.7f), () => Front(hero, 3f, 0.7f, 1.6f),
                                   () => Head(hero), () => Head(hero), 38f, 34f, 3.5f, 0.03f));
            yield return cs.Say(heroName, "Find the tent, Elder. I'll keep them off you!", HeroPitch, 1f);
            yield return cs.Say(Elder, "A minute, child. Give me one minute!", ElderPitch, 0.8f);
            StartCoroutine(cs.Shot(() => hs + new Vector3(0f, 9f, -9f), () => hs + new Vector3(0f, 11f, -11f),
                                   () => es, () => es, 50f, 52f, 2f, 0.02f));
            yield return cs.Title("HOLD THEM OFF", "Strike the mounds before they reach the Elder", 1.3f);
        }

        protected override void Finish()
        {
            DesertClimate.CinematicStorm = null;
            GameSession.PlaceHero(G(VillageSiege.HeroSpot), 0f);
            if (elder != null) elder.position = G(VillageSiege.ElderSpot);
        }
    }

    /// <summary>The stand failed: the hero is back on their feet, ready again (a few seconds). Every retry starts here.</summary>
    public class SiegeAgain : SunscarScene
    {
        protected override bool TravelOutfit => true;
        Transform elder;

        public static void Play(Transform elder)
        {
            var s = Launch<SiegeAgain>("Siege Again");
            s.elder = elder;
        }

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 hs = G(VillageSiege.HeroSpot), es = G(VillageSiege.ElderSpot);
            var hero = HeroActor(hs);
            Face(hero, hs + Vector3.back);
            DesertClimate.CinematicStorm = 0.55f;
            AudioDirector.MusicOverride = MusicKind.Siege;
            cs.Letterbox(true);
            cs.SetVeil(Color.black, 1f);
            // flat in the sand, then up: lying hurt and getting up (the cutscene moves), or tipped flat on an older body
            bool moves = Player.AnimCue.HasState(hero, Player.CutsceneMoves.LieHurt);
            if (moves) { hero.rotation = Quaternion.Euler(0f, 180f, 0f); hero.position = hs; Player.AnimCue.Pose(hero, Player.CutsceneMoves.LieHurt); }
            else { hero.rotation = Quaternion.Euler(-80f, 180f, 0f); hero.position = hs + Vector3.up * 0.25f; }
            StartCoroutine(cs.Shot(() => hs + new Vector3(1.8f, 1.2f, -2.2f), () => hs + new Vector3(1.6f, 1.6f, -2.6f),
                                   () => hs + Vector3.up * 0.4f, () => Head(hero), 42f, 38f, 3.2f, 0.03f));
            yield return cs.Fade(Color.black, 0f, 0.5f);
            yield return cs.Say(Elder, "Up, child! They're coming back!", ElderPitch, 0.5f);
            if (moves)
            {
                Player.AnimCue.Fire(hero, Player.CutsceneMoves.GetUpBack);
                AudioDirector.Play(SfxKind.Place, 0.35f, 0.7f, hs);   // hands and knees in the sand
                yield return Cutscene.Wait(1.2f);
                AudioDirector.Play(SfxKind.StepSand, 0.45f, 0.9f, hs);
                yield return Cutscene.Wait(0.9f);
            }
            else for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                hero.rotation = Quaternion.Euler(Mathf.Lerp(-80f, 0f, k), 180f, 0f);
                hero.position = hs + Vector3.up * Mathf.Lerp(0.25f, 0f, k);
                yield return null;
            }
            hero.position = hs;
            StartCoroutine(TurnTo(hero, es + Vector3.back * 10f, 0.4f));
            Attack(hero);
            yield return cs.Say(heroName, "Not yet... Again!", HeroPitch, 0.6f);
            yield return cs.Title("AGAIN", "Protect Elder Oshane for one minute", 0.9f);
        }

        protected override void Finish()
        {
            DesertClimate.CinematicStorm = null;
            GameSession.PlaceHero(G(VillageSiege.HeroSpot), 0f);
            if (elder != null) elder.position = G(VillageSiege.ElderSpot);
        }
    }

    // ======================================================================================================

    /// <summary>
    /// They held: the Elder runs up with her tent and sends the hero away — the old can't outrun the storm, someone
    /// has to remember Sunwell — while worms rear up on the skyline behind them and houses cave in. The hero runs
    /// round the Great House, turns, and watches seven worms tear the Elder's home down; then out of the north gate
    /// and one last look back: a dozen worms rampaging through Sunwell.
    /// </summary>
    public class SunwellFalls : SunscarScene
    {
        protected override bool TravelOutfit => true;
        Transform elder;

        public static void Play(Transform elder)
        {
            var s = Launch<SunwellFalls>("Sunwell Falls");
            s.elder = elder;
        }

        SiegeChaos chaos;
        bool ownChaos;
        Vector3 viewFrom, viewDir;   // where the camera is looking right now (the horizon worms come up there)
        bool horizon;

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 v = Village;
            Vector3 hs = G(VillageSiege.HeroSpot);
            var hero = HeroActor(hs);
            Transform el = elder != null ? elder : Villager(Elder, G(VillageSiege.ElderSpot), ElderCloth);
            DesertClimate.CinematicStorm = 0.6f;
            AudioDirector.MusicOverride = MusicKind.Siege;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.4f));
            // the village keeps falling all through the scene (the stand's own wreckage, or a fresh one in the gallery)
            chaos = SiegeChaos.Current;
            if (chaos == null) { chaos = SiegeChaos.Create(el); ownChaos = true; }
            chaos.Harmless = true;

            // 1 — the Elder runs up with the rolled tent
            var bundle = Bundle(el);
            Vector3 meet = hs + new Vector3(0f, 0f, 1.6f);
            Face(hero, el.position);
            StartCoroutine(Walk(el, el.position, meet, 1.6f));
            Vector3 cam1 = hs + new Vector3(3.5f, 1.8f, -1.5f);
            StartCoroutine(cs.Shot(() => cam1, () => hs + new Vector3(3f, 1.7f, 0f),
                                   () => Head(el, 1.2f), () => Head(el, 1.3f), 42f, 38f, 2f, 0.02f));
            viewFrom = cam1; viewDir = el.position - cam1;
            horizon = true;
            StartCoroutine(Horizon());
            StartCoroutine(Rumble(1.6f, 0.4f));
            yield return Cutscene.Wait(1.7f);
            Face(el, hero.position);
            yield return cs.Say(Elder, "Here — my tent. Take it, and go!", ElderPitch, 0.8f);
            if (bundle != null) { bundle.SetParent(hero, false); bundle.localPosition = new Vector3(0f, 1.1f, -0.3f); }

            // 2 — the farewell, the village dying on the skyline behind them
            Vector3 two = TwoShot(hero, el, 4.2f);
            viewFrom = two; viewDir = Mid(hero, el) - two;
            StartCoroutine(cs.Shot(() => TwoShot(hero, el, 4.2f), () => TwoShot(hero, el, 3.6f),
                                   () => Mid(hero, el), () => Mid(hero, el), 40f, 36f, 9f, 0.02f));
            yield return cs.Say(heroName, "Come with me! All of you — we can make it together!", HeroPitch, 0.9f);
            yield return cs.Say(Elder, "Look at us, child. Old bones and goats. We'd never live three days in that storm.", ElderPitch, 1.3f);
            yield return cs.Say(Elder, "Someone has to remember Sunwell. Run north — to the coast. Go home!", ElderPitch, 1.2f);
            StartCoroutine(Rumble(1.2f, 0.7f));
            yield return cs.Say(Elder, "RUN!", ElderPitch, 0.4f);
            horizon = false;

            // 3 — the run: round the east end of the Great House…
            // (all inside the village wall: checked against its colliders, out only through the north gap)
            Vector3 corner = G(v + new Vector3(22f, 0f, 24f)), behind = G(v + new Vector3(21f, 0f, 36f));
            StartCoroutine(Walk(hero, hs, corner, 1.8f));
            StartCoroutine(WormBurst(G(v + new Vector3(10f, 0f, 12f)), corner, 1.4f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                var r = Villager("Fleeing " + i, G(v + new Vector3(-12f + i * 7f, 0f, 6f)), Cloths[(i + 2) % Cloths.Length]);
                StartCoroutine(Walk(r, r.position, G(v + new Vector3(-20f + i * 12f, 0f, -20f)), 4f));
                if (i == 1) StartCoroutine(Taken(r, 1.6f));
            }
            StartCoroutine(cs.Shot(() => hero.position + new Vector3(-5f, 3.5f, -5f), () => hero.position + new Vector3(-4f, 3f, -6f),
                                   () => Head(hero, 1f), () => Head(hero, 1f), 50f, 54f, 3.6f, 0.05f));
            chaos.RampageToward(hs, Vector3.right, 10f, 50f, 50f);
            yield return Cutscene.Wait(1.8f);
            yield return Walk(hero, corner, behind, 1.8f);

            // …where he stops and looks back: the worms take the Elder's house
            var house = chaos.GreatHouseBounds;
            Vector3 hc = house.center; hc.y = hero.position.y;
            Face(hero, hc);
            Vector3 away = hero.position - hc; away.y = 0f; away.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, away);
            Vector3 camA = hero.position + away * 5.5f + side * 1.6f + Vector3.up * 2.4f;
            Vector3 camB = hero.position + away * 9.5f + side * 2.6f + Vector3.up * 7f;   // rises to see all the worms round the house
            StartCoroutine(cs.Shot(() => camA, () => camB, () => Head(hero, 1f), () => hc + Vector3.up * 5f, 52f, 60f, 5.2f, 0.04f));
            StartCoroutine(chaos.FallOfTheGreatHouse(7));
            StartCoroutine(Rumble(4.5f, 0.6f));
            yield return Cutscene.Wait(2.2f);
            yield return cs.Say(heroName, "Elder... Sunwell...", HeroPitch, 0.6f);
            yield return Cutscene.Wait(2.4f);

            // 4 — out of the north gate; one last look back: the worms have the whole village
            Vector3 g0 = G(v + new Vector3(19f, 0f, 41.6f)), g1 = G(v + new Vector3(8f, 0f, 44.4f)), g2 = G(v + new Vector3(2f, 0f, 50f)), outside = G(v + new Vector3(-1f, 0f, 58f));
            StartCoroutine(StormTo(0.6f, 0.4f, 3f));   // the sand thins for a moment: the last look must be seen
            StartCoroutine(cs.Shot(() => hero.position + new Vector3(4f, 3f, 5f), () => hero.position + new Vector3(3f, 3f, 6f),
                                   () => Head(hero, 1f), () => Head(hero, 1f), 50f, 52f, 2.4f, 0.05f));
            yield return Walk(hero, behind, g0, 0.6f);   // between the house and the wall
            yield return Walk(hero, g0, g1, 1.0f);
            yield return Walk(hero, g1, g2, 0.9f);
            yield return Walk(hero, g2, outside, 0.9f);
            Face(hero, v + new Vector3(0f, 0f, 10f));
            Vector3 look = v + new Vector3(0f, 3f, 16f);
            Vector3 lastA = outside + new Vector3(-2.5f, 4f, 5f), lastB = outside + new Vector3(-1.5f, 8f, 10f);
            StartCoroutine(cs.Shot(() => lastA, () => lastB, () => Head(hero, 1f), () => look, 52f, 60f, 6.5f, 0.04f));
            // a dozen worms rampaging through Sunwell, and whatever still stands comes down
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 30f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                float r = Random.Range(8f, 34f);
                Vector3 at = v + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r + 8f);   // the near half of the village, in view
                if (i % 3 == 2) StartCoroutine(WormRear(at, v + Random.insideUnitSphere * 10f, Random.Range(1.6f, 2.4f), 0.3f + i * 0.28f));
                else StartCoroutine(WormBurst(at, at + Random.onUnitSphere * 10f, 2f, 0.3f + i * 0.28f));   // arcing through the ruins
            }
            for (int i = 0; i < 4; i++) chaos.RampageToward(outside, v - outside, 10f, 90f, 60f);
            StartCoroutine(Rumble(5f, 0.45f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say(heroName, "...Goodbye, Sunwell.", HeroPitch, 1.6f);
            for (int i = 0; i < 3; i++) chaos.RampageToward(outside, v - outside, 10f, 90f, 60f);
            yield return Cutscene.Wait(1.2f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        /// <summary>While they talk: worms rearing up out on the skyline behind them, buildings caving in.</summary>
        IEnumerator Horizon()
        {
            int n = 0;
            while (horizon)
            {
                Vector3 dir = viewDir; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                Vector3 at = viewFrom + dir * Random.Range(40f, 70f) + side * Random.Range(-28f, 28f);
                StartCoroutine(WormBurst(at, at - dir * 10f + side * Random.Range(-8f, 8f), Random.Range(1.4f, 2.4f)));
                if (n++ % 2 == 0) chaos.RampageToward(viewFrom, dir, 15f, 80f, 35f);
                yield return Cutscene.Wait(Random.Range(1.1f, 1.7f));
            }
        }

        IEnumerator RunPath(Transform t, Vector3[] path, float secondsPerLeg)
        {
            for (int i = 1; i < path.Length; i++) yield return Walk(t, path[i - 1], path[i], secondsPerLeg);
        }

        protected override void Finish()
        {
            horizon = false;
            if (ownChaos && chaos != null) Destroy(chaos.gameObject);   // the gallery's village stands again
            else if (chaos != null) chaos.Harmless = false;
            var h = Player.Hero.Current;
            var inv = h != null ? h.GetComponent<Player.HeroInventory>() : null;
            bool hasKit = false;
            if (inv != null) foreach (var it in inv.AllItems()) if (it.Definition.id == CampTent.KitItemId) hasKit = true;
            if (inv != null && !hasKit && !CutsceneGallery.Testing && Core.Services.TryGet(out Items.GameDatabase db))
            {
                var kit = db.FindItem(CampTent.KitItemId);
                if (kit != null) inv.Add(new Items.ItemInstance(kit, 1));
            }
            var s = GameSession.Current;
            if (s != null && !CutsceneGallery.Testing) s.Flags.Set("ch2_kit_given", true);
            Chapter2Story.FinaleNext(1);
        }
    }

    // ======================================================================================================

    /// <summary>Three days and three nights of sand, in a few shots: noon, a lonely camp (fire and the Elder's tent), the storm,
    /// spiders in the dark, dawn. No captions: the light tells day from night.</summary>
    public class CrossingMontage : SunscarScene
    {
        protected override bool TravelOutfit => true;
        public static void Play() { Launch<CrossingMontage>("The Crossing"); }

        protected override IEnumerator Run()
        {
            yield return null;
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Crossing;

            // DAY ONE — noon, the hero walks the dunes
            DayNightLighting.OverrideHour = 12.5f; DesertClimate.CinematicStorm = 0.3f;
            Vector3 a = T(40f, 140f), a2 = T(30f, 152f);
            var hero = HeroActor(a);
            var walk = StartCoroutine(Walk(hero, a, a2, 5.5f));
            var cam = StartCoroutine(cs.Shot(() => hero.position + new Vector3(7f, 2f, 1f), () => hero.position + new Vector3(6f, 2.6f, 4f),
                                   () => Head(hero), () => Head(hero) + Vector3.forward * 4f, 46f, 44f, 5.5f, 0.01f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Say(heroName, "Three days. Just keep walking.", HeroPitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 0.6f);

            // NIGHT ONE — a small fire, the Elder's tent
            DayNightLighting.OverrideHour = 23f; DesertClimate.CinematicStorm = 0.15f;
            Vector3 c = T(-20f, 190f);
            var camp = Camp(c);
            if (walk != null) StopCoroutine(walk);   // the day's walk and shot mustn't drag the hero (or the camera) away from the fire
            if (cam != null) StopCoroutine(cam);
            hero.position = T(c.x + 1.4f, c.z + 0.4f);
            Face(hero, c);
            cam = StartCoroutine(cs.Orbit(() => c + Vector3.forward * 1.2f, 200f, 245f, 7.5f, 6.5f, 4.2f, 3.4f, Vector3.up * 0.6f, 46f, 42f, 6f));   // high enough to see over the dune: hero, fire, tent
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Say(heroName, N("{love}... are you out there somewhere?"), HeroPitch, 1.6f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
            Destroy(camp);

            // DAY TWO — straight through the storm
            DayNightLighting.OverrideHour = 15f; DesertClimate.CinematicStorm = 1f;
            Vector3 b = T(-10f, 215f), b2 = T(-8f, 224f);
            if (cam != null) StopCoroutine(cam);
            walk = StartCoroutine(Walk(hero, b, b2, 6f));
            cam = StartCoroutine(cs.Shot(() => hero.position + new Vector3(-2.4f, 1.8f, -3f), () => hero.position + new Vector3(-2f, 1.7f, -2.6f),
                                   () => Head(hero) + Vector3.forward * 3f, () => Head(hero) + Vector3.forward * 5f, 48f, 46f, 6f, 0.06f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Say(heroName, "Can't see... can't see a thing. North. Keep north.", HeroPitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 0.6f);

            // NIGHT TWO — spiders out of the dark
            DayNightLighting.OverrideHour = 1.5f; DesertClimate.CinematicStorm = 0.1f;
            Vector3 n = T(10f, 238f);
            var camp2 = Camp(n);
            if (walk != null) StopCoroutine(walk);
            if (cam != null) StopCoroutine(cam);
            hero.position = T(n.x + 1.6f, n.z);
            var spiders = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                float ang = (60f + i * 50f) * Mathf.Deg2Rad;
                Vector3 from = n + new Vector3(Mathf.Sin(ang) * 11f, 0f, Mathf.Cos(ang) * 11f);
                from = T(from.x, from.z);
                var sp = Spider(from);
                spiders.Add(sp);
                StartCoroutine(Walk(sp, from, Vector3.Lerp(from, hero.position, 0.8f), 2.2f + i * 0.3f));
            }
            Face(hero, spiders[1].position);
            StartCoroutine(cs.Shot(() => n + new Vector3(-5f, 3.2f, -4f), () => n + new Vector3(-4f, 2.6f, -3f),
                                   () => hero.position + Vector3.up, () => hero.position + Vector3.up, 46f, 42f, 5.5f, 0.03f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            yield return Cutscene.Wait(0.6f);
            yield return cs.Say(heroName, "Not tonight.", HeroPitch, 0.4f);
            for (int i = 0; i < spiders.Count; i++)
            {
                Face(hero, spiders[i].position);
                Attack(hero);
                AudioDirector.Play(SfxKind.Swing, 0.9f, Random.Range(0.95f, 1.1f));
                yield return Cutscene.Wait(0.35f);
                VFX.SpellVfx.Burst(spiders[i].position + Vector3.up * 0.5f, 1.4f, new Color(0.4f, 0.8f, 0.3f));
                AudioDirector.Play(i == spiders.Count - 1 ? SfxKind.HitCrit : SfxKind.HitPhysical, 1f, Random.Range(0.9f, 1.05f));   // the blade going in
                AudioDirector.Play(SfxKind.EnemyDie, 0.8f, 1.1f);
                spiders[i].gameObject.SetActive(false);
                yield return Cutscene.Wait(0.35f);
            }
            yield return Cutscene.Wait(0.6f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
            Destroy(camp2);

            // DAY THREE — dawn, the last of the water, the last dune
            DayNightLighting.OverrideHour = 6.6f; DesertClimate.CinematicStorm = 0.15f;
            Vector3 d = T(0f, 252f), d2 = T(0f, 262f);
            StartCoroutine(Walk(hero, d, d2, 7f));
            StartCoroutine(cs.Shot(() => hero.position + new Vector3(4f, 1.2f, 5f), () => hero.position + new Vector3(3f, 1.4f, 5.5f),
                                   () => Head(hero), () => Head(hero), 40f, 38f, 7f, 0.02f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Say(heroName, "The water's gone... One more dune. Just one more.", HeroPitch, 1.6f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        GameObject Camp(Vector3 at)
        {
            var root = new GameObject("Montage Camp");
            root.transform.SetParent(actors, false);
            root.transform.position = at;
            var fire = Resources.Load<GameObject>("Props/Campfire");
            if (fire != null) { var f = Instantiate(fire, root.transform); f.transform.position = at; }
            // the Elder's tent, pitched beyond the fire (the camera looks from the south-west), its opening towards it
            var tent = new GameObject("Montage Tent").transform;
            tent.SetParent(root.transform, false);
            tent.position = T(at.x - 0.8f, at.z + 3.2f);
            tent.rotation = Quaternion.Euler(0f, 166f, 0f);
            Desert.CampTent.BuildModel(tent, false);
            var lg = new GameObject("Fire Light"); lg.transform.SetParent(root.transform, false); lg.transform.position = at + Vector3.up * 0.8f;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.intensity = 3f; l.range = 9f;
            return root;
        }

        Transform Spider(Vector3 at)
        {
            var root = new GameObject("Spider").transform;
            root.SetParent(actors, false);
            root.position = at;
            var mesh = Resources.Load<GameObject>("Creatures/Spider");
            if (mesh != null) { var m = Instantiate(mesh, root); m.transform.localPosition = Vector3.zero; m.transform.localScale = Vector3.one * 0.9f; }
            else
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(root, false); b.transform.localScale = new Vector3(0.9f, 0.5f, 1.1f); b.transform.localPosition = Vector3.up * 0.35f;
            }
            return root;
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            DesertClimate.CinematicStorm = null;
            Chapter2Story.FinaleNext(2);
        }
    }

    // ======================================================================================================

    /// <summary>The last dune: the hero climbs it at sunset and below lies the sea — a bay, a harbour, ships, taverns.</summary>
    public class HarborReveal : SunscarScene
    {
        protected override bool TravelOutfit => true;
        GameObject port;

        public static void Play() { Launch<HarborReveal>("The Coast"); }

        protected override IEnumerator Run()
        {
            yield return null;
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Crossing;
            DayNightLighting.OverrideHour = 18.3f;
            DesertClimate.CinematicStorm = 0f;
            port = PortBuilder.Build(new Vector3(0f, 0f, 320f));
            if (port != null) port.transform.SetParent(actors, true);

            Vector3 from = T(2f, 305f), crest = T(0f, 313f);
            var hero = HeroActor(from);
            // 1 — from below: the hero climbs, only sky beyond
            StartCoroutine(Walk(hero, from, crest, 5f));
            StartCoroutine(cs.Shot(() => from + new Vector3(2.5f, 1f, -4.5f), () => crest + new Vector3(2f, 0.6f, -5f),
                                   () => Head(hero), () => Head(hero) + Vector3.up * 0.6f, 44f, 40f, 5f, 0.02f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return Cutscene.Wait(3.2f);
            yield return cs.Say(heroName, "...What's that smell? Salt...?", HeroPitch, 0.8f);

            // 2 — over the shoulder, the camera rises: the sea
            StartCoroutine(cs.Shot(() => crest + new Vector3(1.2f, 2f, -2.5f), () => crest + new Vector3(4f, 9f, -4f),
                                   () => crest + new Vector3(0f, 1.5f, 10f), () => new Vector3(0f, 2f, 410f), 40f, 52f, 7f, 0.01f));
            yield return Cutscene.Wait(3f);
            yield return cs.Say(heroName, "The sea. Ships... a whole town!", HeroPitch, 1.2f);
            yield return cs.Say(heroName, "I made it. I actually made it.", HeroPitch, 1.4f);

            // 3 — the wide view of the bay at sunset
            StartCoroutine(cs.Shot(() => new Vector3(-70f, 26f, 330f), () => new Vector3(-50f, 20f, 345f),
                                   () => new Vector3(10f, 2f, 410f), () => new Vector3(20f, 3f, 420f), 50f, 46f, 7f, 0.005f));
            yield return Cutscene.Wait(1.5f);
            yield return cs.Title("CHAPTER II", "The Sunscar — the end", 2.4f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            if (port != null) Destroy(port);
            DayNightLighting.OverrideHour = -1f;
            DesertClimate.CinematicStorm = null;
            Chapter2Story.FinaleNext(3);
        }
    }
}
