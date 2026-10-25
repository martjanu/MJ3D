using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Ghost;
using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Builds Chapter IV's start: the GhostShip scene (the galleon adrift in the fog, grey dusk-like days and pitch-black
    /// nights), the survivor as a Chapter IV NPC for each sailor who might have come across (npc_c4_*, with his talk:
    /// the day's catch, a spare rod), and the test scenes (Scenes/Tests/Chapter4Test_*.unity).
    /// </summary>
    public static class Chapter4Builder
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter4 Galleon/GhostShip.unity";
        const string TestDir = "Assets/_Game/Scenes/Tests";
        const string NpcDir = "Assets/_Game/Data/Npcs", DlgDir = "Assets/_Game/Data/Dialogues";
        static readonly string[] Sailors = { "mate", "bosun", "jory", "tamsin", "wick", "hal", "bram", "pim", "nell" };

        [MenuItem("Ashvale/Build Chapter IV (ghost ship scene + tests)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Chapter4] stop play mode first"); return; }
            var buddies = BuildData();
            BuildScene(buddies);
            BuildTests();
            AssetDatabase.SaveAssets();
        }

        static DialogueEffect Custom(string id) => new DialogueEffect { kind = EffectKind.Custom, key = id, value = 0 };
        static DialogueChoice C(string text, string next, params DialogueEffect[] fx) => new DialogueChoice { text = text, next = next, effects = fx };
        static DialogueChoice CIf(DialogueCondition[] when, string text, string next, params DialogueEffect[] fx) => new DialogueChoice { text = text, next = next, effects = fx, conditions = when };
        static DialogueCondition Is(string f) => new DialogueCondition { kind = ConditionKind.FlagSet, key = f };
        static DialogueCondition Not(string f) => new DialogueCondition { kind = ConditionKind.FlagNotSet, key = f };

        public static NpcDefinition[] BuildData()
        {
            string gp = DlgDir + "/dlg_c4_buddy.asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(gp);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, gp); }
            g.id = "dlg_c4_buddy";
            var bye = C("Back to it.", "");
            DialogueCondition[] Flag(string f) => new[] { new DialogueCondition { kind = ConditionKind.FlagSet, key = f } };
            g.nodes = new[]
            {
                // dead: the bosun's whistle can still be taken from his body (once Ezra has asked for it)
                new DialogueNode { id = "dead", entry = true, entryConditions = Flag(BuddyLife.DeadFlag),
                    line = "He lies where he fell by the rail, cold and still. A little brass bosun's whistle hangs on a cord round his neck.",
                    choices = new[] { CIf(new[] { Is(Seals.HallSeenFlag), Not(Seals.WhistleTakenFlag) }, "Take the whistle. (\"I'm sorry.\")", "", Custom("c4_whistle")), C("Leave him be.", "") } },
                new DialogueNode { id = "fed", entry = true, entryConditions = Flag(BuddyLife.FedFlag),
                    line = "...He's chewing, slowly, eyes half-closed. A little colour is coming back into his face. Give him an hour.",
                    choices = new[] { C("I'll let him rest.", "") } },
                new DialogueNode { id = "down", entry = true, entryConditions = Flag(BuddyLife.DownFlag),
                    line = "He's lying on the deck by the rail, grey-faced, barely breathing. The rod has slipped from his hand. He hasn't eaten — he needs food, now.",
                    choices = new[] { C("Feed him...", "", new DialogueEffect { kind = EffectKind.OpenService, key = BuddyLife.FeedService, value = 0 }), C("Not now.", "") } },
                // he came over to you himself once you'd seen the Chained Hall: he has something of the crew's
                new DialogueNode { id = "whistle", entry = true, entryConditions = Flag(Seals.WhistleOfferFlag),
                    line = "You've been down there. Down the black stairs — I can see it on you. Listen... whatever's below wants something of this ship's crew, doesn't it? I might have a thing. Found it on the deck the day we came aboard.",
                    choices = new[]
                    {
                        CIf(new[] { Not(Seals.WhistleTakenFlag) }, "Show me.", "", Custom("c4_whistle")),
                        C("Not now.", ""),
                    } },
                // he came over to you himself: hungry, and nothing left to eat
                new DialogueNode { id = "asks", entry = true, entryConditions = Flag(BuddyLife.AsksFlag),
                    line = "There you are. Listen... I've had nothing since yesterday, and they're not biting — not a nibble. My belly's chewing on my backbone. Could you spare me something to eat? Enough to fill me up, if you can. I'm no use to anyone like this.",
                    choices = new[]
                    {
                        C("Here — take what you need.", "", new DialogueEffect { kind = EffectKind.OpenService, key = UI.BuddyTradeWindow.ServiceId, value = 0 }),
                        C("I've nothing to spare right now.", "asksno"),
                    } },
                new DialogueNode { id = "asksno",
                    line = "...Right. Right. I'll keep trying. If you find anything, you know where I'll be.",
                    choices = new[] { C("I'll bring something.", "") } },
                new DialogueNode { id = "hello", entry = true,
                    line = "Fog, fog and more fog. The fish don't seem to mind it. I cook my own on that roaster of yours and keep a couple by — a man can't fish on an empty belly. Whatever I've got, help yourself.",
                    choices = new[]
                    {
                        CIf(new[] { Is(Seals.HallSeenFlag), Not(Seals.WhistleTakenFlag) }, "Do you have anything that belonged to this ship's crew?", "", Custom("c4_whistle")),
                        C("What have you got on you?", "", new DialogueEffect { kind = EffectKind.OpenService, key = UI.BuddyTradeWindow.ServiceId, value = 0 }),
                        CIf(new[] { Not(HolyBomb.HintFlag) }, "Can you make anything?", "", new DialogueEffect { kind = EffectKind.OpenService, key = UI.BuddyCraftWindow.ServiceId, value = 0 }),
                        CIf(new[] { Is(HolyBomb.HintFlag) }, "Can you make anything? Holy bombs, say?", "", new DialogueEffect { kind = EffectKind.SetFlag, key = HolyBomb.AskedFlag, value = 1 }, new DialogueEffect { kind = EffectKind.OpenService, key = UI.BuddyCraftWindow.ServiceId, value = 0 }),
                        C("There's something else...", "more"),
                    } },
                new DialogueNode { id = "more",
                    line = "Go on, then.",
                    choices = new[]
                    {
                        C("A few questions.", "ask"),
                        C("Never mind.", ""),
                    } },
                new DialogueNode { id = "ask",
                    line = "Ask away. Not like either of us is going anywhere.",
                    choices = new[]
                    {
                        C("Can I borrow a rod?", "", Custom("c4_rod")),
                        C("Where is she taking us?", "where"),
                        C("What's down those black stairs?", "below"),
                    } },
                new DialogueNode { id = "where",
                    line = "Nowhere on Captain Holt's chart, that's for sure. No sun to steer by, no stars at night, no wind in those rags — and she sails on anyway. She knows where she's going. I'd rather not.",
                    choices = new[] { bye } },
                new DialogueNode { id = "below",
                    line = "Up on the poop, at her stern? I looked down once. Once. The cold comes up out of it like breath, and the fog with it. Leave it be. For now.",
                    choices = new[] { bye } },
            };
            EditorUtility.SetDirty(g);

            var list = new List<NpcDefinition>();
            foreach (var who in Sailors)
            {
                var src = AssetDatabase.LoadAssetAtPath<NpcDefinition>(NpcDir + "/npc_voy_" + who + ".asset");
                string path = NpcDir + "/npc_c4_" + who + ".asset";
                var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
                if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
                if (src != null) { n.displayName = src.displayName; n.personality = src.personality; n.bodyColor = src.bodyColor; n.height = src.height; }
                n.id = "npc_c4_" + who;
                n.title = "Survivor of the Kittiwake";
                n.dialogue = g; n.runsService = "";
                n.schedule = new[] { new ScheduleEntry { startHour = 0f, spot = "", activity = "fishing" } };
                n.appearsWithFlag = ""; n.goneWithFlag = "";
                EditorUtility.SetDirty(n);
                list.Add(n);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter4] data: " + list.Count + " survivors, dialogue " + g.id);
            return list.ToArray();
        }

        public static void BuildScene(NpcDefinition[] buddies)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 0.6f; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(14f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.28f, 0.28f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = -30f;
            dso.FindProperty("pitchBlackNights").boolValue = true;
            // the day never gets brighter than a dusk: a low, weak, rust-coloured light through the fog
            dso.FindProperty("dayIntensity").floatValue = 0.62f;
            dso.FindProperty("noonColor").colorValue = new Color(0.95f, 0.66f, 0.48f);
            dso.FindProperty("lowSunColor").colorValue = new Color(0.85f, 0.45f, 0.32f);
            dso.FindProperty("moonColor").colorValue = new Color(0.3f, 0.35f, 0.45f);
            dso.FindProperty("moonIntensity").floatValue = 0f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.34f, 0.31f, 0.31f);
            dso.FindProperty("ambientNight").colorValue = new Color(0f, 0f, 0f);
            dso.FindProperty("skyDay").colorValue = new Color(0.46f, 0.42f, 0.41f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.42f, 0.32f, 0.3f);
            dso.FindProperty("skyNight").colorValue = new Color(0f, 0f, 0f);
            var maxEl = dso.FindProperty("maxElevation"); if (maxEl != null) maxEl.floatValue = 22f;
            dso.FindProperty("fogStart").floatValue = 10f;
            dso.FindProperty("fogEnd").floatValue = 32f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.position = new Vector3(0f, Coast.SaltreachMap.SeaLevel, 0f);
            sea.transform.localScale = new Vector3(40f, 1f, 40f);
            sea.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Coast/Sea.mat");
            sea.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ss = sea.AddComponent<SeaSurface>(); ss.metresPerQuad = 4f;

            var mgr = new GameObject("Ghost Ship Manager");
            var gm = mgr.AddComponent<GhostShipManager>();
            gm.ghostModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/GhostShip/GhostShip.fbx");
            gm.buddies = buddies;
            var content = AssetDatabase.LoadAssetAtPath<AI.Chapter4Content>("Assets/_Game/Art/Resources/Chapter4Content.asset");
            if (content != null) { content.buddies = buddies; EditorUtility.SetDirty(content); }   // Vellmark's harbour scene finds the buddy here

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Chapter4] scene built: " + ScenePath);
        }

        public static void BuildTests()
        {
            Test("Chapter4Test_Intro", false, 9f);
            Test("Chapter4Test_Camp", true, 10f);
            Test("Chapter4Test_Night", true, 23f);
        }

        static void Test(string name, bool camp, float hour)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter IV Test Starter");
            var st = go.AddComponent<Chapter4TestStarter>(); st.campUp = camp; st.hour = hour;
            var camGo = new GameObject("Placeholder Camera");
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            EditorSceneManager.SaveScene(scene, TestDir + "/" + name + ".unity");
        }
    }
}
