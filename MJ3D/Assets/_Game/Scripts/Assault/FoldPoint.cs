using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// A place Vaelor can fold to in his mission (design §4, §15: a rooftop puzzle, folds cost mana from a fixed bar,
    /// mana crystals on the roofs top it up). Clicked within <see cref="Range"/> of where he stands: a violet portal
    /// there and here, and he's across. Only shown while playing Vaelor.
    /// </summary>
    public class FoldPoint : MonoBehaviour, IInteractable
    {
        public const float Range = 70f, ManaShare = 0.14f;   // (the roofs stand 45–65 m apart)

        public float InteractRange => Range;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => PartyControl.Playing == PartyMember.Vaelor && !Cinematics.Cutscene.Active;

        Light glow;

        void Start()
        {
            glow = new GameObject("Fold Mark").AddComponent<Light>();
            glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 1.2f;
            glow.type = LightType.Point; glow.range = 5f; glow.intensity = 2.4f; glow.color = PortalCast.Fold; glow.shadows = LightShadows.None;
        }

        void Update() { if (glow != null) glow.enabled = CanInteract; }

        public void Interact(Hero hero)
        {
            if (!CanInteract) return;
            float cost = hero.Mana.Max * ManaShare;
            if (hero.Mana.Current < cost) { UIMessageEvent.Show("Not enough strength left to fold. Find a crystal.", new Color(0.8f, 0.7f, 1f)); return; }
            hero.Mana.Drain(cost);
            Vector3 from = hero.transform.position;
            PortalCast.Open(from + Vector3.up * 1f, hero.transform.forward, PortalCast.Fold, 1.4f, 0.8f);
            PortalCast.Open(transform.position + Vector3.up * 1f, transform.forward, PortalCast.Fold, 1.4f, 0.8f);
            hero.Movement.Stop();
            World.GameSession.PlaceHero(transform.position, transform.eulerAngles.y);
            Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 0.7f, 1.4f, transform.position);
        }
    }
}
