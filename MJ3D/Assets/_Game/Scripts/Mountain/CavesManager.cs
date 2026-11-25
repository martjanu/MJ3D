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
        /// <summary>Where he comes back in from the lake below (up beside the falls, at the caves' far end).</summary>
        public Transform backIn;
        public float backInYaw = 180f;
        /// <summary>Coming back in from the lake at the foot of the mountain (<see cref="LakeFalls"/>).</summary>
        public const string BackArrival = "caves_back";
        /// <summary>Set the first time he's down here: from then on the climb up beside the lake's falls takes him back in
        /// (the user, 2026-11-24: "once I've unlocked it I can go back up to level 6": unlocked = fallen in once).</summary>
        public const string Reached = "c8_caves_reached";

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
            Current = null; MountainClimate.Forced = null; MountainClimate.ForcedCelsius = null; World.DayNightLighting.Underground = 0f;
            Survival.HeroSurvival.NoRestHere = false; Survival.HeroSurvival.FatigueRateScale = 1f;
            if (darkCam != null) { darkCam.clearFlags = darkCamFlags; darkCam.backgroundColor = darkCamColor; }
        }

        IEnumerator Start()
        {
            yield return null;
            MountainClimate.Forced = Survival.Snowfall.Clear;   // no sky down here
            MountainClimate.ForcedCelsius = Survival.MountainWeather.CavesCelsius;   // a little colder than the mine's last level (2026-11-23)
            GreyspineManager.Tiring();                           // he tires down here too: only sleep by a fire takes it off
            World.DayNightLighting.Underground = 1f;   // black but for the crystals, the glowstone and his own light (the user, 2026-11-24: "level 6 must be dark")
            Wildwood.WaterEdge.Ensure(transform);       // drink and fill the waterskins at the river's pools (the user, 2026-11-24)
            // (there's no day-night lighting down here: the scene's own flat ambient and faint sun lit the whole gorge.
            // Pitch black now (the user, 2026-11-24: "the dungeon must be pitch black"): no ambient, no sun, no sky in the
            // reflections, a black fog; only the crystals, the glowstone, the fires and what he carries show the way.)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fogColor = Color.black;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.enabled = false;
            var cam = Camera.main;
            if (cam != null)
            {
                darkCam = cam; darkCamFlags = cam.clearFlags; darkCamColor = cam.backgroundColor;   // no sky past the cave walls either
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
            }
            Survival.HeroDesertNeeds.ThirstOnly = false;
            var s = GameSession.Current;
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            bool back = s != null && s.ArrivalId == BackArrival && backIn != null;
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else if (back) GameSession.PlaceHero(backIn.position, backInYaw);
            else if (landing != null) GameSession.PlaceHero(landing.position, landingYaw);
            if (s == null) yield break;
            s.Arrived("Under the Mine", "Caves no one has ever seen");
            if (!GreyspineStory.Has(Reached)) GreyspineStory.Mark(Reached);
            if (!GreyspineStory.Has(GreyspineStory.MedallionBrought)) MineIncident.GiveMedallion();   // never down here without it
            if (!GreyspineStory.Has(MineIncident.GolemBookGiven)) { MineBooks.GiveGolemBook(); GreyspineStory.Mark(MineIncident.GolemBookGiven); }   // (a save made before the body was emptied)
            GreyspineManager.GiveHeartShards();   // (the same: once only)
            if (back)
            {
                yield return null;
                s.SaveCheckpoint();   // (a death down here starts him where he came back in)
                UIMessageEvent.Show("You haul yourself over the lip beside the falls and into the dark again. The river roars past you, down to the lake.", new Color(0.75f, 0.85f, 1f));
            }
            else if (!loading)
            {
                yield return null;
                s.SaveCheckpoint();   // die down here, and you start the caves over from where you fell
                // he came down into the pool under the hole: soaked through (the user, 2026-11-19)
                var hero = Player.Hero.Current;
                if (hero != null && hero.TryGetComponent(out Survival.HeroWetness wet)) wet.Soak(1f);
                Audio.AudioDirector.Play(Audio.SfxKind.Splash, 1f, 0.85f, hero != null ? hero.transform.position : transform.position);
                UIMessageEvent.Show("You come to in black water up to your waist, aching all over. Far above, the hole you fell through. No way back up. You're soaked: find something to burn, and get dry.", new Color(0.75f, 0.85f, 1f));
            }
        }
    }
}
