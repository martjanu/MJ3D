using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.City;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.Stats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter V, Act 3 — Ruler's Day (<see cref="RulersDay"/>): the main quest, the tournament opponents' duel bodies
    /// (Sir Otto Grell, Old Mordecai Venn, Rennick Hale; Kael's is Act 2's), the semi-final's three prize weapons, the
    /// herald at the arena gate who sends you to each bout, and the three fighters you can meet around the city
    /// once the festival is announced (Otto in the Garrison yard, Mordecai at the Lantern Gardens dock, Rennick at his
    /// father's statue on Lantern Way). Safe to run twice; run after <see cref="VellmarkAct2B"/>. Until their Blender
    /// models are approved the people use the city's KayKit looks.
    /// </summary>
    public static class VellmarkAct3
    {
        const string EnemyDir = "Assets/_Game/Data/Enemies", ItemDir = "Assets/_Game/Data/Items", QuestDir = "Assets/_Game/Data/Quests";
        const string Visuals = "Assets/_Game/Prefabs/Resources/Visuals/V5_";

        [MenuItem("Ashvale/Chapter 5/Add Act 3 (Ruler's Day) to the open Vellmark")]
        static void ApplyToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var root = GameObject.Find("Vellmark");
            var spawner = Object.FindFirstObjectByType<NpcSpawner>();
            var vm = Object.FindFirstObjectByType<VellmarkManager>();
            if (root == null || spawner == null || vm == null) { Debug.LogError("[Vellmark] Open the Vellmark scene first."); return; }
            Apply(root.transform, spawner, vm);
            VellmarkBuilder.SnapSpotsToNavMesh();
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
        }

        public static void Apply(Transform root, NpcSpawner spawner, VellmarkManager vm)
        {
            WireDuelists(vm);
            BuildPrizes();
            VellmarkAct2.RegisterQuest(BuildQuest());
            var spots = root.Find("Spots");
            var people = new List<NpcDefinition>();

            // the herald, at the arena gate (Kael's evening spot is on the gate's other side)
            Vector3 arena = Landmark("arena", out var arenaSize);
            string hgate = VellmarkAct2.Spot(spots, "vm_herald_gate", Nav(arena + new Vector3(-3f, 0f, -arenaSize.y / 2f - 3f)), arena);
            people.Add(VellmarkAct2.Person("herald", "Barnaby Quill", "Master of the Lists", Look("herald", "official"), Herald(), null, 0f, hgate, "calling the lists"));

            // the fighters, out and about while the city fills up
            Vector3 gar = Landmark("garrison", out var garSize);
            string otto = VellmarkAct2.Spot(spots, "vm_otto_yard", Nav(gar + new Vector3(0f, 0f, -garSize.y / 2f - 4f)), gar);
            var o = VellmarkAct2.Person("otto", "Sir Otto Grell", "Rank A · the Wall of the High Ward", Look("otto", "warrior_m"), Otto(), null, 0f, otto, "drilling with his shield");
            o.appearsWithFlag = RulersDay.AnnouncedFlag; EditorUtility.SetDirty(o); people.Add(o);
            Vector3 dock = Landmark("fishing_dock", out _);
            string mord = VellmarkAct2.Spot(spots, "vm_mordecai_dock", Nav(dock + new Vector3(-3f, 0f, 2.5f), 5f), dock);
            var m = VellmarkAct2.Person("mordecai", "Old Mordecai Venn", "Rank A · forty Ruler's Days", Look("mordecai", "mage_m"), Mordecai(), null, 0f, mord, "watching the water");
            m.appearsWithFlag = RulersDay.AnnouncedFlag; EditorUtility.SetDirty(m); people.Add(m);
            Vector3 corwin = CorwinStatue();
            var way = VellmarkMap.MainStreets[0]; Vector2 d2 = (way[way.Length - 1] - way[0]).normalized; Vector3 toStreet = -new Vector3(-d2.y, 0f, d2.x);
            string ren = VellmarkAct2.Spot(spots, "vm_rennick_statue", Nav(corwin + toStreet * 2.2f, 3f), corwin);
            var r = VellmarkAct2.Person("rennick", "Rennick Hale", "The city's champion", Look("rennick", "warrior_b"), Rennick(), null, 0f, ren, "standing before a statue");
            r.appearsWithFlag = RulersDay.AnnouncedFlag; EditorUtility.SetDirty(r); people.Add(r);

            VellmarkAct3Festival.Apply(root, people);   // the festival: dressing by stage, booths, food, its people

            VellmarkAct2.AddResidents(spawner, people);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vellmark] Act 3: Ruler's Day — quest, 3 duellists, 3 prizes, " + people.Count + " people.");
        }

        // ---------------------------------------------------------------- the duellists

        static void WireDuelists(VellmarkManager vm)
        {
            var mira = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/DuelMira.asset");
            var list = new List<EnemyDefinition>(vm.duelists ?? new EnemyDefinition[0]);
            foreach (var (asset, id, name, look, speed, windup) in new[]
            {
                ("DuelOtto", "enemy_duel_otto", "Sir Otto Grell", Look("otto", "warrior_m"), 3.4f, 0.55f),
                ("DuelMordecai", "enemy_duel_mordecai", "Old Mordecai Venn", Look("mordecai", "mage_m"), 3.6f, 0.6f),
                ("DuelRennick", "enemy_duel_rennick", "Rennick Hale", Look("rennick", "warrior_b"), 4.4f, 0.45f),
            })
            {
                string p = EnemyDir + "/" + asset + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
                if (d == null) { d = Object.Instantiate(mira); AssetDatabase.CreateAsset(d, p); } else EditorUtility.CopySerialized(mira, d);
                d.name = asset; d.id = id; d.displayName = name; d.moveSpeed = speed; d.windup = windup;
                d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + look + ".prefab");
                if (id == "enemy_duel_mordecai") { d.attackRange = 2.2f; d.attackType = Combat.DamageType.Ice; }
                EditorUtility.SetDirty(d);
                if (!list.Contains(d)) list.Add(d);
            }
            vm.duelists = list.ToArray();
            EditorUtility.SetDirty(vm);
        }

        /// <summary>A Blender-made person if their prefab exists yet, else the city look they borrow.</summary>
        static string Look(string own, string fallback) => AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + own + ".prefab") != null ? own : fallback;

        // ---------------------------------------------------------------- the prizes

        /// <summary>The semi-final's weapons, one per build, each a step above the best the hero can have found so far.</summary>
        static void BuildPrizes()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var made = new List<ItemDefinition>
            {
                Prize("item_boarding_axe", RulersDay.WarriorPrize, "Champion's Greatsword", "CG",
                      "A tournament blade of the Vellmark lists, long and heavy, the Ruler's crest on its pommel. Given to the fighters who reach the final.",
                      GearRole.Warrior, 30f, 1.25f, 1.9f, true, 950, new[] { (Stat.Strength, 3f, 0f), (Stat.MaxHealth, 40f, 0f) }, (Stat.Strength, 14)),
                Prize("item_bosuns_marlinspike", RulersDay.RoguePrize, "Champion's Fang", "CF",
                      "A slim duelling dagger from the Vellmark lists, blackened steel with a gilt guard. Given to the fighters who reach the final.",
                      GearRole.Rogue, 19f, 0.55f, 1.3f, false, 950, new[] { (Stat.Dexterity, 3f, 0f), (Stat.CritChance, 0f, 0.06f) }, (Stat.Dexterity, 14)),
                Prize("item_ghostwood_staff", RulersDay.MagePrize, "Champion's Staff", "CS",
                      "A staff of pale ash bound in silver, crowned with a clear crystal. Given by the Vellmark lists to the fighters who reach the final.",
                      GearRole.Mage, 10f, 1f, 1.9f, true, 950, new[] { (Stat.SpellPower, 0f, 0.45f), (Stat.MaxMana, 40f, 0f), (Stat.ManaRegen, 1f, 0f) }, (Stat.Intelligence, 14)),
            };
            if (db == null) return;
            var items = new List<ItemDefinition>(db.items ?? new ItemDefinition[0]);
            foreach (var it in made) if (it != null && !items.Contains(it)) items.Add(it);
            db.items = items.ToArray(); EditorUtility.SetDirty(db);
        }

        static ItemDefinition Prize(string proto, string id, string name, string label, string text, GearRole role, float damage, float interval, float range, bool twoHanded,
                                    int value, (Stats.Stat stat, float flat, float percent)[] bonuses, (Stats.Stat stat, int min) req)
        {
            var src = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + proto + ".asset");
            if (src == null) { Debug.LogError("[Vellmark] no item " + proto); return null; }
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null) { d = Object.Instantiate(src); AssetDatabase.CreateAsset(d, p); } else EditorUtility.CopySerialized(src, d);
            d.name = id; d.id = id; d.displayName = name; d.shortLabel = label; d.description = text; d.role = role;
            d.damage = damage; d.attackInterval = interval; d.range = range; d.twoHanded = twoHanded; d.value = value;
            d.iconColor = new Color(1f, 0.86f, 0.5f);
            d.maxRarity = Rarity.Epic;
            var bs = new List<StatBonus>();
            foreach (var b in bonuses) bs.Add(new StatBonus { stat = b.stat, flat = b.flat, percent = b.percent });
            d.bonuses = bs.ToArray();
            d.requirements = new[] { new StatRequirement { stat = req.stat, minimum = req.min } };
            EditorUtility.SetDirty(d);
            return d;
        }

        // ---------------------------------------------------------------- the quest

        static QuestDefinition BuildQuest()
        {
            string path = QuestDir + "/" + RulersDay.Quest + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = RulersDay.Quest; q.title = "Ruler's Day"; q.main = true; q.giver = VellmarkStory.Clerk;
            q.description = "Rank A. The guild has posted it: Ruler's Day, three days of festival, and the tournament in the Arena. Sixteen fighters, rank A only. The winner becomes the city's only rank S.";
            q.turnInHint = "";
            q.requires = null; q.requiresFlag = GuildJobs.RankAFlag; q.endsChapter = false;
            q.reward = new QuestReward { gold = 0, xp = 0, rankPoints = 0, item = null, itemCount = 1 };
            q.objectives = new[]
            {
                VellmarkAct2.Obj(RulersDay.EnteredFlag, "Enter the tournament at the guild board (" + RulersDay.EntryFee + " gold, plus " + RulersDay.EntryTax + " city tax)"),
                VellmarkAct2.Obj(RulersDay.SpeechFlag, "Ruler's Day: hear the Governor in the Market Square (noon)"),
                VellmarkAct2.Obj(RulersDay.Round1Flag, "Day 2, 9 bells: Round One against Sir Otto Grell (the herald at the arena gate)"),
                VellmarkAct2.Obj(RulersDay.Round2Flag, "Day 2, 13 bells: the quarter-final against Old Mordecai Venn"),
                VellmarkAct2.Obj(RulersDay.Round3Flag, "Day 2, 19 bells: the semi-final against Kael Draven"),
                VellmarkAct2.Obj(RulersDay.FinalFlag, "Day 3, 15 bells: the final against Rennick Hale"),
            };
            EditorUtility.SetDirty(q);
            return q;
        }

        // ---------------------------------------------------------------- talk

        static DialogueCondition[] Cond(params DialogueCondition[] c) => c;
        static DialogueCondition Is(string flag) => new DialogueCondition { kind = ConditionKind.FlagSet, key = flag };
        static DialogueNode Node(string id, bool entry, DialogueCondition[] c, string line, params DialogueChoice[] ch) => VellmarkAct2.Node(id, entry, c, line, ch);
        static DialogueChoice Choice(string text, string next, params DialogueEffect[] fx) => VellmarkAct2.Choice(text, next, null, fx);
        static DialogueEffect Run(string action) => VellmarkAct2.Custom(action);

        static DialogueGraph Herald()
        {
            return VellmarkAct2.Graph("c5_herald",
                Node("done", true, Cond(Is(RulersDay.FinalFlag)),
                    "What a final. What a day. ...Whatever happens now, nobody in Vellmark will forget it.",
                    Choice("Farewell.", "")),
                Node("listed", true, Cond(Is(RulersDay.EnteredFlag)),
                    "Ah — one of my sixteen! Barnaby Quill, Master of the Lists. When it's your hour, you come to me and I call your name to the stands.",
                    Choice("I'm ready for my next fight.", "", Run(RulersDay.NextFightAction)),
                    Choice("When do I fight?", "when"),
                    Choice("Farewell.", "")),
                Node("when", false, null,
                    "Day two of the festival: round one at nine bells, the quarter-final at thirteen, the semi-final at nineteen. The final is on day three, fifteen bells, before the Governor's box. Miss your hour and I'll still have you — later. The crowd will grumble.",
                    Choice("I'm ready for my next fight.", "", Run(RulersDay.NextFightAction)),
                    Choice("Farewell.", "")),
                Node("hello", true, null,
                    "Barnaby Quill, Master of the Lists. Ruler's Day: sixteen fighters, rank A only, and the winner is the city's only rank S. Entries at the guild board — " + RulersDay.EntryFee + " gold, and the city's share on top. Naturally.",
                    Choice("Farewell.", "")));
        }

        static DialogueGraph Otto()
        {
            return VellmarkAct2.Graph("c5_otto",
                Node("beaten", true, Cond(Is(RulersDay.Round1Flag)),
                    "Round the shield. I still don't know how you did it. I shall be practising that for a year.",
                    Choice("Farewell.", "")),
                Node("hello", true, null,
                    "Sir Otto Grell, of the High Ward. You must be the newcomer they're all talking about. I hope we meet in the lists — I should like to know if the stories are true.",
                    Choice("How do you fight?", "how"),
                    Choice("Farewell.", "")),
                Node("how", false, null,
                    "A good shield and patience. Most fighters break on the one before they run out of the other.",
                    Choice("We'll see.", "")));
        }

        static DialogueGraph Mordecai()
        {
            return VellmarkAct2.Graph("c5_mordecai",
                Node("beaten", true, Cond(Is(RulersDay.Round2Flag)),
                    "Forty Ruler's Days, and the first time out before the semi-final. My knees thank you. My pride doesn't.",
                    Choice("Farewell.", "")),
                Node("hello", true, null,
                    "Mordecai Venn. I have fought in forty of these tournaments and won none of them. Do you know why I keep coming back? ...Neither do I. The fish here are terrible, by the way. Something in the water.",
                    Choice("Something in the water?", "water"),
                    Choice("Farewell.", "")),
                Node("water", false, null,
                    "A violet sheen, upstream, some mornings. Nobody asks. Nobody asks anything, in Vellmark. Try it — it's very restful.",
                    Choice("...Farewell.", "")));
        }

        static DialogueGraph Rennick()
        {
            var told = new DialogueEffect { kind = EffectKind.SetFlag, key = RulersDay.RennickToldFlag };
            DialogueChoice WhatIKnow(string text, string next, params DialogueCondition[] c) => VellmarkAct2.Choice(text, next, c, told);
            return VellmarkAct2.Graph("c5_rennick",
                Node("told", true, Cond(Is(RulersDay.RennickToldFlag)),
                    "I keep looking up at him and seeing something different. ...Thank you. Whatever happens tomorrow, I owe you that.",
                    Choice("Farewell.", "")),
                Node("ask", true, Cond(Is(RulersDay.RennickTalkFlag)),
                    "You came. ...Go on, then. Whatever it is, I'd rather hear it from you than wonder for another ten years.",
                    WhatIKnow("The Queen is dead. I killed her, on the fifth floor of the Hollow — the thing he went down to stop.", "avenged", Is(Cinematics.QueenDeathCutscene.QueenDead)),
                    WhatIKnow("The village is Ashvale. The cave was the Mossfang Hollow. He went down alone, to stop a Spider Queen, and never came up.", "alone"),
                    Choice("Not now.", "")),
                Node("avenged", false, null,
                    "...Dead. After all this time. He went down there to end her and someone finally did. ...I'd like to think he'd have laughed at it being a stranger from nowhere.",
                    Choice("He'd be proud of you.", "")),
                Node("alone", false, null,
                    "Alone. Of course he went alone. ...Ashvale. The Mossfang Hollow. At least now I have names to put on it.",
                    Choice("I'm sorry.", "")),
                Node("hello", true, null,
                    "Rennick Hale. ...That's my father up there. Corwin Hale. They put him on the Avenue of Heroes the year he didn't come back. I come here before every tournament. Habit.",
                    Choice("I'm sorry.", "sorry"),
                    Choice("Farewell.", "")),
                Node("sorry", false, null,
                    "Don't be. He chose it. Some hole in the ground in the west, in a village nobody here has heard of. ...I'll see you in the lists, I expect. Everyone says you'll make the final.",
                    Choice("Farewell.", "")));
        }

        // ---------------------------------------------------------------- places

        static Vector3 Nav(Vector3 p, float radius = 6f)
        {
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            return VellmarkAct2.Nav(p, radius);
        }

        static Vector3 Landmark(string id, out Vector2 size)
        {
            size = Vector2.zero;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == id) { size = l.size; return new Vector3(l.at.x, 0f, l.at.y); }
            Debug.LogError("[Vellmark] no landmark " + id);
            return Vector3.zero;
        }

        /// <summary>Corwin Hale's statue on Lantern Way (VellmarkBuilder.BuildStatues puts him first).</summary>
        static Vector3 CorwinStatue()
        {
            var s = GameObject.Find("Statue - Corwin Hale");
            if (s != null) return s.transform.position;
            var way = VellmarkMap.MainStreets[0]; var a = way[0]; var b = way[way.Length - 1];
            var p = Vector2.Lerp(a, b, 0.15f); var dir = (b - a).normalized; var at = p + new Vector2(-dir.y, dir.x) * 7f;
            return new Vector3(at.x, 0f, at.y);
        }
    }
}
