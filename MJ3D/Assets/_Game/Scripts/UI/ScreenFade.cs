using Ashvale.Core;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>Black fade over everything while travelling between town and dungeon.</summary>
    public class ScreenFade : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 2f)] float fadeOutSeconds = 0.3f;
        [SerializeField, Range(0.1f, 2f)] float fadeInSeconds = 0.6f;

        Image image;
        float alpha, target;

        void Start()
        {
            var hud = FindFirstObjectByType<HUD>();
            image = UIFactory.Image("Screen Fade", hud.Canvas.transform, Color.black);
            UIFactory.Fill(image.rectTransform);
            image.raycastTarget = false;
            image.transform.SetAsLastSibling();
            Apply();
        }

        void OnEnable()
        {
            EventBus.Subscribe<SceneLeavingEvent>(OnLeaving);
            EventBus.Subscribe<SceneEnteredEvent>(OnEntered);
            EventBus.Subscribe<FadeRequestEvent>(OnFadeRequest);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<SceneLeavingEvent>(OnLeaving);
            EventBus.Unsubscribe<SceneEnteredEvent>(OnEntered);
            EventBus.Unsubscribe<FadeRequestEvent>(OnFadeRequest);
        }

        void OnLeaving(SceneLeavingEvent e)
        {
            target = 1f;
            if (image != null) { image.transform.SetAsLastSibling(); image.raycastTarget = true; }   // block clicks while dark
        }

        void OnEntered(SceneEnteredEvent e) { target = 0f; if (image != null) image.raycastTarget = false; }

        void OnFadeRequest(FadeRequestEvent e)
        {
            if (e.dark) OnLeaving(default);
            else OnEntered(default);
        }

        void Update()
        {
            if (image == null || Mathf.Approximately(alpha, target)) return;
            float speed = target > alpha ? 1f / fadeOutSeconds : 1f / fadeInSeconds;
            alpha = Mathf.MoveTowards(alpha, target, speed * Time.unscaledDeltaTime);
            Apply();
        }

        void Apply()
        {
            image.color = new Color(0f, 0f, 0f, alpha);
            image.enabled = alpha > 0.001f;
        }
    }
}
