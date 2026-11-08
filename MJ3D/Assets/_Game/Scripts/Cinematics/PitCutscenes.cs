using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Pit;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter VI's scenes (the user's notes, 2026-10-28): thrown in, the drop down the shaft, the first platform, a
    /// rider, the depth stages, Nyx in the dark, Nyx on her feet, and the way out. <see cref="PitScenes"/> decides when
    /// each plays; the gallery plays them on its own. The hero's lines are short and plain.
    /// </summary>
    public abstract class PitScene : StoryScene
    {
        /// <summary>A soft light that goes with the camera: the Pit is dark, a scene must still read (off for the scenes
        /// whose point is the dark). It falls with the depth in view (the user, 2026-11-06: "deeper, less and less light;
        /// at the bottom completely dark"): the game's own depth light, squared, and none at all at the Bottom.</summary>
        protected virtual float FillLight => 0.9f * DepthLight;
        Light fill;

        /// <summary>1 at the top of the shaft, falling floor by floor, 0 at the Bottom (<see cref="PitScenes.LightAt"/>, squared:
        /// a scene adds this on top of the game's light, so it fades faster than the game's).</summary>
        protected static float DepthLight
        {
            get
            {
                var pm = PitManager.Current;
                if (pm == null || pm.World == null) return 1f;
                float k = PitScenes.LightAt(pm.World, pm.ViewFloor);
                return k * k;
            }
        }

        void LateUpdate()
        {
            if (FillLight <= 0f && fill != null) fill.intensity = 0f;
            if (FillLight <= 0f || cs == null || cs.Cam == null) return;
            if (fill == null)
            {
                fill = new GameObject("Scene Fill").AddComponent<Light>();
                fill.transform.SetParent(actors, false);
                fill.type = LightType.Point; fill.color = new Color(0.85f, 0.78f, 0.68f); fill.range = 14f; fill.shadows = LightShadows.None;
            }
            fill.intensity = FillLight;
            fill.transform.position = cs.Cam.transform.position + cs.Cam.transform.up * 0.6f;
        }

        // while a scene plays the Pit holds still: the creatures and prisoners stop where they are, the hero can't be hurt,
        // and (for Nyx's scenes) the bats keep out of the shot. Undone when the scene goes, however it ends.
        readonly List<AI.EnemyAI> held = new List<AI.EnemyAI>();
        readonly List<Renderer> hidden = new List<Renderer>();
        bool heroWasInvulnerable;
        protected virtual bool HideCreatures => false;
        /// <summary>The staff of floor 0 are the escape's own actors: it moves them itself.</summary>
        protected virtual bool HoldStaff => true;

        void Start()
        {
            var h = Hero.Current;
            if (h != null) { heroWasInvulnerable = h.Damageable.Invulnerable; h.Damageable.Invulnerable = true; }
            // a copy: switching an enemy off takes it out of EnemyAI.All
            foreach (var e in new List<AI.EnemyAI>(AI.EnemyAI.All))
            {
                if (e == null || e.IsDead || !e.enabled) continue;
                if (!HoldStaff && e.GetComponent<PitPrisoner>() == null && PM != null && Mathf.Abs(e.transform.position.y - PM.FloorCenter(0).y) < 2f) continue;
                e.enabled = false; held.Add(e);
                var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = true;
                if (HideCreatures && e.GetComponent<PitPrisoner>() == null)
                    foreach (var r in e.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            }
        }

        void OnDestroy()
        {
            foreach (var e in held)
            {
                if (e == null) continue;
                e.enabled = true;
                var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = false;
            }
            foreach (var r in hidden) if (r != null) r.enabled = true;
            var h = Hero.Current;
            if (h != null) h.Damageable.Invulnerable = heroWasInvulnerable;
        }

        /// <summary>Over his shoulder, far enough back that his head doesn't fill half the frame.</summary>
        protected static Vector3 Shoulder(Transform from, Transform to, float extra = 0f) => OverShoulder(from, to, 1.15f + extra * 0.2f, 2.5f + extra, 2.05f + extra * 0.3f);

        protected static PitManager PM => PitManager.Current;
        protected static Vector3 C(int floor) => PM.FloorCenter(floor);
        protected static Vector3 Up(float y) => Vector3.up * y;
        protected static Animator Anim(Transform t) => t != null ? t.GetComponentInChildren<Animator>() : null;
        protected float NyxPitch => Pitch(PitStory.NyxNpc);

        /// <summary>The hero as an actor where he stands, facing the way he faces.</summary>
        protected Transform HeroHere()
        {
            var h = Hero.Current;
            var t = HeroActor(h != null ? h.transform.position : C(PM.HeroFloor));
            if (h != null) t.rotation = h.transform.rotation;
            return t;
        }

        protected static PitPrisoner NearestPrisoner(Vector3 to)
        {
            PitPrisoner best = null; float bd = float.MaxValue;
            foreach (var p in PitPrisoner.Present)
                if (p != null && (p.transform.position - to).sqrMagnitude < bd) { bd = (p.transform.position - to).sqrMagnitude; best = p; }
            return best;
        }

        static readonly string[] Numbers = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
        protected static string Word(int n) => n >= 0 && n < Numbers.Length ? char.ToUpperInvariant(Numbers[n][0]) + Numbers[n].Substring(1) : n.ToString();
    }

    /// <summary>6.1 — Thrown in. He comes to on the cold floor and tries to understand where he is: walls, the scratched
    /// number, the hole, the others watching. A checkpoint.</summary>
    public class PitArrivalScene : PitScene
    {
        public static void Play() => Launch<PitArrivalScene>("The Pit");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            int f = PM.HeroFloor; Vector3 c = C(f);
            var hero = HeroHere();
            Vector3 at = hero.position, right = hero.right, fwd = hero.forward;
            var anim = Anim(hero);
            if (anim != null) { anim.Rebind(); anim.Play(PitDown.State(anim), 0, 1f); anim.Update(0f); }   // lying where they dropped him (set now: a new animator would start in Idle)

            StartCoroutine(cs.Shot(() => at + right * 1.4f + Up(0.5f), () => at + right * 1.1f + Up(0.65f), () => at + Up(0.25f), () => at + Up(0.3f), 40f, 38f, 7f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 3f);
            AudioDirector.Play(SfxKind.Cough, 0.8f, 0.95f, at);
            yield return cs.Say(heroName, "...Cold. Stone. Where...?", HeroPitch, 0.6f);
            if (anim != null) anim.SetTrigger("Revive");
            yield return Cutscene.Wait(PitDown.Up(anim, 1.3f));

            StartCoroutine(cs.Orbit(() => hero.position, hero.eulerAngles.y + 160f, hero.eulerAngles.y + 260f, 3.2f, 4.4f, 1.8f, 2.6f, Up(1.2f), 46f, 50f, 6f));
            StartCoroutine(Spin(hero, 40f, 3f));
            yield return cs.Say(heroName, "No door. No window. Just walls.", HeroPitch, 1.2f);

            Vector3 num = c + new Vector3(0f, 2.1f, PitRoom.RoomHalf - 0.2f);
            StartCoroutine(TurnTo(hero, num, 0.6f));
            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 2.4f, 1.2f), () => c + new Vector3(0f, 2.2f, 2.4f), () => num, () => num, 52f, 44f, 4f, 0.004f));
            yield return cs.Say(heroName, "A number, cut into the stone. " + Word(f) + ".", HeroPitch, 1.2f);

            StartCoroutine(TurnTo(hero, c, 0.6f));
            Vector3 away = at - c; away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : -fwd;
            StartCoroutine(cs.Shot(() => at + away * 1.4f + Up(2.6f), () => c + away * 4.5f + Up(4.5f), () => c, () => c + Up(-4f), 46f, 50f, 4.5f, 0.004f));
            yield return cs.Say(heroName, "And a hole in the floor. Straight down.", HeroPitch, 1.0f);

            var other = NearestPrisoner(at);
            if (other != null)
            {
                var o = other.transform;
                StartCoroutine(TurnTo(hero, o.position, 0.6f));
                StartCoroutine(cs.Shot(() => Shoulder(hero, o), () => Shoulder(hero, o, -0.3f), () => Head(o, 1.3f), () => Head(o, 1.3f), 40f, 36f, 4f, 0.003f));
                yield return cs.Say(heroName, "They're all watching me. Nobody says a word.", HeroPitch, 1.0f);
            }

            StartCoroutine(cs.Shot(() => c + away * 6f + Up(9f), () => c + away * 4f + Up(11f), () => c, () => c + Up(-5f), 50f, 50f, 5f, 0.003f));
            yield return cs.Title("Chapter VI", "The Pit", 2.4f);
        }

        protected override void Finish()
        {
            PitStory.Mark(PitScenes.SeenArrival);
            PitStory.Mark(PitScenes.StageLedge);
            PitScenes.Checkpoint();
        }
    }

    /// <summary>After a gassing (2026-11-06, the user): he comes to on another floor, gets up, and finds the number cut
    /// into the wall. Short: a few seconds, no title.</summary>
    public class PitWokenScene : PitScene
    {
        public static void Play() { afterDeath = false; afterFall = false; Launch<PitWokenScene>("Gassed"); }
        /// <summary>Beaten senseless (a death in the Pit loads the last save, 2026-11-07): he comes to the same way, so the
        /// player sees what happened instead of just standing somewhere earlier.</summary>
        public static void PlayAfterDeath(bool fell = false) { afterDeath = true; afterFall = fell; Launch<PitWokenScene>("Gassed"); }
        static bool afterFall;
        static bool afterDeath;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => afterDeath = false;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            int f = PM.HeroFloor; Vector3 c = C(f);
            var hero = HeroHere();
            Vector3 at = hero.position, right = hero.right, fwd = hero.forward;
            // nobody standing in him: whoever is that close steps back a few paces (2026-11-07, the user)
            foreach (var pp in PitPrisoner.Present)
            {
                if (pp == null) continue;
                var d = pp.transform.position - at; d.y = 0f;
                if (d.sqrMagnitude > 2.5f * 2.5f) continue;
                var away = at + (d.sqrMagnitude > 0.01f ? d.normalized : -right) * 3.5f;
                var ag = pp.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (UnityEngine.AI.NavMesh.SamplePosition(away, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) away = hit.position;
                if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(away); else pp.transform.position = away;
            }
            var anim = Anim(hero);
            if (anim != null) { anim.Rebind(); anim.Play(PitDown.State(anim), 0, 1f); anim.Update(0f); }   // where the gas dropped him
            StartCoroutine(cs.Shot(() => at + right * 3.8f + fwd * 1.2f + Up(2.6f), () => at + right * 3.2f + fwd * 1.0f + Up(2.8f), () => at + Up(0.3f), () => at + Up(1.0f), 46f, 42f, 4.5f, 0.004f));   // from above his side: the whole of him on the stone
            yield return cs.Fade(Color.black, 0f, 1.6f);
            AudioDirector.Play(SfxKind.Cough, 0.8f, 0.95f, at);
            yield return cs.Say(heroName, afterDeath ? (afterFall ? "...The rope. The slab came down on it." : "...Still breathing. They left me for dead.") : "...That sweet smell again.", HeroPitch, 0.5f);
            if (anim != null) anim.SetTrigger("Revive");
            yield return Cutscene.Wait(PitDown.Up(anim, 1.2f));
            Vector3 num = c + new Vector3(0f, 2.1f, PitRoom.RoomHalf - 0.2f);
            StartCoroutine(TurnTo(hero, num, 0.6f));
            StartCoroutine(cs.Shot(() => hero.position - hero.forward * 1.6f + Up(1.9f), () => c + new Vector3(0f, 2.5f, PitRoom.RoomHalf - 7f), () => num, () => num, 48f, 46f, 3.6f, 0.004f));   // over his shoulder to the wall, the whole number in frame
            yield return cs.Say(heroName, afterDeath ? "Still " + Word(f).ToLowerInvariant() + ". Get up." : "Another floor. " + Word(f) + ".", HeroPitch, 1.2f);
            afterDeath = false;
            yield return Cutscene.Wait(3f);   // the number stays on screen a while (the user, 2026-11-07)
        }

        protected override void Finish() { }   // nothing to mark: it plays after every gassing
    }

    /// <summary>6.2 — Over the edge. He looks down the hole and the camera drops down the shaft as if falling, floor after
    /// floor, darker and darker, to the Bottom: black, and two faint eyes. Then up at the far square of light.</summary>
    public class PitDiveScene : PitScene
    {
        public static void Play() => Launch<PitDiveScene>("Over the Edge");
        bool dark;
        protected override float FillLight => dark ? 0f : 0.9f * DepthLight;   // the drop and the Bottom are black

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            int f = PM.HeroFloor, bottom = PM.World.Bottom; Vector3 c = C(f);
            var hero = HeroHere();
            Vector3 at = hero.position;
            Face(hero, c);
            Vector3 away = at - c; away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
            StartCoroutine(cs.Shot(() => at + away * 1.3f + Up(2.3f), () => at + away * 0.9f + Up(2.1f), () => c + Up(-2f), () => c + Up(-6f), 46f, 52f, 3.5f, 0.004f));
            yield return Cutscene.Wait(0.8f);
            yield return cs.Say(heroName, "How far down does it go...?", HeroPitch, 0.5f);

            // the drop: down the middle of the shaft, faster and faster, the floors flicking past
            dark = true;
            RenderSettings.fog = false;
            if (cs.Cam != null) { cs.Cam.clearFlags = CameraClearFlags.SolidColor; cs.Cam.backgroundColor = Color.black; }
            float y0 = c.y + 1.2f, y1 = C(bottom).y + 1.8f;
            int built = f;
            const float Dur = 6.5f;
            float nextWhoosh = 0f;
            for (float t = 0f; t < Dur; t += Time.unscaledDeltaTime)
            {
                float k = t / Dur;
                float e = k < 0.9f ? Mathf.Pow(k / 0.9f, 2f) * 0.975f : 0.975f + Mathf.SmoothStep(0f, 1f, (k - 0.9f) / 0.1f) * 0.025f;
                float y = Mathf.Lerp(y0, y1, e);
                int fl = Mathf.Clamp(Mathf.RoundToInt(-(y - PM.transform.position.y) / PitManager.FloorHeight) + 1, 1, bottom);
                if (fl != built) { built = fl; PM.ViewAround(fl); }
                if (cs.Cam != null)
                {
                    cs.Cam.transform.position = new Vector3(c.x, y, c.z - 1.2f);
                    cs.Cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -1f, 0.6f).normalized);
                    cs.Cam.fieldOfView = Mathf.Lerp(60f, 78f, e);
                }
                if (t >= nextWhoosh) { AudioDirector.Play(SfxKind.Rumble, 0.25f + 0.4f * e, 1.4f + e, cs.Cam != null ? cs.Cam.transform.position : c); nextWhoosh = t + 0.6f; }
                yield return null;
            }
            PM.ViewAround(bottom);
            // the Bottom: black, and two points of light in the far corner
            Vector3 b = C(bottom), nest = b + PitRoom.NyxNest;
            var watcher = new GameObject("Something in the dark").transform;
            watcher.SetParent(actors, false);
            watcher.position = nest + Vector3.down * 0.72f;
            Vector3 toMid = b - nest; toMid.y = 0f; watcher.rotation = Quaternion.LookRotation(toMid);
            var eyes = PitScenes.Eyes(watcher, 0f);
            Vector3 camAt = b + new Vector3(0f, 1.6f, 0f);
            StartCoroutine(cs.Shot(() => camAt, () => camAt + (nest - camAt).normalized * 1.2f, () => nest + Up(0.9f), () => nest + Up(0.85f), 50f, 40f, 3.2f, 0.004f));
            for (float t = 0f; t < 2.6f; t += Time.unscaledDeltaTime) { PitScenes.SetGlow(eyes, Mathf.Clamp01((t - 0.8f) / 1.2f)); yield return null; }
            // up: a tiny square of light, far above
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(sky.GetComponent<Collider>());
            sky.transform.SetParent(actors, false);
            sky.transform.position = c + Up(0.2f);
            sky.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            sky.transform.localScale = new Vector3(PitRoom.HoleHalfX * 2f, PitRoom.HoleHalfZ * 2f, 1f);
            var m = new Material(Core.ShaderLibrary.Unlit); m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.6f));
            sky.GetComponent<Renderer>().sharedMaterial = m;
            StartCoroutine(cs.Shot(() => b + Up(1.2f), () => b + Up(1.0f), () => b + new Vector3(0.01f, 50f, 0.3f), () => b + new Vector3(0f, 50f, 0f), 60f, 46f, 3f, 0.003f));
            yield return Cutscene.Wait(3f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
            PM.ViewHero();
            RenderSettings.fog = true;
            dark = false;
            StartCoroutine(cs.Shot(() => Head(hero, 1.5f) + hero.forward * 1.4f + hero.right * 0.3f, () => Head(hero, 1.5f) + hero.forward * 1.2f + hero.right * 0.25f,
                                   () => Head(hero, 1.5f), () => Head(hero, 1.5f), 40f, 36f, 4f, 0.002f));
            StartCoroutine(cs.Fade(Color.black, 0f, 0.6f));
            yield return Cutscene.Wait(0.4f);
            yield return cs.Say(heroName, "Gods... It doesn't end.", HeroPitch, 1.4f);
        }

        protected override void Finish()
        {
            if (PM != null) PM.ViewHero();
            PitStory.Mark(PitScenes.SeenDive);
        }
    }

    /// <summary>6.3 — The first platform: he watches it come down the shaft on its chains, with the food laid out on it.</summary>
    public class PitFirstPlatformScene : PitScene
    {
        public static void Play() => Launch<PitFirstPlatformScene>("The First Platform");
        Transform slab; Vector3 target;

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            slab = PM.Platform.transform; target = slab.position;
            int f = PM.HeroFloor; Vector3 c = C(f);
            var hero = HeroHere();
            Vector3 at = hero.position;
            Face(hero, c);
            Vector3 away = at - c; away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
            slab.position = target + Up(14f);
            StartCoroutine(Lower(6.5f));
            StartCoroutine(cs.Shot(() => at + away * 0.8f + Up(0.9f), () => at + away * 0.6f + Up(1.1f), () => slab.position + Up(0.5f), () => slab.position + Up(0.3f), 50f, 46f, 6.5f, 0.004f));
            yield return Cutscene.Wait(1.4f);
            yield return cs.Say(heroName, "Chains... something's coming down.", HeroPitch, 0.6f);
            yield return Cutscene.Wait(3.6f);
            StartCoroutine(cs.Shot(() => c - away * 0.5f + Up(4.2f) + away * 2.4f, () => c + Up(3.4f) + away * 1.8f, () => c, () => c, 50f, 42f, 4.5f, 0.003f));
            yield return Cutscene.Wait(0.6f);
            yield return cs.Say(heroName, "Food. Laid out on the stone like a table.", HeroPitch, 0.8f);
            var other = NearestPrisoner(c);
            if (other != null)
            {
                var o = other.transform;
                StartCoroutine(cs.Shot(() => c + Up(1.6f) + (o.position - c).normalized * 1.5f, () => c + Up(1.5f) + (o.position - c).normalized * 2f, () => Head(o, 1.3f), () => Head(o, 1.3f), 44f, 38f, 3.5f, 0.003f));
                yield return cs.Say(heroName, "And every one of them is looking at it.", HeroPitch, 1.0f);
            }
        }

        IEnumerator Lower(float seconds)
        {
            Vector3 from = slab.position;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                slab.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                PitSounds.PlatformMoving(slab.position, 3f);
                yield return null;
            }
            slab.position = target;
            PitSounds.PlatformStop(target);
        }

        protected override void Finish()
        {
            if (slab != null) slab.position = target;
            PitStory.Mark(PitScenes.SeenPlatform);
        }
    }

    /// <summary>A rider: someone on the slab, going down with the food.</summary>
    public class PitRiderScene : PitScene
    {
        public static void Play() => Launch<PitRiderScene>("A Rider");

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var rider = PM.RiderOnBoard;
            int f = PM.HeroFloor; Vector3 c = C(f);
            var hero = HeroHere();
            Vector3 at = hero.position;
            Transform r = rider != null ? rider : PM.Platform.transform;
            Face(hero, r.position);
            if (rider != null) StartCoroutine(TurnTo(rider, hero.position, 1.2f, 0.6f));   // he looks back at the one staying
            StartCoroutine(cs.Shot(() => Shoulder(hero, r, 0.6f), () => Shoulder(hero, r, 0.3f), () => Head(r, 1.2f), () => Head(r, 1.2f), 42f, 36f, 5f, 0.003f));
            yield return Cutscene.Wait(0.8f);
            yield return cs.Say(heroName, "He's riding it down... further than the food goes.", HeroPitch, 0.6f);
            yield return cs.Say(heroName, "Anything's better than this floor, I suppose.", HeroPitch, 1.0f);
        }

        protected override void Finish() => PitStory.Mark(PitScenes.SeenRider);
    }

    /// <summary>A new depth stage: a few seconds over the floor, its name, a line from him; then a checkpoint.</summary>
    public class PitStageScene : PitScene
    {
        static string next;
        string stage;
        // the light falls with depth like every Pit scene (the user, 2026-11-06, replacing 2026-10-28's extra light for the
        // deeper stages): the Bottom's scene is black, her eyes the only light
        protected override bool HideCreatures => (stage ?? next) == PitScenes.StageBottom;

        public static string TitleOf(string flag) => flag == PitScenes.StageDrip ? "The Drip" : flag == PitScenes.StageRot ? "The Rot" : flag == PitScenes.StageHungry ? "The Hungry" : flag == PitScenes.StageBottom ? "The Bottom" : "The Ledge";

        public static void Play(string stageFlag)
        {
            next = stageFlag;
            // each by its own name (the gallery's key)
            if (stageFlag == PitScenes.StageDrip) Launch<PitStageScene>("The Drip");
            else if (stageFlag == PitScenes.StageRot) Launch<PitStageScene>("The Rot");
            else if (stageFlag == PitScenes.StageHungry) Launch<PitStageScene>("The Hungry");
            else Launch<PitStageScene>("The Bottom");
        }

        protected override IEnumerator Run()
        {
            stage = next;
            cs.Letterbox(true);
            yield return null;
            string sub = stage == PitScenes.StageDrip ? "Floors 13 to 32" : stage == PitScenes.StageRot ? "Floors 33 to 56" : stage == PitScenes.StageHungry ? "Floors 57 to 80" : "Below the last floor";
            string line = stage == PitScenes.StageDrip ? "Water runs down every wall. At least there's water."
                        : stage == PitScenes.StageRot ? "That smell... whatever gets this far down has gone bad."
                        : stage == PitScenes.StageHungry ? "Nobody here looks at the food the way they look at me."
                        : "No floor under this one. Nothing comes down here but the slab.";
            int f = PM.HeroFloor; Vector3 c = C(f);
            var hero = HeroHere();
            float y0 = hero.eulerAngles.y + 150f;
            StartCoroutine(cs.Orbit(() => c, y0, y0 + 80f, 6.2f, 5.2f, 4.2f, 3.4f, Up(0.6f), 52f, 50f, 7.5f));
            yield return Cutscene.Wait(0.8f);
            StartCoroutine(cs.Title(TitleOf(stage), sub, 2.2f));
            yield return Cutscene.Wait(3.6f);
            yield return cs.Say(heroName, line, HeroPitch, 1.2f);
        }

        protected override void Finish()
        {
            PitStory.Mark(stage ?? next);
            PitScenes.Checkpoint();
        }
    }

    /// <summary>Finding Nyx: black, then two eyes; with light (his Ember, or the last oil in a lamp by her nest) he sees a
    /// woman sitting on the ground with her back to the wall.</summary>
    public class NyxFoundScene : PitScene
    {
        public const string Woman = "The woman in the dark";
        public static void Play() => Launch<NyxFoundScene>("In the Dark");
        protected override float FillLight => 0f;   // only her eyes, then the lamp or his Ember
        protected override bool HideCreatures => true;

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var nyx = PM.Nyx != null ? PM.Nyx.transform : null;
            if (nyx == null) yield break;
            int b = PM.World.Bottom; var room = PM.RoomAt(b);
            var hero = HeroHere();
            Face(hero, nyx.position);
            var eyes = PitScenes.Eyes(nyx, 0f);
            bool ember = Skills.HeroEmber.IsLit(Hero.Current);
            StartCoroutine(cs.Shot(() => Shoulder(hero, nyx), () => Shoulder(hero, nyx, -0.3f), () => nyx.position + Up(0.8f), () => nyx.position + Up(0.8f), 44f, 40f, 4f, 0.003f));
            for (float t = 0f; t < 2.2f; t += Time.unscaledDeltaTime) { PitScenes.SetGlow(eyes, Mathf.Clamp01((t - 0.6f) / 1.2f)); yield return null; }
            yield return cs.Say(heroName, "...Someone's there. Eyes, in the dark.", HeroPitch, 0.5f);

            // light
            Vector3 toward = nyx.position - hero.position; toward.y = 0f;
            yield return Walk(hero, hero.position, hero.position + toward.normalized * Mathf.Min(1.6f, toward.magnitude - 1.8f), 1.2f);
            Light glow;
            if (ember)
            {
                glow = new GameObject("Ember Glow").AddComponent<Light>();
                glow.transform.SetParent(hero, false); glow.transform.localPosition = new Vector3(0f, 1.2f, 0.5f);
                glow.type = LightType.Point; glow.color = new Color(1f, 0.55f, 0.25f); glow.range = 7f; glow.shadows = LightShadows.None;
            }
            else
            {
                glow = room != null ? PitDressing.LightNestLamp(room.transform) : null;
                AudioDirector.Play(SfxKind.Place, 0.6f, 1.2f, nyx.position);
                yield return cs.Say(heroName, "A lamp... still a little oil in it.", HeroPitch, 0.3f);
            }
            float full = glow != null ? (ember ? 2.4f : 1.4f) : 0f;
            for (float t = 0f; t < 1.4f && glow != null; t += Time.unscaledDeltaTime) { glow.intensity = full * Mathf.SmoothStep(0f, 1f, t / 1.4f) * (0.9f + Mathf.Sin(t * 30f) * 0.1f); yield return null; }
            if (glow != null) glow.intensity = full;

            // her: sitting on the ground, her back to the wall
            Vector3 face = nyx.position + nyx.forward * 2.2f + Up(1.0f) + nyx.right * 0.4f;
            StartCoroutine(cs.Shot(() => face, () => face - nyx.forward * 0.4f, () => nyx.position + Up(0.75f), () => nyx.position + Up(0.75f), 40f, 34f, 6f, 0.002f));
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { PitScenes.SetGlow(eyes, 1f - t); yield return null; }   // in the light, only a face
            yield return cs.Say(Woman, "...Another one. Come to finish me, or to watch?", NyxPitch, 0.6f);
            yield return cs.Say(heroName, "Neither.", HeroPitch, 1.0f);
        }

        protected override void Finish()
        {
            PitStory.Mark(PitScenes.NyxFound);
            PitStory.Mark(PitScenes.LampLit);
            if (PM != null)
            {
                var room = PM.RoomAt(PM.World.Bottom);
                if (room != null) PitDressing.LightNestLamp(room.transform);
                if (PM.Nyx != null) PitScenes.Eyes(PM.Nyx.transform, 0f);
            }
        }
    }

    /// <summary>Fed and clean, Nyx gets up: slowly, a stretch, her eyes alight.</summary>
    public class NyxStandsScene : PitScene
    {
        public static void Play() => Launch<NyxStandsScene>("Nyx Stands");
        protected override bool HideCreatures => true;

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var nyx = PM.Nyx != null ? PM.Nyx.transform : null;
            if (nyx == null) yield break;
            var hero = HeroHere();
            // he stands at her side, out of the shot in front of her (2026-11-07: fed from the front, he stood in the camera's way)
            Vector3 side = nyx.position - nyx.right * 1.6f + nyx.forward * 0.7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(side, out var sideHit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) side = sideHit.position;
            var heroAgent = Hero.Current != null ? Hero.Current.Movement.Agent : null;
            if (heroAgent != null && heroAgent.enabled && heroAgent.isOnNavMesh) heroAgent.Warp(side);   // the real one, for after
            hero.position = side;   // and the scene's stand-in of him
            Face(hero, nyx.position);
            var anim = Anim(nyx);
            var vis = nyx.Find("Visual");
            var eyes = PitScenes.Eyes(nyx, 0f);
            Vector3 face = nyx.position + nyx.forward * 2.6f + Up(1.1f) + nyx.right * 0.5f;
            StartCoroutine(cs.Shot(() => face, () => face + Up(0.6f), () => nyx.position + Up(0.8f), () => nyx.position + Up(1.3f), 42f, 38f, 7f, 0.002f));
            yield return Cutscene.Wait(0.6f);
            yield return cs.Say("Nyx", "Don't. I'll get up on my own.", NyxPitch, 0.4f);
            if (anim != null) anim.SetTrigger("Stand");
            Vector3 from = vis != null ? vis.localPosition : Vector3.zero;
            for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime)
            {
                if (vis != null) vis.localPosition = Vector3.Lerp(from, Vector3.zero, Mathf.SmoothStep(0f, 1f, t / 1.4f));
                PitScenes.SetGlow(eyes, Mathf.Sin(Mathf.Clamp01(t / 1.4f) * Mathf.PI) * 0.8f);   // a flash as she rises
                yield return null;
            }
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say("Nyx", "The poison's out. I can feel my hands again.", NyxPitch, 0.5f);
            yield return cs.Say("Nyx", "...Thank you. I don't say that often.", NyxPitch, 1.0f);
            // and the way out
            // the two of them from the side, from the room's middle (her nest is in a corner)
            Vector3 mid = (hero.position + nyx.position) * 0.5f, across = Vector3.Cross(Vector3.up, nyx.position - hero.position); across.y = 0f;
            across = across.sqrMagnitude > 0.001f ? across.normalized : Vector3.forward;
            if (Vector3.Dot(across, C(PM.HeroFloor) - mid) < 0f) across = -across;
            Vector3 two = mid + across * 3.6f + Up(1.7f);
            StartCoroutine(cs.Shot(() => two, () => two + across * 0.3f + Up(0.1f), () => mid + Up(1.1f), () => mid + Up(1.2f), 44f, 42f, 8f, 0.002f));
            yield return cs.Say("Nyx", "Now listen. The slab comes down every morning. Here at the bottom it shakes, turns, and goes up fast. All the way.", NyxPitch, 0.6f);
            yield return cs.Say("Nyx", "It stops for nobody on the way up. So we're on it before it turns, and we ride it past every floor. Past the top.", NyxPitch, 0.6f);
            yield return cs.Say(heroName, "Into the guards.", HeroPitch, 0.4f);
            yield return cs.Say("Nyx", "Into their kitchen. Leave the guards to me. You keep up.", NyxPitch, 1.2f);
        }

        protected override void Finish()
        {
            if (PM == null) return;
            PM.NyxUp();
            if (PM.Nyx != null) PitScenes.Eyes(PM.Nyx.transform, 0f);
        }
    }

    /// <summary>The escape: up on floor 0, the guards go for him; Nyx kills them all in a few heartbeats, kicks the staff
    /// door open, and the two of them run out. The chapter ends.</summary>
    public class PitEscapeScene : PitScene
    {
        public static void Play() => Launch<PitEscapeScene>("Out");
        protected override bool HoldStaff => false;
        readonly List<AI.EnemyAI> staff = new List<AI.EnemyAI>();

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            PM.SpawnStaffNow();
            staff.AddRange(PM.Staff());
            var companion = NyxCompanion.Current;
            var nyx = PM.Nyx != null ? PM.Nyx.transform : (companion != null ? companion.transform : null);
            if (companion != null) companion.enabled = false;
            if (PM.Nyx != null && PM.Nyx.Agent != null) PM.Nyx.Agent.enabled = false;
            foreach (var e in staff) { e.enabled = false; var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false; }
            Vector3 c = C(0);
            var hero = HeroHere();
            if (nyx != null) nyx.position = hero.position - hero.forward * 1.2f + hero.right * 0.6f;

            // they come for him
            StartCoroutine(cs.Shot(() => c + new Vector3(0.5f, 8.5f, -3.5f), () => c + new Vector3(0.3f, 7.8f, -3.0f), () => hero.position + Up(0.8f), () => hero.position + Up(0.8f), 52f, 48f, 3f, 0.003f));
            foreach (var e in staff) { if (e == null) continue; Face(e.transform, hero.position); StartCoroutine(Walk(e.transform, e.transform.position, Vector3.Lerp(e.transform.position, hero.position, 0.45f), 1.6f)); }
            yield return cs.Say("Guard", "One of them got out! Kill h—", 0.85f, 0.1f);

            // Nyx, from one to the next, faster than they can turn
            var nanim = Anim(nyx);
            foreach (var e in staff)
            {
                if (e == null || nyx == null) continue;
                var t = e.transform;
                nyx.position = t.position - t.forward * 0.9f;
                Face(nyx, t.position);
                PitSpellsFx(nyx.position);
                if (nanim != null) nanim.SetTrigger("Attack");
                StartCoroutine(cs.Shot(() => t.position + (nyx.position - t.position).normalized * 3.2f + Vector3.Cross(Vector3.up, nyx.forward) * 1.5f + Up(1.8f),
                                       () => t.position + (nyx.position - t.position).normalized * 3.0f + Vector3.Cross(Vector3.up, nyx.forward) * 1.4f + Up(1.7f),
                                       () => t.position + Up(1f), () => t.position + Up(1f), 46f, 44f, 0.5f, 0.002f));
                yield return Cutscene.Wait(0.18f);
                AudioDirector.Play(SfxKind.HitPhysical, 1f, Random.Range(0.85f, 1.1f), t.position);
                e.Damageable.Kill();
                cs.Shake(0.12f);
                yield return Cutscene.Wait(0.32f);
            }
            yield return Cutscene.Wait(0.4f);
            if (nyx != null) yield return cs.Say("Nyx", "Told you. Leave the guards to me.", NyxPitch, 0.4f);

            // the door: one kick
            var room = PM.RoomAt(0);
            var leaf = room != null ? room.transform.Find("PK_StaffDoorLeaf") : null;
            Vector3 door = leaf != null ? leaf.position + leaf.right * 0.6f : c + PitRoom.StaffDoor + new Vector3(0f, 0f, -0.8f);
            Vector3 outward = leaf != null ? leaf.forward * -1f : Vector3.forward;   // the leaf faces into the kitchen
            Vector3 before = door - outward * 1.1f;
            if (nyx != null)
            {
                StartCoroutine(Walk(hero, hero.position, before - outward * 1.2f + Vector3.Cross(Vector3.up, outward) * 0.8f, 1.6f));
                StartCoroutine(cs.Shot(() => before - outward * 3.2f + Vector3.Cross(Vector3.up, outward) * 1.8f + Up(1.9f), () => before - outward * 2.8f + Vector3.Cross(Vector3.up, outward) * 1.6f + Up(1.7f),
                                       () => door + Up(1.2f), () => door + Up(1.1f), 48f, 44f, 3.4f, 0.003f));
                yield return Walk(nyx, nyx.position, before, 1.6f);
                Face(nyx, door);
                if (nanim != null) nanim.SetTrigger("Attack");
                yield return Cutscene.Wait(0.25f);
            }
            // smashed off its hinges (the user, 2026-10-28): the wood splits with a crack, the door flies back into the
            // dark beyond, splinters everywhere
            AudioDirector.Play(SfxKind.Collapse, 1f, 1.25f, door);
            AudioDirector.Play(SfxKind.Plank, 1f, 0.8f, door);
            AudioDirector.Play(SfxKind.HitCrit, 0.9f, 0.6f, door);
            cs.Shake(0.6f);
            for (int i = 0; i < 8; i++)
                VFX.SpellVfx.Burst(door + Vector3.Cross(Vector3.up, outward) * Random.Range(-0.6f, 0.6f) + Up(Random.Range(0.3f, 2.0f)), 0.5f, new Color(0.45f, 0.32f, 0.2f));
            if (leaf != null)
            {
                Vector3 from = leaf.position; Quaternion r0 = leaf.rotation;
                for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
                {
                    float k = Mathf.Sqrt(t / 0.35f);
                    leaf.position = from + outward * (1.25f * k) + Up(Mathf.Sin(k * Mathf.PI) * 0.25f);
                    leaf.rotation = r0 * Quaternion.Euler(-28f * k, 0f, 9f * k);   // tipping back, twisted off the top hinge
                    yield return null;
                }
                leaf.gameObject.SetActive(false);   // gone into the black beyond the doorway
                AudioDirector.Play(SfxKind.Thud, 0.8f, 0.7f, door + outward * 3f);
            }
            if (nyx != null) yield return cs.Say("Nyx", "Move!", NyxPitch, 0.1f);
            // out, both of them, into the dark beyond
            if (nyx != null) StartCoroutine(Walk(nyx, nyx.position, door + outward * 3f, 1.1f));
            StartCoroutine(Walk(hero, hero.position, door + outward * 3f, 1.5f));
            yield return Cutscene.Wait(0.9f);
            yield return cs.Fade(Color.black, 1f, 1.0f);
        }

        static void PitSpellsFx(Vector3 at) => AudioDirector.Play(SfxKind.Swing, 0.9f, 1.4f, at);

        protected override void Finish()
        {
            foreach (var e in staff) if (e != null && !e.IsDead) e.Damageable.Kill();
            if (PM != null) PM.Escape();
        }
    }

    /// <summary>Lying in the Pit and getting up (2026-11-06): the end of the cutscene moves' fall back (lying the way the
    /// KayKit fall did, so the shots still find him) and their get-up where the body has them, else the KayKit fall and
    /// its get-up.</summary>
    static class PitDown
    {
        public static bool Moves(Animator a) => a != null && a.HasState(0, Animator.StringToHash(Player.CutsceneMoves.DeathBack));
        public static string State(Animator a) => Moves(a) ? Player.CutsceneMoves.DeathBack : "Die";
        public static float Up(Animator a, float kaykit) => Moves(a) ? 2.3f : kaykit;
    }
}
