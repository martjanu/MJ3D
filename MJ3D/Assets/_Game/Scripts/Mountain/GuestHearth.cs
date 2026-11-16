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
        public const int StickPoints = 2, FirewoodPoints = 3, NightPoints = 6;

        /// <summary>The guest house's hearth in this scene.</summary>
        public static GuestHearth Current { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        bool lit = true;
        float burnUntil;
        int points;
        Light[] lights; LampFlicker[] flickers; WarmthSource[] warmth;

        public bool Lit => lit;
        public float SecondsLeft => lit ? Mathf.Max(0f, burnUntil - Time.time) : 0f;
        /// <summary>Enough wood on it, and burning, to last a sleep.</summary>
        public bool LaidForTheNight => lit && Enough(points);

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
        public string StillWants => Wants(lit ? points : 0);

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        void OnEnable() { Current = this; }
        void OnDisable() { if (Current == this) Current = null; }
        void Start() { Set(false); }

        void Update()
        {
            if (lit && Time.time >= burnUntil)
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
            points = (lit ? points : 0) + (stick ? StickPoints : FirewoodPoints);
            burnUntil = Mathf.Max(lit ? burnUntil : 0f, Time.time) + (stick ? MadeCampfire.BurnFor(0, 1) : MadeCampfire.BurnFor(1, 0));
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
    }
}
