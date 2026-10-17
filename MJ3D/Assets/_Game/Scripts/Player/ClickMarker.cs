using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>Small ring shown where the player clicked; shrinks and hides itself.</summary>
    public class ClickMarker : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 2f)] float lifetime = 0.45f;
        [SerializeField] Vector3 startScale = new Vector3(0.6f, 0.02f, 0.6f);

        float timer;

        void Awake()
        {
            // Hidden until the first click (Show sets the timer before activating us).
            if (timer <= 0f) gameObject.SetActive(false);
        }

        public void Show(Vector3 point)
        {
            transform.position = point + Vector3.up * 0.03f;
            transform.localScale = startScale;
            timer = lifetime;
            gameObject.SetActive(true);
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) { gameObject.SetActive(false); return; }
            float t = timer / lifetime;               // 1 -> 0
            float s = Mathf.Lerp(0.15f, 1f, t * t);   // ease-out shrink
            transform.localScale = new Vector3(startScale.x * s, startScale.y, startScale.z * s);
        }
    }
}
