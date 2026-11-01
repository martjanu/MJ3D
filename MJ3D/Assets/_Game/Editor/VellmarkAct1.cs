using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter V, Act 1 — Arrival (<see cref="VellmarkStory"/>): the three quests, the four people who carry them
    /// (harbourmaster on the arrival pier, the Drowned Gull's innkeeper, the guild clerk at the Guild gate, Mira Vesk
    /// at the arena), their talk, and their spots in the city. Called by "Build Vellmark", or on the saved scene from
    /// the menu. Safe to run twice: assets are updated in place, spots and residents are added once.
    /// </summary>
    public static class VellmarkAct1
    {
        const string QuestDir = "Assets/_Game/Data/Quests", DlgDir = "Assets/_Game/Data/Dialogues", NpcDir = "Assets/_Game/Data/Npcs";
        const string Visuals = "Assets/_Game/Prefabs/Resources/Visuals/V5_";

        [MenuItem("Ashvale/Chapter 5/Add Act 1 (quests, people) to the open Vellmark")]
        static void ApplyToOpenScene()
        {
            var root = GameObject.Find("Vellmark");
            var spawner = Object.FindFirstObjectByType<NpcSpawner>();
            if (root == null || spawner == null) { Debug.LogError("[Vellmark] Open the Vellmark scene first."); return; }
            Apply(root.transform, spawner);
            VellmarkBuilder.SnapSpotsToNavMesh();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        public static void Apply(Transform root, NpcSpawner spawner)
        {
            var quests = BuildQuests();
            foreach (var q in quests) RegisterQuest(q);
            var spots = PlaceSpots(root);
            var people = new List<NpcDefinition>
            {
                Person("harbourmaster", "Harbourmaster Quint", "Harbourmaster", "official", HarbourMaster(), null, 0f, spots[0], "collecting fees", 21f, spots[0], "on the night watch"),
                // Hettie keeps the Drowned Gull from behind its counter, inside (VellmarkInteriors spawns her there; the user
                // 2026-11-01: a quest's place always has its person)
                Person("innkeeper", "Hettie Brine", "Keeper of the Drowned Gull", "commoner_f", Innkeeper(), VellmarkStory.InnService, 0f, VellmarkInteriors.InnCounterSpot, "keeping the Drowned Gull"),
                // Odile keeps her desk inside the Guild's hall (VellmarkInteriors spawns her; the user, 2026-11-01)
                Person("guild_clerk", "Odile Sparrow", "Clerk of the Adventurers' Guild", "official", Clerk(), null, 0f, VellmarkInteriors.GuildDeskSpot, "at her desk in the Guild hall"),
                Person("pier_guard", "Guard", "Harbour Guard", "guard", PierGuard(), null, 0f, spots[4], "keeping the pier"),
                Person("mira", "Mira Vesk", "B-rank Examiner", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_mira.prefab") != null ? "mira" : "warrior_f", Mira(), null, 0f, spots[3], "waiting at the arena"),
            };
            people.RemoveAll(p => VellmarkInteriors.IndoorHosts.ContainsKey(p.id));   // the ones who live in a room: not in the street
            AddResidents(spawner, people);
            DropResidents(spawner, VellmarkInteriors.IndoorHosts.Keys);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vellmark] Act 1: " + quests.Count + " quests, " + people.Count + " people.");
        }

        // ---------------------------------------------------------------- quests

        static List<QuestDefinition> BuildQuests()
        {
            return new List<QuestDefinition>
            {
                Quest(VellmarkStory.SaltQuest, "Salt and Coin", VellmarkStory.HarbourMaster,
                    "Vellmark, the City of Adventurers. Before your boots are dry, the harbour wants its fee — and the city wants its tax on top.",
                    "Done.", null, Rw(0, 60),
                    Obj(VellmarkStory.HarbourPaid, "Settle the harbour fee with the harbourmaster"),
                    Obj(VellmarkStory.InnNight, "Spend a night at the Drowned Gull")),
                Quest(VellmarkStory.RankQuest, "Rank E", VellmarkStory.Clerk,
                    "Register at the Adventurers' Guild in the Guild Quarter. Whatever you've done, whatever your level: everyone starts at rank E.",
                    "Talk to the clerk.", null, Rw(0, 80),
                    Obj(VellmarkStory.Registered, "Register with the guild clerk")),
                // the guiding quests (2026-11-01): never left wondering where the next work is
                Side(Quest(VellmarkStory.TalkTrialQuest, "The Trial, Later", VellmarkStory.Clerk,
                    "You turned down the guild's trial for now. When you've the coin and the nerve, Odile Sparrow in the Guild's hall will sign you up.",
                    "Done.", null, Rw(0, 0), Talk(VellmarkStory.Clerk, "Talk to Odile Sparrow about the trial"))),
                Side(Quest(VellmarkStory.BoardQuest, "The Job Board", VellmarkStory.Clerk,
                    "Rank C: the board in the Guild yard has work for you now. Every job pays, less the guild's cut.",
                    "Done.", null, Rw(0, 0), Obj(VellmarkStory.BoardSeen, "Read the job board in the Guild yard"))),
                Side(Quest(VellmarkStory.SeeClerkQuest, "A Note on the Board", VellmarkStory.Clerk,
                    "Nothing on the job board for you yet. The note says to see Odile Sparrow in the Guild's hall.",
                    "Done.", null, Rw(0, 0), Talk(VellmarkStory.Clerk, "See Odile Sparrow in the Guild's hall"))),
                Side(Quest(VellmarkStory.SeeVesnaQuest, "The Levy", VellmarkStory.Vesna,
                    "No new jobs while the guild's levy is owing. Vesna Crane at the Guild gate collects it.",
                    "Done.", null, Rw(0, 0), Talk(VellmarkStory.Vesna, "See Vesna Crane about the levy"))),
                Quest(VellmarkStory.TrialQuest, "Prove It", VellmarkStory.Clerk,
                    "A paid trial: beat a guild examiner one on one and skip straight to rank C. The examiner is Mira Vesk, rank B — she enjoys this part.",
                    "Back to the guild clerk.", VellmarkStory.RankQuest, Rw(60, 250),
                    Obj(Duels.MiraWonFlag, "Beat Mira Vesk in the arena")),
            };
        }

        static QuestDefinition Quest(string id, string title, string giver, string desc, string hint, string requires, QuestReward reward, params QuestObjective[] objectives)
        {
            string path = QuestDir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.main = true; q.giver = giver; q.description = desc; q.turnInHint = hint;
            q.requires = requires; q.requiresFlag = null; q.reward = reward; q.objectives = objectives; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            return q;
        }

        static QuestObjective Obj(string flag, string text) => new QuestObjective { kind = ObjectiveKind.Flag, key = flag, count = 1, text = text };
        static QuestObjective Talk(string npc, string text) => new QuestObjective { kind = ObjectiveKind.Talk, key = npc, count = 1, text = text };
        static QuestDefinition Side(QuestDefinition q) { q.main = false; EditorUtility.SetDirty(q); return q; }
        static QuestReward Rw(int gold, int xp) => new QuestReward { gold = gold, xp = xp, rankPoints = 0, item = null, itemCount = 1 };

        static void RegisterQuest(QuestDefinition q)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var list = new List<QuestDefinition>(db.quests ?? new QuestDefinition[0]);
            if (list.Contains(q)) return;
            list.Add(q); db.quests = list.ToArray(); EditorUtility.SetDirty(db);
        }

        // ---------------------------------------------------------------- talk

        /// <summary>"15 g: 10 g + 5 g Harbour Dues", the way the choices spell a fee (as the dialogue assets have it).</summary>
        static string Fee(int fee, int tax, string taxName) => (fee + tax) + " g: " + fee + " g + " + tax + " g " + taxName;

        /// <summary>The harbour guard: nobody past him till Quint has had his fee (City.HarbourGate holds the line).</summary>
        static DialogueGraph PierGuard()
        {
            return Graph("c5_pier_guard",
                Node("settled", true, Cond(Is(VellmarkStory.HarbourPaid)),
                    "Fee's settled, so on you go. Mind your purse past the quay — Vellmark's got more hands than pockets.",
                    Choice("Thanks.", "")),
                Node("stop", true, null,
                    "Hold it. Nobody sets foot in the city till the harbour fee's settled. Harbourmaster Quint, back along the pier — pay him, or tell him you can't and he'll put it on the city's books.",
                    Choice("And if I just walk past?", "past"), Choice("Fine.", "")),
                Node("past", false, null,
                    "Then you'll be the first. Quint. Back there. Go on.",
                    Choice("Fine.", "")));
        }

        static DialogueGraph HarbourMaster()
        {
            int fee = VellmarkStory.HarbourFee + VellmarkStory.HarbourTax;
            return Graph("c5_harbourmaster",
                Node("settled", true, Cond(Is(VellmarkStory.HarbourPaid)),
                    "Still here? The Drowned Gull's along the quay if you want a bed. The Guild's up the north road — that's where your sort ends up.",
                    Choice("Your sort?", "sort"), Choice("Thanks.", "")),
                Node("sort", false, null,
                    "Swords, scars, a story nobody believes. Vellmark's full of you. The city loves adventurers — they pay tax like everyone else.",
                    Choice("Farewell.", "")),
                Node("fee", true, null,
                    "Hold there! Fresh off a boat? Harbour fee: " + VellmarkStory.HarbourFee + " gold, and " + VellmarkStory.HarbourTax + " in Harbour Dues for the city — everyone pays the city.",
                    Choice("Pay (" + Fee(VellmarkStory.HarbourFee, VellmarkStory.HarbourTax, Economy.CityTax.HarbourDues) + ").", "paid", Cond(Gold(ConditionKind.GoldAtLeast, fee)), Fx(EffectKind.SpendGold, null, fee), Custom(VellmarkStory.HarbourAction)),
                    Choice("I've nothing to pay with.", "broke", Cond(Gold(ConditionKind.GoldBelow, fee)), Custom(VellmarkStory.HarbourOwedAction)),
                    Choice("A tax? For what?", "tax")),
                Node("tax", false, null,
                    "The Ruler's statue. The Ruler's festival. The Ruler's roads. Mostly the Ruler. Now — " + fee + " gold.",
                    Choice("Pay (" + Fee(VellmarkStory.HarbourFee, VellmarkStory.HarbourTax, Economy.CityTax.HarbourDues) + ").", "paid", Cond(Gold(ConditionKind.GoldAtLeast, fee)), Fx(EffectKind.SpendGold, null, fee), Custom(VellmarkStory.HarbourAction)),
                    Choice("I've nothing to pay with.", "broke", Cond(Gold(ConditionKind.GoldBelow, fee)), Custom(VellmarkStory.HarbourOwedAction))),
                Node("paid", false, null,
                    "Welcome to Vellmark, the City of Adventurers. A bed? The Drowned Gull, along the quay. Work? The Guild, up the north road.",
                    Choice("Thanks.", "")),
                Node("broke", false, null,
                    "Nothing? ...Then it goes on the city's books, and the city remembers. Vesna Crane will come asking. Go on — the Drowned Gull lets you wash dishes for a bed.",
                    Choice("Thanks... I think.", "")));
        }

        static DialogueGraph Innkeeper()
        {
            return Graph("c5_innkeeper",
                Node("hello", true, null,
                    "Room upstairs: ten gold, and the city's " + VellmarkStory.InnTax + " on top. Sailors snore, but the beds are dry. No coin? There's always dishes.",
                    Choice("Why does the city take a cut of my bed?", "tax")),
                Node("tax", false, null,
                    "Ask the Magistracy. Better yet — don't. Folk who ask too many questions about the tax stop paying it. One way or another.",
                    Choice("I see.", "")));
        }

        static DialogueGraph Clerk()
        {
            string rq = VellmarkStory.RankQuest, tq = VellmarkStory.TrialQuest;
            int fee = VellmarkStory.TrialFee + VellmarkStory.TrialTax;
            return Graph("c5_guild_clerk",
                // the trial won: hand it in
                NodeFx("trial_done", true, Cond(QS(tq, QuestState.Complete)),
                    "Mira signed your card herself. Rank C. Half the hall bet against you — I'll be drinking for free tonight.",
                    new[] { Fx(EffectKind.CompleteQuest, tq, 0) }, Choice("Glad to help.", "board")),
                Node("board", false, null,
                    "And now the board's yours. On the wall there, by the door to the yard: smugglers, gargoyles, worse. The guild takes its cut, the city takes its tax, you take what's left.",
                    Choice("I'll have a look.", "", null, Fx(EffectKind.StartQuest, VellmarkStory.BoardQuest, 0))),
                Node("trial_on", true, Cond(QS(tq, QuestState.Active)),
                    "The arena's east of here, {epithet}. Mira's waiting at the gate. Try not to bleed on the sand — it's freshly raked.",
                    Choice("On my way.", "")),
                Node("after", true, Cond(QS(tq, QuestState.TurnedIn)),
                    "{Epithet}. Rank C. The board has work for you now — and the tournament wants rank A. Climb.",
                    Choice("Farewell.", "")),
                // registered: offer the trial
                Node("offer", true, Cond(QS(rq, QuestState.TurnedIn)),
                    "{Epithet}. Rank E means rats in cellars. Want better? Pay for a trial: " + VellmarkStory.TrialFee + " gold, and " + VellmarkStory.TrialTax + " Trial Levy for the city. Beat an examiner one on one and you skip straight to C.",
                    Choice("Pay for the trial (" + Fee(VellmarkStory.TrialFee, VellmarkStory.TrialTax, Economy.CityTax.TrialLevy) + ").", "paid", Cond(Gold(ConditionKind.GoldAtLeast, fee)), Fx(EffectKind.SpendGold, null, fee), Fx(EffectKind.SetFlag, VellmarkStory.TrialPaid, 0), Fx(EffectKind.StartQuest, tq, 0)),
                    Choice("I can't afford it.", "free", Cond(Gold(ConditionKind.GoldBelow, fee)), Fx(EffectKind.StartQuest, tq, 0)),
                    Choice("Not now.", "later", null, Custom(VellmarkStory.TrialLaterAction))),
                Node("later", false, null,
                    "Suit yourself. The offer stands — come back when you've the coin and the nerve.",
                    Choice("I will.", "")),
                Node("paid", false, null,
                    "Paid and stamped. Your examiner is Mira Vesk, rank B. She's at the arena gate, east of here. She'll enjoy this more than you will.",
                    Choice("We'll see.", "")),
                Node("free", false, null,
                    "Then talk to Mira yourself, at the arena gate. She's been known to fight for free... when she's bored. She's often bored.",
                    Choice("I'll find her.", "")),
                // not registered yet
                Node("register", true, null,
                    "Adventurers' Guild of Vellmark. Name? ...Papers from another guild? Doesn't matter, we don't read them. Everyone starts at rank E here — dragon-slayers and dishwashers alike.",
                    Choice("Sign me up.", "registered", null, Fx(EffectKind.StartQuest, rq, 0), Custom(VellmarkStory.RegisterAction), Fx(EffectKind.CompleteQuest, rq, 0)),
                    Choice("Not now.", "")),
                Node("registered", false, null,
                    "(Laughter from the benches.) Rank E. Don't mind them. The board's on the wall there: Lord Vaelor's bounty is the big one — don't even look at it. And the Ruler's Day tournament: rank A only. The winner becomes the city's only rank S.",
                    Choice("Rank A, then.", "offer_now")),
                // straight on from registering: the way up (the user, 2026-11-01: the talk goes on to the next quest)
                Node("offer_now", false, null,
                    "Then don't waste a year on rats. Pay for a trial: " + VellmarkStory.TrialFee + " gold, and " + VellmarkStory.TrialTax + " Trial Levy for the city. Beat an examiner one on one and you skip straight to C.",
                    Choice("Pay for the trial (" + Fee(VellmarkStory.TrialFee, VellmarkStory.TrialTax, Economy.CityTax.TrialLevy) + ").", "paid", Cond(Gold(ConditionKind.GoldAtLeast, fee)), Fx(EffectKind.SpendGold, null, fee), Fx(EffectKind.SetFlag, VellmarkStory.TrialPaid, 0), Fx(EffectKind.StartQuest, tq, 0)),
                    Choice("I can't afford it.", "free", Cond(Gold(ConditionKind.GoldBelow, fee)), Fx(EffectKind.StartQuest, tq, 0)),
                    Choice("Not now.", "later", null, Custom(VellmarkStory.TrialLaterAction))));
        }

        static DialogueGraph Mira()
        {
            return Graph("c5_mira",
                Node("beaten", true, Cond(Is(Duels.MiraWonFlag)),
                    "Don't look so pleased. I was going easy. ...Mostly. Go and get your card stamped.",
                    Choice("Good fight.", "")),
                Node("ready", true, Cond(QS(VellmarkStory.TrialQuest, QuestState.Active)),
                    "So you're the newcomer who thinks rank E is beneath them. Fine. One on one, in the arena. Nobody dies — when you hit the sand, you yield.",
                    Choice("Let's go.", "", null, Custom(VellmarkStory.TrialAction)),
                    Choice("Give me a moment.", "")),
                Node("hello", true, null,
                    "Rank E? Then we've got nothing to talk about. Come back when the clerk sends you.",
                    Choice("Farewell.", "")));
        }

        static DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            string path = DlgDir + "/dlg_" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = "dlg_" + id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        static DialogueNode Node(string id, bool entry, DialogueCondition[] conds, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = conds, line = line, choices = choices };
        static DialogueNode NodeFx(string id, bool entry, DialogueCondition[] conds, string line, DialogueEffect[] onEnter, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = conds, line = line, onEnter = onEnter, choices = choices };
        static DialogueChoice Choice(string text, string next, DialogueCondition[] conditions = null, params DialogueEffect[] effects)
            => new DialogueChoice { text = text, next = next, conditions = conditions, effects = effects };
        static DialogueCondition[] Cond(params DialogueCondition[] c) => c;
        static DialogueCondition Is(string flag) => new DialogueCondition { kind = ConditionKind.FlagSet, key = flag };
        static DialogueCondition Gold(ConditionKind kind, int amount) => new DialogueCondition { kind = kind, value = amount };
        static DialogueCondition QS(string q, QuestState s) => new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)s };
        static DialogueEffect Fx(EffectKind kind, string key, int value) => new DialogueEffect { kind = kind, key = key, value = value };
        static DialogueEffect Custom(string action) => new DialogueEffect { kind = EffectKind.Custom, key = action };

        // ---------------------------------------------------------------- people and where they stand

        static NpcDefinition Person(string id, string name, string title, string visual, DialogueGraph dialogue, string service, params object[] sched)
        {
            string path = NpcDir + "/npc_c5_" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (def == null) { def = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(def, path); }
            def.id = "npc_c5_" + id; def.displayName = name; def.title = title; def.height = 1f;
            def.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + visual + ".prefab");
            def.dialogue = dialogue; def.runsService = service ?? "";
            var list = new List<ScheduleEntry>();
            for (int i = 0; i + 2 < sched.Length; i += 3) list.Add(new ScheduleEntry { startHour = System.Convert.ToSingle(sched[i]), spot = (string)sched[i + 1], activity = (string)sched[i + 2] });
            list.Sort((a, b) => a.startHour.CompareTo(b.startHour));   // NpcDefinition.Current needs them in order
            def.schedule = list.ToArray();
            EditorUtility.SetDirty(def);
            return def;
        }

        /// <summary>The four spots (harbourmaster, innkeeper, clerk, Mira), from what the city already has: the arrival
        /// spawn, the Drowned Gull's door spot, the Guild gate spot, the arena landmark.</summary>
        static string[] PlaceSpots(Transform root)
        {
            var parent = root.Find("Spots");
            if (parent == null) { parent = new GameObject("Spots").transform; parent.SetParent(root, false); }
            SpawnPoint arrival = null;   // (SpawnPoint.Find is the runtime registry: empty in the editor)
            foreach (var sp in Object.FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None)) if (sp.id == GameSession.ArriveChapter5) arrival = sp;
            Vector3 pier = arrival != null ? arrival.transform.position + arrival.transform.forward * 4f + arrival.transform.right * 2.5f : Vector3.zero;
            var inn = parent.Find("Spot vm_harbour_inn_door");
            var gate = parent.Find("Spot vm_guild_gate1");
            Vector3 arena = Duels.ArenaCenter, guild = Vector3.zero;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == "guild") guild = new Vector3(l.at.x, 0f, l.at.y);
            Vector3 toGuild = guild - arena; toGuild.y = 0f; toGuild.Normalize();
            return new[]
            {
                Spot(parent, "vm_harbourmaster", pier, arrival != null ? arrival.transform.position : pier),
                Spot(parent, "vm_innkeeper", inn != null ? inn.position + inn.right * 1.6f : pier, inn != null ? inn.position + inn.forward * 4f : pier),
                Spot(parent, "vm_guild_clerk", gate != null ? gate.position + gate.right * 3f : guild, gate != null ? gate.position - gate.forward * 6f : arena),
                Spot(parent, "vm_arena_gate", arena + toGuild * 15f, arena),
                // the harbour guard, beside his line across the arrival pier (City.HarbourGate), facing the boats
                Spot(parent, "vm_pier_guard", City.HarbourGate.LinePoint + new Vector3(0.8f, 0f, 2.2f), City.HarbourGate.LinePoint + Vector3.left * 10f),
            };
        }

        static string Spot(Transform parent, string id, Vector3 at, Vector3 face)
        {
            if (UnityEngine.AI.NavMesh.SamplePosition(at + Vector3.up * 2f, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            var t = parent.Find("Spot " + id);
            var s = t != null ? t.GetComponent<NpcSpot>() : new GameObject("Spot " + id).AddComponent<NpcSpot>();
            s.transform.SetParent(parent, true);
            s.id = id;
            s.transform.position = at + Vector3.up * 0.05f;
            Vector3 d = face - at; d.y = 0f;
            s.transform.rotation = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
            return id;
        }

        static void DropResidents(NpcSpawner spawner, IEnumerable<string> ids)
        {
            var drop = new HashSet<string>(ids);
            var so = new SerializedObject(spawner);
            var arr = so.FindProperty("residents");
            for (int i = arr.arraySize - 1; i >= 0; i--)
            {
                var d = arr.GetArrayElementAtIndex(i).objectReferenceValue as NpcDefinition;
                if (d != null && drop.Contains(d.id)) { arr.GetArrayElementAtIndex(i).objectReferenceValue = null; arr.DeleteArrayElementAtIndex(i); }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddResidents(NpcSpawner spawner, List<NpcDefinition> people)
        {
            var so = new SerializedObject(spawner);
            var arr = so.FindProperty("residents");
            var have = new HashSet<Object>();
            for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var p in people)
            {
                if (have.Contains(p)) continue;
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = p;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
