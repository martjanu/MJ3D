using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's fall (the user: hard, about 2–3 minutes, many jumps, debris to dodge; dying starts the fall again;
    /// the Three always make their own jumps). The burning tree goes over with the four on it:
    /// <list type="bullet">
    /// <item>A, the lean: the deck tilts and burning crates slide down it in lanes (a red lane shows where): click to
    /// step aside.</item>
    /// <item>B, through the crowns: the tree drops past other trees; a branch glows when one comes level — click it in the
    /// short window (time slows while it's open) and he leaps onto it, and it gives way under him in turn. Burning
    /// debris falls on whatever he stands on (red rings: step out). Ropes: grab one, swing, and let go in the bright
    /// window onto the next branch.</item>
    /// <item>C, the low canopy: faster, shorter windows, down to the river.</item>
    /// </list>
    /// A missed branch or rope, or the debris taking all but the last of his health, is a fall: everything starts again
    /// from the lean. The hero is driven here, not by the NavMesh: his agent is off for the whole fall.
    /// </summary>
    public class TreeFall : MonoBehaviour
    {
        public const float Window = 1.2f, LateWindow = 0.95f, SlowTime = 0.35f, DebrisWarn = 1.3f, DebrisShare = 0.34f;
        public static readonly Vector3 Origin = new Vector3(2600f, 990f, 0f);

        public static bool Running { get; private set; }
        /// <summary>Play tests only: every window is taken in time and every red mark stepped out of (never set in play).</summary>
        public static bool AutoPlay;
        /// <summary>Times the fall has started over (this attempt's number, from 1).</summary>
        public int Attempt { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Running = false; AutoPlay = false; }

        System.Action onLanded;
        Transform set, platform;
        Vector3 standLocal;
        float targetX;
        bool failed;
        string failLine;
        Hero hero;
        Camera cam;
        Light glowLight;
        readonly List<Transform> three = new List<Transform>();
        readonly Vector3[] threeOffsets = { new Vector3(-5.5f, 0f, 2f), new Vector3(5.5f, 0f, 1.5f), new Vector3(0f, 0.5f, -6f) };
        static Material fire, bark, glowMat, warn, water;

        public static TreeFall Begin(System.Action landed)
        {
            var go = new GameObject("The Fall");
            var f = go.AddComponent<TreeFall>();
            f.onLanded = landed;
            return f;
        }

        void Start() => StartCoroutine(Loop());

        void OnDestroy()
        {
            Running = false;
            Time.timeScale = 1f;
            World.DayNightLighting.FullMoon = 0f;
            if (hero != null) { hero.Damageable.HealthFloor = 0f; hero.Movement.AcceptInput = hero.IsAlive; }
            UI.BossBar.ScriptedOn = false;
        }

        static Material M(Color c, float glow = 0f) => Core.RuntimeMaterials.SharedLit(c, 0.2f, 0f, glow);

        static readonly Color Gold = new Color(1f, 0.82f, 0.35f), Red = new Color(1f, 0.15f, 0.05f);

        /// <summary>A piece of the canopy kit (Resources/Canopy/CK_*), or null.</summary>
        static Transform Kit(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var src = Resources.Load<GameObject>("Canopy/" + name);
            if (src == null) return null;
            var g = Object.Instantiate(src, parent, false);
            g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = scale;
            return g.transform;
        }

        /// <summary>The camera's side of the hero, flat (where nothing tall may stand).</summary>
        Vector3 CamOffset()
        {
            Vector3 d = cam != null && hero != null ? cam.transform.position - hero.transform.position : Vector3.back;
            d.y = 0f; return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.back;
        }

        static void Hide(Transform t) { if (t != null && t.TryGetComponent(out Renderer rd)) rd.enabled = false; }

        IEnumerator Loop()
        {
            Running = true;
            hero = Hero.Current;
            cam = Camera.main;
            if (hero == null) yield break;
            fire = M(new Color(1f, 0.45f, 0.1f), 2.2f); bark = M(new Color(0.3f, 0.22f, 0.15f)); glowMat = M(new Color(1f, 0.85f, 0.4f), 3f);
            warn = M(new Color(0.9f, 0.1f, 0.05f), 1.6f); water = M(new Color(0.12f, 0.3f, 0.36f));
            while (true)
            {
                Attempt++;
                failed = false;
                yield return Fall();
                if (!failed) break;
                // a fall: the screen goes, and the tree leans again
                Time.timeScale = 1f;
                UIMessageEvent.Warn(failLine ?? "You fall.");
                AudioDirector.Play(SfxKind.HurtHero, 0.8f, 0.8f);
                yield return new WaitForSecondsRealtime(1.6f);
                Clear();
                if (hero != null) hero.RestoreAll();
            }
            Clear();
            Running = false;
            var t = onLanded; onLanded = null;
            Destroy(gameObject);
            t?.Invoke();
        }

        void Clear()
        {
            if (set != null) Destroy(set.gameObject);
            set = null; platform = null;
            three.Clear();
            Time.timeScale = 1f;
            UI.BossBar.ScriptedOn = false;
        }

        // ---------------------------------------------------------------- the pieces

        Transform Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collide = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.SetParent(parent, false); g.transform.position = pos; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Destroy(g.GetComponent<Collider>());
            return g.transform;
        }

        /// <summary>A branch (or the trunk's deck) to stand on: a slab of bark, burning at one end.</summary>
        Transform Branch(Vector3 at, float length, bool burning)
        {
            var b = new GameObject("Branch").transform; b.SetParent(set, false); b.position = at;
            var slab = Box("Bark", b, at, new Vector3(2.4f, 0.6f, length), bark, true);
            slab.gameObject.layer = LayerMask.NameToLayer("Interactable");
            if (Kit(burning ? "CK_BranchBurnt" : "CK_Branch", b, at + new Vector3(0f, 0.3f, length / 2f), Quaternion.identity, new Vector3(0.95f, 1f, length / 10f)) != null) Hide(slab);
            if (burning) CanopyFire.Add(b, at + new Vector3(0f, 0.3f, -length * 0.4f), 0.8f, 1.2f, false, platform == null);   // (only the first deck crackles aloud)
            return b;
        }

        Transform Actor(string prefab, Vector3 at)
        {
            var src = Resources.Load<GameObject>("Visuals/" + prefab);
            var root = new GameObject(prefab).transform; root.SetParent(set, false); root.position = at;
            if (src != null) { var v = Instantiate(src, root); v.transform.localPosition = Vector3.zero; }
            return root;
        }

        void Crowns(float fromY, float toY)
        {
            // the giant trunks of the jungle all round, from the floor up past the camp: what he falls past. None on the
            // camera's side (it looks down at him from there: a crown or trunk in between would fill the screen)
            var rnd = new System.Random(2600);
            Vector3 camDir = cam != null && hero != null ? cam.transform.position - hero.transform.position : Vector3.back;
            camDir.y = 0f; camDir = camDir.sqrMagnitude > 0.01f ? camDir.normalized : Vector3.back;
            bool CamSide(Vector3 at) { Vector3 d = at - Origin; d.y = 0f; return d.sqrMagnitude > 0.01f && Vector3.Dot(d.normalized, camDir) > 0.2f; }
            for (int k = 0; k < 9; k++)
            {
                float a = k * 40f * Mathf.Deg2Rad + (float)rnd.NextDouble() * 0.4f, r = 16f + (float)rnd.NextDouble() * 18f;
                Vector3 foot = new Vector3(Origin.x + Mathf.Sin(a) * r, 0f, Origin.z + Mathf.Cos(a) * r);
                if (CamSide(foot)) continue;
                Kit("CK_Trunk", set, foot, Quaternion.Euler(0f, k * 47f, 0f), new Vector3(3.2f, 104f, 3.2f));
            }
            // their crowns and branches all the way down; the high ones burning
            int fires = 0;
            for (float y = fromY; y > toY; y -= 18f)
            {
                for (int k = 0; k < 3; k++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, r = 20f + (float)rnd.NextDouble() * 18f;
                    Vector3 at = Origin + new Vector3(Mathf.Sin(a) * r, y - Origin.y, Mathf.Cos(a) * r);
                    if (CamSide(at)) continue;
                    bool burn = y > 650f && k == 0 && fires < 14;
                    if (Kit(y > 400f ? "CK_Crown" : "CK_CrownDark", set, at, Quaternion.Euler(0f, a * 57f, 0f), Vector3.one * 1.5f) == null)
                    {
                        var c = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(c.GetComponent<Collider>());
                        c.transform.SetParent(set, false); c.transform.position = at; c.transform.localScale = new Vector3(14f, 6f, 14f);
                        c.GetComponent<Renderer>().sharedMaterial = M(new Color(0.12f, 0.28f, 0.12f));
                    }
                    if (burn) { fires++; CanopyFire.Add(set, at + Vector3.up * 2f, 5f, 3.5f, true, false); }
                    if (k == 1) Kit("CK_Branch", set, at + new Vector3(0f, -3f, 0f), Quaternion.Euler(0f, a * 57f + 90f, 0f), Vector3.one * 1.3f);
                }
            }
            // the river under the trees: dark water between banks of undergrowth
            var river = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Destroy(river.GetComponent<Collider>());
            river.transform.SetParent(set, false); river.transform.position = new Vector3(Origin.x, 0f, Origin.z); river.transform.localScale = new Vector3(3f, 1f, 30f);
            river.GetComponent<Renderer>().sharedMaterial = M(new Color(0.03f, 0.07f, 0.08f));
            for (int k = -6; k <= 6; k++)
                for (int side = -1; side <= 1; side += 2)
                    Kit("CK_CrownDark", set, new Vector3(Origin.x + side * (18f + (k & 1) * 4f), -1.5f, Origin.z + k * 22f), Quaternion.Euler(0f, k * 33f, 0f), Vector3.one * 0.9f);
        }

        // ---------------------------------------------------------------- one attempt

        IEnumerator Fall()
        {
            set = new GameObject("Fall Set").transform; set.SetParent(transform, false);
            // the burning tree lights the way down: a warm glow that goes with him
            glowLight = new GameObject("Fire Glow").AddComponent<Light>();
            glowLight.transform.SetParent(set, false);
            glowLight.type = LightType.Point; glowLight.range = 22f; glowLight.intensity = 3.2f; glowLight.color = new Color(1f, 0.55f, 0.22f); glowLight.shadows = LightShadows.None;
            var below = new GameObject("Fire Below").AddComponent<Light>();
            below.transform.SetParent(set, false); below.transform.rotation = Quaternion.Euler(-55f, 30f, 0f);   // shining up from the burning floor
            below.type = LightType.Directional; below.intensity = 0.7f; below.color = new Color(1f, 0.5f, 0.2f); below.shadows = LightShadows.None;
            World.DayNightLighting.FullMoon = 1f;   // a bright night overhead: the fall must read
            Crowns(Origin.y - 10f, 20f);
            platform = Branch(Origin, 12f, true);
            // the tree itself, under the deck: it leans and goes over with it
            Kit("CK_Trunk", platform, Origin + new Vector3(0f, -60f, -7.5f), Quaternion.identity, new Vector3(3f, 6f, 3f));
            Kit("CK_Crown", platform, Origin + new Vector3(0f, 2f, -18f) - CamOffset() * 10f, Quaternion.identity, Vector3.one * 0.9f);
            CanopyFire.Add(platform, Origin + new Vector3(0f, -4f, -7.5f), 3f, 2.5f, false, true);
            standLocal = new Vector3(0f, 0.3f, 2f); targetX = 0f;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            hero.Movement.Agent.enabled = false;
            hero.Damageable.HealthFloor = 1f;
            three.Add(Actor("C4_Ezra", Origin + threeOffsets[0]));
            three.Add(Actor("V5_nyx", Origin + threeOffsets[1]));
            three.Add(Actor("V5_c1_aldric", Origin + threeOffsets[2]));
            var threePads = new List<Transform>();
            foreach (var off in threeOffsets) threePads.Add(Branch(Origin + off - Vector3.up * 0.3f, 4f, false));

            // ---- A: the lean (about 30 s): the deck tilts, burning crates slide down it in lanes
            UIMessageEvent.Show("The tree is going over. Stay on your feet — click to step out of the crates' way.", new Color(1f, 0.7f, 0.4f));
            AudioDirector.Play(SfxKind.TreeCreak, 1f, 0.7f, Origin);
            float leanTime = 30f, t0 = Time.time;
            int crates = 0;
            float nextCrate = Time.time + 3f;
            while (Time.time - t0 < leanTime && !failed)
            {
                float k = (Time.time - t0) / leanTime;
                platform.rotation = Quaternion.Euler(-28f * k, 0f, 6f * Mathf.Sin(k * 9f));
                platform.position = Origin + Vector3.down * (k * k * 12f);
                if (Time.time >= nextCrate && crates < 8) { crates++; nextCrate = Time.time + 3.2f; StartCoroutine(Crate()); }
                Stand(true);
                yield return null;
            }
            if (failed) yield break;
            AudioDirector.Play(SfxKind.TreeFall, 1f, 0.8f, platform.position);
            UIMessageEvent.Show("It's falling! Jump for the glowing branches — click them as they come level.", new Color(1f, 0.7f, 0.4f));

            // ---- B: through the crowns. Jumps, debris, two rope swings
            float speed = 7f;
            // (about 2½ minutes in all with the lean and the low canopy: the user asked for a hard, long fall)
            string[] plan = { "jump", "debris", "jump", "jump", "rope", "debris", "jump", "jump", "debris", "jump", "rope", "debris", "jump", "jump", "debris", "jump" };
            foreach (var step in plan)
            {
                if (failed) yield break;
                if (step == "jump") yield return Jump(speed, Window, threePads);
                else if (step == "rope") yield return Rope(speed, threePads);
                else yield return Debris(speed, 3);
            }
            // ---- C: the low canopy: faster, shorter windows
            speed = 10f;
            UIMessageEvent.Show("The low canopy — vines, then water below!", new Color(1f, 0.7f, 0.4f));
            for (int i = 0; i < 6 && !failed; i++)
            {
                yield return Jump(speed, LateWindow, threePads);
                if ((i == 1 || i == 3) && !failed) yield return Debris(speed, 2);
            }
            if (failed) yield break;
            // the last drop: off the end and down into the river
            Vector3 from = hero.transform.position, to = new Vector3(from.x, 0.4f, from.z);
            float dropT = Mathf.Max(1.5f, (from.y - 0f) / 30f);
            for (float u = 0f; u < dropT; u += Time.deltaTime)
            {
                float k = u / dropT;
                hero.transform.position = Vector3.Lerp(from, to, k * k);
                MoveThree(platform, threePads, 0f);
                yield return null;
            }
            hero.transform.position = to;
            AudioDirector.Play(SfxKind.Splash, 1f, 0.7f, to);
            AudioDirector.Play(SfxKind.Splash, 0.8f, 0.9f, to + Vector3.right * 4f);
            yield return new WaitForSeconds(0.6f);
        }

        void Fail(string line)
        {
            if (failed) return;
            failed = true; failLine = line;
        }

        /// <summary>Keep the hero where he stands on the platform; with <paramref name="steer"/>, a click on the platform
        /// moves him across it (left or right).</summary>
        void Stand(bool steer)
        {
            if (platform == null || hero == null) return;
            if (steer && GameInput.MovePressed && cam != null && Physics.Raycast(GameInput.MouseRay(cam), out var hit, 200f))
                if (hit.transform.IsChildOf(platform)) targetX = Mathf.Clamp(platform.InverseTransformPoint(hit.point).x, -1f, 1f);
            standLocal.x = Mathf.MoveTowards(standLocal.x, targetX, 5f * Time.deltaTime);
            if (glowLight != null) glowLight.transform.position = hero.transform.position + Vector3.up * 3f + CamOffset() * 2.5f;   // he always reads
            hero.transform.position = platform.TransformPoint(standLocal);
            if (hero.Damageable.Health.Current <= 1.5f) Fail("The fire takes you, and the tree goes on without you.");
        }

        /// <summary>A burning crate sliding down the tilted deck in one of three lanes (a red lane first).</summary>
        IEnumerator Crate()
        {
            if (platform == null) yield break;
            float lane = new[] { -0.9f, 0f, 0.9f }[Random.Range(0, 3)];
            var stripe = AI.BossTelegraphs.Strip(platform.TransformPoint(new Vector3(lane, 0.35f, 6f)), -platform.forward, 12f, 0.9f, DebrisWarn, Red).transform;
            stripe.SetParent(platform, true);
            if (AutoPlay) targetX = lane >= 0f ? -0.9f : 0.9f;
            yield return new WaitForSeconds(DebrisWarn);
            if (stripe != null) Destroy(stripe.gameObject);
            if (platform == null) yield break;
            var crate = Kit("CK_RainBarrel", platform, platform.TransformPoint(new Vector3(lane, 0.3f, 6f)), platform.rotation, Vector3.one);
            if (crate == null) crate = Box("Crate", platform, platform.TransformPoint(new Vector3(lane, 0.8f, 6f)), Vector3.one * 0.9f, fire);
            else CanopyFire.Add(crate, crate.position + Vector3.up * 1f, 0.3f, 0.5f, false, false);
            AudioDirector.Play(SfxKind.WoodSnap, 0.7f, 1f, crate.position);
            bool hit = false;
            for (float z = 6f; z > -7f && crate != null && platform != null; z -= 12f * Time.deltaTime)
            {
                crate.position = platform.TransformPoint(new Vector3(lane, 0.3f, z));
                if (!hit && Mathf.Abs(z - standLocal.z) < 0.7f && Mathf.Abs(lane - standLocal.x) < 0.6f) { hit = true; Hurt("A burning crate"); }
                yield return null;
            }
            if (crate != null) Destroy(crate.gameObject);
        }

        void Hurt(string what)
        {
            if (hero == null) return;
            AudioDirector.Play(SfxKind.Thud, 0.9f, 0.9f, hero.transform.position);
            var info = Combat.DamageInfo.Simple(hero.Damageable.Health.Max * DebrisShare, Combat.DamageType.Fire, null);
            hero.Damageable.ApplyDamage(info);
            UIMessageEvent.Warn(what + " hits you!");
        }

        /// <summary>The platform falls at <paramref name="speed"/> (the hero and the Three on it) for one frame.</summary>
        void Drop(float speed, List<Transform> pads)
        {
            if (platform == null) return;
            platform.position += Vector3.down * speed * Time.deltaTime;
            foreach (var p in pads) if (p != null) p.position += Vector3.down * speed * Time.deltaTime;
            MoveThree(platform, pads, 0f);
            Stand(true);
        }

        void MoveThree(Transform onto, List<Transform> pads, float hop)
        {
            for (int i = 0; i < three.Count && i < pads.Count; i++)
                if (three[i] != null && pads[i] != null) three[i].position = pads[i].position + Vector3.up * (0.3f + hop);
        }

        /// <summary>Burning debris from above: red rings on the platform, then the impact.</summary>
        IEnumerator Debris(float speed, int count)
        {
            for (int i = 0; i < count && !failed; i++)
            {
                float x = Random.Range(-0.9f, 0.9f), z = standLocal.z + Random.Range(-1f, 1f);
                Vector3 local = new Vector3(Mathf.Abs(x - standLocal.x) < 0.3f ? standLocal.x : x, 0.32f, z);
                var ring = AI.BossTelegraphs.Circle(platform.TransformPoint(local + Vector3.up * 0.05f), 0.7f, DebrisWarn, Red).transform;
                ring.SetParent(platform, true);
                if (AutoPlay) targetX = local.x > 0f ? -1f : 1f;
                for (float u = 0f; u < DebrisWarn && !failed; u += Time.deltaTime) { Drop(speed, Pads()); ring.position = platform.TransformPoint(local); yield return null; }
                if (ring != null) Destroy(ring.gameObject);
                if (failed) yield break;
                // the burning branch comes down where the ring was
                var hit = Kit("CK_BranchBurnt", set, platform.TransformPoint(local) + Vector3.up * 0.5f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(0.5f, 0.5f, 0.25f));
                if (hit != null) { CanopyFire.Add(hit, hit.position, 0.4f, 0.6f, false, false); StartCoroutine(FallAway(hit)); }
                AudioDirector.Play(SfxKind.WoodSnap, 0.9f, 0.8f, hero.transform.position);
                if (Mathf.Abs(local.x - standLocal.x) < 0.75f && Mathf.Abs(local.z - standLocal.z) < 0.75f) Hurt("A burning branch");
                for (float u = 0f; u < 0.9f && !failed; u += Time.deltaTime) { Drop(speed, Pads()); yield return null; }
            }
        }

        List<Transform> padsCache;
        List<Transform> Pads()
        {
            if (padsCache != null) return padsCache;
            padsCache = new List<Transform>();
            if (set != null) foreach (Transform c in set) if (c.name == "Branch" && c != platform && c.GetComponentInChildren<Light>() == null) padsCache.Add(c);
            return padsCache;
        }

        /// <summary>A branch comes level: it glows for the window (time slows); a click on it leaps onto it.</summary>
        IEnumerator Jump(float speed, float window, List<Transform> pads)
        {
            padsCache = pads;
            // the branch, ahead and below, still where its tree stands
            float side = Random.value < 0.5f ? -1f : 1f;
            float lead = 2.4f;
            Vector3 at = platform.position + new Vector3(side * 3.2f, -speed * lead, 5f);
            var b = Branch(at, 6f, false);
            var glow = new GameObject("Glow").transform; glow.SetParent(b, false); glow.position = at + Vector3.up * 0.4f;
            var gp = AI.BossTelegraphs.Patch(at + Vector3.up * 0.4f, 2.2f, Gold, 60f); gp.transform.SetParent(glow, true);
            var gl = new GameObject("Glow Light").AddComponent<Light>(); gl.transform.SetParent(glow, false); gl.transform.localPosition = Vector3.up * 2f;
            gl.type = LightType.Point; gl.range = 8f; gl.intensity = 4f; gl.color = Gold; gl.shadows = LightShadows.None;
            glow.gameObject.SetActive(false);
            for (float u = 0f; u < lead - window / 2f && !failed; u += Time.deltaTime) { Drop(speed, pads); yield return null; }
            if (failed) yield break;
            glow.gameObject.SetActive(true);
            AudioDirector.Play(SfxKind.UiTick, 0.8f, 1.4f);
            Time.timeScale = SlowTime;
            bool clicked = false;
            for (float u = 0f; u < window && !failed; u += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
            {
                Drop(speed, pads);
                if (GameInput.MovePressed && cam != null && Physics.Raycast(GameInput.MouseRay(cam), out var hit, 200f) && hit.transform.IsChildOf(b)) { clicked = true; break; }
                if (AutoPlay && u > window * 0.4f) { clicked = true; break; }
                yield return null;
            }
            Time.timeScale = 1f;
            glow.gameObject.SetActive(false);
            if (!clicked) { Fail("You miss the branch, and fall."); yield break; }
            yield return Leap(b, pads);
        }

        /// <summary>Over onto the new branch in an arc (the Three onto theirs); it gives way under him and falls on.</summary>
        IEnumerator Leap(Transform onto, List<Transform> pads)
        {
            Vector3 from = hero.transform.position, to = onto.TransformPoint(new Vector3(0f, 0.3f, 0f));
            AudioDirector.Play(SfxKind.Swing, 0.7f, 0.8f, from);
            var newPads = new List<Transform>();
            for (int i = 0; i < threeOffsets.Length; i++) newPads.Add(Branch(onto.position + threeOffsets[i] - Vector3.up * 0.3f, 4f, false));
            var threeFrom = new List<Vector3>();
            foreach (var a in three) threeFrom.Add(a != null ? a.position : Vector3.zero);
            for (float u = 0f; u < 0.6f; u += Time.deltaTime)
            {
                float k = u / 0.6f;
                Vector3 p = Vector3.Lerp(from, to, k); p.y += 2f * 4f * k * (1f - k);
                hero.transform.position = p;
                Vector3 dir = to - from; dir.y = 0f; if (dir.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(dir);
                for (int i = 0; i < three.Count; i++)
                    if (three[i] != null) { Vector3 q = Vector3.Lerp(threeFrom[i], newPads[i].position + Vector3.up * 0.3f, k); q.y += 2f * 4f * k * (1f - k); three[i].position = q; }
                yield return null;
            }
            AudioDirector.Play(SfxKind.Thud, 0.6f, 1.2f, to);
            AudioDirector.Play(SfxKind.TreeCreak, 0.6f, 1.1f, to);     // and it gives way under him
            var old = platform;
            foreach (var p in pads) if (p != null) Destroy(p.gameObject, 3f);
            if (old != null) StartCoroutine(FallAway(old));
            pads.Clear(); pads.AddRange(newPads);
            platform = onto;
            standLocal = new Vector3(0f, 0.3f, 0f); targetX = 0f;
        }

        IEnumerator FallAway(Transform t)
        {
            for (float u = 0f; u < 3f && t != null; u += Time.deltaTime) { t.position += Vector3.down * 25f * Time.deltaTime; t.Rotate(40f * Time.deltaTime, 0f, 0f); yield return null; }
            if (t != null) Destroy(t.gameObject);
        }

        /// <summary>A rope hangs in reach: click it to grab, swing, then click again in the bright window to let go onto
        /// the branch beyond.</summary>
        IEnumerator Rope(float speed, List<Transform> pads)
        {
            padsCache = pads;
            Vector3 anchor = platform.position + new Vector3(0f, 6f - speed * 2.4f, 7f);
            var rope = new GameObject("Rope").transform; rope.SetParent(set, false); rope.position = anchor;
            var line = new GameObject("Rope Line").transform; line.SetParent(rope, false); line.position = anchor + Vector3.down * 3f;
            var click = line.gameObject.AddComponent<BoxCollider>(); click.size = new Vector3(0.6f, 6f, 0.6f);
            line.gameObject.layer = LayerMask.NameToLayer("Interactable");
            if (Kit("CK_Vines", line, line.position + Vector3.down * 3f, Quaternion.identity, new Vector3(0.6f, 0.75f, 0.6f)) == null)
                Box("Rope", line, line.position, new Vector3(0.12f, 6f, 0.12f), M(new Color(0.6f, 0.5f, 0.3f)));
            var glow = new GameObject("Glow").AddComponent<Light>().transform; glow.SetParent(rope, false); glow.position = anchor + Vector3.down * 2f;
            var rl = glow.GetComponent<Light>(); rl.type = LightType.Point; rl.range = 7f; rl.intensity = 4f; rl.color = Gold; rl.shadows = LightShadows.None;
            glow.gameObject.SetActive(false);
            for (float u = 0f; u < 2.4f - Window / 2f && !failed; u += Time.deltaTime) { Drop(speed, pads); yield return null; }
            if (failed) yield break;
            glow.gameObject.SetActive(true);
            Time.timeScale = SlowTime;
            bool grabbed = false;
            for (float u = 0f; u < Window && !failed; u += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
            {
                Drop(speed, pads);
                if (GameInput.MovePressed && cam != null && Physics.Raycast(GameInput.MouseRay(cam), out var hit, 200f) && hit.transform.IsChildOf(rope)) { grabbed = true; break; }
                if (AutoPlay && u > Window * 0.4f) { grabbed = true; break; }
                yield return null;
            }
            Time.timeScale = 1f;
            glow.gameObject.SetActive(false);
            if (!grabbed) { Fail("The rope swings past your fingers."); yield break; }
            // the swing: out under the anchor and up the far side; the far branch waits beyond
            AudioDirector.Play(SfxKind.Creak, 0.8f, 0.8f, anchor);
            Vector3 far = anchor + new Vector3(0f, -4.5f, 6.5f);
            var target = Branch(far + Vector3.down * 0.6f + Vector3.forward * 2.5f, 6f, false);
            var old = platform;
            foreach (var p in pads) if (p != null) Destroy(p.gameObject, 3f);
            if (old != null) StartCoroutine(FallAway(old));
            pads.Clear();
            var newPads = new List<Transform>();
            for (int i = 0; i < threeOffsets.Length; i++) newPads.Add(Branch(target.position + threeOffsets[i] - Vector3.up * 0.3f, 4f, false));
            platform = null;
            bool let = false;
            float swingT = 2.6f;
            for (float u = 0f; u < swingT && !let; u += Time.deltaTime)
            {
                float k = u / swingT;
                float ang = Mathf.Lerp(-55f, 60f, Mathf.SmoothStep(0f, 1f, k)) * Mathf.Deg2Rad;
                hero.transform.position = anchor + new Vector3(0f, -Mathf.Cos(ang) * 5.5f, Mathf.Sin(ang) * 5.5f);
                line.position = (anchor + hero.transform.position) / 2f + Vector3.up * 0.9f;
                line.up = (anchor - hero.transform.position).normalized;
                bool bright = k > 0.72f && k < 0.95f;
                glow.gameObject.SetActive(bright);
                Time.timeScale = bright ? SlowTime : 1f;
                if (bright && (GameInput.MovePressed || (AutoPlay && k > 0.8f))) let = true;
                MoveThreeTo(newPads, k);
                yield return null;
            }
            Time.timeScale = 1f;
            glow.gameObject.SetActive(false);
            if (!let) { Fail("You hang on too long — the rope swings back into the fire."); yield break; }
            // let go: a short flight onto the far branch, which gives way and falls on with him
            Vector3 from = hero.transform.position, to = target.TransformPoint(new Vector3(0f, 0.3f, 0f));
            for (float u = 0f; u < 0.5f; u += Time.deltaTime)
            {
                float k = u / 0.5f;
                Vector3 p = Vector3.Lerp(from, to, k); p.y += 1.5f * 4f * k * (1f - k);
                hero.transform.position = p;
                MoveThreeTo(newPads, k);
                yield return null;
            }
            AudioDirector.Play(SfxKind.Thud, 0.6f, 1.2f, to);
            Destroy(rope.gameObject, 0.5f);
            platform = target;
            standLocal = new Vector3(0f, 0.3f, 0f); targetX = 0f;
            pads.AddRange(newPads);
            padsCache = pads;
        }

        void MoveThreeTo(List<Transform> pads, float k)
        {
            for (int i = 0; i < three.Count && i < pads.Count; i++)
                if (three[i] != null && pads[i] != null) three[i].position = Vector3.Lerp(three[i].position, pads[i].position + Vector3.up * 0.3f, k);
        }
    }
}
