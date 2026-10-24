using System.Collections;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The black stairs in the galleon's poop deck: they go down into the hull, and fog pours up out of them. Step
    /// onto them and the fog swallows everything — a pull, a long creak — and you wake in the ship's belly
    /// (<see cref="GameSession.HoldScene"/>, the generated hold).
    /// </summary>
    public class FogStairs : MonoBehaviour, IInteractable
    {
        [Tooltip("Where the hero stands at the top (local).")]
        public Vector3 front;
        bool going;

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.TransformPoint(front);
        public bool CanInteract => !going;

        /// <summary>Service id for the choice once the Chained Hall has been found: the hold's first deck, or straight down to the hall.</summary>
        public const string ChoiceService = "c4_stairs";

        public void Interact(Hero hero)
        {
            if (hero == null || going || !hero.IsAlive) return;
            var s = GameSession.Current;
            if (s == null) { UIMessageEvent.Show("Pitch black down there. (No game session in this test scene.)"); return; }
            if (!AI.EnemyAI.CheckSafeToLeave(hero.transform.position)) return;
            // once the Chained Hall is known: a choice — down the stairs to the first deck, or a teleport scroll straight to the hall
            if (s.Flags.Has(Seals.HallSeenFlag)) { hero.Movement.Stop(); EventBus.Publish(new ServiceRequestedEvent { serviceId = ChoiceService, point = null, at = transform.position }); return; }
            Go(GameSession.ArriveHoldTop);
        }

        /// <summary>Down the stairs: to the hold's first deck, or (<see cref="GameSession.ArriveHoldHall"/>) all the way to the Chained Hall.</summary>
        public void Go(string arrival)
        {
            var hero = Hero.Current; var s = GameSession.Current;
            if (hero == null || s == null || going) return;
            StartCoroutine(Descend(hero, s, arrival));
        }

        IEnumerator Descend(Hero hero, GameSession s, string arrival)
        {
            going = true;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            AudioDirector.Play(SfxKind.Creak, 0.9f, 0.8f);
            AudioDirector.Play(SfxKind.Whisper, 0.5f, 0.9f);
            UIMessageEvent.Show("You set a foot on the first step. The fog rises up around your knees, your chest, your eyes...", new Color(0.75f, 0.8f, 0.88f));
            // the fog swallows the screen (the veil lives on through the scene change and removes itself)
            var veil = new GameObject("Fog Pull").AddComponent<FogVeil>();
            DontDestroyOnLoad(veil.gameObject);
            veil.Run(s, arrival);
            yield break;
        }
    }

    /// <summary>A grey veil that thickens to near white, hands over to the travel fade, and goes once the hold is loaded.</summary>
    public class FogVeil : MonoBehaviour
    {
        Image img;
        static readonly Color Fog = new Color(0.62f, 0.64f, 0.66f, 0f);

        public void Run(GameSession s, string arrival)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            img = new GameObject("Veil", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(transform, false);
            var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            img.color = Fog;
            StartCoroutine(Go(s, arrival));
        }

        IEnumerator Go(GameSession s, string arrival)
        {
            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                img.color = new Color(Fog.r, Fog.g, Fog.b, Mathf.SmoothStep(0f, 0.95f, t / 1.8f));
                if (CameraSystem.IsoCameraRig.Main != null && t > 1.1f) CameraSystem.IsoCameraRig.Main.AddTrauma(0.02f);
                yield return null;
            }
            AudioDirector.Play(SfxKind.Thud, 0.6f, 0.7f);
            s.Travel(GameSession.HoldScene, arrival);
            for (float t = 0f; t < 4.5f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / 0.8f);
                var black = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01((t - 2.8f) / 1.4f));
                img.color = Color.Lerp(new Color(Fog.r, Fog.g, Fog.b, 0.95f), black, k);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
