using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Chapter IV: the hero's sanity, 0..100. Frights (the hold's jumpscares), the fear auras of what haunts the
    /// galleon and standing in total darkness without a light all wear it down; sleeping in the tent (+40), cooked
    /// food (+3) and Salt Tea (+20) bring it back. It never kills: below 50 the world loses its colour, below 30
    /// the dark closes in, below 15 everything swims (see <see cref="VFX.SanityFx"/>), and at 0 the mind breaks —
    /// phantoms come through the walls (<see cref="AI.SanityPhantoms"/>) until it is back to 10.
    /// Only while <see cref="Active"/> (the galleon and its hold; the sanity test scene).
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroSanity : MonoBehaviour
    {
        public const float Max = 100f;
        /// <summary>The thresholds of the effects.</summary>
        public const float Grey = 50f, Narrow = 30f, Flow = 15f, RecoverFrom = 10f;
        /// <summary>Drain per second standing in total darkness with no light of your own.</summary>
        public const float DarkDrain = 0.5f;
        public const float SleepCalm = 40f, CookedCalm = 3f;
        /// <summary>On the galleon's deck, in daylight or by your own light, the mind slowly settles (per second).</summary>
        public const float DeckCalm = 0.12f;

        /// <summary>Set by the Chapter IV scenes while they're loaded (a counter: the galleon, the hold, the test).</summary>
        public static int Zones { get; private set; }
        public static bool Active => Zones > 0;
        public static void EnterZone() => Zones++;
        public static void LeaveZone() => Zones = Mathf.Max(0, Zones - 1);

        public static HeroSanity Current { get; private set; }

        public float Value { get; private set; } = Max;
        public float Ratio => Value / Max;
        /// <summary>Hit 0 and not yet back to <see cref="RecoverFrom"/>: the phantoms come.</summary>
        public bool Broken { get; private set; }
        /// <summary>True while the hero stands in light (any lamp, the day, their own torch).</summary>
        public bool InLight { get; private set; } = true;
        /// <summary>Sum of the fear auras on the hero this frame (per second), for the HUD hint.</summary>
        public float AuraNow { get; private set; }

        Hero hero;
        HeroLight heroLight;
        int lastBand = 4;
        float auraAccum, nextLightCheck, lastFrightAt = -99f, lastCurseAt = -99f;
        static readonly List<Light> lights = new List<Light>();
        static float lightsListedAt = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Zones = 0; Current = null; lights.Clear(); lightsListedAt = -99f; cooked = null; }

        void Awake() { hero = GetComponent<Hero>(); heroLight = GetComponent<HeroLight>(); Current = this; }
        void OnEnable() { if (hero != null && hero.Damageable != null) hero.Damageable.Damaged += OnHurt; }
        void OnDisable() { if (hero != null && hero.Damageable != null) hero.Damageable.Damaged -= OnHurt; }
        void OnDestroy() { if (Current == this) Current = null; }

        /// <summary>A cursed blow (the Captain's bolts and the like): it costs sanity too.</summary>
        void OnHurt(Combat.DamageResult r, Combat.DamageInfo info)
        {
            if (!Active || info.source == null || r.final <= 0f) return;
            var curse = info.source.GetComponent<Ghost.CurseSource>() ?? info.source.GetComponentInParent<Ghost.CurseSource>();
            // one curse per second at most: a fan of bolts landing together costs one, not three
            if (curse != null && Time.time - lastCurseAt > 1f) { lastCurseAt = Time.time; Fright(curse.sanityPerHit, null, false); }
        }

        public void Restore(float value)
        {
            Value = Mathf.Clamp(value, 0f, Max);
            Broken = Value <= 0.01f;
            lastBand = Band(Value);
        }

        /// <summary>Lose sanity in one go (a fright). Optional line in the message log, and a sting + camera jolt.</summary>
        public void Fright(float amount, string line = null, bool sting = true)
        {
            if (!Active || hero == null || !hero.IsAlive || amount <= 0f) return;
            Change(-amount);
            lastFrightAt = Time.time;
            if (sting) AudioDirector.Play(SfxKind.Sting, 0.75f, Random.Range(0.92f, 1.08f));
            var rig = CameraSystem.IsoCameraRig.Main;
            if (rig != null) rig.AddTrauma(Mathf.Clamp(amount * 0.03f, 0.12f, 0.4f));
            if (!string.IsNullOrEmpty(line)) UIMessageEvent.Show(line, new Color(0.78f, 0.84f, 0.9f));
        }

        /// <summary>Drain over time (an aura, the dark): call every frame with the per-second rate.</summary>
        public void Drain(float perSecond)
        {
            if (!Active || hero == null || !hero.IsAlive || perSecond <= 0f) return;
            auraAccum += perSecond;
            Change(-perSecond * Time.deltaTime);
        }

        /// <summary>Win some back (food, tea, sleep). <paramref name="say"/> shows how it felt.</summary>
        public void Calm(float amount, bool say = false)
        {
            if (!Active || amount <= 0f) return;
            float before = Value;
            Change(amount);
            if (say && Value > before + 0.5f)
                UIMessageEvent.Show(amount >= 15f ? "Warmth spreads through you. The whispering at the edge of hearing goes quiet." : "Your hands stop shaking, a little.", new Color(0.75f, 0.9f, 0.85f));
        }

        /// <summary>For the test panel: set it outright.</summary>
        public void Set(float value) { Change(value - Value); }

        void Change(float delta)
        {
            Value = Mathf.Clamp(Value + delta, 0f, Max);
            if (!Broken && Value <= 0.01f)
            {
                Broken = true;
                UIMessageEvent.Warn("Something in your mind gives way. They're coming through the walls...");
                AudioDirector.Play(SfxKind.Whisper, 1f, 0.8f);
            }
            else if (Broken && Value >= RecoverFrom)
            {
                Broken = false;
                UIMessageEvent.Show("You pull yourself together. The shapes in the walls fade.", new Color(0.75f, 0.9f, 0.85f));
            }
            int band = Band(Value);
            if (band < lastBand && Active && hero != null && hero.IsAlive)
            {
                if (band == 3) UIMessageEvent.Show("The colours drain out of everything. Your heart won't slow down.", new Color(0.75f, 0.78f, 0.8f));
                else if (band == 2) UIMessageEvent.Show("The dark presses in at the edges of your sight.", new Color(0.7f, 0.72f, 0.78f));
                else if (band == 1) UIMessageEvent.Warn("The planks swim under your feet. You can't trust your eyes.");
            }
            lastBand = band;
        }

        static int Band(float v) => v < Flow ? 1 : v < Narrow ? 2 : v < Grey ? 3 : 4;

        void Update()
        {
            AuraNow = auraAccum;
            auraAccum = 0f;
            if (!Active || hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return;
            if (Time.time >= nextLightCheck)
            {
                nextLightCheck = Time.time + 0.4f;
                InLight = IsLit(transform.position + Vector3.up);
            }
            if (!InLight) Change(-DarkDrain * Time.deltaTime);
            // on deck nothing else wears at you: daylight or a light of your own and it slowly comes back
            else if (Ghost.GhostShipManager.Current != null && Value < Max) Change(DeckCalm * Time.deltaTime);
        }

        // ---------------- light ----------------

        /// <summary>Is this spot lit by anything: the hero's own torch or lantern, a lamp in range, or daylight?</summary>
        public bool IsLit(Vector3 p)
        {
            if (heroLight == null) heroLight = GetComponent<HeroLight>();
            if (heroLight != null && heroLight.HasLight) return true;
            if (Time.time - lightsListedAt > 2f)
            {
                lightsListedAt = Time.time;
                lights.Clear();
                lights.AddRange(FindObjectsByType<Light>(FindObjectsSortMode.None));
            }
            for (int i = 0; i < lights.Count; i++)
            {
                var l = lights[i];
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity < 0.15f) continue;
                if (l.transform.IsChildOf(transform)) continue;   // your own: only a carried lamp or torch counts (HeroLight, above) — not a staff's glow
                if (l.type == LightType.Directional)
                {
                    // the galleon's nights are pitch black (her manager puts the sky out after the lighting has run)
                    var g = Ghost.GhostShipManager.Current;
                    if (g != null && g.Darkness > 0.5f) continue;
                    if (l.intensity >= 0.25f) return true;
                    continue;
                }
                if ((l.transform.position - p).sqrMagnitude < l.range * l.range * 0.45f) return true;
            }
            return false;
        }

        // ---------------- food ----------------

        static HashSet<ItemDefinition> cooked;

        /// <summary>How much this item calms: Salt Tea its own amount, anything cooked (cooked fish...) a little.</summary>
        public static float Calming(ItemDefinition d)
        {
            if (d == null) return 0f;
            float v = d.restoreSanity;
            if (d.restoreHunger > 0f && IsCooked(d)) v += CookedCalm;
            return v;
        }

        static bool IsCooked(ItemDefinition d)
        {
            if (cooked == null)
            {
                cooked = new HashSet<ItemDefinition>();
                if (Services.TryGet(out GameDatabase db) && db.items != null)
                    foreach (var it in db.items) if (it != null && it.cooksInto != null) cooked.Add(it.cooksInto);
            }
            return cooked.Contains(d);
        }
    }
}
