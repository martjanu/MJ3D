using System.Collections;
using Ashvale.City;
using Ashvale.Core;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The cathedral belfry, once the gargoyles are gone (<see cref="BellTowerJob"/>): the whole city below. Pick where to
    /// go and the bell-ringer's back stairs and alleys take you there; or just take the stair down to the cathedral door.
    /// Made on first use (on the HUD).
    /// </summary>
    public class BelfryWindow : GameWindow
    {
        struct Place { public string name, spot; }
        static readonly Place[] Places =
        {
            new Place { name = "The Market Square", spot = "vm_square_1" },
            new Place { name = "The Harbour quay", spot = "vm_quay_1" },
            new Place { name = "The Guild Quarter", spot = "vm_guild_gate1" },
            new Place { name = "Crown Hill", spot = "vm_lane_CrownHill_1" },
            new Place { name = "The Lantern Gardens", spot = "vm_pond_1" },
            new Place { name = "Lowtown", spot = "vm_lane_Lowtown_1" },
            new Place { name = "The Rookery", spot = "vm_lane_Rookery_1" },
        };
        const float W = 360f;
        static BelfryWindow instance;
        static bool openWhenReady;
        bool moving;

        protected override string WindowTitle => "The Belfry";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 10f);
        protected override Vector2 Size => new Vector2(W + 28f, 120f + (Places.Length + 1) * 44f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; }

        public static void Show()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<BelfryWindow>();
                openWhenReady = true;
                return;
            }
            instance.Open();
        }

        protected override void Start()
        {
            instance = this;
            base.Start();
            if (openWhenReady) { openWhenReady = false; Open(); }
        }

        protected override void OnDestroy()
        {
            if (instance == this) instance = null;
            base.OnDestroy();
        }

        protected override void Build(RectTransform content)
        {
            var t = UIFactory.Text("Text", content, "The whole city below you. The bell-ringer's back stairs and alleys go anywhere.", 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(t.rectTransform, 2f, 0f, W, 44f);
            for (int i = 0; i < Places.Length; i++)
            {
                int idx = i;
                var b = UIFactory.Button("Place " + i, content, Places[i].name, 16, () => Go(idx));
                UIFactory.TopLeft((RectTransform)b.transform, 0f, 50f + i * 44f, W, 38f);
            }
            var down = UIFactory.Button("Down", content, "Take the stair down", 16, () => { Close(); var j = FindFirstObjectByType<BellTowerJob>(); if (j != null) j.GoDown(); });
            UIFactory.TopLeft((RectTransform)down.transform, 0f, 50f + Places.Length * 44f + 6f, W, 38f);
        }

        protected override void Refresh() { }

        void Go(int i)
        {
            if (moving) return;
            var spot = Npc.NpcSpot.Find(Places[i].spot);
            if (spot == null) { UIMessageEvent.Show("No way down to there."); return; }
            Close();
            StartCoroutine(Travel(spot.transform, Places[i].name));
        }

        IEnumerator Travel(Transform to, string name)
        {
            moving = true;
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(0.8f);
            var s = GameSession.Current;
            if (s != null && s.Clock != null) s.Clock.SetTotalMinutes(s.Clock.TotalMinutes + 20.0);   // the walk takes a little while
            GameSession.PlaceHero(to.position, to.eulerAngles.y);
            yield return new WaitForSeconds(0.3f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            UIMessageEvent.Show(name, new Color(0.9f, 0.85f, 0.7f));
            moving = false;
        }
    }
}
