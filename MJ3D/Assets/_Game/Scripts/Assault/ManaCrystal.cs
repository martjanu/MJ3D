using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>A mana crystal on a roof: walk over it and Vaelor's strength comes back (once per stage).</summary>
    public class ManaCrystal : MonoBehaviour
    {
        public float share = 0.35f;
        bool taken;

        public void ResetCrystal() { taken = false; gameObject.SetActive(true); }

        void Update()
        {
            if (taken) return;
            var hero = Hero.Current;
            if (hero == null || PartyControl.Playing != PartyMember.Vaelor) return;
            if ((hero.transform.position - transform.position).sqrMagnitude > 1.6f * 1.6f) return;
            taken = true;
            hero.Mana.SetCurrent(hero.Mana.Current + hero.Mana.Max * share);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 1.3f, transform.position);
            gameObject.SetActive(false);
        }
    }
}
