using System.Collections;
using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Voyage
{
    /// <summary>
    /// Runs the crossing (Chapter III, the Kittiwake at sea). The ship lies still at the origin with her sails set and
    /// the sea slides past her; her crew of ten go about their work by day, and by night the watch walks the deck with
    /// lanterns while the captain keeps the helm under the one lamp. Five days to Port Vell: days one to three are
    /// calm (side jobs aboard pay in food, water and potions); on the fourth night the full moon comes up and
    /// <see cref="VoyageAttack"/> takes over. Thirst only, like Saltreach.
    /// </summary>
    public class VoyageManager : MonoBehaviour
    {
        public const string OnBoard = "ch3_voyage";
        public const string Day0Key = "ch3_voyage_day0";
        public const string BunkService = "ship_bunk";

        public GameObject shipModel, ghostModel;
        public NpcDefinition[] crew = new NpcDefinition[0];
        [Header("Fishmen (the attack)")]
        public AI.EnemyAI enemyPrefab;
        public AI.EnemyDefinition fishman, deepFishman;

        public static VoyageManager Current { get; private set; }
        public ShipRig Ship { get; private set; }
        public World.SeaSurface Sea { get; private set; }
        public readonly List<NpcBrain> Crew = new List<NpcBrain>();
        /// <summary>The ship is under way (the water runs past, the wake foams). The attack stops her.</summary>
        public bool Sailing { get; private set; } = true;

        ParticleSystem wakeL, wakeR, bowSpray, sternWake;
        Light helmLamp;
        readonly List<Transform> gulls = new List<Transform>();
        int announcedDay = -1;
        bool ready;

        static GameSession S => GameSession.Current;

        /// <summary>Days since she sailed: 0 the evening she left, 1–3 the calm days, 4 the night of the full moon.</summary>
        public static int VoyageDay
        {
            get
            {
                var s = S;
                if (s == null || s.Clock == null) return 1;
                return s.Clock.Day - s.Flags.Number(Day0Key, s.Clock.Day - 1);
            }
        }

        /// <summary>No sleeping from the afternoon of the fourth day (the crew are uneasy), or while they're aboard.</summary>
        public static bool NoSleep
        {
            get
            {
                if (VoyageAttack.Running) return true;
                var s = S;
                if (s == null || s.Clock == null || Current == null) return false;
                return HoursUntilNoSleep < 0.25f;
            }
        }
        public const string NoSleepLine = "You can't sleep. The whole ship is wide awake — something about the sea tonight.";

        /// <summary>The hour of the fourth day from which nobody aboard can sleep (the ghost ship is coming).</summary>
        public const float NoSleepHour = 15f;

        /// <summary>How long you can still sleep before that afternoon (no sleeping through it into the night).</summary>
        public static float HoursUntilNoSleep
        {
            get
            {
                var s = S;
                if (s == null || s.Clock == null || Current == null) return float.PositiveInfinity;
                int day0 = s.Flags.Number(Day0Key, s.Clock.Day - 1);
                double at = (day0 + 4 - 1) * Survival.GameClock.MinutesPerDay + NoSleepHour * 60.0;
                return Mathf.Max(0f, (float)((at - s.Clock.TotalMinutes) / 60.0));
            }
        }

        /// <summary>The sea's own (Blender) point on the Kittiwake → world.</summary>
        public Vector3 P(Vector3 blender) => Ship != null ? Ship.transform.TransformPoint(ShipRig.B(blender.x, blender.y, blender.z)) : VoyageMap.ShipPos;
        public Vector3 OnDeck(Vector3 blender)
        {
            var p = P(blender);
            return NavMesh.SamplePosition(p, out var hit, 2.5f, NavMesh.AllAreas) ? hit.position : p;
        }

        void Awake()
        {
            Current = this;
            Survival.HeroDesertNeeds.ThirstOnly = true;
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            DayNightLighting.FullMoon = 0f;
        }

        IEnumerator Start()
        {
            yield return null;
            if (TitleScene.Active) yield break;
            var seaGo = GameObject.Find("Sea");
            if (seaGo != null) { Sea = seaGo.GetComponent<World.SeaSurface>() ?? seaGo.AddComponent<World.SeaSurface>(); Sea.Flow = new Vector2(0f, -VoyageMap.Speed); }
            Ship = ShipRig.Spawn(shipModel, transform, VoyageMap.ShipPos, VoyageMap.ShipYaw, true, false, "Kittiwake");
            if (Ship == null) { Debug.LogError("[Voyage] no ship model"); yield break; }
            Ship.Sails(ShipRig.SailSet.Set);
            Ship.BuildNavMesh();
            Ship.Gangway(false);
            BuildProps();
            BuildSailing();
            SpawnCrew();
            if (GetComponent<VoyageAttack>() == null) gameObject.AddComponent<VoyageAttack>();
            // at sea: the passage is behind you (older saves may still have "Passage Out" open)
            if (S != null && S.Quests.StateOf(Coast.Chapter3Story.ShipQuest) != Quests.QuestState.TurnedIn
                && S.Quests.StateOf(Coast.Chapter3Story.ShipQuest) != Quests.QuestState.Unavailable)
                Coast.Chapter3Story.Mark(Coast.Chapter3Story.Boarded);

            var session = S;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : GameSession.ArriveVoyage;
            bool first = session != null && !session.Flags.Has(OnBoard);
            if (id == GameSession.ArriveLoad && session != null && session.LoadPosition.sqrMagnitude > 0.01f)
                GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else
                GameSession.PlaceHero(OnDeck(VoyageMap.Arrival), 0f);
            if (session != null)
            {
                if (first)
                {
                    session.Flags.Set(OnBoard, true);
                    session.Flags.SetNumber(Day0Key, session.Clock.Day);
                }
                session.Arrived("The Kittiwake", "Five days to Port Vell");
                if (!string.IsNullOrEmpty(session.RewindReason)) { UIMessageEvent.Warn(session.RewindReason); session.RewindReason = null; }
            }
            announcedDay = VoyageDay;
            ready = true;
            if (first) StartCoroutine(FirstEvening(session));
        }

        IEnumerator FirstEvening(GameSession session)
        {
            for (float t = 0f; t < 5f && session != null && session.IsTraveling; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSeconds(1.5f);
            if (session != null && session.SaveGame()) UIMessageEvent.Show("At sea — game saved", new Color(0.7f, 0.82f, 0.9f));
            yield return new WaitForSeconds(2f);
            UIMessageEvent.Show("Saltreach is a smudge on the horizon behind you. The crew go about their work. Find your feet — and maybe a job or two.", new Color(0.75f, 0.85f, 0.95f));
        }

        // ---------------- the ship's things ----------------

        void BuildProps()
        {
            // the guest bunk in the little cabin aft
            var bunk = new GameObject("Bunk");
            bunk.transform.SetParent(Ship.transform, false);
            bunk.transform.position = P(VoyageMap.Bunk) + Vector3.up * 0.5f;
            bunk.layer = Layers.Interactable;
            var bc = bunk.AddComponent<BoxCollider>(); bc.size = new Vector3(1.8f, 1f, 1.2f);
            var sp = bunk.AddComponent<ServicePoint>(); sp.serviceId = BunkService; sp.range = 2.4f;
            // the helm lamp: the one light the captain keeps burning all night
            var lampGo = new GameObject("Helm Lamp");
            lampGo.transform.SetParent(Ship.transform, false);
            lampGo.transform.position = P(VoyageMap.HelmLamp);
            helmLamp = lampGo.AddComponent<Light>();
            helmLamp.type = LightType.Point; helmLamp.range = 11f; helmLamp.color = new Color(1f, 0.72f, 0.4f); helmLamp.shadows = LightShadows.Soft; helmLamp.intensity = 0f;
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(glass.GetComponent<Collider>());
            glass.transform.SetParent(lampGo.transform, false); glass.transform.localScale = new Vector3(0.28f, 0.2f, 0.28f);
            glass.GetComponent<Renderer>().sharedMaterial = Glow(new Color(1f, 0.75f, 0.4f));
            // the side jobs' things (VoyageQuests)
            VoyageQuests.PlaceFinds(this);
        }

        public static Material Glow(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var m = new Material(sh); m.color = c * 2f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c * 2f);
            return m;
        }

        // ---------------- under way: wake, spray, gulls ----------------

        void BuildSailing()
        {
            wakeL = Foam("Wake Port", P(new Vector3(8.4f, -20f, -2.1f)), new Vector3(0f, 0f, -1f), 60f);
            wakeR = Foam("Wake Starboard", P(new Vector3(-8.4f, -20f, -2.1f)), new Vector3(0f, 0f, -1f), 60f);
            sternWake = Foam("Stern Wake", P(new Vector3(0f, 41f, -2.1f)), new Vector3(0f, 0f, -1f), 90f, 5f);
            bowSpray = Foam("Bow Spray", P(new Vector3(0f, -42f, -1.6f)), new Vector3(0f, 0.6f, 0.6f), 40f, 2.4f);
            for (int i = 0; i < 5; i++) gulls.Add(Gull(i));
        }

        ParticleSystem Foam(string name, Vector3 at, Vector3 dir, float rate, float width = 1.2f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, VoyageMap.SeaLevel + 0.08f, at.z);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); m.maxParticles = 600; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(0.85f, 0.92f, 0.95f, 0.55f);
            var e = ps.emission; e.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 0.1f, 36f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(dir.x * 0.5f - 0.4f, dir.x * 0.5f + 0.4f); v.y = new ParticleSystem.MinMaxCurve(dir.y * 1.5f, dir.y * 2.5f);
            v.z = new ParticleSystem.MinMaxCurve(-VoyageMap.Speed * 1.05f, -VoyageMap.Speed * 0.9f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Alpha, 1f);
            ps.Play();
            return ps;
        }

        Transform Gull(int i)
        {
            var g = new GameObject("Gull " + i).transform;
            g.SetParent(transform, false);
            var mat = Glow(new Color(0.46f, 0.46f, 0.45f));
            for (int s = -1; s <= 1; s += 2)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(w.GetComponent<Collider>());
                w.name = s < 0 ? "L" : "R";
                w.transform.SetParent(g, false);
                w.transform.localScale = new Vector3(0.75f, 0.03f, 0.22f);
                w.transform.localPosition = new Vector3(s * 0.38f, 0f, 0f);
                w.GetComponent<Renderer>().sharedMaterial = mat;
            }
            return g;
        }

        void UpdateSailing(bool dark)
        {
            float k = Sailing ? 1f : 0f;
            foreach (var ps in new[] { wakeL, wakeR, sternWake, bowSpray })
                if (ps != null) { var e = ps.emission; e.enabled = Sailing; }
            if (Sea != null)
            {
                // becalmed she still drifts a little: the sea never sits dead still
                var want = new Vector2(0f, -(Sailing ? VoyageMap.Speed : DriftSpeed));
                Sea.Flow = Vector2.MoveTowards(Sea.Flow, want, Time.deltaTime * 0.8f);
            }
            // gulls wheel over the masts by day (none at night, none in the fog of the attack)
            for (int i = 0; i < gulls.Count; i++)
            {
                var g = gulls[i];
                bool on = !dark && Sailing;
                if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on);
                if (!on) continue;
                float t = Time.time * (0.18f + 0.03f * i) + i * 1.7f;
                float r = 16f + 6f * Mathf.Sin(i * 3.1f);
                Vector3 c = VoyageMap.ShipPos + new Vector3(0f, 26f + 4f * Mathf.Sin(t * 0.7f + i), 6f - i * 4f);
                Vector3 p = c + new Vector3(Mathf.Cos(t) * r, 0f, Mathf.Sin(t) * r * 0.7f);
                Vector3 nxt = c + new Vector3(Mathf.Cos(t + 0.05f) * r, 0f, Mathf.Sin(t + 0.05f) * r * 0.7f);
                g.position = p;
                g.rotation = Quaternion.LookRotation(nxt - p) * Quaternion.Euler(0f, 0f, 18f);
                float flap = Mathf.Sin(Time.time * 7f + i) * 25f;
                var L = g.Find("L"); var R = g.Find("R");
                if (L != null) L.localRotation = Quaternion.Euler(0f, 0f, flap);
                if (R != null) R.localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
        }

        /// <summary>Heave to (the ghost ship grinds alongside) or get under way again.</summary>
        public void SetSailing(bool on) => Sailing = on;
        /// <summary>How fast the water slides past when she lies becalmed (m/s).</summary>
        public const float DriftSpeed = 0.35f;

        // ---------------- the crew ----------------

        void SpawnCrew()
        {
            if (Crew.Count > 0) return;
            var parent = new GameObject("Crew").transform; parent.SetParent(transform, false);
            for (int i = 0; i < crew.Length; i++)
            {
                if (crew[i] == null) continue;
                var npc = NpcSpawner.Spawn(crew[i], parent);
                npc.Direct(true);
                Crew.Add(npc);
                var a = npc.Agent;
                var p = OnDeck(VoyageMap.DayPost[i % VoyageMap.DayPost.Length]);
                if (a != null && a.enabled) a.Warp(p); else npc.transform.position = p;
                var cb = npc.gameObject.AddComponent<CrewMember>();
                cb.index = i;
            }
        }

        void Update()
        {
            if (!ready) return;
            var s = S;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool dark = CoastTime.IsDark(hour);
            UpdateSailing(dark);
            if (helmLamp != null) helmLamp.intensity = Mathf.MoveTowards(helmLamp.intensity, dark ? 2.6f : 0f, Time.deltaTime);
            int day = VoyageDay;
            if (day != announcedDay && !dark && !Cinematics.Cutscene.Active && hour >= CoastTime.DayStart)
            {
                announcedDay = day;
                string[] lines =
                {
                    "", "Day one at sea. A fair wind, and Saltreach gone behind the horizon.",
                    "Day two at sea. Nothing but water from edge to edge.", "Day three at sea. The crew talk of Port Vell — two more days.",
                    "Day four at sea. The sky is clear; tonight the moon will be full.", "Day five at sea.",
                };
                if (day > 0 && day < lines.Length) UIMessageEvent.Show(lines[day], new Color(0.75f, 0.85f, 0.95f));
                if (s != null && !VoyageAttack.Running && s.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.7f, 0.8f, 0.9f));
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
