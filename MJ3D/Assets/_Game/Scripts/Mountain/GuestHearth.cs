using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The long hearth of Emberfall's guest house (Chapter VIII; the user, 2026-11-17: "the house must have a hearth I
    /// have to throw wood into for it to be warm. Three sticks or two pieces of firewood if I want to sleep the whole
    /// time; otherwise it mustn't let me go to bed, it would be cold. The fee is only for sleeping: I can come and warm
    /// myself there for nothing"). Nobody keeps it: it is cold until he lays wood from his own pack on it. While it
    /// burns the hall is warm (<see cref="ShelterZone"/>) and he can cook; out, the hall is only a roof, warmer than the
    /// open by <see cref="MountainClimate.RoofCelsius"/>. Wood counts in points (a stick <see cref="StickPoints"/>, a
    /// piece of firewood <see cref="FirewoodPoints"/>); <see cref="NightPoints"/> on it is a fire that lasts a sleep,
    /// and the bed asks for that. The sleep burns it down.
    /// </summary>
    public class GuestHearth : MonoBehaviour, IInteractable
    {
        public const string Service = "c8_guest_hearth";
        // a point is an hour of fire: six sticks or two pieces of firewood keep the hall warm a whole night (the user,
        // 2026-11-19: "two pieces of firewood are enough to warm the house and sleep in the bed without limits"; it was
        // nine or three earlier that day): less, and no bed; that much, and he sleeps as long as he likes
        public const int StickPoints = 1, FirewoodPoints = 3, NightPoints = 6;

        /// <summary>The guest house's hearth in this scene.</summary>
        public static GuestHearth Current { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        bool lit = true;
        float burnUntil;
        int points;
        Light[] lights; LampFlicker[] flickers; WarmthSource[] warmth;
        ParticleSystem flames, embers;

        public bool Lit => lit;
        public float SecondsLeft => lit ? Mathf.Max(0f, burnUntil - FireClock.Now) : 0f;
        /// <summary>Game hours of fire left.</summary>
        public float HoursLeft { get { var s = World.GameSession.Current; return s != null && s.Clock != null ? SecondsLeft * s.Clock.MinutesPerSecond / 60f : SecondsLeft / 37.5f; } }
        /// <summary>Enough wood on it, and burning, to last a sleep.</summary>
        public bool LaidForTheNight => lit && Enough(PointsNow);
        /// <summary>The wood still on it, in points: what was laid, less what has burned since (an hour's grace).</summary>
        public int PointsNow => lit ? Mathf.Min(points, Mathf.CeilToInt(HoursLeft - 0.001f) + 1) : 0;
        /// <summary>Game hours as fire-clock seconds.</summary>
        static float HoursToSeconds(float h) { var s = World.GameSession.Current; return s != null && s.Clock != null && s.Clock.MinutesPerSecond > 0f ? h * 60f / s.Clock.MinutesPerSecond : h * 37.5f; }

        /// <summary>What wood on the hearth is worth.</summary>
        public static int PointsOf(int sticks, int firewood) => Mathf.Max(0, sticks) * StickPoints + Mathf.Max(0, firewood) * FirewoodPoints;
        /// <summary>Three sticks, two pieces of firewood, or a piece and two sticks: a fire for a whole sleep.</summary>
        public static bool Enough(int points) => points >= NightPoints;
        /// <summary>How much more it wants, said in wood.</summary>
        public static string Wants(int points)
        {
            int left = Mathf.Max(0, NightPoints - points);
            if (left <= 0) return "";
            int sticks = Mathf.CeilToInt(left / (float)StickPoints), wood = Mathf.CeilToInt(left / (float)FirewoodPoints);
            return sticks + (sticks == 1 ? " more stick" : " more sticks") + " or " + wood + (wood == 1 ? " more piece of firewood" : " more pieces of firewood");
        }
        public string StillWants => Wants(PointsNow);

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        void OnEnable() { Current = this; }
        void OnDisable() { if (Current == this) Current = null; }
        void Start()
        {
            // the fire itself, on the logs in the fireplace (the user, 2026-11-17: "so it shows"): flames and sparks while
            // it burns, nothing while it's out
            flames = Particles("Flames", VFX.VfxAssets.Flame, 1.7f, new Vector2(0.45f, 0.8f), 26f, 0.85f);
            var sheet = flames.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 4;
            embers = Particles("Embers", VFX.VfxAssets.Spark, 2.5f, new Vector2(0.03f, 0.07f), 6f, 1.8f);
            Set(false);
        }

        ParticleSystem Particles(string name, string tex, float intensity, Vector2 size, float rate, float speed)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.maxParticles = 140; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.35f, 0.7f, 0.05f); sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.15f), 0.5f), new GradientColorKey(new Color(0.7f, 0.15f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = VFX.VfxAssets.Mat(tex, VFX.VfxBlend.Additive, intensity);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        void Update()
        {
            if (lit && FireClock.Now >= burnUntil)
            {
                Set(false);
                var hero = Hero.Current;
                if (hero != null && (hero.transform.position - transform.position).sqrMagnitude < 64f) UIMessageEvent.Show("The hearth has burned down to grey ash. The hall begins to cool.", new Color(0.8f, 0.8f, 0.85f));
            }
        }

        void Set(bool on)
        {
            lit = on;
            if (!on) { points = 0; burnUntil = 0f; }
            if (lights == null)
            {
                lights = GetComponentsInChildren<Light>(true); flickers = GetComponentsInChildren<LampFlicker>(true);
                warmth = GetComponentsInChildren<WarmthSource>(true);
            }
            foreach (var l in lights) if (l != null) l.enabled = on;
            foreach (var f in flickers) if (f != null) f.enabled = on;
            foreach (var w in warmth) if (w != null) w.enabled = on;
            foreach (var a in GetComponentsInChildren<Audio.FireSound>(true)) if (a != null) a.enabled = on;   // (the crackle is added when the flicker first starts)
            foreach (var ps in new[] { flames, embers })
            {
                if (ps == null) continue;
                if (on && !ps.isPlaying) ps.Play(); else if (!on) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        public void Interact(Hero hero) => EventBus.Publish(new ServiceRequestedEvent { serviceId = Service, at = transform.position });

        /// <summary>One stick or one piece of firewood from his pack onto the hearth: it lights, or burns longer.</summary>
        public bool Feed(Hero hero, bool stick)
        {
            if (hero == null || !Services.TryGet(out Items.GameDatabase db)) return false;
            var inv = hero.GetComponent<HeroInventory>();
            var def = db.FindItem(stick ? StickPile.SticksItem : EmberfallCrafts.Firewood);
            if (inv == null || def == null || inv.CountOf(def) <= 0 || !inv.RemoveItems(def, 1)) { UIMessageEvent.Warn(stick ? "You've no sticks." : "You've no firewood."); return false; }
            bool was = lit;
            int add = stick ? StickPoints : FirewoodPoints;
            points = PointsNow + add;
            burnUntil = Mathf.Max(lit ? burnUntil : 0f, FireClock.Now) + HoursToSeconds(add);   // (an hour a point)
            if (!lit) Set2(true);
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 0.9f, transform.position);
            UIMessageEvent.Show(!was ? "You lay it on the cold stones and blow on the old coals. It catches, and the hall begins to warm."
                              : LaidForTheNight ? "The hearth is well laid now: it will last a sleep."
                              : "You lay it on the fire.", new Color(1f, 0.8f, 0.5f));
            return true;
        }

        void Set2(bool on) { int p = points; float b = burnUntil; Set(on); points = p; burnUntil = b; }

        /// <summary>He slept by it: the night burned the wood, and he wakes to ash.</summary>
        public void BurnDown() { if (lit) Set(false); }

        /// <summary>He lies down by a hearth laid for the night: it keeps the hall warm the whole sleep, however long, and
        /// what is left of the wood after it is what was laid less the hours slept.</summary>
        public void KeepThrough(float hours)
        {
            if (!lit) return;
            points = Mathf.Max(0, PointsNow - Mathf.CeilToInt(hours - 0.01f));
            burnUntil = Mathf.Max(burnUntil, FireClock.Now + HoursToSeconds(hours));
        }
    }
}
