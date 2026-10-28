using Ashvale.Cinematics;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// When Chapter VI's scenes play (the user's notes, 2026-10-28): each once, from story flags so a save remembers.
    /// <see cref="PitManager"/> asks every frame (<see cref="Watch"/>) and on arrival (<see cref="Arrived"/>). The
    /// depth stages (the Drip, the Rot, the Hungry, the Bottom) each play a short scene the first time he is on such a
    /// floor and then save the game: a checkpoint (dying loads it). Nothing plays in the cutscene gallery, which calls the
    /// scenes itself. Also keeps the Bottom truly dark.
    /// </summary>
    public static class PitScenes
    {
        // flag ids are permanent (saves)
        public const string SeenArrival = "ch6_seen_arrival", SeenDive = "ch6_seen_dive", SeenPlatform = "ch6_seen_platform", SeenRider = "ch6_seen_rider",
                            StageLedge = "ch6_stage_ledge", StageDrip = "ch6_stage_drip", StageRot = "ch6_stage_rot", StageHungry = "ch6_stage_hungry", StageBottom = "ch6_stage_bottom",
                            NyxFound = "ch6_nyx_found", LampLit = "ch6_lamp_lit";

        static bool Has(string f) => PitStory.Has(f);

        /// <summary>The stage a floor belongs to, as its flag (null for floor 0).</summary>
        public static string StageFlag(PitWorld w, int floor)
        {
            if (floor <= 0) return null;
            if (floor >= w.Bottom) return StageBottom;
            switch (w.Zone(floor))
            {
                case PitZone.Ledge: return StageLedge;
                case PitZone.Drip: return StageDrip;
                case PitZone.Rot: return StageRot;
                default: return StageHungry;
            }
        }

        /// <summary>A new Pit: he comes to on his first floor.</summary>
        public static void Arrived(PitManager pm)
        {
            if (CutsceneGallery.Active || Has(SeenArrival)) return;
            pm.StartCoroutine(ArriveWhenShown());
        }

        /// <summary>Not in the arrival's own frame: the hero isn't drawn yet while the scene settles (the cutscene would
        /// hide nothing and then restore nothing, leaving him invisible). Wait until he is, and the loading card is gone.</summary>
        static System.Collections.IEnumerator ArriveWhenShown()
        {
            for (float t = 0f; t < 4f; t += Time.unscaledDeltaTime)
            {
                var h = Hero.Current;
                bool shown = false;
                if (h != null) foreach (var r in h.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled) { shown = true; break; }
                if (shown && !UI.LoadingScreen.IsShowing && !World.GameSession.Current.IsTraveling) break;
                yield return null;
            }
            yield return null;
            if (!Has(SeenArrival) && !Cutscene.Active) PitArrivalScene.Play();
        }

        /// <summary>Every frame (no scene running): the first time something is seen, its scene.</summary>
        public static void Watch(PitManager pm)
        {
            Darkness(pm);
            var hero = Hero.Current;
            if (CutsceneGallery.Active || hero == null || !hero.IsAlive || pm.Aboard || UI.StoryScreen.IsOpen) return;
            int f = pm.HeroFloor;
            var stage = StageFlag(pm.World, f);
            if (stage != null && stage != StageLedge && !Has(stage)) { PitStageScene.Play(stage); return; }
            if (f == 0 && NyxCompanion.Current != null && !Has(PitStory.Escaped)) { PitEscapeScene.Play(); return; }
            Vector3 h = hero.transform.position;
            if (f >= pm.World.Bottom && !Has(NyxFound) && pm.Nyx != null && !Has(PitStory.NyxUp))
            {
                Vector3 d = pm.Nyx.transform.position - h; d.y = 0f;
                if (d.magnitude < 5.5f) { NyxFoundScene.Play(); return; }
            }
            if (pm.StoppedAtHero)
            {
                if (!Has(SeenPlatform)) { PitFirstPlatformScene.Play(); return; }
                if (pm.RiderOnBoard != null && !Has(SeenRider)) { PitRiderScene.Play(); return; }
            }
            if (f >= 1 && f < pm.World.Bottom && !Has(SeenDive))
            {
                var c = pm.FloorCenter(f);
                if (Mathf.Abs(h.x - c.x) < PitRoom.HoleHalfX + 0.9f && Mathf.Abs(h.z - c.z) < PitRoom.HoleHalfZ + 0.9f && Mathf.Abs(h.y - c.y) < 1f) { PitDiveScene.Play(); return; }
            }
        }

        static Light sun;
        static float sunBase = -1f;

        /// <summary>The Bottom has no lamps and no light from above: the sun and the ambient all but go.</summary>
        static void Darkness(PitManager pm)
        {
            if (sun == null) { foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; sunBase = l.intensity; break; } }
            bool deep = pm.HeroFloor >= pm.World.Bottom && !Cutscene.Active;
            if (sun != null) sun.intensity = deep ? sunBase * 0.12f : sunBase;
            RenderSettings.ambientLight = deep ? new Color(0.012f, 0.012f, 0.016f) : new Color(0.06f, 0.065f, 0.075f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sun = null; sunBase = -1f; }

        /// <summary>A stage reached: the game saved where he stands (dying loads it).</summary>
        public static void Checkpoint()
        {
            var s = World.GameSession.Current;
            if (s != null && s.SaveCheckpoint()) Core.UIMessageEvent.Show("Checkpoint — the game is saved.", new Color(0.8f, 0.78f, 0.7f));
        }

        // ------------------------------------------------------------------ Nyx's eyes

        /// <summary>Two faint points of light in her face: all you see of her in the dark.</summary>
        public static Transform Eyes(Transform who, float glow = 1f)
        {
            if (who == null) return null;
            var old = Find(who, "Nyx Eyes"); if (old != null) { SetGlow(old, glow); return old; }
            var head = Find(who, "head");
            var root = new GameObject("Nyx Eyes").transform;
            root.SetParent(head != null ? head : who, false);
            root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity;
            // where her painted eyes are: two fifths up the head model's face, a little in from its sides, on its front
            Bounds hb = new Bounds(who.position + Vector3.up * 1.45f, Vector3.one * 0.5f);
            foreach (var r in who.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name.Contains("Head")) { hb = r.bounds; break; }
            var body = who;
            Vector3 face = hb.center + body.forward * (hb.extents.magnitude * 0.55f) + Vector3.up * hb.extents.y * 0.05f;
            for (int i = 0; i < 2; i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(e.GetComponent<Collider>());
                e.name = "Eye"; e.transform.SetParent(root, false);
                e.transform.position = face + body.right * (i == 0 ? -1f : 1f) * hb.extents.x * 0.3f;
                e.transform.localScale = Vector3.one * 0.06f / Mathf.Max(0.01f, root.lossyScale.x);
                var m = new Material(Core.ShaderLibrary.Unlit) { name = "Nyx Eye" };
                e.GetComponent<Renderer>().sharedMaterial = m;
                e.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            SetGlow(root, glow);
            return root;
        }

        public static void SetGlow(Transform eyes, float glow)
        {
            if (eyes == null) return;
            foreach (var r in eyes.GetComponentsInChildren<Renderer>())
                r.sharedMaterial.SetColor("_BaseColor", Color.Lerp(new Color(0.05f, 0.04f, 0.07f), new Color(0.85f, 0.7f, 1f), Mathf.Clamp01(glow)));
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
            return null;
        }
    }
}
