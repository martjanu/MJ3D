using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A campfire the hero lit himself (sticks and flint, Chapter VIII): it warms and dries whoever stands by it
    /// (<see cref="WarmthSource"/>), crackles, and burns down after <see cref="BurnSeconds"/>. Right-clicking it opens its
    /// window (<see cref="Service"/>) while it burns: sit and save, or cook what's raw. Spawned from Resources/Mountain/MadeCampfire (the forest kit's ring of stones).
    /// </summary>
    public class MadeCampfire : MonoBehaviour, IInteractable
    {
        /// <summary>How long it burns: three sticks are soon gone, split firewood lasts (the user, 2026-11-17).</summary>
        // (by the game's clock, an hour 37.5 s: three sticks about an hour, two pieces of firewood about three, one sleep's
        // worth and no more. The user, 2026-11-18: "I can sleep and sleep by my fire and it never goes out": two pieces burned
        // 480 s, thirteen hours.)
        public const float StickBurnSeconds = 37.5f, FirewoodBurnSeconds = 112.5f, DieSeconds = 12f;
        /// <summary>The window he chooses his fire in when he strikes the flint.</summary>
        public const string LightService = "c8_light_fire";
        /// <summary>What a fire can be built of: (pieces of firewood, sticks), the longest-burning first.</summary>
        public static readonly (int firewood, int sticks)[] Recipes = { (2, 0), (1, 2), (0, 3) };
        /// <summary>How long a fire of this wood burns: a stick 50 s, a piece of firewood 240 s.</summary>
        public static float BurnFor(int firewood, int sticks) => firewood * (FirewoodBurnSeconds / 2f) + sticks * (StickBurnSeconds / 3f);
        /// <summary>This fire's own burning time, set when it's lit.</summary>
        public float BurnSeconds = StickBurnSeconds;
        /// <summary>How long it has left to burn (real seconds at the normal pace).</summary>
        public float SecondsLeft => dying ? 0f : Mathf.Max(0f, BurnSeconds - (FireClock.Now - lit));
        /// <summary>Game hours of fire left.</summary>
        public float HoursLeft { get { var s = World.GameSession.Current; return s != null && s.Clock != null ? SecondsLeft * s.Clock.MinutesPerSecond / 60f : SecondsLeft / 37.5f; } }
        /// <summary>A sleep by it: two hours at a time (tiredness only comes off with sleep in the mountains).</summary>
        public const float SleepHours = 2f;
        const string PrefabPath = "Mountain/MadeCampfire";
        /// <summary>The service window's id for his own fire (sit and save, cook).</summary>
        public const string Service = "c8_made_fire";
        /// <summary>The fire whose window is open (the last one he sat down at).</summary>
        public static MadeCampfire Using { get; private set; }
        public bool Burning => !dying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Using = null;

        float lit;
        bool dying;
        ParticleSystem flames, embers;
        Light glow;
        AudioSource crackle;
        WarmthSource warmth;

        public float InteractRange => 2.8f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !dying;

        /// <summary>A new fire on the ground at <paramref name="at"/>.</summary>
        public static MadeCampfire Light(Vector3 at, float burnSeconds = StickBurnSeconds)
        {
            var prefab = Resources.Load<GameObject>(PrefabPath);
            var go = prefab != null ? Instantiate(prefab) : new GameObject("Campfire");
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var fire = go.GetComponent<MadeCampfire>();
            if (fire == null) fire = go.AddComponent<MadeCampfire>();
            fire.BurnSeconds = burnSeconds;
            return fire;
        }

        void Awake()
        {
            lit = FireClock.Now;   // (by the game's clock: a sleep by it burns it down, 2026-11-17)
            warmth = GetComponent<WarmthSource>();
            if (warmth == null) warmth = gameObject.AddComponent<WarmthSource>();
            flames = Particles("Flames", VfxAssets.Flame, VfxBlend.Additive, 1.6f, new Vector2(0.55f, 0.9f), 26f, 0.9f);
            var sheet = flames.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 4;
            embers = Particles("Embers", VfxAssets.Spark, VfxBlend.Additive, 2.5f, new Vector2(0.04f, 0.09f), 8f, 2.2f);
            var lightGo = new GameObject("Glow"); lightGo.transform.SetParent(transform, false); lightGo.transform.localPosition = Vector3.up * 0.8f;
            glow = lightGo.AddComponent<UnityEngine.Light>();
            glow.type = LightType.Point; glow.range = 9f; glow.color = new Color(1f, 0.6f, 0.28f); glow.intensity = 2.6f; glow.shadows = LightShadows.None;
            crackle = gameObject.AddComponent<AudioSource>();
            crackle.clip = RecordedClips.Sfx(SfxKind.FireCrackle) ?? SynthClips.Sfx(SfxKind.FireCrackle);
            crackle.loop = true; crackle.spatialBlend = 1f; crackle.rolloffMode = AudioRolloffMode.Linear; crackle.minDistance = 2f; crackle.maxDistance = 22f;
            crackle.volume = 0.55f * GameSettings.MasterVolume * GameSettings.EffectsVolume;
            crackle.Play();
        }

        ParticleSystem Particles(string name, string tex, VfxBlend blend, float intensity, Vector2 size, float rate, float speed)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.2f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.25f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = VfxAssets.Mat(tex, blend, intensity);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        void Update()
        {
            float age = FireClock.Now - lit;
            float left = Mathf.Clamp01(1f - age / BurnSeconds);
            if (glow != null) glow.intensity = (dying ? 0f : 1.4f + left * 1.6f) * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, 0.3f));
            if (!dying && age >= BurnSeconds) Die();
            if (dying)
            {
                if (crackle != null) crackle.volume = Mathf.MoveTowards(crackle.volume, 0f, Time.deltaTime * 0.08f);
                if (age >= BurnSeconds + DieSeconds) Destroy(gameObject);
            }
        }

        void Die()
        {
            dying = true;
            if (warmth != null) warmth.enabled = false;
            var em = flames.emission; em.rateOverTime = 0f;
            var em2 = embers.emission; em2.rateOverTime = 2f;
            if ((Hero.Current != null ? (Hero.Current.transform.position - transform.position).sqrMagnitude : 999f) < 100f)
                UIMessageEvent.Show("Your fire burns down to embers.", new Color(0.95f, 0.75f, 0.5f));
        }

        public void Interact(Hero hero)
        {
            if (dying) return;
            Using = this;
            EventBus.Publish(new ServiceRequestedEvent { serviceId = Service, at = transform.position });
        }

        /// <summary>Sit by it: a save, while it burns.</summary>
        public void Sit()
        {
            if (dying) return;
            var s = GameSession.Current;
            if (s != null && s.SaveCheckpoint()) UIMessageEvent.Show("You sit by the fire and warm your hands. Game saved.", new Color(1f, 0.85f, 0.6f));
            else UIMessageEvent.Show("You sit by the fire and warm your hands.", new Color(1f, 0.85f, 0.6f));
        }
    }
}
