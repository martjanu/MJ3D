using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Food growing in the forest (backlog 68: "pick berries and mushrooms; they grow back; some mushrooms are
    /// poisonous"): a berry bush or a patch of mushrooms the hero picks clean with a click. It grows back after
    /// <see cref="RegrowHours"/> game hours; when it was picked is kept in the save (<see cref="KeyPrefix"/> + id, in game
    /// hours). The pale caps look like the good mushrooms and make him sick (<see cref="PaleCapsId"/>).
    /// </summary>
    public class ForageSpot : MonoBehaviour, IInteractable
    {
        public const string KeyPrefix = "ch7_forage_";
        public const float RegrowHours = 30f;
        public const string BerriesId = "item_wild_berries", MushroomsId = "item_forest_mushrooms", PaleCapsId = "item_pale_caps";

        /// <summary>Unique within the chapter (saved).</summary>
        public string id;
        public ItemDefinition item;
        public int min = 2, max = 4;
        /// <summary>What he's told as he picks it.</summary>
        public string what = "berries";
        /// <summary>The model: drawn smaller while it's picked clean.</summary>
        public Transform visual;

        Vector3 fullScale = Vector3.one;
        bool wasReady = true;
        float nextCheck;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        static double NowHours => GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.TotalMinutes / 60.0 : 0.0;

        /// <summary>Ready to pick: never picked, or long enough ago.</summary>
        public bool Ready
        {
            get
            {
                var s = GameSession.Current;
                int at = s != null ? s.Flags.Number(KeyPrefix + id) : 0;
                return at <= 0 || NowHours - (at - 1) >= RegrowHours;
            }
        }

        /// <summary>Has what grew here come back (plain rule, for the tests): picked at an hour, asked at another.</summary>
        public static bool Regrown(double pickedAtHour, double nowHour) => nowHour - pickedAtHour >= RegrowHours;

        void Start()
        {
            if (visual != null) fullScale = visual.localScale;
            Show(Ready);
            ForageMark.Attach(this);   // its picture over it, once he's near
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 2f;
            bool ready = Ready;
            if (ready != wasReady) Show(ready);
        }

        void Show(bool ready)
        {
            wasReady = ready;
            if (visual != null) visual.localScale = ready ? fullScale : fullScale * 0.72f;
        }

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive || item == null) return;
            if (!Ready) { UIMessageEvent.Show("Picked clean. It'll want a day or two to grow back.", new Color(0.85f, 0.85f, 0.8f)); return; }
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return;
            int n = Random.Range(min, max + 1);
            if (inv.Add(new ItemInstance(item, n)) <= 0) return;
            var s = GameSession.Current;
            if (s != null) s.Flags.SetNumber(KeyPrefix + id, (int)NowHours + 1);
            Show(false);
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.8f, 1.1f, transform.position);
            UIMessageEvent.Show("You pick " + n + " " + what + ".", new Color(0.8f, 0.9f, 0.7f));
        }

        // ----------------------------------------------------------------- the pale caps

        static HeroInventory hooked;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => hooked = null;

        /// <summary>Listens for the hero eating pale caps (the manager calls this when a region begins).</summary>
        public static void WatchWhatHeEats()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || inv == hooked) return;
            if (hooked != null) hooked.Consumed -= Ate;
            hooked = inv;
            inv.Consumed += Ate;
        }

        static void Ate(ItemDefinition d)
        {
            if (d == null || d.id != PaleCapsId) return;
            var hero = Hero.Current;
            if (hero == null || hero.Status == null) return;
            hero.Status.ApplyPoison(4f, 8f, hero.gameObject);
            UIMessageEvent.Show("Bitter. Then your gut clenches like a fist. Those weren't the good ones.", new Color(0.8f, 0.85f, 0.5f));
        }
    }
}
