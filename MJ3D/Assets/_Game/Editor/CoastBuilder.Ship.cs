using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Dialogue;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter III's ship: the <see cref="RescueShip"/> controller in the scene (with the model from
    /// Assets/Models/RescueShip, made in Blender) and her crew of ten, each with a few words to say.
    /// </summary>
    public static partial class CoastBuilder
    {
        const string ShipModelPath = "Assets/Models/RescueShip/RescueShip.fbx";
        internal const string GhostModelPath = "Assets/Models/GhostShip/GhostShip.fbx";

        static void BuildRescueShip(Transform mgr)
        {
            var go = new GameObject("Rescue Ship");
            go.transform.SetParent(mgr, false);
            var rs = go.AddComponent<RescueShip>();
            rs.shipModel = AssetDatabase.LoadAssetAtPath<GameObject>(ShipModelPath);
            if (rs.shipModel == null) Debug.LogWarning("[Coast] no ship model at " + ShipModelPath);
            rs.ghostModel = AssetDatabase.LoadAssetAtPath<GameObject>(GhostModelPath);
            rs.crew = BuildCrew();
        }

        static NpcDefinition[] BuildCrew()
        {
            DialogueGraph Graph(string id, DialogueNode[] nodes)
            {
                string p = DlgFolder + "/" + id + ".asset";
                var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(p);
                if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, p); }
                g.id = id; g.nodes = nodes;
                EditorUtility.SetDirty(g);
                return g;
            }
            DialogueChoice C(string text, string next, params DialogueEffect[] fx) => new DialogueChoice { text = text, next = next, effects = fx };
            DialogueEffect Set(string flag) => new DialogueEffect { kind = EffectKind.SetFlag, key = flag, value = 1 };
            DialogueCondition[] Not(string flag) => new[] { new DialogueCondition { kind = ConditionKind.FlagNotSet, key = flag } };

            var bye = C("Goodbye.", "");
            var captain = Graph("dlg_crew_captain", new[]
            {
                new DialogueNode { id = "first", entry = true, entryConditions = Not(Chapter3Story.MetCaptain), onEnter = new[] { Set(Chapter3Story.MetCaptain) },
                    line = "Maren Holt, master of the Kittiwake. We were three days out of Port Vell when we saw your light — the first light on this coast in a year. I didn't believe it.",
                    choices = new[] { C("What did you hear in Port Vell?", "heard"), C("Can you take me with you?", "take"), C("How long is the crossing?", "crossing"), C("The keeper won't come.", "keeper"), bye } },
                new DialogueNode { id = "again", entry = true,
                    line = "Still ashore? We sail before dark. I'll not keep my people in this place one minute after sundown.",
                    choices = new[] { C("What did you hear in Port Vell?", "heard"), C("Can you take me with you?", "take"), C("How long is the crossing?", "crossing"), C("The keeper won't come.", "keeper"), bye } },
                new DialogueNode { id = "crossing",
                    line = "Five days of open sea to Port Vell, if the wind holds and the sea behaves. Five days, five nights. Bring a strong stomach — and pray none of those nights is a full moon.",
                    choices = new[] { C("Can you take me with you?", "take"), bye } },
                new DialogueNode { id = "heard",
                    line = "That the coast had gone quiet. That ships which put in here never came out again. A fisherman swore he'd watched a whole village walk down into the sea, singing. We'd never have come in — if not for the light.",
                    choices = new[] { C("Can you take me with you?", "take"), bye } },
                new DialogueNode { id = "take",
                    line = "You've a berth if you're aboard by dusk — five days to Port Vell, and you'll earn your keep. My people come back from the town in the late afternoon; I'll wait at the foot of the gangway for you — last of all. Don't make me wait into the dark.",
                    choices = new[] { C("I'll be there.", "") } },
                new DialogueNode { id = "keeper",
                    line = "Some men belong to their light. Leave him be — and thank him for me. Without that lamp we'd have run onto the Teeth and never known this place was here.",
                    choices = new[] { bye } },
            });
            var mate = Graph("dlg_crew_mate", new[]
            {
                new DialogueNode { id = "first", entry = true,
                    line = "Edda Strand, first mate. The captain says we're taking you aboard. Five days to Port Vell — so: don't touch the charts, don't whistle on deck, and don't go near the rail after dark.",
                    choices = new[] { C("What are you all looking for out here?", "look"), bye } },
                new DialogueNode { id = "look",
                    line = "Answers. Where a whole town goes in one night. Tables set, boots by the doors... and not a body anywhere. I don't like a sea that keeps its dead.",
                    choices = new[] { bye } },
            });
            var sailorA = Graph("dlg_crew_sailor_a", new[]
            {
                new DialogueNode { id = "first", entry = true,
                    line = "Whole town and not a soul. Doors open, bread on the tables gone to stone... Gives me the shivers. Five days of open sea back to Port Vell — never thought I'd be glad of it.",
                    choices = new[] { bye } },
            });
            var sailorB = Graph("dlg_crew_sailor_b", new[]
            {
                new DialogueNode { id = "first", entry = true,
                    line = "Don't go near the water's edge, friend. Something's been watching us from under the quay all day. I saw eyes. I'm not mad.",
                    choices = new[] { bye } },
            });
            var cook = Graph("dlg_crew_cook", new[]
            {
                new DialogueNode { id = "first", entry = true,
                    line = "Old Pim, ship's cook. Hungry? There's stew in the galley — salt pork, mind, and enough of it for five days out to Port Vell. Not a fish from these waters goes in my pot, not for any money.",
                    choices = new[] { bye } },
            });

            var list = new List<NpcDefinition>();
            NpcDefinition Crew(string id, string name, string title, Color cloth, float h, DialogueGraph dlg, string who)
            {
                string path = NpcFolder + "/" + id + ".asset";
                var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
                if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
                n.id = id; n.displayName = name; n.title = title; n.personality = who;
                n.bodyColor = cloth; n.height = h; n.dialogue = dlg; n.runsService = "";
                n.schedule = new[] { new ScheduleEntry { startHour = 0f, spot = "", activity = "aboard the Kittiwake" } };
                n.appearsWithFlag = ""; n.goneWithFlag = "";
                EditorUtility.SetDirty(n);
                list.Add(n); return n;
            }
            Crew("npc_crew_captain", "Captain Maren Holt", "master of the Kittiwake", new Color(0.15f, 0.2f, 0.42f), 1.0f, captain, "Steady, blunt, brave; came in only because of the light.");
            Crew("npc_crew_mate", "Edda Strand", "first mate", new Color(0.2f, 0.32f, 0.22f), 0.98f, mate, "Sharp, superstitious about the sea, protective of the crew.");
            Crew("npc_crew_bosun", "Bosun Kell", "bosun", new Color(0.4f, 0.28f, 0.16f), 1.06f, sailorA, "Big, quiet, unsettled by the empty town.");
            Crew("npc_crew_jory", "Jory", "sailor", new Color(0.55f, 0.16f, 0.12f), 0.97f, sailorB, "Young, jumpy, sure something watches from the water.");
            Crew("npc_crew_tamsin", "Tamsin", "sailor", new Color(0.16f, 0.42f, 0.42f), 0.96f, sailorA, "Curious; pokes into every house.");
            Crew("npc_crew_wick", "Wick", "sailor", new Color(0.42f, 0.42f, 0.44f), 0.99f, sailorB, "Old salt, says little.");
            Crew("npc_crew_hal", "Hal", "sailor", new Color(0.62f, 0.5f, 0.2f), 1.02f, sailorA, "Cheerful until the sun starts to go down.");
            Crew("npc_crew_bram", "Bram", "sailor", new Color(0.4f, 0.12f, 0.18f), 1.0f, sailorB, "Superstitious, keeps a charm in his fist.");
            Crew("npc_crew_pim", "Old Pim", "ship's cook", new Color(0.8f, 0.78f, 0.7f), 0.94f, cook, "Won't cook local fish.");
            Crew("npc_crew_nell", "Nell", "ship's girl", new Color(0.25f, 0.35f, 0.65f), 0.86f, sailorB, "Young, brave, wants to see everything.");
            AssetDatabase.SaveAssets();
            return list.ToArray();
        }
    }
}
