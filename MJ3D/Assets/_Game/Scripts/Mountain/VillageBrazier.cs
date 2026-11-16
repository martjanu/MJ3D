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
        public const float StickSeconds = 90f, FirewoodSeconds = 300f;

        bool lit = true;
        float fedUntil, nextLook;
        Light[] lights; LampFlicker[] flickers; WarmthSource[] warmth; Audio.FireSound[] sounds;

        /// <summary>The window of a burning brazier: sleep by it, feed it.</summary>
        public const string Service = "c8_brazier";
        /// <summary>The brazier whose window is open.</summary>
        public static VillageBrazier Using { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Using = null;

        public bool Lit => lit;
        /// <summary>Burning on wood he fed it (at night), not on the village's keeping: it will go out when that's gone.</summary>
        public bool OnHisWood => lit && Time.time < fedUntil;
        public float SecondsLeft => Mathf.Max(0f, fedUntil - Time.time);

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        /// <summary>The hours the village lets its fires go out.</summary>
        public static bool NightHour(float hour) => hour >= OutFrom || hour < LitFrom;

        void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool want = !NightHour(hour) || Time.time < fedUntil;
            if (want != lit) Set(want);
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
            fedUntil = Mathf.Max(fedUntil, Time.time) + seconds;
            if (!lit) Set(true);
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.5f, 0.9f, transform.position);
            UIMessageEvent.Show(seconds > StickSeconds ? "You lay a piece of firewood on it and blow. It burns well."
                                                       : "You push a stick into it and blow. It catches: it won't last long.", new Color(1f, 0.8f, 0.5f));
            return true;
        }
    }
}
