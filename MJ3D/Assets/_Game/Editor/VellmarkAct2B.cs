using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.City;
using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter V, Act 2 — the guild's B → A jobs (<see cref="GuildJobs.TierB"/>): the four job quests, their enemies
    /// (cutpurses, grey cloaks), Kael Draven's duel body, the people (Lord Edric Varne, Bettany Hollis, Grandmother
    /// Ysolde, Corra Flint, Kael), their spots, and the places the jobs use (the cutpurses' door and strongbox at the
    /// Harbour Warehouses, the three signs of the Missing, the grey wagon outside the north gate and its ambush on the
    /// road). Safe to run twice; run after <see cref="VellmarkAct2"/>. Blender models (Kael, Ysolde, the prison wagon) are
    /// picked up when present; until then the people use the city's KayKit looks and the wagon the farm wagon.
    /// </summary>
    public static class VellmarkAct2B
    {
        const string EnemyDir = "Assets/_Game/Data/Enemies", Visuals = "Assets/_Game/Prefabs/Resources/Visuals/V5_";
        const string PropDir = "Assets/_Game/Art/Props/Vellmark", Kenney = "Assets/_Game/Art/Kenney/";
/// <summary>The NavMesh under a plan point, from the terrain's height there (Crown Hill stands 11 m up).</summary>
        static Vector3 Nav(Vector3 p, float radius = 6f)
        {
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            return VellmarkAct2.Nav(p, radius);
        }

        static Vector3 P(float px, float py) => new Vector3((px - 900f) * VellmarkMap.Scale, 0f, -(py - 650f) * VellmarkMap.Scale);

        [MenuItem("Ashvale/Chapter 5/Add Act 2 B-A (guild jobs) to the open Vellmark")]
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
            WireEnemies(vm);
            foreach (var q in BuildQuests()) VellmarkAct2.RegisterQuest(q);
            var parent = VellmarkAct2.Child(root, "Act 2 B-A");
            var spots = root.Find("Spots");
            var people = new List<NpcDefinition>();

            // The Ledger: Lord Varne on the Magistracy steps; the cutpurses' door at the warehouses' east end
            Vector3 mag = Landmark("magistracy", out var magSize);
            string varne = VellmarkAct2.Spot(spots, "vm_varne", Nav(mag + new Vector3(-4f, 0f, -magSize.y / 2f - 3f)), mag + new Vector3(-4f, 0f, -magSize.y / 2f - 10f));
            people.Add(VellmarkAct2.Person("lord_varne", "Lord Edric Varne", "Treasurer of the Magistracy", "noble_m", Varne(), null, 0f, varne, "waiting on the Magistracy steps"));
            Vector3 wh = Landmark("warehouses", out var whSize);
            var sites = VellmarkAct2.Child(parent, "Job Sites");
            for (int i = sites.childCount - 1; i >= 0; i--) Object.DestroyImmediate(sites.GetChild(i).gameObject);
            Vector3 door = Nav(wh + new Vector3(whSize.x / 2f + 1.5f, 0f, 0f), 5f);
            var hide = Site(sites, LedgerJob.HideoutSite, "A back door of the Harbour Warehouses, barred from inside.", door, 270f, 3f);
            Prop(hide.transform, Kenney + "FantasyTown/wall-wood-door.fbx", new Vector3(0f, 0f, 0.6f), Quaternion.identity, 1.2f);
            var box = Site(sites, LedgerJob.BoxSite, "A strongbox under a tarp.", Nav(door + new Vector3(3.5f, 0f, 2.5f), 4f), 200f, 2.4f);
            Prop(box.transform, Kenney + "MiniDungeon/chest.fbx", Vector3.zero, Quaternion.identity, 1.3f);

            // The Missing: Bettany in a Rookery lane, her door, the cart lane, the north gate's tally; Ysolde by the black market
            Vector3 bet = Nav(P(560, 900));
            string bettany = VellmarkAct2.Spot(spots, "vm_bettany", bet, bet + new Vector3(0f, 0f, 5f));
            people.Add(VellmarkAct2.Person("bettany", "Bettany Hollis", "Rookery Washerwoman", "commoner_f", Bettany(), null, 0f, bettany, "waiting for news"));
            var bdoor = Site(sites, MissingJob.DoorSite, "A door hanging off one hinge.", Nav(bet + new Vector3(-3.5f, 0f, 2f), 4f), 30f, 2.6f);
            Prop(bdoor.transform, Kenney + "FantasyTown/wall-wood-door.fbx", Vector3.zero, Quaternion.Euler(-12f, 0f, 8f), 1.1f);
            var rut = Site(sites, MissingJob.BuckleSite, "Deep cart ruts in the mud of the lane.", Nav(P(600, 1060), 6f), 0f, 2.6f);
            Prop(rut.transform, Kenney + "FantasyTown/wheel.fbx", new Vector3(0.6f, 0.08f, 0f), Quaternion.Euler(90f, 20f, 0f), 0.9f);
            var gate = NorthGate();
            var tally = Site(sites, MissingJob.TallySite, "The gate guards' tally board.", Nav(gate + new Vector3(-4f, 0f, -9f), 5f), 90f, 2.6f);
            Prop(tally.transform, "Assets/_Game/Art/Kenney/Desert/sign.fbx", Vector3.zero, Quaternion.identity, 1.6f);
            Vector3 ys = Nav(P(500, 860));
            string ysolde = VellmarkAct2.Spot(spots, "vm_ysolde", ys, ys + new Vector3(4f, 0f, 3f));
            people.Add(VellmarkAct2.Person("ysolde", "Grandmother Ysolde", "The Rookery's Oldest", Look("ysolde", "commoner_f"), Ysolde(), null, 0f, ysolde, "listening to the street"));

            // Grey Wagons: the wagon outside the north gate, the ambush up the road, Corra Flint (after the fight)
            Vector3 home = Nav(gate + new Vector3(4f, 0f, 12f), 6f);
            Vector3 ambush = Nav(gate + new Vector3(0f, 0f, 36f), 8f);
            Wagon(parent, home, ambush);
            string corra = VellmarkAct2.Spot(spots, "vm_wagon_ambush", Nav(ambush + new Vector3(-3f, 0f, 5f), 4f), ambush);
            var cf = VellmarkAct2.Person("corra_flint", "Corra Flint", "Grey Cloak", "warrior_b", Corra(), null, 0f, corra, "keeping watch on the road");
            cf.appearsWithFlag = GreyWagonsJob.Beaten; cf.goneWithFlag = GreyWagonsJob.Resolved; EditorUtility.SetDirty(cf);
            people.Add(cf);

            // The Unbeaten: Kael in the Guild yard by day, at the arena gate from dusk
            Vector3 arena = Landmark("arena", out var arenaSize);
            string kgate = VellmarkAct2.Spot(spots, "vm_kael_gate", Nav(arena + new Vector3(3f, 0f, -arenaSize.y / 2f - 3f)), arena);
            Vector3 g = Landmark("guild", out var gSize);
            string kyard = VellmarkAct2.Spot(spots, "vm_kael_yard", Nav(g + new Vector3(4f, 0f, -gSize.y / 2f - 4f)), g + new Vector3(-6f, 0f, -gSize.y / 2f - 2.5f));
            var kael = VellmarkAct2.Person("kael", "Kael Draven", "Rank A · the Unbeaten", Look("kael", "rogue_m"), Kael(), null, 9f, kyard, "holding court", 17f, kgate, "warming up the crowd", 2f, "vm_guild_inn_door", "off duty");
            kael.appearsWithFlag = GuildJobs.RankBFlag; EditorUtility.SetDirty(kael);
            people.Add(kael);

            KrakenTrophy(parent);

            VellmarkAct2.AddResidents(spawner, people);
            CheckPaths(new[] { varne, bettany, ysolde, kgate, kyard }, new[] { door, box.transform.position, bdoor.transform.position, rut.transform.position, tally.transform.position, home, ambush });
            AssetDatabase.SaveAssets();
            Debug.Log("[Vellmark] Act 2 B-A: 4 jobs, " + people.Count + " people.");
        }

        // ---------------------------------------------------------------- enemies

        static void WireEnemies(VellmarkManager vm)
        {
            var cut = VellmarkAct2.Clone("DuelMira", "Cutpurse", LedgerJob.CutpurseId, "Cutpurse", new Color(0.4f, 0.36f, 0.34f), 460f, 6f, 4.2f, 36f, 1f, 210, Combat.CreatureTag.None);
            cut.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + "rogue_m.prefab"); cut.attackRange = 1.5f; cut.relentless = true; cut.aggroRange = 16f;
            var cloak = VellmarkAct2.Clone("DuelMira", "GreyCloak", GreyWagonsJob.FighterId, "Grey Cloak", new Color(0.5f, 0.5f, 0.52f), 520f, 8f, 4.0f, 40f, 1f, 240, Combat.CreatureTag.None);
            cloak.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + "rogue_f.prefab"); cloak.attackRange = 1.6f; cloak.relentless = true; cloak.aggroRange = 18f;
            foreach (var d in new[] { cut, cloak }) EditorUtility.SetDirty(d);
            var jobs = new List<EnemyDefinition>(vm.jobEnemies ?? new EnemyDefinition[0]);
            foreach (var d in new[] { cut, cloak }) if (!jobs.Contains(d)) jobs.Add(d);
            vm.jobEnemies = jobs.ToArray();

            // Kael's duel body: Mira's numbers, quicker on his feet (health and damage are set per duel from the hero)
            string kp = EnemyDir + "/DuelKael.asset";
            var mira = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/DuelMira.asset");
            var kael = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(kp);
            if (kael == null) { kael = Object.Instantiate(mira); AssetDatabase.CreateAsset(kael, kp); } else EditorUtility.CopySerialized(mira, kael);
            kael.name = "DuelKael"; kael.id = "enemy_duel_kael"; kael.displayName = "Kael Draven";
            kael.moveSpeed = 5.1f; kael.windup = 0.35f; kael.recovery = 0.4f; kael.attackCooldown = 1.0f;
            kael.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + Look("kael", "rogue_m") + ".prefab");
            EditorUtility.SetDirty(kael);
            var duelists = new List<EnemyDefinition>(vm.duelists ?? new EnemyDefinition[0]);
            if (!duelists.Contains(kael)) duelists.Add(kael);
            vm.duelists = duelists.ToArray();
            EditorUtility.SetDirty(vm);
        }

        /// <summary>A Blender-made person if their prefab exists yet, else the city look they borrow.</summary>
        static string Look(string own, string fallback) => AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + own + ".prefab") != null ? own : fallback;

        // ---------------------------------------------------------------- quests

        static IEnumerable<QuestDefinition> BuildQuests()
        {
            var j = GuildJobs.TierB;
            yield return VellmarkAct2.Quest(j[0], 900,
                VellmarkAct2.Obj(LedgerJob.Briefed, "Ask Lord Edric Varne on the Magistracy steps what was taken"),
                VellmarkAct2.Obj(LedgerJob.ThievesBeaten, "Find the cutpurses' den behind the Harbour Warehouses"),
                VellmarkAct2.Obj(LedgerJob.Found, "Open their strongbox"),
                VellmarkAct2.Obj(LedgerJob.Resolved, "Take the ledger back to Lord Varne"));
            yield return VellmarkAct2.Quest(j[1], 800,
                VellmarkAct2.Obj(MissingJob.Briefed, "Talk to Bettany Hollis in the Rookery"),
                VellmarkAct2.Obj(MissingJob.Door, "Look at Bettany's broken door"),
                VellmarkAct2.Obj(MissingJob.Buckle, "Search the cart lane in the south of the Rookery"),
                VellmarkAct2.Obj(MissingJob.Tally, "Read the night tally at the north gate"),
                VellmarkAct2.Obj(MissingJob.SentToYsolde, "Tell Bettany what you found"),
                VellmarkAct2.Obj(MissingJob.Heard, "Hear what Grandmother Ysolde knows (by the black market)"));
            yield return VellmarkAct2.Quest(j[2], 950,
                VellmarkAct2.Obj(GreyWagonsJob.Beaten, "Ride out with the grey wagon from the north gate (it rolls by day)"),
                VellmarkAct2.Obj(GreyWagonsJob.Resolved, "Decide what happens to the wagon"));
            yield return VellmarkAct2.Quest(j[3], 1200,
                VellmarkAct2.Obj(Duels.KaelWonFlag, "Beat Kael Draven in the arena (talk to him at the arena gate after dusk)"));
        }

        // ---------------------------------------------------------------- talk

        static DialogueCondition[] Cond(params DialogueCondition[] c) => c;
        static DialogueCondition Is(string flag) => new DialogueCondition { kind = ConditionKind.FlagSet, key = flag };
        static DialogueCondition Not(string flag) => new DialogueCondition { kind = ConditionKind.FlagNotSet, key = flag };
        static DialogueCondition Active(string q) => new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)QuestState.Active };
        static DialogueNode Node(string id, bool entry, DialogueCondition[] c, string line, params DialogueChoice[] ch) => VellmarkAct2.Node(id, entry, c, line, ch);
        static DialogueChoice Choice(string text, string next, params DialogueEffect[] fx) => VellmarkAct2.Choice(text, next, null, fx);
        static DialogueEffect Run(string action) => VellmarkAct2.Custom(action);

        static DialogueGraph Varne()
        {
            string q = LedgerJob.Quest;
            return VellmarkAct2.Graph("c5_lord_varne",
                Node("done", true, Cond(Is(LedgerJob.Resolved)),
                    "Not a word of it, to anyone. The guild was paid. So were you.",
                    Choice("Farewell.", "")),
                Node("back", true, Cond(Active(q), Is(LedgerJob.Found)),
                    "You have it? Give it here. You didn't read it, of course.",
                    Choice("Every page, just as I found it.", "thanks", Run(LedgerJob.ReturnAction)),
                    Choice("(Keep the page about the deep works.) Here.", "nocount", Run(LedgerJob.KeepPageAction))),
                Node("waiting", true, Cond(Active(q), Is(LedgerJob.Briefed)),
                    "The warehouses by the harbour, the east end. The cutpurses' den. Bring the ledger back, and bring it back closed.",
                    Choice("On my way.", "")),
                Node("brief", true, Cond(Active(q)),
                    "The guild sent you? Good. Last night someone took a ledger from my study at the Magistracy. The tax rolls. My clerk saw cutpurses run for the Harbour Warehouses.",
                    Choice("What's in it?", "what"),
                    Choice("I'll get it back.", "", Run(LedgerJob.BriefAction))),
                Node("what", false, null,
                    "Numbers. Dull, official numbers. In the wrong hands they might be... misunderstood. Bring it back unread.",
                    Choice("I'll get it back.", "", Run(LedgerJob.BriefAction))),
                Node("thanks", false, null,
                    "Good. You have a future in this city.",
                    Choice("...", "")),
                Node("nocount", false, null,
                    "(He weighs it in his hand and doesn't open it.) Good. You have a future in this city.",
                    Choice("...", "")),
                Node("hello", true, null,
                    "The Magistracy hears no petitions on the steps. Write to the Treasury. In triplicate.",
                    Choice("Farewell.", "")));
        }

        static DialogueGraph Bettany()
        {
            string q = MissingJob.Quest;
            return VellmarkAct2.Graph("c5_bettany",
                Node("after", true, Cond(Is(MissingJob.Heard)),
                    "North, then. I'll light a candle for him every night. ...Thank you for the truth. It's more than the Watch ever gave me.",
                    Choice("I'm sorry.", "")),
                Node("sent", true, Cond(Is(MissingJob.SentToYsolde)),
                    "Go to Grandmother Ysolde, by the black market. If anyone knows what's north, she does.",
                    Choice("I'm going.", "")),
                Node("clues", true, Cond(Active(q), Is(MissingJob.Door), Is(MissingJob.Buckle), Is(MissingJob.Tally)),
                    "Garrison boots. A garrison cart. Out of the north gate at night, like a sack of turnips. (She sits down hard on the step.) There's one person in the Rookery who'll say out loud where north goes. Grandmother Ysolde, by the black market.",
                    Choice("I'll go to her.", "", Run(MissingJob.SendAction))),
                Node("looking", true, Cond(Active(q), Is(MissingJob.Briefed)),
                    "Our door. The cart lane in the south of the Rookery. The north gate's tally. Someone saw something. Someone always does.",
                    Choice("I'm on it.", "")),
                Node("brief", true, Cond(Active(q)),
                    "You're from the guild? I pinned every coin I had to that board. My Wil, sixteen. Four nights ago they kicked our door in while I was at the laundry. The Watch says he ran off. He didn't run off.",
                    Choice("Where should I start?", "start", Run(MissingJob.BriefAction))),
                Node("start", false, null,
                    "Look at our door, there. Then the cart lane in the south — the carts come through at night. And the north gate chalks up everything that goes out.",
                    Choice("I'll find out.", "")),
                Node("hello", true, null,
                    "Washing's a copper a basket. ...Unless you've seen a boy? Sixteen, red hair, freckles. No. No one has.",
                    Choice("Farewell.", "")));
        }

        static DialogueGraph Ysolde()
        {
            return VellmarkAct2.Graph("c5_ysolde",
                Node("known", true, Cond(Is(MissingJob.Heard)),
                    "Sit, if you like. The old don't sleep much. Ask, and I'll tell you what the young won't.",
                    Choice("Tell me about the three.", "three"),
                    Choice("What's in the Pit?", "pit"),
                    Choice("Farewell.", "")),
                Node("sent", true, Cond(Is(MissingJob.SentToYsolde)),
                    "Bettany's boy. ...Yes. I heard the cart that night. Sit down, guild. You'll want to.",
                    Choice("Where do they take them?", "north")),
                Node("north", false, null,
                    "North, to the Pit. Ten thousand steps down into the ground. They dig the violet stone, and they dig until they drop. Most never come back up.",
                    Choice("Most?", "wrong")),
                Node("wrong", false, null,
                    "Some do. Months later. They walk like people and talk like people... but they come back wrong. Empty behind the eyes. Don't let Bettany see him, if he does.",
                    Choice("Who are you, grandmother?", "who")),
                Node("who", false, null,
                    "Once? A girl who carried messages for the three. When the Ruler's men couldn't find them, they burned the villages that hid them. Mine was one. I'm blind now. I still remember the smell.",
                    Choice("Thank you for telling me.", "", Run(MissingJob.HeardAction))),
                Node("three", false, null,
                    "Murderers, the criers say. They stood between Lowtown and the taxmen, and they lost. The last one still free... we pray every night they never catch him.",
                    Choice("And the Pit?", "pit"), Choice("Farewell.", "")),
                Node("pit", false, null,
                    "A hole in the world, north of the wall. The violet stone comes up, and people go down. That's all an old woman knows. That's enough.",
                    Choice("Farewell.", "")),
                Node("hello", true, null,
                    "(She turns her clouded eyes toward you.) A stranger who walks like a soldier. Come back when you have a real question, guild.",
                    Choice("Farewell.", "")));
        }

        static DialogueGraph Corra()
        {
            return VellmarkAct2.Graph("c5_corra_flint",
                Node("look", true, null,
                    "Easy. Nobody's dead — we don't kill guild hands. Look in the wagon before you decide what you are.",
                    Choice("(Look inside.)", "inside"),
                    Choice("Back off. The wagon goes on.", "defended", Run(GreyWagonsJob.DefendAction))),
                Node("inside", false, null,
                    "(Eight people in chains on the boards, gagged. Behind them, sealed crates seep a violet light.) \"Labour for the Pit, and the stone they'll dig. Every week. Your guild escorts it.\"",
                    Choice("Take them. Go.", "freed", Run(GreyWagonsJob.FreeAction)),
                    Choice("The wagon goes on. That's the job.", "defended", Run(GreyWagonsJob.DefendAction))),
                Node("freed", false, null,
                    "...Remember the grey cloaks, friend. We'll remember you.",
                    Choice("Go, quickly.", "")),
                Node("defended", false, null,
                    "Then you're the Ruler's dog after all. Pity. You fought like someone better.",
                    Choice("...", "")));
        }

        static DialogueGraph Kael()
        {
            return VellmarkAct2.Graph("c5_kael",
                Node("beaten", true, Cond(Is(Duels.KaelWonFlag)),
                    "Enjoy it while it lasts. Ruler's Day, the tournament — I'll be there. They'll be chanting my name again, and you'll be on your back.",
                    Choice("We'll see.", "")),
                Node("ready", true, Cond(Active(UnbeatenJob.Quest)),
                    "So the guild sent me a challenger. Cute. I fight at night, rookie — when the stands are full and the lamps are lit.",
                    Choice("Let's give them a show.", "", Run(UnbeatenJob.DuelAction)),
                    Choice("Not yet.", "")),
                Node("hello", true, null,
                    "Kael Draven. You've heard of me — everybody has. Rank B now, are you? Then take my job off the board, if you dare. The Unbeaten. I'll be at the arena gate after dark.",
                    Choice("Farewell.", "")));
        }

        // ---------------------------------------------------------------- places

        static Vector3 Landmark(string id, out Vector2 size)
        {
            size = Vector2.zero;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == id) { size = l.size; return new Vector3(l.at.x, 0f, l.at.y); }
            Debug.LogError("[Vellmark] no landmark " + id);
            return Vector3.zero;
        }

        static Vector3 NorthGate()
        {
            foreach (var g in VellmarkMap.Gates) if (g.id == "north") return Nav(new Vector3(g.at.x, 0f, g.at.y), 8f);
            return Vector3.zero;
        }

        static JobSite Site(Transform parent, string id, string idle, Vector3 at, float yaw, float range)
        {
            var s = VellmarkAct2.Site(parent, id, idle, range);
            s.transform.position = at; s.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return s;
        }

        static void Prop(Transform parent, string path, Vector3 local, Quaternion rot, float scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogWarning("[Vellmark] missing prop " + path); return; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.name = "Model"; g.transform.localPosition = local; g.transform.localRotation = rot; g.transform.localScale = Vector3.one * scale;
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);   // the site's own box takes the clicks
        }

        /// <summary>The Garrison's grey wagon (it carries the escort site and moves out with you) and the ambush mark up the road.</summary>
        static void Wagon(Transform parent, Vector3 home, Vector3 ambush)
        {
            var old = parent.Find(GreyWagonsJob.WagonName); if (old != null) Object.DestroyImmediate(old.gameObject);
            var oldA = parent.Find(GreyWagonsJob.AmbushName); if (oldA != null) Object.DestroyImmediate(oldA.gameObject);
            var w = VellmarkAct2.Site(parent, GreyWagonsJob.WagonSite, "A grey wagon with the Garrison's tower-and-key on its side, its back barred shut.", 3.6f);
            w.name = GreyWagonsJob.WagonName;
            w.transform.position = home; w.transform.rotation = Quaternion.identity;   // facing north, up the road
            var col = w.GetComponent<BoxCollider>(); col.size = new Vector3(2.4f, 2.6f, 4.6f); col.center = new Vector3(0f, 1.3f, 0f);
            bool own = AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "/PrisonWagon.fbx") != null;
            Prop(w.transform, own ? PropDir + "/PrisonWagon.fbx" : "Assets/_Game/Art/Props/Wagon.fbx", Vector3.zero, Quaternion.identity, 1f);
            // the prison wagon has its shafts but no horse of its own: the Chapter 0 horse stands in them
            if (own) { Prop(w.transform, "Assets/_Game/Art/Props/Horse.fbx", new Vector3(0f, 0f, 3.5f), Quaternion.identity, 1f); w.transform.GetChild(w.transform.childCount - 1).name = "Horse"; }
            var a = new GameObject(GreyWagonsJob.AmbushName).transform; a.SetParent(parent, false);
            a.position = ambush; a.rotation = Quaternion.identity;
        }

        /// <summary>Act 1's harbour trophy (ashvale-chapter5-city-plan.md, "Monster trophies"): the kraken's arm from the
        /// Chapter III fight, hung on a timber gibbet beside Lantern Way just up from the arrival pier. Clicking it
        /// reads the plaque. A carving obstacle keeps people from walking through the footing.</summary>
        static void KrakenTrophy(Transform parent)
        {
            var old = parent.Find("Kraken Trophy"); if (old != null) Object.DestroyImmediate(old.gameObject);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "/KrakenTrophy.fbx") == null) return;
            var s = VellmarkAct2.Site(parent, "kraken_trophy",
                "The plaque: \"An arm of the Deep One, cut free off the Saltreach coast by the crew of the Kittiwake. Presented to the Harbour of Vellmark.\" Scratched underneath, in a smaller hand: \"...and one passenger.\"", 4f);
            s.name = "Kraken Trophy";
            // the north edge of Lantern Way, a few steps up from the arrival pier, facing the street off the pier (the quay
            // itself is too narrow between the basin and the houses for a 6 m frame)
            s.transform.position = Nav(P(612, 506), 3f); s.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var col = s.GetComponent<BoxCollider>(); col.size = new Vector3(6.2f, 6f, 1.6f); col.center = new Vector3(0f, 3f, 0f);
            Prop(s.transform, PropDir + "/KrakenTrophy.fbx", Vector3.zero, Quaternion.identity, 1f);
            foreach (var r in s.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
            var ob = s.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.size = new Vector3(6.4f, 2f, 1.8f); ob.center = new Vector3(0f, 1f, 0f); ob.carving = true;
        }

        /// <summary>Everything the jobs use must be walkable from the market square.</summary>
        static void CheckPaths(string[] spotIds, Vector3[] places)
        {
            Vector3 from = Nav(new Vector3(VellmarkMap.Statue.x, 0f, VellmarkMap.Statue.y) + new Vector3(0f, 0f, -8f), 10f);
            var list = new List<(string, Vector3)>();
            foreach (var id in spotIds) { var s = GameObject.Find("Spot " + id); if (s != null) list.Add((id, s.transform.position)); }
            for (int i = 0; i < places.Length; i++) list.Add(("place " + i, places[i]));
            var path = new UnityEngine.AI.NavMeshPath();
            foreach (var (name, at) in list)
            {
                bool ok = UnityEngine.AI.NavMesh.CalculatePath(from, at, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                if (!ok) Debug.LogWarning("[Vellmark] Act 2 B-A: no walk from the square to " + name + " at " + at);
            }
        }
    }
}
