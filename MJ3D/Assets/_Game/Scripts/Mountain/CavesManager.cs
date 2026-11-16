using System.Collections;
using Ashvale.Core;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Level 6, the caves under the mine (Chapter VIII): where the hero lands after the cave-in. Untouched natural caves —
    /// clean water, waterfalls, glowing fungi and blue crystal — with an underground river to follow out. Cold (the
    /// region's <see cref="MountainClimate"/>, no snow), and the water soaks you: swim, wade, dry by your own fire.
    /// Landing here saves (dying on level 6 starts level 6 over); the teleport scroll won't work (the crystal's hum).
    /// </summary>
    public class CavesManager : MonoBehaviour
    {
        public static CavesManager Current { get; private set; }
        public Transform landing;
        public float landingYaw;

        Camera darkCam;
        CameraClearFlags darkCamFlags;
        Color darkCamColor;

        void Awake()
        {
            Current = this;
            if (GetComponent<RockFalls>() == null) gameObject.AddComponent<RockFalls>();   // the caves' roof comes down behind him too
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null; MountainClimate.Forced = null; World.DayNightLighting.Underground = 0f;
            Survival.HeroSurvival.NoRestHere = false; Survival.HeroSurvival.FatigueRateScale = 1f;
            if (darkCam != null) { darkCam.clearFlags = darkCamFlags; darkCam.backgroundColor = darkCamColor; }
        }

        IEnumerator Start()
        {
            yield return null;
            MountainClimate.Forced = Survival.Snowfall.Clear;   // no sky down here
            GreyspineManager.Tiring();                           // he tires down here too: only sleep by a fire takes it off
            World.DayNightLighting.Underground = 0.6f;   // the crystal's light, not black
            var cam = Camera.main;
            if (cam != null)
            {
                darkCam = cam; darkCamFlags = cam.clearFlags; darkCamColor = cam.backgroundColor;   // no sky past the cave walls either
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
            }
            Survival.HeroDesertNeeds.ThirstOnly = false;
            var s = GameSession.Current;
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else if (landing != null) GameSession.PlaceHero(landing.position, landingYaw);
            if (s == null) yield break;
            s.Arrived("Under the Mine", "Caves no one has ever seen");
            if (!GreyspineStory.Has(GreyspineStory.MedallionBrought)) MineIncident.GiveMedallion();   // never down here without it
            if (!loading)
            {
                yield return null;
                s.SaveCheckpoint();   // die down here, and you start the caves over from where you fell
                UIMessageEvent.Show("You come to on wet stone, aching all over. Far above, the hole you fell through. No way back up. Somewhere ahead, running water.", new Color(0.75f, 0.85f, 1f));
            }
        }
    }
}
