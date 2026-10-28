using System.Collections;
using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// One arm of the kraken: a chain of tapering, wet segments with pale suckers along the inside of the curl — a
    /// tower of flesh, thick as a hogshead at the water. Its pose is an even curl from the water (<see cref="curl"/>
    /// radians in all, <see cref="length"/> metres) turned toward <see cref="facing"/>, and it is never still: it swings
    /// from side to side, the curl breathes in and out, and waves roll up it from the water to the tip.
    /// <para>It can be killed. Its <see cref="Body"/> (what blows, spells and the crew aim at) rides along it: on the
    /// deck where it lies after a strike (<see cref="Stuck"/>), otherwise where it rears closest to the ship. Cut down,
    /// it slumps back into the sea and stays there.</para>
    /// </summary>
    public class Tentacle : MonoBehaviour
    {
        public const int Segments = 18;
        public const float Thickness = 3.1f;   // radius at the water
        public float length = 36f, curl = 0.6f, facing, sway = 1f;
        public float rise;   // 0 under the water .. 1 fully out
        readonly Transform[] joints = new Transform[Segments];
        float phase, speed, hitAt = -10f;
        public bool Striking { get; set; }
        /// <summary>How much of the idle writhing still plays during a strike or a grab (0 = held to the pose).</summary>
        public float Hold { get; set; }
        public float FlinchUntil { get; private set; }
        /// <summary>Lying across the deck after a strike: within reach of a sword.</summary>
        public bool Stuck { get; set; }
        public Damageable Body { get; private set; }
        public bool Dead { get; private set; }
        /// <summary>Alive and up out of the water (a fit target).</summary>
        public bool Up => !Dead && gameObject.activeSelf && rise > 0.9f;
        public event System.Action<Tentacle> Killed;

        static Material skin, sucker, barBack, barFill;
        Transform bar, barPivot;

        public static Tentacle Make(Transform parent, Vector3 basePos, float yaw, float len, float hp = 0f)
        {
            if (skin == null)
            {
                skin = new Material(Core.ShaderLibrary.Lit); skin.SetColor("_BaseColor", new Color(0.36f, 0.1f, 0.18f)); skin.SetFloat("_Smoothness", 0.78f);
                skin.EnableKeyword("_EMISSION"); skin.SetColor("_EmissionColor", new Color(0.16f, 0.03f, 0.08f));
                sucker = new Material(Core.ShaderLibrary.Lit); sucker.SetColor("_BaseColor", new Color(0.85f, 0.6f, 0.6f)); sucker.SetFloat("_Smoothness", 0.5f);
                sucker.EnableKeyword("_EMISSION"); sucker.SetColor("_EmissionColor", new Color(0.25f, 0.14f, 0.15f));
                var unlit = Core.ShaderLibrary.Unlit;
                barBack = new Material(unlit); barBack.SetColor("_BaseColor", new Color(0.05f, 0.03f, 0.04f));
                barFill = new Material(unlit); barFill.SetColor("_BaseColor", new Color(0.85f, 0.15f, 0.3f));
            }
            var go = new GameObject("Tentacle");
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            var t = go.AddComponent<Tentacle>();
            t.length = len; t.facing = yaw; t.phase = Random.Range(0f, 20f); t.speed = Random.Range(0.8f, 1.25f);
            t.Build(hp);
            return t;
        }

        void Build(float hp)
        {
            Transform prev = transform;
            for (int i = 0; i < Segments; i++)
            {
                var j = new GameObject("J" + i).transform;
                j.SetParent(prev, false);
                j.localPosition = i == 0 ? Vector3.zero : Vector3.up * (length / Segments);
                joints[i] = j;
                float k = i / (float)(Segments - 1);
                float r = Mathf.Lerp(Thickness, 0.3f, Mathf.Pow(k, 0.8f));
                var seg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(seg.GetComponent<Collider>());
                seg.name = "Flesh";
                seg.transform.SetParent(j, false);
                float segLen = length / Segments;
                seg.transform.localPosition = Vector3.up * segLen * 0.5f;
                seg.transform.localScale = new Vector3(r * 2f, segLen * 0.75f + r, r * 2f);
                var sr = seg.GetComponent<Renderer>(); sr.sharedMaterial = skin;
                if (i > 1 && i < Segments - 1)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var su = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        Destroy(su.GetComponent<Collider>());
                        su.name = "Sucker";
                        su.transform.SetParent(j, false);
                        su.transform.localPosition = new Vector3(s * r * 0.45f, segLen * 0.5f, r * 0.82f);
                        su.transform.localScale = new Vector3(r * 0.55f, r * 0.55f, r * 0.2f);
                        var r2 = su.GetComponent<Renderer>(); r2.sharedMaterial = sucker; r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                prev = j;
            }
            // what gets hit: a body that rides along the arm (see LateUpdate)
            var bodyGo = new GameObject("Tentacle Body");
            bodyGo.layer = Layers.Enemy;
            bodyGo.transform.SetParent(transform.parent, false);
            var sc = bodyGo.AddComponent<SphereCollider>(); sc.radius = 1.9f;
            Body = bodyGo.AddComponent<Damageable>();
            bool mortal = hp > 0f;
            Body.Configure(mortal ? hp : 100000f, 0f, 0f, null, CreatureTag.None);
            if (!mortal) Body.HealthFloor = 99000f;
            Body.Damaged += (r, i) => { FlinchUntil = Time.time + 0.35f; hitAt = Time.time; };
            Body.Died += OnKilled;
            if (mortal) BuildBar();
        }

        void BuildBar()
        {
            bar = new GameObject("Tentacle Health").transform;
            bar.SetParent(transform.parent, false);
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(back.GetComponent<Collider>());
            back.transform.SetParent(bar, false);
            back.transform.localScale = new Vector3(2.4f, 0.26f, 1f);
            back.GetComponent<Renderer>().sharedMaterial = barBack;
            barPivot = new GameObject("Fill").transform;
            barPivot.SetParent(bar, false);
            barPivot.localPosition = new Vector3(-1.12f, 0f, -0.01f);
            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(barPivot, false);
            fill.transform.localPosition = new Vector3(1.12f, 0f, 0f);
            fill.transform.localScale = new Vector3(2.24f, 0.18f, 1f);
            fill.GetComponent<Renderer>().sharedMaterial = barFill;
            foreach (var r in bar.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bar.gameObject.SetActive(false);
        }

        public void Retarget(float len) { length = len; for (int i = 1; i < Segments; i++) joints[i].localPosition = Vector3.up * (length / Segments); }

        public Transform Joint(int i) => joints[Mathf.Clamp(i, 0, Segments - 1)];

        void LateUpdate()
        {
            if (Dead && rise <= 0f) return;
            float t = (Time.time + phase) * speed;
            float flinch = Time.time < FlinchUntil ? -0.25f : 0f;
            float free = Striking ? Hold : 1f;
            // the whole arm swings round its base and the curl breathes in and out
            float swing = free * sway * (Mathf.Sin(t * 0.45f) * 22f + Mathf.Sin(t * 1.1f + 1.3f) * 9f);
            float breathe = free * sway * (Mathf.Sin(t * 0.6f + 0.7f) * 0.55f + Mathf.Sin(t * 1.7f) * 0.12f);
            transform.rotation = Quaternion.Euler(0f, facing + swing, 0f);
            float per = (curl + breathe + flinch) / Segments;
            for (int i = 0; i < Segments; i++)
            {
                float k = i / (float)Segments;
                // waves running up the arm, both ways round, bigger toward the tip
                float wob = free * sway * (Mathf.Sin(t * 2.1f - k * 7f) * 7f + Mathf.Sin(t * 3.3f - k * 11f) * 2.5f) * (0.25f + k);
                float side = free * sway * (Mathf.Sin(t * 1.6f - k * 5.5f + 2f) * 9f) * (0.2f + k);
                joints[i].localRotation = Quaternion.Euler(per * Mathf.Rad2Deg + wob, 0f, side);
            }
            // rising out of the water: the whole arm slides up from below the surface
            var p = transform.position;
            float baseY = VoyageMap.SeaLevel - 1.2f - (1f - rise) * (length + 4f);
            transform.position = new Vector3(p.x, baseY, p.z);
            PlaceBody();
        }

        /// <summary>The body sits where you'd hit it: on the deck where the arm lies, else the part of it nearest the ship.</summary>
        void PlaceBody()
        {
            if (Body == null) return;
            Vector3 at;
            if (Stuck)
            {
                // the part of it lying lowest on the deck
                at = joints[Segments - 3].position;
                for (int i = Segments / 2; i < Segments; i++) if (joints[i].position.y < at.y && joints[i].position.y > VoyageMap.SeaLevel + 0.5f) at = joints[i].position;
            }
            else
            {
                var ship = VoyageManager.Current != null && VoyageManager.Current.Ship != null ? VoyageManager.Current.Ship.transform.position : Vector3.zero;
                at = joints[Segments / 2].position; float bd = float.MaxValue;
                for (int i = 4; i < Segments; i++)
                {
                    var j = joints[i].position;
                    if (j.y < VoyageMap.SeaLevel + 0.5f) continue;
                    float d = new Vector2(j.x - ship.x, j.z - ship.z).sqrMagnitude + Mathf.Abs(j.y - ship.y - 2f) * 6f;
                    if (d < bd) { bd = d; at = j; }
                }
            }
            Body.transform.position = at;
            if (bar == null) return;
            var ph = VoyageAttack.State;
            bool show = !Dead && rise > 0.5f && (Stuck || Time.time - hitAt < 4f) && !Cinematics.Cutscene.Active
                        && (ph == VoyageAttack.Phase.Hold || ph == VoyageAttack.Phase.Escape);
            if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
            if (!show) return;
            bar.position = at + Vector3.up * 3.2f;
            var cam = Camera.main;
            if (cam != null) bar.rotation = cam.transform.rotation;
            barPivot.localScale = new Vector3(Mathf.Clamp01(Body.Health.Current / Mathf.Max(1f, Body.Health.Max)), 1f, 1f);
        }

        void OnKilled()
        {
            if (Dead) return;
            Dead = true;
            Stuck = false;
            var c = Body.GetComponent<Collider>(); if (c != null) c.enabled = false;
            if (bar != null) bar.gameObject.SetActive(false);
            Killed?.Invoke(this);
            StartCoroutine(Collapse());
        }

        /// <summary>Cut down: it goes limp, slumps back off the deck and sinks out of sight for good.</summary>
        IEnumerator Collapse()
        {
            Striking = true; Hold = 0.6f;
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.8f, 0.25f, Body.transform.position);
            float c0 = curl, r0 = rise, l0 = length;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.8f)
            {
                curl = Mathf.Lerp(c0, c0 * 0.4f, x);
                Retarget(Mathf.Lerp(l0, l0 * 0.9f, x));
                yield return null;
            }
            Kraken.SeaBurst(new Vector3(transform.position.x, VoyageMap.SeaLevel + 0.2f, transform.position.z), 6f, new Color(0.8f, 0.9f, 0.95f));
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.6f) { rise = Mathf.Lerp(r0, 0f, x * x); curl = Mathf.Lerp(c0 * 0.4f, 0.1f, x); yield return null; }
            rise = 0f;
            Kraken.SeaBurst(new Vector3(transform.position.x, VoyageMap.SeaLevel + 0.2f, transform.position.z), 4f, new Color(0.8f, 0.9f, 0.95f));
            gameObject.SetActive(false);
        }

        void OnDisable() { if (bar != null) bar.gameObject.SetActive(false); }

        void OnDestroy()
        {
            if (Body != null) Destroy(Body.gameObject);
            if (bar != null) Destroy(bar.gameObject);
        }

        /// <summary>The tip's world position.</summary>
        public Vector3 Tip => joints[Segments - 1].TransformPoint(Vector3.up * (length / Segments));
    }

    /// <summary>
    /// The kraken: ten huge arms come up out of the sea all round the Kittiwake (two in the black water between her and
    /// the galleon, one rearing up beyond the galleon). For the minute you hold her they never stop writhing, and every
    /// second or so one rears and smashes down onto someone, the deck or her rail (a ring warns where) — and then lies
    /// there across the deck for a while, writhing, slowly dragging itself back off her: that's when swords and spells
    /// can reach it. Each arm can be cut down (<see cref="Killed"/>); a sailor a blow would kill is snatched off the deck
    /// and dragged under instead. Now and then one goes for YOU (<see cref="Seize"/>). After the minute it goes on more
    /// slowly while you get off her.
    /// </summary>
    public class Kraken : MonoBehaviour
    {
        /// <summary>Spray where an arm breaks the surface or goes back under, and the sound of it: the bigger the
        /// spray, the deeper the splash.</summary>
        public static void SeaBurst(Vector3 at, float size, Color color)
        {
            VFX.SpellVfx.Burst(at, size, color);
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, Mathf.Clamp01(0.55f + size * 0.08f), Mathf.Lerp(0.85f, 0.5f, Mathf.InverseLerp(3f, 6f, size)), at);
        }

        public static Kraken Current { get; private set; }
        readonly List<Tentacle> arms = new List<Tentacle>();
        VoyageManager v;
        ShipWreckage wreck;
        float started, nextStrike, nextSeize;
        bool seizing;
        bool mastFell;
        public const float StrikeDamage = 46f;
        /// <summary>How long an arm lies across the deck after it strikes.</summary>
        public const float StuckSeconds = 8.5f;
        /// <summary>Arms cut down this fight.</summary>
        public int Killed { get; private set; }

        /// <summary>Where the arms come up (ship-local, Unity: +x is her starboard side, toward the galleon).</summary>
        static readonly Vector3[] Bases =
        {
            new Vector3(11.2f, 0f, -24f), new Vector3(11.2f, 0f, 27f), new Vector3(38f, 0f, -6f), new Vector3(0f, 0f, 64f),
            new Vector3(-21f, 0f, 30f), new Vector3(-23f, 0f, 2f), new Vector3(-21f, 0f, -28f), new Vector3(0f, 0f, -62f),
            new Vector3(-20f, 0f, 50f), new Vector3(-20f, 0f, -48f),
        };

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>
        /// How much an arm can take: tuned so that cutting down three takes well under the minute, grabs and all — the hero's
        /// damage per second (weapon plus every spell on its cooldown) and a share for the crew, times ~8 s each.
        /// </summary>
        static float ArmHealth()
        {
            var hero = Hero.Current;
            if (hero == null) return 4500f;
            float dps = 0f;
            var pc = hero.GetComponent<PlayerCombat>();
            if (pc != null) dps += pc.AttackDamage;   // about a swing a second
            var sc = hero.GetComponent<Skills.SkillCaster>();
            if (sc != null)
                for (int i = 0; i < Skills.SkillCaster.SlotCount; i++)
                {
                    var k = sc.GetSlot(i);
                    if (k != null && k.baseDamage > 0f) dps += k.baseDamage * hero.SpellPower / Mathf.Max(1f, k.cooldown);
                }
            return Mathf.Clamp((dps + 60f) * 8f, 700f, 9000f);
        }

        bool risen;
        public void Rise(VoyageManager vm, ShipWreckage w)
        {
            v = vm; wreck = w;
            if (risen) return;
            risen = true;
            if (arms.Count == 0)
            {
                float hp = ArmHealth();
                foreach (var b in Bases)
                {
                    Vector3 p = vm.Ship.transform.TransformPoint(b); p.y = VoyageMap.SeaLevel;
                    Vector3 toShip = vm.Ship.transform.position - p; toShip.y = 0f;
                    var a = Tentacle.Make(transform, p, Quaternion.LookRotation(toShip).eulerAngles.y, Random.Range(33f, 42f), hp);
                    a.curl = Random.Range(0.4f, 1.0f);
                    a.Killed += OnArmKilled;
                    arms.Add(a);
                }
            }
            foreach (var a in arms) if (!a.Dead) StartCoroutine(Emerge(a, Random.Range(0f, 1.6f)));
            BeginAssault();
        }

        void OnArmKilled(Tentacle a)
        {
            Killed++;
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.3f);
            UIMessageEvent.Show("A tentacle slumps back into the sea!" + (Killed <= VoyageAttack.ArmsToKill ? "  (" + Killed + "/" + VoyageAttack.ArmsToKill + ")" : ""), new Color(0.75f, 1f, 0.8f));
        }

        /// <summary>From now: strikes (the minute of "hold on" starts).</summary>
        public void BeginAssault()
        {
            started = Time.time;
            nextStrike = Time.time + 2.0f;
            nextSeize = Time.time + Random.Range(12f, 18f);
            seizing = false;
            planned = false; crewGrabs = 0;
            mastFell = false;
            Calm(false);
        }

        /// <summary>The captain has called it: the arms go on smashing her, and come for you while you run for the plank.</summary>
        public void BeginEscape()
        {
            nextStrike = Time.time + 0.6f;
            nextSeize = Time.time + Random.Range(5f, 7f);
            Calm(false);
        }

        /// <summary>Is a point on the Kittiwake (not across on the galleon)?</summary>
        bool OnKittiwake(Vector3 p)
        {
            if (v == null || v.Ship == null) return false;
            Vector3 l = v.Ship.transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < 8f && Mathf.Abs(l.z) < 40f;
        }

        public IReadOnlyList<Tentacle> Arms => arms;

        /// <summary>The arms lying across the deck right now (what the crew go for).</summary>
        public static Tentacle NearestStuck(Vector3 from, float range)
        {
            if (Current == null) return null;
            Tentacle best = null; float bd = range * range;
            foreach (var a in Current.arms)
            {
                if (a == null || !a.Stuck || a.Dead || a.Body == null) continue;
                float d = (a.Body.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        IEnumerator Emerge(Tentacle a, float delay)
        {
            yield return new WaitForSeconds(delay);
            Kraken.SeaBurst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 5f, new Color(0.75f, 0.85f, 0.9f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.4f) { a.rise = Mathf.SmoothStep(0f, 1f, t); yield return null; }
            a.rise = 1f;
        }

        /// <summary>Cutscenes (the captain's last words): the arms go on smashing at her deck — for show, no one hurt.</summary>
        public bool Rampage { get; set; }
        /// <summary>A blow landed (cutscenes shake their camera on it).</summary>
        public static event System.Action Impacted;

        // the crew, one by one: by the end of the minute only the one who lives (and the captain) are left
        readonly List<CrewMember> doomed = new List<CrewMember>();
        readonly List<float> doomedAt = new List<float>();
        bool planned;
        int crewGrabs;
        float nextRampage;

        void PlanDoomed()
        {
            planned = true;
            doomed.Clear(); doomedAt.Clear();
            foreach (var n in v.Crew)
            {
                var cm = n != null ? n.GetComponent<CrewMember>() : null;
                if (cm != null && cm.Alive && !cm.Spared) doomed.Add(cm);
            }
            for (int i = doomed.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var x = doomed[i]; doomed[i] = doomed[j]; doomed[j] = x; }
            for (int i = 0; i < doomed.Count; i++) doomedAt.Add(7f + 45f * (i + 0.5f) / doomed.Count + Random.Range(-1.5f, 1.5f));
        }

        void Update()
        {
            if (v == null || arms.Count == 0) return;
            if (Cinematics.Cutscene.Active) { if (Rampage) RampageUpdate(); return; }
            var phase = VoyageAttack.State;
            if (phase != VoyageAttack.Phase.Hold && phase != VoyageAttack.Phase.Escape) return;
            float t = Time.time - started;
            if (!mastFell && t > 26f) { mastFell = true; wreck.FallMast(); }
            var hero = Hero.Current;
            if (phase == VoyageAttack.Phase.Hold)
            {
                if (!planned && t > 0.5f) PlanDoomed();
                // a sailor's time is up: an arm comes for him
                while (doomed.Count > 0 && (doomed[0] == null || !doomed[0].Alive)) { doomed.RemoveAt(0); doomedAt.RemoveAt(0); }
                if (doomed.Count > 0 && t >= doomedAt[0] && crewGrabs < 2)
                {
                    var cm = doomed[0];
                    var arm = PickArm(cm.transform.position);
                    if (arm != null) { doomed.RemoveAt(0); doomedAt.RemoveAt(0); StartCoroutine(GrabStrike(arm, cm.transform, cm)); return; }
                }
            }
            // ...and now and then one goes for YOU (on the run for the plank too: sooner and more often)
            if (!seizing && hero != null && hero.IsAlive && Time.time >= nextSeize && OnKittiwake(hero.transform.position))
            {
                nextSeize = Time.time + (phase == VoyageAttack.Phase.Hold ? Random.Range(13f, 19f) : Random.Range(6f, 9f));
                var arm = PickArm(hero.transform.position);
                if (arm != null) { StartCoroutine(GrabStrike(arm, hero.transform, null)); return; }
            }
            if (Time.time < nextStrike) return;
            float gap = phase == VoyageAttack.Phase.Hold ? Mathf.Lerp(1.8f, 0.9f, Mathf.Clamp01(t / VoyageAttack.HoldSeconds)) : 1.1f;
            nextStrike = Time.time + gap * Random.Range(0.8f, 1.2f);
            Vector3 target = PickTarget();
            var a = PickArm(target);
            // some blows smash and lift straight away; others stay lying across her deck (and can be cut down there)
            if (a != null) StartCoroutine(Strike(a, target, Random.value < 0.8f, false));
        }

        void RampageUpdate()
        {
            if (Time.time < nextRampage) return;
            nextRampage = Time.time + Random.Range(0.9f, 1.6f);
            Vector3 p = v.OnDeck(new Vector3(Random.Range(-6f, 6f), Random.Range(-30f, 30f), 0f));
            var a = PickArm(p);
            if (a != null) StartCoroutine(Strike(a, p, false, true));
        }

        Vector3 PickTarget()
        {
            var hero = Hero.Current;
            float r = Random.value;
            if (hero != null && hero.IsAlive && r < (VoyageAttack.State == VoyageAttack.Phase.Escape ? 0.45f : 0.3f) && OnKittiwake(hero.transform.position)) return hero.transform.position;
            if (r < 0.6f)
            {
                var crew = new List<CrewMember>();
                foreach (var n in v.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && cm.Alive && cm.Fighting) crew.Add(cm); }
                if (crew.Count > 0) return crew[Random.Range(0, crew.Count)].transform.position;
            }
            if (r < 0.8f)   // her rail and bulwarks: smashing the ship itself
                return v.OnDeck(new Vector3((Random.value < 0.5f ? -1f : 1f) * Random.Range(5.0f, 6.4f), Random.Range(-30f, 30f), 0f));
            return v.OnDeck(new Vector3(Random.Range(-5f, 5f), Random.Range(-28f, 28f), 0f));
        }

        Tentacle PickArm(Vector3 target)
        {
            Tentacle best = null; float bd = float.MaxValue;
            foreach (var a in arms)
            {
                if (a == null || a.Striking || a.Dead || !a.gameObject.activeSelf || a.rise < 0.95f) continue;
                Vector3 d = target - a.transform.position; d.y = 0f;
                float score = Mathf.Abs(d.magnitude - 22f) + Random.Range(0f, 8f);
                if (score < bd) { bd = score; best = a; }
            }
            return best;
        }

        /// <summary>The single even curl (from the arm's base) that brings its tip down onto <paramref name="target"/>.</summary>
        static void Aim(Tentacle a, Vector3 target, out float face, out float theta, out float len)
        {
            Vector3 b = a.transform.position;
            Vector3 flat = target - b; flat.y = 0f;
            float h = Mathf.Max(3f, flat.magnitude), vtx = Mathf.Max(0.5f, target.y + 0.6f - (VoyageMap.SeaLevel - 1.2f));
            theta = 2f * Mathf.Atan2(h, vtx);
            len = Mathf.Clamp(h * theta / Mathf.Max(0.05f, 1f - Mathf.Cos(theta)), 14f, 70f);
            face = Quaternion.LookRotation(flat.normalized).eulerAngles.y;
        }

        IEnumerator Strike(Tentacle a, Vector3 target, bool stick, bool harmless)
        {
            a.Striking = true; a.Hold = 0.25f;
            Aim(a, target, out float face, out float theta, out float len);
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            if (!harmless) AI.BossTelegraphs.Circle(target + Vector3.up * 0.05f, 3.2f, 1.1f, new Color(0.85f, 0.3f, 0.45f));
            // rear back, high over the ship
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.0f)
            {
                if (a.Dead) yield break;
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.facing = Mathf.LerpAngle(fromFace, face, e);
                a.curl = Mathf.Lerp(fromCurl, -0.6f, e);
                a.Hold = Mathf.Lerp(0.25f, 0f, e);
                a.Retarget(Mathf.Lerp(fromLen, len, x));
                yield return null;
            }
            // and down
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.28f) { if (a.Dead) yield break; a.curl = Mathf.Lerp(-0.6f, theta, x * x); yield return null; }
            a.curl = theta;
            var taken = Impact(target, a, harmless);
            if (taken != null) { yield return CarryOff(a, taken, theta, len, fromLen); yield break; }
            if (!stick) { yield return new WaitForSeconds(0.35f); if (!a.Dead) yield return Settle(a, fromLen); yield break; }
            // it lies there across her deck, writhing, slowly dragging itself back off her — now it can be hit
            a.Stuck = true; a.Hold = 0.12f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / StuckSeconds)
            {
                if (a.Dead) yield break;
                float e = x * x;
                a.Retarget(Mathf.Lerp(len, len * 0.86f, e));
                a.curl = Mathf.Lerp(theta, theta * 0.93f, e);
                yield return null;
            }
            a.Stuck = false;
            if (a.Dead) yield break;
            yield return Settle(a, fromLen);
        }

        IEnumerator Settle(Tentacle a, float toLen)
        {
            float c0 = a.curl, l0 = a.length, to = Random.Range(0.4f, 1.0f);
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.3f)
            {
                if (a.Dead) yield break;
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.curl = Mathf.Lerp(c0, to, e);
                a.Hold = e;
                a.Retarget(Mathf.Lerp(l0, toLen, e));
                yield return null;
            }
            a.Striking = false; a.Hold = 0f;
        }

        /// <summary>A blow lands: people near it are hurt and thrown, the deck is smashed, the ship shudders. A sailor
        /// the blow would kill is caught instead — the arm takes him (returned; never the one meant to live).</summary>
        CrewMember Impact(Vector3 c, Tentacle arm, bool harmless = false)
        {
            Jolt(c, 1f);
            Impacted?.Invoke();
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.55f);
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 1f, 0.4f, c);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, 0.55f, c);     // the arm slamming down on her deck
            Audio.AudioDirector.Play(Audio.SfxKind.Plank, 0.9f, 0.7f, c);   // planks giving under it
            VFX.SpellVfx.Burst(c + Vector3.up * 0.3f, 2.4f, new Color(0.8f, 0.75f, 0.65f));
            CrewMember taken = null;
            if (!harmless)
            foreach (var d in VoyageAttack.People(c, 3.4f))
            {
                var cm = d.GetComponent<CrewMember>();
                if (arm != null && taken == null && cm != null && !cm.Spared && d.Health.Current <= StrikeDamage + 0.5f) { taken = cm; continue; }
                var info = DamageInfo.Simple(StrikeDamage, DamageType.Physical, gameObject);
                info.knockback = 6f;
                d.ApplyDamage(info);
            }
            if (wreck != null) { wreck.BreakNear(c, 3.2f); wreck.Splinters(c + Vector3.up * 0.3f, 8); if (Random.value < 0.6f) wreck.Hole(c); }
            return taken;
        }

        /// <summary>The arm wraps the sailor it struck, lifts him off the deck, and drags him over the side and under.</summary>
        IEnumerator CarryOff(Tentacle a, CrewMember who, float theta, float len, float fromLen)
        {
            UIMessageEvent.Warn("The kraken snatches " + who.DisplayName + " off the deck!");
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 0.9f, 0.5f, who.transform.position);
            who.Body.Kill();
            var victim = who.transform;
            var tip = a.Joint(Tentacle.Segments - 2);
            var agent = victim.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (agent != null) agent.enabled = false;
            foreach (var c in victim.GetComponentsInChildren<Collider>()) c.enabled = false;
            Vector3 held = victim.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 1.4f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.curl = Mathf.Lerp(theta, 0.5f, e);
                a.Retarget(Mathf.Lerp(len, fromLen, e));
                if (victim != null) victim.position = Vector3.Lerp(held, tip.position, Mathf.Min(1f, x * 3f));
                if (a.Dead) break;
                yield return null;
            }
            for (float x = 0f; x < 1f && !a.Dead; x += Time.deltaTime / 1.6f)
            {
                a.rise = Mathf.Lerp(1f, 0f, x * x);
                if (victim != null) victim.position = tip.position;
                yield return null;
            }
            Kraken.SeaBurst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 4f, new Color(0.75f, 0.85f, 0.9f));
            if (victim != null) victim.gameObject.SetActive(false);
            if (a.Dead) yield break;
            yield return new WaitForSeconds(1.5f);
            a.Striking = false; a.Hold = 0f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 2.2f) { a.rise = Mathf.SmoothStep(0f, 1f, x); yield return null; }
            a.rise = 1f;
        }

        // ---------------- the ship shudders ----------------

        float joltAt = -10f, joltAmp, joltSide, joltEnd;
        bool jolting;

        /// <summary>A blow lands on her: she shudders and rolls away from it, and settles again (a damped rock).</summary>
        public void Jolt(Vector3 at, float strength)
        {
            if (v == null || v.Ship == null) return;
            Vector3 l = v.Ship.transform.InverseTransformPoint(at);
            joltAt = Time.time; joltAmp = 1.8f * strength; joltSide = Mathf.Clamp(l.x / 6f, -1f, 1f); joltEnd = l.z > 0f ? 1f : -1f;
            jolting = true;
        }

        void LateUpdate()
        {
            if (!jolting || v == null || v.Ship == null) return;
            var phase = VoyageAttack.State;
            var ship = v.Ship.transform;
            float t = Time.time - joltAt;
            bool ours = phase == VoyageAttack.Phase.Hold || phase == VoyageAttack.Phase.Escape || phase == VoyageAttack.Phase.Abandon;
            if (t > 1.6f || !ours)
            {
                jolting = false;
                if (ours)
                {
                    ship.rotation = Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f);
                    ship.position = new Vector3(ship.position.x, VoyageMap.ShipPos.y, ship.position.z);
                }
                return;
            }
            float k = Mathf.Exp(-t * 3.2f) * Mathf.Cos(t * 13f);
            ship.rotation = Quaternion.Euler(joltEnd * joltAmp * 0.35f * k, VoyageMap.ShipYaw, -joltSide * joltAmp * k);
            ship.position = new Vector3(ship.position.x, VoyageMap.ShipPos.y - 0.12f * joltAmp * Mathf.Exp(-t * 3.2f) * Mathf.Abs(Mathf.Sin(t * 13f)), ship.position.z);
        }

        // ---------------- the grab: it takes someone, and that's death ----------------

        /// <summary>
        /// An arm singles someone out: it rears up higher than the rest, a dark ring marks the spot, and it comes down.
        /// Whoever it catches is lifted off the deck, carried over the side and dragged under — dead. The hero gets the
        /// ring as a warning (step out of it; cut the arm down while it holds you and it lets go). A sailor whose time has
        /// come (<paramref name="victim"/>) is taken wherever he stands.
        /// </summary>
        IEnumerator GrabStrike(Tentacle a, Transform target, CrewMember victim)
        {
            var hero = Hero.Current;
            bool forHero = victim == null;
            if (forHero) seizing = true; else crewGrabs++;
            try
            {
                a.Striking = true; a.Hold = 0.2f;
                Vector3 at = target.position;
                Aim(a, at, out float face, out float theta, out float len);
                float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
                const float R = 3.2f;
                if (forHero) UIMessageEvent.Warn("A huge arm rears up over you — get out from under it!");
                AI.BossTelegraphs.Circle(at + Vector3.up * 0.05f, R, forHero ? 1.9f : 1.5f, new Color(0.55f, 0.15f, 0.75f));
                Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.7f, 0.35f, at);
                float wind = forHero ? 1.9f : 1.5f;
                for (float x = 0f; x < 1f; x += Time.deltaTime / wind)
                {
                    if (a.Dead) yield break;
                    if (!forHero && victim != null && victim.Alive) { at = victim.transform.position; Aim(a, at, out face, out theta, out len); }
                    float e = Mathf.SmoothStep(0f, 1f, x);
                    a.facing = Mathf.LerpAngle(fromFace, face, e);
                    a.curl = Mathf.Lerp(fromCurl, -1.1f, e);
                    a.Hold = Mathf.Lerp(0.2f, 0f, e);
                    a.Retarget(Mathf.Lerp(fromLen, len * 1.05f, x));
                    yield return null;
                }
                for (float x = 0f; x < 1f; x += Time.deltaTime / 0.3f) { if (a.Dead) yield break; a.curl = Mathf.Lerp(-1.1f, theta, x * x); a.Retarget(Mathf.Lerp(len * 1.05f, len, x)); yield return null; }
                a.curl = theta;
                // who's caught? the sailor it was sent for; else the hero if he's still in the ring; else any sailor there
                bool heroCaught = false;
                if (hero != null && hero.IsAlive && (victim == null || !victim.Alive))   // an arm sent for a sailor takes the sailor
                {
                    Vector3 d = hero.transform.position - at; float dy = Mathf.Abs(d.y); d.y = 0f;
                    heroCaught = d.magnitude <= R && dy <= 2.5f;
                    // on the plank (or already across): out of its reach
                    var va = VoyageAttack.Current;
                    if (heroCaught && va != null && va.Plank != null && va.Plank.GetComponent<PlankCrossing>().Crossing) heroCaught = false;
                }
                CrewMember sailor = null;
                if (!heroCaught)
                {
                    if (victim != null && victim.Alive) sailor = victim;
                    else foreach (var n in v.Crew)
                    {
                        var cm = n != null ? n.GetComponent<CrewMember>() : null;
                        if (cm == null || !cm.Alive || cm.Spared) continue;
                        Vector3 d = cm.transform.position - at; d.y = 0f;
                        if (d.magnitude <= R) { sailor = cm; break; }
                    }
                }
                if (heroCaught) hero.Damageable.Invulnerable = true;   // (no knockback out of its grip)
                Impact(at, null);
                Jolt(at, 1.6f);
                if (sailor != null) { yield return CarryOff(a, sailor, theta, len, fromLen); yield break; }
                if (!heroCaught)
                {
                    // it lies there like any other blow
                    a.Stuck = true; a.Hold = 0.12f;
                    for (float x = 0f; x < 1f && !a.Dead; x += Time.deltaTime / StuckSeconds) { a.Retarget(Mathf.Lerp(len, len * 0.86f, x * x)); yield return null; }
                    a.Stuck = false;
                    if (!a.Dead) yield return Settle(a, fromLen);
                    yield break;
                }
                // the hero
                UIMessageEvent.Warn("The arm coils round you and tears you off the deck!");
                hero.Movement.Stop();
                hero.Movement.AcceptInput = false;
                hero.Movement.Agent.enabled = false;
                var tip = a.Joint(Tentacle.Segments - 2);
                Vector3 held = hero.transform.position;
                for (float x = 0f; x < 1f; x += Time.deltaTime / 1.5f)
                {
                    if (a.Dead) { Release(hero, held); yield break; }
                    float e = Mathf.SmoothStep(0f, 1f, x);
                    a.curl = Mathf.Lerp(theta, 0.6f, e);
                    a.Retarget(Mathf.Lerp(len, fromLen, e));
                    hero.transform.position = Vector3.Lerp(held, tip.position, Mathf.Min(1f, x * 3f));
                    yield return null;
                }
                for (float x = 0f; x < 1f; x += Time.deltaTime / 1.6f)
                {
                    a.rise = Mathf.Lerp(1f, 0f, x * x);
                    hero.transform.position = tip.position;
                    yield return null;
                }
                Kraken.SeaBurst(new Vector3(a.transform.position.x, VoyageMap.SeaLevel + 0.2f, a.transform.position.z), 4f, new Color(0.75f, 0.85f, 0.9f));
                yield return new WaitForSeconds(0.8f);
                hero.Damageable.Invulnerable = false;
                UIMessageEvent.Warn("Dragged down into the black water, you drown.");
                hero.Damageable.Kill();
                a.Striking = false; a.Hold = 0f;
                for (float x = 0f; x < 1f; x += Time.deltaTime / 2.2f) { a.rise = Mathf.SmoothStep(0f, 1f, x); yield return null; }
                a.rise = 1f;
            }
            finally { if (forHero) seizing = false; else crewGrabs--; }
        }

        /// <summary>The arm holding the hero was cut down: he drops back onto the deck.</summary>
        static void Release(Hero hero, Vector3 deck)
        {
            if (hero == null) return;
            UIMessageEvent.Show("The arm goes slack — you drop back onto the deck!", new Color(0.75f, 1f, 0.8f));
            hero.transform.position = deck;
            hero.Movement.Agent.enabled = true;
            hero.Movement.Warp(deck);
            hero.Movement.AcceptInput = true;
            hero.Damageable.Invulnerable = false;
        }

        // ---------------- the end ----------------

        /// <summary>She's going: every arm comes down across her deck at once, wraps her and pulls her under with it —
        /// each arm sinks exactly as far as she does, then on down until the sea closes over it.</summary>
        public void Engulf(Transform ship, float window, float sinkSeconds)
        {
            StopAllCoroutines();
            jolting = false;
            float y0 = ship.position.y;
            foreach (var a in arms)
                if (a != null && !a.Dead && a.gameObject.activeSelf) StartCoroutine(Wrap(a, ship, y0, Random.Range(0f, window), sinkSeconds));
        }

        IEnumerator Wrap(Tentacle a, Transform ship, float y0, float delay, float sinkSeconds)
        {
            yield return new WaitForSeconds(delay);
            a.Striking = true; a.Hold = 0.1f; a.Stuck = false;
            if (a.rise < 0.99f) a.rise = 1f;
            Vector3 target = ship.TransformPoint(ShipRig.B(Random.Range(-5f, 5f), Mathf.Clamp(-ship.InverseTransformPoint(a.transform.position).z, -32f, 32f) * 0.8f + Random.Range(-6f, 6f), 0f));
            Aim(a, target, out float face, out float theta, out float len);
            float fromCurl = a.curl, fromFace = a.facing, fromLen = a.length;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.7f)
            {
                float e = Mathf.SmoothStep(0f, 1f, x);
                a.facing = Mathf.LerpAngle(fromFace, face, e);
                a.curl = Mathf.Lerp(fromCurl, -0.5f, e);
                a.Retarget(Mathf.Lerp(fromLen, len, x));
                yield return null;
            }
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.25f) { a.curl = Mathf.Lerp(-0.5f, theta * 1.04f, x * x); yield return null; }
            a.curl = theta * 1.04f;   // a little past the deck: it wraps round her
            if (wreck != null) wreck.Splinters(target + Vector3.up * 0.3f, 10);
            VFX.SpellVfx.Burst(target + Vector3.up * 0.3f, 2.4f, new Color(0.8f, 0.75f, 0.65f));
            Audio.AudioDirector.Play(Audio.SfxKind.HitCrit, 0.9f, 0.3f, target);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, 0.5f, target);
            Audio.AudioDirector.Play(Audio.SfxKind.Plank, 1f, 0.6f, target);
            // down with her
            float t0 = Time.time;
            while (a.rise > 0.01f)
            {
                float follow = 1f - (y0 - ship.position.y) / (a.length + 4f);
                float after = Time.time - t0 > sinkSeconds ? (Time.time - t0 - sinkSeconds) * 0.35f : 0f;
                a.rise = Mathf.Max(0f, Mathf.Min(a.rise, follow - after));
                yield return null;
            }
            a.rise = 0f;
            a.gameObject.SetActive(false);
        }

        /// <summary>The arms go down one after another and the sea closes over them.</summary>
        public void Submerge(float seconds)
        {
            StopAllCoroutines();
            foreach (var a in arms) if (a != null && a.gameObject.activeSelf) StartCoroutine(GoUnder(a, Random.Range(0f, seconds * 0.4f), seconds * 0.6f));
        }

        IEnumerator GoUnder(Tentacle a, float delay, float seconds)
        {
            yield return new WaitForSeconds(delay);
            a.Stuck = false;
            float from = a.rise;
            for (float x = 0f; x < 1f; x += Time.deltaTime / seconds) { a.rise = Mathf.Lerp(from, 0f, x * x); yield return null; }
            a.rise = 0f;
            a.gameObject.SetActive(false);
        }

        /// <summary>Cutscenes: the arms writhe more slowly (no strikes).</summary>
        public void Calm(bool on) { foreach (var a in arms) if (a != null) a.sway = on ? 0.5f : 1f; }
    }
}
