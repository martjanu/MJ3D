using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Assault
{
    /// <summary>
    /// A spot on the shore to watch the walls through the spyglass (design §9, §15): looking, the view closes in on one
    /// patrol (<see cref="patrol"/>); watched for <see cref="WatchSeconds"/> it's learnt — its route goes on the maps
    /// book for the missions. Click again (or walk off) to lower the glass.
    /// </summary>
    public class Spyglass : MonoBehaviour, IInteractable
    {
        public int index;
        public FarPatrol patrol;
        [TextArea] public string learnt;

        public const float WatchSeconds = 7f;
        public static string Flag(int i) => "ch11_scouted_patrol_" + i;
        public static Spyglass Watching { get; private set; }

        Camera glass;
        Image mask;
        float watched;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => ShoreManager.Day3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Watching = null;

        public void Interact(Hero hero)
        {
            if (Watching == this) { Lower(); return; }
            if (Watching != null) Watching.Lower();
            Raise(hero);
        }

        void Raise(Hero hero)
        {
            Watching = this;
            watched = 0f;
            hero.Movement.Stop();
            if (glass == null)
            {
                glass = new GameObject("Spyglass View").AddComponent<Camera>();
                glass.transform.SetParent(transform, false);
                glass.transform.localPosition = Vector3.up * 1.7f;
                glass.fieldOfView = 4.5f; glass.nearClipPlane = 1f; glass.farClipPlane = 2500f; glass.depth = 50;
                var canvas = UIFactory.CreateCanvas("Spyglass Mask", 30);
                canvas.transform.SetParent(glass.transform, false);
                mask = UIFactory.Image("Ring", canvas.transform, new Color(0f, 0f, 0f, 0.92f));
                UIFactory.Fill(mask.rectTransform);
                mask.sprite = MaskSprite(); mask.type = Image.Type.Simple; mask.preserveAspect = false;
            }
            glass.gameObject.SetActive(true);
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.5f, 1.6f, transform.position);
            UIMessageEvent.Show(AssaultStory.Has(Flag(index)) ? "You know this patrol's round already." : "Hold the glass steady on them...", new Color(0.85f, 0.85f, 0.75f));
        }

        public void Lower()
        {
            if (Watching == this) Watching = null;
            if (glass != null) glass.gameObject.SetActive(false);
        }

        void Update()
        {
            if (Watching != this) return;
            var hero = Hero.Current;
            if (hero == null || (hero.transform.position - transform.position).sqrMagnitude > 4f * 4f || Cinematics.Cutscene.Active) { Lower(); return; }
            if (patrol == null) return;
            var look = patrol.transform.position + Vector3.up * 1.5f - glass.transform.position;
            glass.transform.rotation = Quaternion.Slerp(glass.transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 3f);
            if (AssaultStory.Has(Flag(index))) return;
            watched += Time.deltaTime;
            if (watched < WatchSeconds) return;
            AssaultStory.Mark(Flag(index));
            Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.5f, 1.1f);
            UIMessageEvent.Show(learnt + " (Drawn on the maps book.)", new Color(0.9f, 0.85f, 0.6f));
        }

        /// <summary>A round hole in black (the glass's eyepiece).</summary>
        static Sprite MaskSprite()
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 0.95f, d))));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        }
    }
}
