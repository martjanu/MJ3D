using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// A shop counter in Chapter IX's Ashvale that nobody keeps any more (the user, 2026-11-25: "only she sells the shop's
    /// things; you talk to her and go to the shop together"). The keys are with her: the counter opens only while she
    /// stands behind it (<see cref="HerErrands"/>); otherwise it says so. Its shelf is the Chapter IX one, under her
    /// name (<see cref="ShopFor"/>).
    /// </summary>
    public class KeptCounter : MonoBehaviour, IInteractable
    {
        /// <summary>The two counters still standing (the General Trader fell in).</summary>
        public const string Alchemist = "shop_c9_alchemist", Smith = "shop_c9_smith";

        [Tooltip("The shop's id without her name (shop_c9_alchemist): \"_elin\" or \"_lira\" is added.")]
        public string shopId;
        [Tooltip("What she calls the place in a message (\"the alchemist's\").")]
        public string place;
        [Tooltip("Where she stands to serve (behind the counter).")]
        public Transform standAt;
        public float range = 3f;

        public float InteractRange => range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        static readonly System.Collections.Generic.List<KeptCounter> all = new System.Collections.Generic.List<KeptCounter>();
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>The counter whose shop id is this one (null if the scene has none).</summary>
        public static KeptCounter Find(string shopId)
        {
            foreach (var c in all) if (c != null && c.shopId == shopId) return c;
            return null;
        }

        /// <summary>Her shelf for a counter (the shops carry her name as keeper, so each girl has her own pair).</summary>
        public static string ShopFor(string shopId, bool lira) => shopId + (lira ? "_lira" : "_elin");

        public void Interact(Hero hero)
        {
            var her = HerErrands.Current;
            if (her != null && her.ServingAt(this)) { her.OpenShop(this); return; }
            string love = Cinematics.Romance.Name;
            if (her == null) UIMessageEvent.Show("Locked, and nobody left in Ashvale with the key.", new Color(0.85f, 0.85f, 0.75f));
            else if (her.GoingTo(this)) UIMessageEvent.Show(love + " has the keys. Give her a moment.", new Color(0.85f, 0.85f, 0.75f));
            else UIMessageEvent.Show("Locked. " + love + " has the keys to the shops now: ask her, and she'll come and open up.", new Color(0.85f, 0.85f, 0.75f));
        }
    }
}
