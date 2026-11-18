using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// One of Emberfall's braziers (Chapter VIII; the user, 2026-11-17: "at night the fires in the village are out, but
    /// you can throw a stick or a piece of firewood on and it catches"): the village keeps it burning through the day
    /// and the evening, and lets it go out for the night (<see cref="OutFrom"/> to <see cref="LitFrom"/>: no light, no
    /// warmth, no crackle). Out, a right-click feeds it from his pack: a stick burns <see cref="StickSeconds"/>, a piece
    /// of firewood <see cref="FirewoodSeconds"/> (a stick first, if he has one). The kit's brazier with its light,
    /// <see cref="LampFlicker"/> and <see cref="WarmthSource"/> under it.
    /// </summary>
    public class VillageBrazier : MonoBehaviour, IInteractable
    {
        public const float OutFrom = 22f, LitFrom = 6f;
        // (a piece of wood burns as long as on his own fire, 2026-11-18: a stick about 20 game minutes, firewood an hour and a half)
        public const float StickSeconds = MadeCampfire.StickBurnSeconds / 3f, FirewoodSeconds = MadeCampfire.FirewoodBurnSeconds / 2f;

        // ---- who lights it (the user, 2026-11-17: "the village's fires don't light themselves; some NPCs must light them";
        // asked: each trader his own tent's, the square's by Tomas; at night "they burn out by themselves, but not all at
        // the same time") ----
        [Tooltip("The NpcDefinition id of the one who lights it in the morning (empty: it lights itself at dawn, the old way).")]
        public string keeper;
        /// <summary>How near its keeper has to come to light it (m).</summary>
        public const float KindleReach = 3.5f;
        /// <summary>The longest any brazier burns on past <see cref="OutFrom"/> (h): each its own share of it.</summary>
        public const float StaggerHours = 1.5f;
        /// <summary>After this hour, a brazier the hero finds out in daytime on arriving is taken as lit long since (its
        /// keeper came while he was away).</summary>
        public const float SurelyLitBy = 8.5f;

        bool lit = true, kept, looked;
        float fedUntil, nextLook, outHour = OutFrom;
        Light[] lights; LampFlicker[] flickers; WarmthSource[] warmth; Audio.FireSound[] sounds;

        /// <summary>The window of a burning brazier: sleep by it, feed it.</summary>
        public const string Service = "c8_brazier";
        /// <summary>The brazier whose window is open.</summary>
        public static VillageBrazier Using { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Using = null;

        public bool Lit => lit;
        /// <summary>Burning on wood he fed it (at night), not on the village's keeping: it will go out when that's gone.</summary>
        public bool OnHisWood => lit && FireClock.Now < fedUntil;
        public float SecondsLeft => Mathf.Max(0f, fedUntil - FireClock.Now);

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        /// <summary>The hours the village lets its fires go out.</summary>
        public static bool NightHour(float hour) => hour >= OutFrom || hour < LitFrom;

        /// <summary>How long past <see cref="OutFrom"/> this brazier burns before it is ash: its own share of
        /// <see cref="StaggerHours"/>, from where it stands (so they don't all go out together, and always the same).</summary>
        public static float Stagger(Vector3 at) => Mathf.Repeat(Mathf.Abs(at.x * 12.9898f + at.z * 78.233f) * 0.731f, 1f) * StaggerHours;
        /// <summary>The hours its keeper's fire can burn: from first light till its own burning-out hour.</summary>
        public static bool KeptHour(float hour, float outHour) => hour >= LitFrom && hour < outHour;

        void Start() { outHour = OutFrom + Stagger(transform.position); }

        /// <summary>Game hours till it goes out: the village's keeping till its own hour, or the wood he put on it,
        /// whichever lasts longer. 0 when it's out.</summary>
        public float HoursLeft
        {
            get
            {
                if (!lit) return 0f;
                var s = GameSession.Current;
                float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
                float h = kept && KeptHour(hour, outHour) ? outHour - hour : 0f;
                if (OnHisWood && s != null && s.Clock != null) h = Mathf.Max(h, SecondsLeft * s.Clock.MinutesPerSecond / 60f);
                return h;
            }
        }

        /// <summary>Who sees to it (for the one who wakes him when it goes out).</summary>
        public string KeeperName
        {
            get
            {
                foreach (var n in Npc.NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == keeper) return n.DisplayName;
                return "Someone";
            }
        }

        /// <summary>
        /// Asleep by it as it's let go out for the night (the user, 2026-11-17: "if you fall asleep just before the fire's
        /// put out, they wake you before the NPC goes to bed and puts it out"): its keeper shakes him awake.
        /// </summary>
        public string WakeLine => KeeperName + " shakes you by the shoulder. \"Up you get. The fire's going out for the night, and you'll freeze out here. Find a roof.\"";

        /// <summary>When a brazier is surely lit if the hero only arrives now: the square's, once Tomas's round is over
        /// (07:00, he's gone to his work by then: a death that wakes the hero at 08:00 must not find them dead all day);
        /// a tent's, once its trader has had time to come (<see cref="SurelyLitBy"/>).</summary>
        public static float LitByHour(string keeper) => keeper == GreyspineStory.RefugeeANpc ? LitFrom + 1f : SurelyLitBy;

        void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool day = KeptHour(hour, outHour);
            if (!day) kept = false;                                       // burned out: tomorrow it wants lighting again
            else if (!kept)
            {
                if (string.IsNullOrEmpty(keeper)) kept = true;              // (no keeper: the old way, it lights itself)
                else if (!looked && hour >= LitByHour(keeper)) kept = true;   // he's only just come: it was lit while he was away
                else if (KeeperNear()) Kindle();
            }
            looked = true;
            bool want = kept || FireClock.Now < fedUntil;
            if (want != lit) Set(want);
        }

        /// <summary>Is its keeper (out of doors, not at home) standing by it?</summary>
        bool KeeperNear()
        {
            foreach (var n in Npc.NpcBrain.All)
            {
                if (n == null || n.Definition == null || n.Definition.id != keeper || n.HomeSpotId != null) continue;
                Vector3 d = n.transform.position - transform.position; d.y = 0f;
                if (d.magnitude <= KindleReach) return true;
            }
            return false;
        }

        /// <summary>Its keeper lights it: a crackle and a flare if he's near enough to hear it.</summary>
        void Kindle()
        {
            kept = true;
            var hero = Player.Hero.Current;
            if (hero != null && (hero.transform.position - transform.position).sqrMagnitude < 400f)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 1f, transform.position);
                VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.1f, 0.4f, new Color(1f, 0.6f, 0.25f));
            }
        }

        void Set(bool on)
        {
            lit = on;
            if (lights == null)
            {
                lights = GetComponentsInChildren<Light>(true); flickers = GetComponentsInChildren<LampFlicker>(true);
                warmth = GetComponentsInChildren<WarmthSource>(true);
            }
            sounds = GetComponentsInChildren<Audio.FireSound>(true);   // (the crackle is added when the flicker first starts)
            foreach (var l in lights) if (l != null) l.enabled = on;
            foreach (var f in flickers) if (f != null) f.enabled = on;
            foreach (var w in warmth) if (w != null) w.enabled = on;
            foreach (var a in sounds) if (a != null) a.enabled = on;
        }

        /// <summary>Out: he feeds it from his pack (a stick first) and it catches. Burning: its window (sleep by it; at
        /// night, feed it again). The user, 2026-11-17: "when I throw firewood on the fire I must be able to sleep too".</summary>
        public void Interact(Hero hero)
        {
            if (!lit && !Feed(hero, true)) return;
            Using = this;
            EventBus.Publish(new ServiceRequestedEvent { serviceId = Service, at = transform.position });
        }

        /// <summary>Wood from his pack onto it: a stick, or (no stick, or <paramref name="preferStick"/> false) a piece of
        /// firewood. Lights it if it was out; adds to its time if it was burning on his wood.</summary>
        public bool Feed(Hero hero, bool preferStick)
        {
            if (hero == null || !Services.TryGet(out Items.GameDatabase db)) return false;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return false;
            var stick = db.FindItem(StickPile.SticksItem); var wood = db.FindItem(EmberfallCrafts.Firewood);
            bool hasStick = stick != null && inv.CountOf(stick) > 0, hasWood = wood != null && inv.CountOf(wood) > 0;
            float seconds;
            if (hasStick && (preferStick || !hasWood) && inv.RemoveItems(stick, 1)) seconds = StickSeconds;
            else if (hasWood && inv.RemoveItems(wood, 1)) seconds = FirewoodSeconds;
            else { UIMessageEvent.Show(lit ? "You've no wood to put on it." : "The brazier is out for the night, a bed of grey ash. A stick or a piece of firewood would bring it back."); return false; }
            fedUntil = Mathf.Max(fedUntil, FireClock.Now) + seconds;   // (the game's clock: a sleep burns it down)
            if (!lit) Set(true);
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 0.9f, transform.position);
            UIMessageEvent.Show(seconds > StickSeconds ? "You lay a piece of firewood on it and blow. It burns well."
                                                       : "You push a stick into it and blow. It catches: it won't last long.", new Color(1f, 0.8f, 0.5f));
            return true;
        }
    }
}
