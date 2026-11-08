using System;
using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.CameraSystem;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Shared machinery for in-game cutscenes (see the ashvale-cinematics skill): one session at a time with a
    /// strict enter/exit contract (input locked, HUD hidden, gameplay camera rig parked, hero hidden, lighting /
    /// music / post overrides restored on EVERY path), a letterbox + subtitle + title overlay, and camera shot
    /// helpers. Everything runs on unscaled time so slow-motion beats never stall the cutscene clock.
    /// Esc skips: the cutscene's own skip handler must reach the same final state as watching.
    /// </summary>
    public class Cutscene : MonoBehaviour
    {
        public static Cutscene Current { get; private set; }
        public static bool Active => Current != null;
        /// <summary>When the last scene ended (game time): the Pit's people hold off a moment after (backlog 60).</summary>
        public static float LastEndedAt { get; private set; } = -99f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLastEnded() => LastEndedAt = -99f;   // (Time.time starts again each play)
        /// <summary>A scene plays, or one ended less than <paramref name="grace"/> seconds ago.</summary>
        public static bool JustPlayed(float grace) => Active || Time.time < LastEndedAt + grace;

        public Camera Cam { get; private set; }
        public bool SkipRequested { get; private set; }

        // overlay
        Canvas canvas;
        RectTransform topBar, bottomBar;
        Image fade;
        Text speaker, line, titleMain, titleSub, skipHint, cardText;
        CanvasGroup subtitleGroup, titleGroup, cardGroup;
        float barTarget, bar;

        // restored state
        readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        readonly List<Behaviour> parkedBehaviours = new List<Behaviour>();
        bool prevBlocked;
        float prevFov;
        bool prevFog; Color prevAmbient; float prevAmbientIntensity; UnityEngine.Rendering.AmbientMode prevAmbientMode;
        CameraClearFlags prevClear; Color prevBackground;
        readonly List<Light> mutedLights = new List<Light>();
        readonly List<float> mutedIntensity = new List<float>();
        System.Action onSkip;
        bool ended;

        // ---------------------------------------------------------------- lifecycle

        /// <summary>Start a cutscene session. <paramref name="onSkip"/> must jump to the final state.</summary>
        public static Cutscene Begin(string name, System.Action onSkip)
        {
            if (Current != null) Current.End();
            // unlocks it in the Extras gallery — not from a throwaway game started straight from a scene in the editor
            // (test runs unlocked scenes in the player's own gallery: seen_cutscenes.json is shared with the build)
            if (!CutsceneGallery.Testing && !World.GameSession.StartedInScene) SeenCutscenes.Mark(name);
            var go = new GameObject("Cutscene " + name);
            var c = go.AddComponent<Cutscene>();
            c.onSkip = onSkip;
            c.Enter();
            Current = c;
            return c;
        }

        void Enter()
        {
            Cam = Camera.main;
            prevBlocked = GameInput.GameplayBlocked;
            GameInput.GameplayBlocked = true;

            // hide every screen-space UI canvas (HUD, toasts, region titles); ours is created after
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (cv.isRootCanvas && cv.enabled && cv.renderMode != RenderMode.WorldSpace && cv.name != "Loading Canvas") { cv.enabled = false; hiddenCanvases.Add(cv); }   // the loading card stays until the scene has settled

            if (Cam != null)
            {
                prevFov = Cam.fieldOfView; prevClear = Cam.clearFlags; prevBackground = Cam.backgroundColor;
                foreach (var b in Cam.GetComponents<Behaviour>())
                    if (b != null && b.enabled && (b is IsoCameraRig || b is OcclusionFader)) { b.enabled = false; parkedBehaviours.Add(b); }
            }

            // building name plates would float through the shots
            foreach (var b in FindObjectsByType<World.Billboard>(FindObjectsSortMode.None))
            {
                if (!b.enabled) continue;
                b.enabled = false; parkedBehaviours.Add(b);
                var br = b.GetComponent<Renderer>(); if (br != null && br.enabled) { br.enabled = false; hiddenRenderers.Add(br); }
            }

            // the playable hero is played by an actor during the scene
            var hero = Hero.Current;
            if (hero != null)
            {
                if (hero.Movement != null) hero.Movement.Stop();
                foreach (var r in hero.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            }

            prevFog = RenderSettings.fog; prevAmbient = RenderSettings.ambientLight;
            prevAmbientIntensity = RenderSettings.ambientIntensity; prevAmbientMode = RenderSettings.ambientMode;
            BuildOverlay();
            begunAt = Time.unscaledTime;
        }

        /// <summary>Run the exit contract (idempotent). Called at the natural end and after a skip.</summary>
        public void End()
        {
            if (ended) return;
            Restore();
            if (Current == this) Current = null;
            Destroy(gameObject);
        }

        /// <summary>Undo everything Enter/DarkSet changed. Runs from End and, if the scene unloads mid-scene, OnDestroy.</summary>
        void Restore()
        {
            if (ended) return;
            ended = true;
            LastEndedAt = Time.time;
            foreach (var kv in talking) EndGesture(kv.Key, kv.Value);   // a skipped line leaves no one talking
            talking.Clear();
            Time.timeScale = 1f;
            foreach (var cv in hiddenCanvases) if (cv != null) cv.enabled = true;
            foreach (var r in hiddenRenderers) if (r != null) r.enabled = true;
            RestoreLighting();
            RenderSettings.fog = prevFog; RenderSettings.ambientLight = prevAmbient;
            RenderSettings.ambientIntensity = prevAmbientIntensity; RenderSettings.ambientMode = prevAmbientMode;
            if (Cam != null)
            {
                Cam.fieldOfView = prevFov; Cam.clearFlags = prevClear; Cam.backgroundColor = prevBackground;
            }
            foreach (var b in parkedBehaviours) if (b != null) b.enabled = true;
            if (IsoCameraRig.Main != null) IsoCameraRig.Main.SnapToTarget();
            World.DayNightLighting.OverrideHour = -1f;
            World.DayNightLighting.FogOff = false;
            Desert.DesertClimate.CinematicStorm = null;
            AudioDirector.MusicOverride = null;
            AudioDirector.AmbienceOverride = null;
            if (VFX.PostFx.Instance != null) VFX.PostFx.Instance.SetCinematic(0f, 0f);
            GameInput.GameplayBlocked = prevBlocked;
        }

        void OnDestroy()
        {
            Restore();   // the exit contract runs on every path, including a scene unload mid-cutscene
            if (Current == this) Current = null;
        }

        void Update()
        {
            if (!SkipRequested && GameInput.PausePressed) { GameWindow.ConsumeEsc(); Skip(); return; }
            if (ended) return;
            // the veil opens black so a scene's first frames (actors being placed) never show; a scene that never
            // touches it (no SetVeil, no Fade) still has to be seen: it lifts by itself after those first frames
            // (2026-10-28: Kael, the final's intro, The Fall, Taken and the Pit's scenes played black under their sound)
            if (!veilTouched && fade != null && Time.unscaledTime - begunAt > 0.35f && fade.color.a > 0f)
                fade.color = new Color(fade.color.r, fade.color.g, fade.color.b, Mathf.MoveTowards(fade.color.a, 0f, Time.unscaledDeltaTime / 0.4f));
            bar = Mathf.MoveTowards(bar, barTarget, Time.unscaledDeltaTime / 0.45f);
            float h = Mathf.SmoothStep(0f, 1f, bar) * 0.12f;
            topBar.anchorMin = new Vector2(0f, 1f - h); bottomBar.anchorMax = new Vector2(1f, h);
        }

        /// <summary>Jump to the final state and end (Esc, the SKIP button, the gallery).</summary>
        public void Skip()
        {
            if (SkipRequested || ended) return;
            SkipRequested = true;
            StopAllCoroutines();
            var s = onSkip; onSkip = null;
            try { if (s != null) s(); }
            finally { End(); }
        }

        // ---------------------------------------------------------------- overlay

        void BuildOverlay()
        {
            canvas = MenuStyle.CreateCanvas("Cinematic Overlay", 950, transform);
            var root = (RectTransform)canvas.transform;
            topBar = Stretch(UIFactory.Image("Top Bar", root, Color.black).rectTransform, new Vector2(0f, 1f), Vector2.one);
            bottomBar = Stretch(UIFactory.Image("Bottom Bar", root, Color.black).rectTransform, Vector2.zero, new Vector2(1f, 0f));

            var sub = new GameObject("Subtitle", typeof(RectTransform), typeof(CanvasGroup));
            sub.transform.SetParent(root, false);
            var srt = Stretch((RectTransform)sub.transform, new Vector2(0.12f, 0.005f), new Vector2(0.88f, 0.118f));
            subtitleGroup = sub.GetComponent<CanvasGroup>(); subtitleGroup.alpha = 0f;
            speaker = MenuStyle.Label("Speaker", srt, "", MenuStyle.Display, 15, MenuStyle.Gold, TextAnchor.UpperCenter);
            Stretch(speaker.rectTransform, new Vector2(0f, 0.62f), Vector2.one);
            line = MenuStyle.Label("Line", srt, "", MenuStyle.BodyItalic, 22, MenuStyle.TextBright, TextAnchor.UpperCenter);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(line.rectTransform, Vector2.zero, new Vector2(1f, 0.64f));

            var tg = new GameObject("Title", typeof(RectTransform), typeof(CanvasGroup));
            tg.transform.SetParent(root, false);
            var trt = Stretch((RectTransform)tg.transform, new Vector2(0f, 0.35f), new Vector2(1f, 0.65f));
            titleGroup = tg.GetComponent<CanvasGroup>(); titleGroup.alpha = 0f;
            titleMain = MenuStyle.Label("Main", trt, "", MenuStyle.Display, 64, MenuStyle.Gold, TextAnchor.MiddleCenter, true);
            titleMain.fontStyle = FontStyle.Bold;
            Stretch(titleMain.rectTransform, new Vector2(0f, 0.38f), Vector2.one);
            titleSub = MenuStyle.Label("Sub", trt, "", MenuStyle.BodyItalic, 26, MenuStyle.TextSoft, TextAnchor.UpperCenter, true);
            Stretch(titleSub.rectTransform, Vector2.zero, new Vector2(1f, 0.4f));

            // a story card: one line of narration over the picture, low in the frame (the prologue's cards, 2026-11-02)
            var cg = new GameObject("Card", typeof(RectTransform), typeof(CanvasGroup));
            cg.transform.SetParent(root, false);
            var crt = Stretch((RectTransform)cg.transform, new Vector2(0.1f, 0.14f), new Vector2(0.9f, 0.3f));
            cardGroup = cg.GetComponent<CanvasGroup>(); cardGroup.alpha = 0f;
            cardText = MenuStyle.Label("Text", crt, "", MenuStyle.Display, 34, MenuStyle.TextBright, TextAnchor.MiddleCenter, true);
            cardText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Stretch(cardText.rectTransform, Vector2.zero, Vector2.one);

            fade = UIFactory.Image("Fade", root, new Color(0f, 0f, 0f, 1f));
            Stretch(fade.rectTransform, Vector2.zero, Vector2.one);
            fade.raycastTarget = false;

            // a clickable SKIP button (Esc works too); sits on the top letterbox bar
            var btn = UIFactory.Image("Skip Button", root, new Color(0.035f, 0.039f, 0.07f, 0.75f), true);
            Stretch(btn.rectTransform, new Vector2(0.885f, 0.935f), new Vector2(0.985f, 0.985f));
            var edge = UIFactory.Image("Edge", btn.transform, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.5f));
            Stretch(edge.rectTransform, Vector2.zero, Vector2.one); edge.raycastTarget = false;
            var inner = UIFactory.Image("Inner", edge.transform, new Color(0.035f, 0.039f, 0.07f, 0.92f));
            Stretch(inner.rectTransform, Vector2.zero, Vector2.one); inner.rectTransform.offsetMin = new Vector2(1f, 1f); inner.rectTransform.offsetMax = new Vector2(-1f, -1f); inner.raycastTarget = false;
            skipHint = MenuStyle.Label("Skip", btn.transform, "SKIP  ▸", MenuStyle.Display, 13, MenuStyle.Gold, TextAnchor.MiddleCenter);
            Stretch(skipHint.rectTransform, Vector2.zero, Vector2.one); skipHint.raycastTarget = false;
            var b = btn.gameObject.AddComponent<Button>();
            var cols = b.colors; cols.highlightedColor = new Color(1.5f, 1.4f, 1.2f); cols.pressedColor = new Color(0.7f, 0.7f, 0.7f); b.colors = cols;
            b.onClick.AddListener(Skip);
            var hint = MenuStyle.Label("Esc", root, "or ESC", MenuStyle.Body, 11, new Color(1f, 1f, 1f, 0.3f), TextAnchor.UpperCenter);
            Stretch(hint.rectTransform, new Vector2(0.885f, 0.905f), new Vector2(0.985f, 0.935f)); hint.raycastTarget = false;
            bar = barTarget = 1f;
            Update();
        }

        static RectTransform Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        public void Letterbox(bool on) => barTarget = on ? 1f : 0f;

        /// <summary>Set the full-screen veil at once (a cutscene that must open on black or white, no game frame showing).</summary>
        public void SetVeil(Color color, float alpha) { veilTouched = true; if (fade != null) fade.color = new Color(color.r, color.g, color.b, alpha); }

        /// <summary>The scene has taken charge of the veil (else it lifts by itself: see Update).</summary>
        bool veilTouched;
        float begunAt;

        /// <summary>Fade the full-screen veil to <paramref name="alpha"/> in <paramref name="seconds"/> (colour stays).</summary>
        public IEnumerator Fade(Color color, float alpha, float seconds)
        {
            veilTouched = true;
            Color from = fade.color; Color to = new Color(color.r, color.g, color.b, alpha);
            if (from.a < 0.01f) from = new Color(color.r, color.g, color.b, 0f);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                fade.color = Color.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            fade.color = to;
        }

        /// <summary>Typed subtitle with voice babble; holds, then fades. Total time ≈ typing + hold.</summary>
        /// <summary>Set by a scene that moves its own people: speakers are not turned by <see cref="Say"/> while this is on.</summary>
        public bool SpeakersKeepFacing { get; set; }

        /// <summary>The rule: whoever speaks turns to the hero — no one delivers a line to a wall. The speaker is looked up
        /// by name among the scene's actors and the live NPCs; the hero is the scene's hero actor when there is one, else
        /// the real one. The hero himself isn't turned.</summary>
        void FaceTheHero(string who)
        {
            if (SpeakersKeepFacing || string.IsNullOrEmpty(who) || who == HeroActorName) return;
            Transform speaker = null, heroT = null;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.GetComponent<Player.CharacterAnimator>() == null && t.GetComponent<Npc.NpcBrain>() == null) continue;   // people only
                if (speaker == null && t.name == who) speaker = t;
                else if (heroT == null && !string.IsNullOrEmpty(HeroActorName) && t.name == HeroActorName && t.GetComponent<Player.Hero>() == null) heroT = t;
            }
            if (speaker == null) return;
            if (heroT == null && Player.Hero.Current != null) heroT = Player.Hero.Current.transform;
            if (heroT == null) return;
            facing[speaker] = heroT;   // and he keeps facing him for the rest of the scene (a live NpcBrain would turn back to its spot)
            FaceNow(speaker, heroT);
        }

        /// <summary>Lets a speaker turned toward the hero look elsewhere again (to the work in his hands, say).</summary>
        public void StopFacing(Transform who) { if (who != null) facing.Remove(who); }

        /// <summary>Speakers turned toward the hero stay turned: re-applied after everything else has moved them.</summary>
        readonly System.Collections.Generic.Dictionary<Transform, Transform> facing = new System.Collections.Generic.Dictionary<Transform, Transform>();

        static void FaceNow(Transform who, Transform at)
        {
            Vector3 d = at.position - who.position; d.y = 0f;
            if (d.sqrMagnitude > 0.05f) who.rotation = Quaternion.LookRotation(d);
        }

        void LateUpdate()
        {
            if (ended || facing.Count == 0) return;
            foreach (var kv in facing) if (kv.Key != null && kv.Value != null) FaceNow(kv.Key, kv.Value);
        }

        /// <summary>The name the scene gave the hero's actor (StoryScene sets it), so a speaker can find him.</summary>
        public static string HeroActorName { get; set; }

        /// <summary>The person speaking a line: an actor or a live NPC by name, the scene's hero actor, or the hero.</summary>
        static Transform FindSpeaker(string who)
        {
            if (string.IsNullOrEmpty(who)) return null;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == who && (t.GetComponent<Player.CharacterAnimator>() != null || t.GetComponent<Npc.NpcBrain>() != null)) return t;
            return who == HeroActorName && Player.Hero.Current != null ? Player.Hero.Current.transform : null;
        }

        public IEnumerator Say(string who, string text, float voicePitch, float hold = 1.6f)
        {
            FaceTheHero(who);
            var mouth = FindSpeaker(who);
            string gesture = TalkGesture(mouth, text, out var talker);
            speaker.text = string.IsNullOrEmpty(who) ? "" : MenuStyle.Spaced(who.ToUpperInvariant());
            line.text = "";
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) { subtitleGroup.alpha = t / 0.25f; yield return null; }
            subtitleGroup.alpha = 1f;
            float cps = 34f; int shown = 0, since = 0; float acc = 0f;
            int accent = VoiceAccent.ForSpeaker(who); int per = VoiceAccent.Of(accent).lettersPerSyllable + 1;
            while (shown < text.Length)
            {
                acc += Time.unscaledDeltaTime * cps;
                while (acc >= 1f && shown < text.Length)
                {
                    acc -= 1f;
                    char ch = text[shown++];
                    if (char.IsLetter(ch) && voicePitch > 0f && ++since >= per)
                    {
                        since = 0;
                        AudioDirector.PlayVoice(accent, ch, 0.66f, voicePitch * UnityEngine.Random.Range(0.94f, 1.06f));
                        Player.TalkingMouth.Syllable(mouth, ch);
                    }
                }
                line.text = text.Substring(0, shown);
                yield return null;
            }
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            EndGesture(talker, gesture);
            if (talker != null) talking.Remove(talker);
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { subtitleGroup.alpha = 1f - t / 0.3f; yield return null; }
            subtitleGroup.alpha = 0f;
        }

        /// <summary>A speaker standing in plain idle talks with the hands while the line runs (the cutscene moves,
        /// 2026-11-06): Argue for a line that ends in "!", Talk otherwise. Anyone sitting, lying, walking or in a scripted
        /// move is left as they are. Returns the move started, or null.</summary>
        string TalkGesture(Transform mouth, string text, out Animator talker)
        {
            talker = mouth != null ? mouth.GetComponentInChildren<Animator>() : null;
            if (!Player.AnimCue.Idle(talker)) return null;
            string move = text != null && text.TrimEnd().EndsWith("!") ? Player.CutsceneMoves.Argue : Player.CutsceneMoves.Talk;
            if (!talker.HasState(0, Animator.StringToHash(move))) return null;
            talker.SetTrigger(move);
            talking[talker] = move;
            return move;
        }

        readonly System.Collections.Generic.Dictionary<Animator, string> talking = new System.Collections.Generic.Dictionary<Animator, string>();

        /// <summary>Back to standing when the line is done (only if the talking move is still what plays).</summary>
        static void EndGesture(Animator talker, string move)
        {
            if (talker == null || move == null) return;
            talker.ResetTrigger(move);
            if (talker.GetCurrentAnimatorStateInfo(0).IsName(move) || talker.GetNextAnimatorStateInfo(0).IsName(move)) talker.SetTrigger("Stand");
        }


        /// <summary>Stable per-character voice pitch (same formula as the dialogue window).</summary>
        /// <summary>Voices set by ear instead of by the id's hash (the user, 2026-10-28: the captain sounded too low).</summary>
        static readonly System.Collections.Generic.Dictionary<string, float> PitchByEar = new System.Collections.Generic.Dictionary<string, float>
        {
            { "npc_crew_captain", 1.1f },
        };

        public static float VoicePitch(string id)
        {
            if (string.IsNullOrEmpty(id)) return 1f;
            if (PitchByEar.TryGetValue(id, out var byEar)) return byEar;
            int h = Dungeon.StableHash.Fnv1a(id);
            return 0.75f + ((h & 0x7fffffff) % 1000) / 1000f * 0.7f;
        }

        public IEnumerator Title(string main, string sub, float hold)
        {
            titleMain.text = MenuStyle.Spaced(main); titleSub.text = sub;
            for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) { titleGroup.alpha = Mathf.SmoothStep(0f, 1f, t / 1.2f); yield return null; }
            titleGroup.alpha = 1f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { titleGroup.alpha = 1f - t; yield return null; }
            titleGroup.alpha = 0f;
        }

        /// <summary>A line of narration on the picture: it fades in over 0.8 s, stays <paramref name="hold"/> seconds and
        /// fades out over 0.8 s (start it with StartCoroutine to run it over the shots).</summary>
        public IEnumerator Card(string text, float hold)
        {
            cardText.text = text;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime) { cardGroup.alpha = Mathf.SmoothStep(0f, 1f, t / 0.8f); yield return null; }
            cardGroup.alpha = 1f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime) { cardGroup.alpha = 1f - t / 0.8f; yield return null; }
            cardGroup.alpha = 0f;
        }

        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        // ---------------------------------------------------------------- camera

        /// <summary>
        /// Move the camera from one pose to another over <paramref name="seconds"/> (ease in-out). Positions and
        /// look targets are re-evaluated every frame so shots can follow moving actors. Optional handheld sway.
        /// </summary>
        public IEnumerator Shot(Func<Vector3> posFrom, Func<Vector3> posTo, Func<Vector3> lookFrom, Func<Vector3> lookTo,
                                float fovFrom, float fovTo, float seconds, float sway = 0.03f)
        {
            if (Cam == null) yield break;
            float seed = UnityEngine.Random.value * 100f;
            for (float t = 0f; t <= seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                Pose(Vector3.Lerp(posFrom(), posTo(), k), Vector3.Lerp(lookFrom(), lookTo(), k), Mathf.Lerp(fovFrom, fovTo, k), sway, seed, t);
                yield return null;
            }
            Pose(posTo(), lookTo(), fovTo, sway, seed, seconds);
        }

        /// <summary>Orbit around a pivot from one angle to another (degrees, world yaw) at a radius and height.</summary>
        public IEnumerator Orbit(Func<Vector3> pivot, float yawFrom, float yawTo, float radiusFrom, float radiusTo,
                                 float heightFrom, float heightTo, Vector3 lookOffset, float fovFrom, float fovTo, float seconds)
        {
            if (Cam == null) yield break;
            float seed = UnityEngine.Random.value * 100f;
            for (float t = 0f; t <= seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                float yaw = Mathf.Lerp(yawFrom, yawTo, k) * Mathf.Deg2Rad;
                float r = Mathf.Lerp(radiusFrom, radiusTo, k), h = Mathf.Lerp(heightFrom, heightTo, k);
                Vector3 p = pivot();
                Pose(p + new Vector3(Mathf.Sin(yaw) * r, h, Mathf.Cos(yaw) * r), p + lookOffset, Mathf.Lerp(fovFrom, fovTo, k), 0.02f, seed, t);
                yield return null;
            }
        }

        float shake;
        /// <summary>Add a short camera shake (decays by itself).</summary>
        public void Shake(float amount) => shake = Mathf.Clamp01(shake + amount);

        void Pose(Vector3 pos, Vector3 look, float fov, float sway, float seed, float t)
        {
            shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 1.4f);
            // linear, and the camera rocks as well as jolts: a quarter-strength tremor now reads on screen (2026-10-28)
            float s = shake;
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(seed, t * 0.35f) - 0.5f, Mathf.PerlinNoise(seed + 3f, t * 0.3f) - 0.5f, 0f) * sway * 2f
                           + new Vector3(Mathf.PerlinNoise(seed, t * 22f) - 0.5f, Mathf.PerlinNoise(seed + 7f, t * 22f) - 0.5f, Mathf.PerlinNoise(seed + 9f, t * 22f) - 0.5f) * s * 0.7f;
            Vector3 rock = new Vector3(Mathf.PerlinNoise(seed + 11f, t * 18f) - 0.5f, Mathf.PerlinNoise(seed + 13f, t * 18f) - 0.5f, Mathf.PerlinNoise(seed + 17f, t * 18f) - 0.5f) * s * 5f;
            Cam.transform.position = pos + jitter;
            Cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up) * Quaternion.Euler(rock);
            Cam.fieldOfView = fov;
        }

        // ---------------------------------------------------------------- lighting

        /// <summary>Dark set lighting (for staged "memory" sets far from the world): no fog, no sun, black sky.</summary>
        public void DarkSet(bool on)
        {
            if (on)
            {
                RenderSettings.fog = false;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.035f, 0.04f, 0.05f);
                if (Cam != null) { Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Color.black; }
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional && l.enabled && !mutedLights.Contains(l)) { mutedLights.Add(l); mutedIntensity.Add(l.intensity); l.enabled = false; }
                var dn = FindFirstObjectByType<World.DayNightLighting>();
                if (dn != null && dn.enabled) { dn.enabled = false; parkedBehaviours.Add(dn); }
            }
            else
            {
                RestoreLighting();
                RenderSettings.fog = prevFog; RenderSettings.ambientLight = prevAmbient;
                RenderSettings.ambientIntensity = prevAmbientIntensity; RenderSettings.ambientMode = prevAmbientMode;
                if (Cam != null) { Cam.clearFlags = prevClear; Cam.backgroundColor = prevBackground; }
                for (int i = parkedBehaviours.Count - 1; i >= 0; i--)
                    if (parkedBehaviours[i] is World.DayNightLighting) { parkedBehaviours[i].enabled = true; parkedBehaviours.RemoveAt(i); }
            }
        }

        void RestoreLighting()
        {
            for (int i = 0; i < mutedLights.Count; i++) if (mutedLights[i] != null) { mutedLights[i].enabled = true; mutedLights[i].intensity = mutedIntensity[i]; }
            mutedLights.Clear(); mutedIntensity.Clear();
        }
    }
}
