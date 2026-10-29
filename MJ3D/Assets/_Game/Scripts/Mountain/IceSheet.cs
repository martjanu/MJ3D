using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A frozen pond's ice (Chapter VIII build plan: "without crampons he slips and moves very slowly on ice"). While the
    /// hero stands on it without crampons he slides and stumbles (<see cref="MountainClimate.Slow"/>); with them he walks
    /// as on snow. The ice is <see cref="sheet"/> (a broken thin-ice sheet is not ice any more).
    /// </summary>
    public class IceSheet : MonoBehaviour
    {
        public float radius = 9f;
        public GameObject sheet;

        static readonly List<IceSheet> all = new List<IceSheet>();
        static int frame = -1;
        static bool heroOn;
        bool warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); frame = -1; heroOn = false; }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        bool Under(Vector3 p)
        {
            if (sheet != null && !sheet.activeInHierarchy) return false;
            Vector3 d = p - transform.position;
            return Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).magnitude < radius;
        }

        /// <summary>The hero is on ice this frame.</summary>
        public static bool HeroOnIce
        {
            get
            {
                if (frame == Time.frameCount) return heroOn;
                frame = Time.frameCount; heroOn = false;
                var hero = Hero.Current;
                if (hero == null) return false;
                foreach (var s in all) if (s.Under(hero.transform.position)) { heroOn = true; break; }
                return heroOn;
            }
        }

        static readonly string[] Crampons = { EmberfallCrafts.Crampons };
        public static bool HasCrampons => GreyspineManager.HasAll(Crampons);

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || warned || Time.frameCount % 10 != 0 || !Under(hero.transform.position)) return;
            warned = true;
            if (HasCrampons) UIMessageEvent.Show("Your crampons bite into the ice. Sure-footed.", new Color(0.8f, 0.9f, 1f));
            else UIMessageEvent.Warn("The ice is smooth as glass. Without crampons you slide and stumble with every step.");
        }
    }
}
