using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>
    /// Title screen background: loads the village additively, freezes the light at dusk (lamps lit),
    /// hides the name plates, adds evening haze and slowly circles the camera around Ashvale, keeping the
    /// village to the right of the menu panel. When the saved game is in Chapter II, the camera circles
    /// Sunwell in the Sunscar instead. With several save slots, "the saved game" is the one saved most recently.
    /// </summary>
    public class TitleScene : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] Vector3 center = new Vector3(2f, 3f, 6f);
        [SerializeField, Min(10f)] float radius = 64f;
        [SerializeField] float height = 15f;
        [SerializeField] float degreesPerSecond = 1.6f;
        [SerializeField] float startYaw = 205f;
        [Tooltip("Aim this far to the left of the centre so the village sits right of the menu panel.")]
        [SerializeField] float sideOffset = 15f;
        [SerializeField, Range(0f, 24f)] float hour = 19.6f;
        [SerializeField] Color fogColor = new Color(0.25f, 0.19f, 0.25f);
        [SerializeField] Color landColor = new Color(0.05f, 0.065f, 0.055f);
        [SerializeField] Color treeColor = new Color(0.03f, 0.045f, 0.04f);

        float yaw;
        // a still view instead of the circling one (Chapter XI: the jungle's edge), with a slow breath of sway
        bool still; Vector3 stillAt, stillLook;
        // a still view that doesn't breathe at all (Chapter VII: the fixed look down the great road)
        bool fixedView;
        float fixedSince = -1f;
        /// <summary>Another component flies the camera (Chapter VI: TitlePitDescent).</summary>
        bool driven;
        Material treeMaterial;

        /// <summary>True once the village background has loaded (the menu fades in after this).</summary>
        public static bool Loaded { get; private set; }
        /// <summary>The title screen is up: whatever scene is loaded behind it is scenery only (no saving, no gameplay).</summary>
        public static bool Active { get; private set; }

        void Awake()
        {
            Active = true;
            // several save slots: the backdrop, music and "Continue" follow the one saved most recently
            int newest = Save.SaveSystem.NewestSlot();
            if (newest > 0) Save.SaveSystem.ActiveSlot = newest;
        }

        /// <summary>The hero chosen in the save the title follows (<see cref="Player.HeroLooks"/>; 0 with none or an old save).</summary>
        public static int SavedHeroLook()
        {
            if (!Save.SaveSystem.Exists()) return Player.HeroLooks.Default;
            var d = Save.SaveSystem.Read();
            return d != null ? Player.HeroLooks.Clamp(d.heroLook) : Player.HeroLooks.Default;
        }

        /// <summary>The chapter the save is in (0 = the homestead … 5 = Vellmark); -1 with no save.</summary>
        public static int SavedChapter()
        {
            if (DebugChapter <= 0 && !Save.SaveSystem.Exists()) return -1;
            if (SaveIsComplete()) return 13;   // the story over: every scene of XII unlocked
            if (SaveInChapter12()) return 12;
            if (SaveInChapter11()) return 11;
            if (SaveInChapter10()) return 10;
            if (SaveInChapter9()) return 9;
            if (SaveInChapter8()) return 8;
            if (SaveInChapter7()) return 7;
            if (SaveInChapter6()) return 6;
            if (SaveInChapter5()) return 5;
            if (SaveInChapter4()) return 4;
            if (SaveInChapter3()) return 3;
            if (SaveInChapter2()) return 2;
            return SaveInChapter0() ? 0 : 1;
        }

        /// <summary>The saved game has reached Chapter II (the Sunscar), so the title shows Sunwell.</summary>
        public static bool SaveInChapter2()
        {
            if (DebugChapter > 0) return DebugChapter >= 2;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                if (d.flags != null && (d.flags.Contains("chapter2_started") || d.flags.Contains("ch2_arrived"))) return true;
                return d.scene == GameSession.DesertScene || d.scene == "Temple" || d.scene == "Canyon";
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter III (Saltreach).</summary>
        public static bool SaveInChapter3()
        {
            if (DebugChapter > 0) return DebugChapter >= 3;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.CoastScene || (d.flags != null && d.flags.Contains("chapter3_started"));
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter IV (the galleon).</summary>
        public static bool SaveInChapter4()
        {
            if (DebugChapter > 0) return DebugChapter >= 4;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.GhostShipScene || d.scene == GameSession.HoldScene || (d.flags != null && d.flags.Contains("chapter4_started"));
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>Dev: pretend the save is in this chapter (0 = read the real save). Lets the title backdrops be checked without touching anyone's save.</summary>
        public static int DebugChapter
        {
#if UNITY_EDITOR
            get => UnityEditor.SessionState.GetInt("ashvale.title.chapter", 0);   // survives the play-mode domain reload
            set => UnityEditor.SessionState.SetInt("ashvale.title.chapter", value);
#else
            get => 0;
            set { }
#endif
        }

        /// <summary>The saved game is still in Chapter 0 (the homestead): started there and not yet left for Ashvale.</summary>
        public static bool SaveInChapter0()
        {
            if (DebugChapter > 0) return DebugChapter == 100;   // (debug 100 = the homestead; 10 is Chapter X)
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null || d.flags == null) return false;
                return d.flags.Contains("chapter0_started") && !d.flags.Contains("chapter0_done") && d.scene == GameSession.HomesteadScene;
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter X (the camp in the canopy).</summary>
        public static bool SaveInChapter10()
        {
            if (DebugChapter > 0) return DebugChapter == 10;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return (d.scene == GameSession.CanopyScene || (d.flags != null && d.flags.Contains(Canopy.CanopyStory.Started))) && !InChapter11(d) && !InChapter12(d);
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter XI (the assault: the jungle, the shore, the Capital).</summary>
        public static bool SaveInChapter11()
        {
            if (DebugChapter > 0) return DebugChapter == 11;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                return d != null && InChapter11(d);
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>A save in Chapter XI: one of its scenes, or its start flag (and not gone on to XII).</summary>
        public static bool InChapter11(Save.SaveData d) =>
            (d.scene == GameSession.JungleScene || d.scene == GameSession.ShoreScene || d.scene == GameSession.CapitalScene
            || (d.flags != null && d.flags.Contains(Assault.AssaultStory.Started))) && !InChapter12(d);

        /// <summary>A save in Chapter XII: the Keep, the epilogue, or its start flag.</summary>
        public static bool InChapter12(Save.SaveData d) =>
            d.scene == GameSession.KeepScene || d.scene == GameSession.EpilogueScene || (d.flags != null && d.flags.Contains(Throne.ThroneStory.Started));

        /// <summary>The saved game has reached Chapter XII (the Keep, the throne).</summary>
        public static bool SaveInChapter12()
        {
            if (DebugChapter > 0) return DebugChapter == 12 || DebugChapter == 13;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                return d != null && InChapter12(d);
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game is finished: the credits seen, the slot reads "The End" (debug 13).</summary>
        public static bool SaveIsComplete()
        {
            if (DebugChapter > 0) return DebugChapter == 13;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                return d != null && Throne.GameEnd.IsComplete(d.flags);
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game is in Chapter IX (Ashvale again) and not gone on to X.</summary>
        public static bool SaveInChapter9() => (DebugChapter > 0 ? DebugChapter == 9 : ReachedChapter9() && !SaveInChapter10() && !SaveInChapter11() && !SaveInChapter12());

        /// <summary>The saved game has reached Chapter IX or later (the earlier chapters' checks step aside for it).</summary>
        static bool ReachedChapter9()
        {
            if (DebugChapter > 0) return DebugChapter >= 9;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.WestlandsScene || d.scene == GameSession.AshvaleRuinsScene
                    || (d.flags != null && d.flags.Contains(Homecoming.HomecomingStory.Started));
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter VIII (the Greyspine) and not gone on to IX.</summary>
        public static bool SaveInChapter8()
        {
            if (DebugChapter > 0) return DebugChapter == 8;
            if (ReachedChapter9()) return false;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.GreyspineScene || (d.flags != null && d.flags.Contains(Mountain.GreyspineStory.Started));
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter VII (the Wildwood) and not gone on to VIII.</summary>
        public static bool SaveInChapter7()
        {
            if (DebugChapter > 0) return DebugChapter == 7;
            if (SaveInChapter8() || ReachedChapter9()) return false;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.WildwoodScene || (d.flags != null && d.flags.Contains(Wildwood.WildwoodStory.Started));
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter VI (the Pit).</summary>
        public static bool SaveInChapter6()
        {
            if (DebugChapter > 0) return DebugChapter >= 6;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.PitScene || (d.flags != null && d.flags.Contains(Pit.PitStory.Started));
            }
            catch (System.Exception) { return false; }
        }

        /// <summary>The saved game has reached Chapter V (Vellmark).</summary>
        public static bool SaveInChapter5()
        {
            if (DebugChapter > 0) return DebugChapter >= 5;
            try
            {
                if (!Save.SaveSystem.Exists()) return false;
                var d = Save.SaveSystem.Read();
                if (d == null) return false;
                return d.scene == GameSession.VellmarkScene || d.scene == City.VellmarkInteriors.Scene || d.scene == City.CatacombsJob.Scene || (d.flags != null && d.flags.Contains("chapter5_started"));
            }
            catch (System.Exception) { return false; }
        }

        IEnumerator Start()
        {
            Loaded = false;
            yaw = startYaw;
            if (SaveInChapter0() && Application.CanStreamedLevelBeLoaded(GameSession.HomesteadScene))
            {
                // Chapter 0: the homestead in the forest on a soft morning, the camera circling the house
                DayNightLighting.PreviewHour = 7.5f;
                yield return StartCoroutine(LoadHomestead());
                yield break;
            }
            if (SaveIsComplete() && Application.CanStreamedLevelBeLoaded(GameSession.EpilogueScene))
            {
                // the end: the cliff at sunset, the two small against the light
                DayNightLighting.PreviewHour = 19.2f;
                yield return StartCoroutine(LoadCliff());
                yield break;
            }
            if (SaveInChapter12() && Application.CanStreamedLevelBeLoaded(GameSession.KeepScene))
            {
                // Chapter XII: the gardens at dawn, the Keep rising behind the avenue, the gold light coming up (a still view)
                DayNightLighting.PreviewHour = 6.1f;
                yield return StartCoroutine(LoadGardens());
                yield break;
            }
            if (SaveInChapter11() && Application.CanStreamedLevelBeLoaded(GameSession.ShoreScene))
            {
                // Chapter XI: the jungle's edge at dusk in the rain, the Capital far off across the water (a still view)
                DayNightLighting.PreviewHour = 19.4f;
                yield return StartCoroutine(LoadJungleEdge());
                yield break;
            }
            if ((SaveInChapter10() || SaveInChapter11()) && Application.CanStreamedLevelBeLoaded(GameSession.CanopyScene))
            {
                // Chapter X: the camp in the canopy at dusk in the rain, the camera circling the Command deck
                DayNightLighting.PreviewHour = 18.4f;
                yield return StartCoroutine(LoadCanopy());
                yield break;
            }
            if (SaveInChapter9() && Application.CanStreamedLevelBeLoaded(GameSession.AshvaleRuinsScene))
            {
                // Chapter IX: Ashvale damaged, in the evening, a little smoke still rising
                DayNightLighting.PreviewHour = 18.6f;
                yield return StartCoroutine(LoadAshvaleRuins());
                yield break;
            }
            if (SaveInChapter8())
            {
                // Chapter VIII: the wide snowy mountains with Emberfall's lights far off (the backdrop scene, if built)
                DayNightLighting.PreviewHour = 16.5f;
                if (Application.CanStreamedLevelBeLoaded(GreyspineTitleScene)) { yield return StartCoroutine(LoadGreyspine()); yield break; }
            }
            else if (SaveInChapter7() && Application.CanStreamedLevelBeLoaded(WildwoodTitleScene))
            {
                // Chapter VII: the great road through the forest at night, travellers' lights on it, the Greyspine far off
                DayNightLighting.PreviewHour = 23.2f;
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = WildwoodTitleView.Fog;
                RenderSettings.fogStartDistance = WildwoodTitleView.FogStart; RenderSettings.fogEndDistance = WildwoodTitleView.FogEnd;
                yield return StartCoroutine(LoadWildwood());
                yield break;
            }
            if (SaveInChapter8())
            {
                // without the backdrop scene: the plain title, a grey afternoon
            }
            else if (SaveInChapter7())
            {
                // without the backdrop scene: the plain title in the dark
                DayNightLighting.PreviewHour = 23f;
            }
            else if (SaveInChapter6() && Pit.PitKit.Ready)
            {
                // Chapter VI: down the Pit's shaft to the Bottom and back up (TitlePitDescent moves the camera)
                DayNightLighting.PreviewHour = 23f;
                center = TitlePitBackdrop.Build(cam);
                driven = true;
                if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; }
                yield return null;
                Loaded = true;
                yield break;
            }
            if (SaveInChapter6())
            {
                // without the kit: the plain title, in the dark
                DayNightLighting.PreviewHour = 23f;
            }
            else if (SaveInChapter5() && Application.CanStreamedLevelBeLoaded(GameSession.VellmarkScene))
            {
                // Chapter V: Vellmark at lamp-lighting, the camera circling the market square and the cathedral
                DayNightLighting.PreviewHour = 20.3f;   // just after lamp-lighting
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.36f, 0.33f, 0.4f);
                RenderSettings.fogStartDistance = 90f; RenderSettings.fogEndDistance = 420f;
                yield return StartCoroutine(LoadVellmark());
                yield break;
            }
            if (SaveInChapter4() && Application.CanStreamedLevelBeLoaded(GameSession.GhostShipScene))
            {
                // the rule: the menu shows the chapter the save is in — Chapter IV is the galleon in her fog, a grey morning
                DayNightLighting.PreviewHour = 10.5f;
                yield return StartCoroutine(LoadGalleon());
                yield break;
            }
            bool coast = SaveInChapter3() && Application.CanStreamedLevelBeLoaded(GameSession.CoastScene);
            if (coast)
            {
                DayNightLighting.PreviewHour = 19.2f;
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.3f, 0.34f, 0.4f);
                RenderSettings.fogStartDistance = 50f; RenderSettings.fogEndDistance = 300f;
                yield return StartCoroutine(LoadCoast());
                yield break;
            }
            bool desert = SaveInChapter2();
            DayNightLighting.PreviewHour = desert ? 18.6f : hour;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = desert ? new Color(0.42f, 0.3f, 0.24f) : fogColor;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = desert ? 420f : 330f;
            if (desert) { yield return StartCoroutine(LoadDesert()); yield break; }
            BuildLandscape();
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                var sky = new Material(RenderSettings.skybox) { name = "Title Dusk Sky" };
                sky.SetFloat("_Exposure", 0.55f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.9f);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.45f, 0.4f, 0.6f));
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.03f);
                RenderSettings.skybox = sky;
            }
            var op = SceneManager.LoadSceneAsync(GameSession.TownScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter VII's backdrop scene (built by the Wildwood builder; scenery only).</summary>
        public const string WildwoodTitleScene = "WildwoodTitle";

        /// <summary>Chapter VIII's backdrop scene (built by the Greyspine builder; scenery only).</summary>
        public const string GreyspineTitleScene = "GreyspineTitle";

        IEnumerator LoadGreyspine()
        {
            var op = SceneManager.LoadSceneAsync(GreyspineTitleScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            center = new Vector3(-12f, 36f, 8f);            // over the snowfield, Emberfall on its far side
            radius = 46f; height = 20f; sideOffset = 0f;    // circling high over the flat, the peaks all round, the village's lights in view
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        IEnumerator LoadWildwood()
        {
            var op = SceneManager.LoadSceneAsync(WildwoodTitleScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            // backlog 67: the great road by night, the Greyspine on the horizon; low over the road since 2026-11-13 (WildwoodTitleView)
            still = true; fixedView = true;
            stillAt = WildwoodTitleView.Eye;
            stillLook = WildwoodTitleView.Look;
            // a real night: no daylight from the default sky's ambient or reflections, the stars over the mountains
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.reflectionIntensity = 0.12f;
            SkyDome.TitleSky = WildwoodTitleView.Sky;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; cam.farClipPlane = 3400f; cam.fieldOfView = WildwoodTitleView.FieldOfView; }
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter V: the city behind the menu — a slow circle over the market square, the cathedral and the lamps.</summary>
        IEnumerator LoadHomestead()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.HomesteadScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            center = Homestead.HomesteadMap.House + Vector3.up * 2f;
            radius = 34f; height = 12f; sideOffset = 6f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter IX: ruined Ashvale behind the menu — a slow circle over the square, the fallen houses and the smoke.</summary>
        IEnumerator LoadCanopy()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.CanopyScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            Canopy.CanopyWeather.ForceStorm = 0f;   // the user: the camp at dusk, dry (bridges swaying in a light wind)
            center = Canopy.CanopyMap.Command.Deck + Vector3.up * 2f;
            radius = 34f; height = 12f; sideOffset = 6f;
            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = 2600f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter XI: from the reeds on the shore, through the last palms, to the island and its walls at dusk;
        /// the rain coming in over the lake.</summary>
        IEnumerator LoadJungleEdge()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.ShoreScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var weather = FindFirstObjectByType<Assault.AssaultWeather>();
            if (weather != null) { weather.target = 0.7f; Assault.AssaultRain.Amount = 0.7f; }
            still = true;
            stillAt = new Vector3(-22f, 3.2f, 18f);
            stillLook = new Vector3(0f, 16f, 650f);
            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = 2600f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter XII: from the Golden Gate up the gardens' avenue to the Keep, at dawn.</summary>
        IEnumerator LoadGardens()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.KeepScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var gate = SpawnPoint.Find(Throne.ThroneStory.ArriveGardens);
            Vector3 g = gate != null ? gate.transform.position : Vector3.zero;
            still = true;
            stillAt = g + new Vector3(-7f, 4.2f, -6f);
            stillLook = g + new Vector3(0f, 18f, 110f);
            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = 1200f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>The end of the story: the cliff at sunset (the epilogue's last scene), the land below.</summary>
        IEnumerator LoadCliff()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.EpilogueScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            var e = FindFirstObjectByType<Throne.EpilogueManager>();
            Vector3 c = e != null && e.cliff != null ? e.cliff.position : Vector3.zero;
            Vector3 view = e != null && e.cliffView != null ? e.cliffView.position : c + Vector3.forward * 200f;
            Vector3 fwd = view - c; fwd.y = 0f; fwd.Normalize();
            if (e != null) e.Light(new Color(1f, 0.62f, 0.35f), 1.4f, 6f, 250f);
            if (e != null && e.cliff != null) TitleCouple(c, fwd);
            still = true;
            stillAt = c - fwd * 9f + Vector3.up * 3f + Vector3.Cross(Vector3.up, fwd) * 2f;
            stillLook = view + Vector3.up * 8f;
            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = 2600f;
            Loaded = true;
        }

        /// <summary>The two of them on the rock, for the finished game's title (the hero in his own look, Nyx scarred).</summary>
        static void TitleCouple(Vector3 c, Vector3 fwd)
        {
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var nyxSrc = Resources.Load<GameObject>("Visuals/" + Throne.ThroneLooks.NyxScarred);
            var heroSrc = Player.CharacterVisuals.Hero;
            if (heroSrc != null) { var h = Instantiate(heroSrc, c - right * 0.32f, Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 6f, 0f)); Player.KayKitRig.Ensure(h); Player.HeroLooks.Apply(h, SavedHeroLook()); Throne.ThroneProps.Wear(h.transform, Throne.ThroneProps.Crown); }
            if (nyxSrc != null) { var n = Instantiate(nyxSrc, c + right * 0.32f, Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, -10f, 3f)); Player.KayKitRig.Ensure(n); }
        }

        IEnumerator LoadAshvaleRuins()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.AshvaleRuinsScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            center = new Vector3(-6f, 3f, -10f);
            radius = 44f; height = 20f; sideOffset = 8f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        IEnumerator LoadVellmark()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.VellmarkScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var sq = City.VellmarkMap.Statue;
            center = new Vector3(sq.x, 6f, sq.y + 10f);
            radius = 80f; height = 36f; sideOffset = 12f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter IV: the galleon behind the menu, the camera circling her slowly through the fog.</summary>
        IEnumerator LoadGalleon()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.GhostShipScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null; yield return null;   // the manager spawns her a frame in
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var m = Ghost.GhostShipManager.Current;
            center = m != null && m.Ship != null ? m.Ship.transform.position + Vector3.up * 4f : new Vector3(0f, 4f, 0f);
            radius = 50f; height = 14f; sideOffset = 10f;
            // no sky out here: the fog wall goes all the way up (the lighting paints the background in the fog colour)
            var cam = Camera.main;
            if (cam != null) cam.clearFlags = CameraClearFlags.SolidColor;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter III: Saltreach behind the menu, the camera circling the harbour at dusk.</summary>
        IEnumerator LoadCoast()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.CoastScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            center = new Vector3(10f, 2f, 40f);
            radius = 80f; height = 26f; sideOffset = 20f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Chapter II: the Sunscar loaded behind the menu, the camera circling Sunwell at dusk.</summary>
        IEnumerator LoadDesert()
        {
            var op = SceneManager.LoadSceneAsync(GameSession.DesertScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var climate = Desert.DesertClimate.Current;
            Vector3 village = climate != null ? climate.villageCenter : Vector3.zero;
            center = new Vector3(village.x, Desert.Sandworm.Ground(village).y + 2f, village.z);
            radius = 72f; height = 22f; sideOffset = 18f;
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Dark land, hills and tree silhouettes around the village so the horizon reads at dusk.</summary>
        void BuildLandscape()
        {
            var land = new GameObject("Title Landscape").transform;
            var block = new MaterialPropertyBlock();
            System.Func<PrimitiveType, Vector3, Vector3, Color, GameObject> make = (type, pos, scale, color) =>
            {
                var go = GameObject.CreatePrimitive(type);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(land, false);
                go.transform.position = pos;
                go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                block.SetColor("_BaseColor", color);
                r.SetPropertyBlock(block);
                return go;
            };
            make(PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), new Vector3(900f, 0.5f, 900f), landColor);
            var rng = new System.Random(11);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.2f;
                float d = 150f + (float)rng.NextDouble() * 70f;
                float s = 50f + (float)rng.NextDouble() * 60f;
                make(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * d, -s * 0.25f, Mathf.Sin(a) * d), new Vector3(s * 1.6f, s * 0.55f, s), landColor * 0.8f);
            }
            var cone = ConeMesh(10);
            for (int i = 0; i < 170; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 58f + (float)rng.NextDouble() * 80f;
                float h = 8f + (float)rng.NextDouble() * 9f;
                var tree = new GameObject("Pine");
                tree.transform.SetParent(land, false);
                tree.transform.position = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                tree.transform.localScale = new Vector3(h * 0.32f, h, h * 0.32f);
                tree.AddComponent<MeshFilter>().sharedMesh = cone;
                var r = tree.AddComponent<MeshRenderer>();
                r.sharedMaterial = treeMaterial != null ? treeMaterial : (treeMaterial = new Material(Core.ShaderLibrary.Unlit));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                block.SetColor("_BaseColor", treeColor);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Unit cone (radius 1, height 1, base at y = 0) for pine silhouettes.</summary>
        static Mesh ConeMesh(int segments)
        {
            var v = new Vector3[segments + 2];
            var t = new int[segments * 6];
            v[0] = Vector3.up;
            v[segments + 1] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float ang = i / (float)segments * Mathf.PI * 2f;
                v[i + 1] = new Vector3(Mathf.Cos(ang), 0.12f, Mathf.Sin(ang));
                int n = (i + 1) % segments + 1;
                t[i * 6] = 0; t[i * 6 + 1] = n; t[i * 6 + 2] = i + 1;
                t[i * 6 + 3] = segments + 1; t[i * 6 + 4] = i + 1; t[i * 6 + 5] = n;
            }
            var m = new Mesh { name = "Pine Cone", vertices = v, triangles = t };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void OnDestroy()
        {
            Active = false;
            DayNightLighting.PreviewHour = -1f;
            SkyDome.TitleSky = null;
            Loaded = false;
        }

        void LateUpdate()
        {
            if (cam == null || driven) return;
            if (still)
            {
                if (fixedView)
                {
                    // Chapter VII: no breathing sway, but a slow drift on over the forest toward the Greyspine
                    if (fixedSince < 0f) fixedSince = Time.unscaledTime;
                    WildwoodTitleView.Drift(Time.unscaledTime - fixedSince, out var eye, out var look);
                    cam.transform.position = eye; cam.transform.LookAt(look);
                    return;
                }
                float t = Time.unscaledTime;
                cam.transform.position = stillAt + new Vector3(Mathf.Sin(t * 0.13f) * 0.35f, Mathf.Sin(t * 0.21f) * 0.12f, 0f);
                cam.transform.LookAt(stillLook + new Vector3(Mathf.Sin(t * 0.09f) * 6f, 0f, 0f));
                return;
            }
            yaw += degreesPerSecond * Time.unscaledDeltaTime;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.position = center + rot * new Vector3(0f, 0f, -radius) + Vector3.up * height;
            cam.transform.LookAt(center + Vector3.up * 2f - rot * Vector3.right * sideOffset);
        }
    }
}
