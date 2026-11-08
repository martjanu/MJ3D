using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Vellmark's ordinary people (2026-10-31): anyone in the city without a scripted talk can be spoken to. Each has a
    /// manner of their own that stays the same (a hash of their id): a few won't stop for you; the rest pass the time,
    /// tell you the news, and when you ask the way they answer like people do — some know and tell you, some mark it on
    /// your map of the city, some haven't a clue, some won't help. You can ask them the way to the inns, the Guild, the
    /// market (and the map seller), the Arena, the smithy, the harbour, the Cathedral, the Magistracy — or to wherever
    /// your current quest wants you. The talk is a <see cref="DialogueGraph"/> built when you speak to them.
    /// </summary>
    public static class TownTalk
    {
        /// <summary>A place you can ask the way to: a landmark's id, or one of the specials.</summary>
        public const string Inn = "inn", Market = "market", Harbour = "harbour", QuestPlace = "quest";
        public const string PinPrefix = "vm_pin_";
        /// <summary>The market square stalls' shops (built by the editor's VellmarkMarket): their keepers count as traders.</summary>
        public const string StallShopPrefix = "shop_vm_stall_";
        static DialogueGraph last;

        public static void Register()
        {
            NpcBrain.FallbackTalk = For;
            foreach (var key in Places) { string k = key; DialogueActions.Register(PinAction(k), () => Pin(k)); }
        }

        public static void Unregister()
        {
            if (NpcBrain.FallbackTalk == (System.Func<NpcBrain, DialogueGraph>)For) NpcBrain.FallbackTalk = null;
            foreach (var key in Places) DialogueActions.Unregister(PinAction(key));
            if (last != null) { Object.Destroy(last); last = null; }
        }

        static readonly string[] Places = { Inn, "guild", QuestPlace, Market, "arena", "smithy", Harbour, "cathedral", "magistracy" };
        static string PinAction(string key) => "vm_tt_pin_" + key;

        // ---------------------------------------------------------------- who they are

        /// <summary>A stable number for this person (and this question): their manner never changes between talks.</summary>
        public static int Hash(string s)
        {
            unchecked
            {
                int h = 23;
                if (s != null) foreach (char c in s) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }

        public enum Manner { Silent, Helpful, MapMarker, Curt, Unhelpful }

        /// <summary>How this person treats a stranger who stops them. Guards always answer; traders always talk.</summary>
        public static Manner MannerOf(string id, string role)
        {
            int h = Hash(id) % 10;
            if (IsGuard(role)) return h < 3 ? Manner.Curt : Manner.Helpful;
            if (role == "Merchant") return h < 5 ? Manner.Helpful : Manner.MapMarker;
            if (h < 2) return Manner.Silent;
            if (h < 3) return Manner.Unhelpful;
            if (h < 5) return Manner.Curt;
            if (h < 7) return Manner.MapMarker;
            return Manner.Helpful;
        }

        static bool IsGuard(string role) => role != null && role.EndsWith("Guard");

        /// <summary>Whether they know the way there (guards know everything; visitors know little).</summary>
        public static bool Knows(string id, string role, string place)
        {
            int chance = IsGuard(role) ? 100 : role == "Visitor" ? 35 : role == "Beggar" ? 70
                       : role == "Dockhand" || role == "Sailor" ? (place == Harbour || place == Inn ? 100 : 60) : role == "Merchant" ? 85 : 75;
            if (place == QuestPlace) chance -= 15;   // a stranger's errand: fewer have heard of it
            return Hash(id + "/" + place) % 100 < chance;
        }

        // ---------------------------------------------------------------- the talk

        public static DialogueGraph For(NpcBrain npc)
        {
            if (npc == null || npc.Definition == null) return null;
            if (last != null) Object.Destroy(last);
            var d = npc.Definition;
            string id = d.id, role = !string.IsNullOrEmpty(d.runsService) && d.runsService.StartsWith(StallShopPrefix) ? "Merchant" : d.title ?? "";
            bool indoors = VellmarkInteriors.IsIndoors(npc);   // the people in a building's room always help (the user, 2026-11-01)
            var manner = indoors ? Manner.Helpful : MannerOf(id, role);
            var g = ScriptableObject.CreateInstance<DialogueGraph>();
            g.id = "towntalk_" + id;
            g.hideFlags = HideFlags.DontSave;
            var nodes = new List<DialogueNode>();
            if (manner == Manner.Silent)
            {
                nodes.Add(Node("start", true, Pick(id, Silent), null));
                g.nodes = nodes.ToArray();
                return last = g;
            }
            nodes.Add(indoors
                ? Node("start", true, Greeting(id, role, manner),
                    Choice("Where should I go next?", "w_" + QuestPlace),
                    Choice("Can you tell me the way?", "ways1"),
                    Choice("What's the news in town?", "news"),
                    Choice("Goodbye.", ""))
                : Node("start", true, Greeting(id, role, manner),
                Choice("Can you tell me the way?", "ways1"),
                Choice("What's the news in town?", "news"),
                Choice("Goodbye.", "")));
            nodes.Add(Node("news", false, Pick(id + "/news/" + Day, News),
                Choice("Anywhere a body can try their luck?", "luck"),
                Choice("Can you tell me the way somewhere?", "ways1"),
                Choice("Goodbye.", "")));
            // Bones, the dice den (backlog 54): whoever you ask has heard of it; asking starts "Try Your Luck"
            var luck = Node("luck", false, Pick(id + "/luck", Luck),
                Choice("Can you tell me the way somewhere?", "ways1"),
                Choice("Goodbye.", ""));
            luck.onEnter = new[] { Custom(BonesGame.RumourAction) };
            nodes.Add(luck);
            nodes.Add(Node("ways1", false, manner == Manner.Unhelpful ? Pick(id, WaysUnhelpful) : "Where to?",
                Choice("An inn — somewhere to sleep.", "w_" + Inn),
                Choice("The Adventurers' Guild.", "w_guild"),
                Choice("Somewhere else...", "ways2")));
            nodes.Add(Node("ways2", false, "Where, then?",
                Choice("Where I'm meant to go next.", "w_" + QuestPlace),
                Choice("The market — and someone who sells maps.", "w_" + Market),
                Choice("Somewhere else...", "ways3")));
            nodes.Add(Node("ways3", false, "Go on.",
                Choice("The Arena.", "w_arena"),
                Choice("A smithy.", "w_smithy"),
                Choice("Somewhere else...", "ways4")));
            nodes.Add(Node("ways4", false, "Anywhere else?",
                Choice("The harbour.", "w_" + Harbour),
                Choice("The Cathedral. Or the Magistracy.", "w_cathedral"),
                Choice("Never mind.", "")));
            var npcPos = indoors ? VellmarkInteriors.Current.CityDoor : npc.transform.position;   // indoors: from the building's door
            foreach (var place in Places)
            {
                if (place == "magistracy") continue;   // asked together with the Cathedral (one choice: both answered)
                string line = Answer(npc, id, role, manner, place, npcPos, out bool pins);
                if (place == "cathedral") line += " " + Answer(npc, id, role, manner, "magistracy", npcPos, out bool pins2).Replace("Give me your map — ", "");
                var n = Node("w_" + place, false, line,
                    Choice("Thanks. One more thing...", "ways1"),
                    Choice("Goodbye.", ""));
                if (pins) n.onEnter = place == "cathedral" ? new[] { Custom(PinAction("cathedral")), Custom(PinAction("magistracy")) } : new[] { Custom(PinAction(place)) };
                nodes.Add(n);
            }
            g.nodes = nodes.ToArray();
            return last = g;
        }

        static int Day => GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.Day : 0;

        static string Answer(NpcBrain npc, string id, string role, Manner manner, string place, Vector3 from, out bool pins)
        {
            pins = false;
            if (manner == Manner.Unhelpful) return Pick(id + place, Unhelpful);
            if (!Where(place, from, out var to, out string what))
                return place == QuestPlace ? "Your errand? Couldn't say — you'd best tell me what you're after first. Try the Guild, they hand out the work."
                                           : "Couldn't tell you.";
            if (!VellmarkInteriors.IsIndoors(npc) && !Knows(id, role, place)) return Pick(id + place, DontKnow).Replace("{what}", what);
            string way = Directions(from, to, what);
            if (manner == Manner.Curt) return Cap(way) + ".";
            if (manner == Manner.MapMarker)
            {
                if (VellmarkChart.HeroHasMap()) { pins = true; return "Give me your map — there, marked. " + Cap(Route(way)) + "."; }
                return Cap(way) + ". You want a map of the city — Hob Pennywort sells them at his stall in the market square.";
            }
            string extra = place == Market ? " Hob Pennywort's stall sells maps of the city, if you're lost — and you look it." : place == Inn ? " Tell them I sent you; it won't help, but tell them." : "";
            return Pick(id + "/lead", Lead) + Cap(way) + "." + extra;
        }

        /// <summary>Where a place is, seen from <paramref name="from"/>: the nearest inn, a landmark, your quest's person.</summary>
        public static bool Where(string place, Vector3 from, out Vector3 at, out string what)
        {
            at = from; what = place;
            switch (place)
            {
                case Inn:
                {
                    float best = float.MaxValue; bool found = false;
                    foreach (var l in VellmarkMap.Landmarks)
                        if (l.id == "harbour_inn" || l.id == "market_inn" || l.id == "guild_inn")
                        {
                            var p = new Vector3(l.at.x, 0f, l.at.y);
                            float dd = (p - from).sqrMagnitude;
                            if (dd < best) { best = dd; at = p; what = Strip(l.name); found = true; }
                        }
                    return found;
                }
                case Market: at = new Vector3(VellmarkMap.Statue.x, 0f, VellmarkMap.Statue.y); what = "the Market Square"; return true;
                case Harbour: at = new Vector3(VellmarkMap.Quay.x, 0f, VellmarkMap.Quay.y); what = "the harbour"; return true;
                case QuestPlace: return QuestTarget(out at, out what);
            }
            foreach (var l in VellmarkMap.Landmarks)
                if (l.id == place) { at = new Vector3(l.at.x, 0f, l.at.y); what = (l.id == "smithy" ? "the smithy" : l.name.StartsWith("The ") ? "the " + l.name.Substring(4) : "the " + l.name); return true; }
            return false;
        }

        static string Strip(string n) { int i = n.IndexOf(" ("); return i > 0 ? n.Substring(0, i) : n; }

        /// <summary>The person your current quest sends you to (a main quest first): who to talk to, or who gave it.</summary>
        public static bool QuestTarget(out Vector3 at, out string what)
        {
            at = Vector3.zero; what = null;
            var s = GameSession.Current;
            if (s == null) return false;
            QuestProgress pick = null;
            foreach (var q in s.Quests.All)
                if (q.Def != null && (q.State == QuestState.Active || q.State == QuestState.Complete) && (pick == null || (q.Def.main && !pick.Def.main))) pick = q;
            // out in the city: the step itself (a person, a job's site, a spot), as the quest arrows have it
            if (pick != null && VellmarkManager.Current != null && QuestWaypoint.Where(pick, out at, out what))
            {
                if (string.IsNullOrEmpty(what)) what = "the place for \"" + pick.Def.title + "\"";
                return true;
            }
            string npcId;
            if (pick != null)
            {
                npcId = pick.Def.giver;
                if (pick.State == QuestState.Active && pick.Def.objectives != null)
                    foreach (var o in pick.Def.objectives) if (o.kind == ObjectiveKind.Talk && !string.IsNullOrEmpty(o.key)) { npcId = o.key; break; }
            }
            else npcId = VellmarkStory.NextLead(out _);   // nothing on: whoever gives the next work
            if (string.IsNullOrEmpty(npcId)) return false;
            foreach (var n in NpcBrain.All)
                if (n != null && n.Definition != null && n.Definition.id == npcId)
                {
                    // someone in this very room: right here (their position is the room's, not the city's)
                    at = VellmarkInteriors.IsIndoors(n) ? VellmarkInteriors.Current.CityDoorOf(n.transform.position) : n.transform.position;
                    what = n.DisplayName + (string.IsNullOrEmpty(n.Definition.title) ? "" : ", the " + n.Definition.title.ToLowerInvariant());
                    return true;
                }
            // indoors: the city's people, by their schedules
            if (VellmarkInteriors.Current != null && VellmarkInteriors.Current.CityPosition(npcId, out at, out what)) return true;
            if (VellmarkInteriors.IndoorHosts.TryGetValue(npcId, out var building))
                foreach (var l in VellmarkMap.Landmarks) if (l.id == building) { at = new Vector3(l.at.x, 0f, l.at.y); what = l.name; return true; }
            return false;
        }

        /// <summary>Where directions are given from: the hero, or the door of the building they're inside.</summary>
        static Vector3 Here()
        {
            if (VellmarkInteriors.Current != null) return VellmarkInteriors.Current.CityDoor;
            var hero = Player.Hero.Current;
            return hero != null ? hero.transform.position : Vector3.zero;
        }

        /// <summary>"head north-east, past the market square — two hundred paces or so, in the Guild Quarter".</summary>
        public static string Directions(Vector3 from, Vector3 to, string what)
        {
            Vector2 d = new Vector2(to.x - from.x, to.z - from.z);
            float m = d.magnitude;
            if (m < 18f) return what + "? You're practically standing in it — look about you";
            string[] compass = { "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east" };
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; if (ang < 0f) ang += 360f;
            string dir = compass[Mathf.RoundToInt(ang / 45f) % 8];
            int paces = Mathf.RoundToInt(m / 0.75f / 50f) * 50;
            string far = m > 220f ? "right across town" : paces < 100 ? "not a hundred paces" : paces + " paces or so";
            string past = "";
            var sq = VellmarkMap.Statue;
            Vector2 a = new Vector2(from.x, from.z), b = new Vector2(to.x, to.z);
            if (Vector2.Distance(a, sq) > 40f && Vector2.Distance(b, sq) > 40f && VellmarkMap.DistToPolyline(new[] { a, b }, sq, out _, out _) < 45f) past = ", past the statue in the square";
            var district = VellmarkMap.DistrictAt(b);
            string dn = VellmarkMap.DistrictName(district);
            if (dn.StartsWith("The ")) dn = "the " + dn.Substring(4);
            string inDistrict = district != VellmarkMap.District.None && district != VellmarkMap.DistrictAt(a) ? ", in " + dn : "";
            return what + "? Head " + dir + past + " — " + far + inDistrict;
        }

        /// <summary>The way without its "the Guild? " opening (when it's already been named).</summary>
        static string Route(string way) { int i = way.IndexOf("? "); return i >= 0 ? way.Substring(i + 2) : way; }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        static void Pin(string place)
        {
            var s = GameSession.Current;
            var hero = Player.Hero.Current;
            if (s == null) return;
            if (!Where(place, Here(), out var at, out _)) return;
            s.Flags.SetNumber(PinPrefix + place + "_x", Mathf.RoundToInt(at.x));
            s.Flags.SetNumber(PinPrefix + place + "_z", Mathf.RoundToInt(at.z));
            s.Flags.Set(PinPrefix + place, true);
            Core.UIMessageEvent.Show("Marked on your map of Vellmark (Tab).", new Color(0.9f, 0.85f, 0.6f));
        }

        static DialogueNode Node(string id, bool entry, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = new DialogueCondition[0], line = line, choices = choices ?? new DialogueChoice[0], onEnter = new DialogueEffect[0] };
        static DialogueChoice Choice(string text, string next) => new DialogueChoice { text = text, next = next, conditions = new DialogueCondition[0], effects = new DialogueEffect[0] };
        static DialogueEffect Custom(string key) => new DialogueEffect { kind = EffectKind.Custom, key = key };

        // ---------------------------------------------------------------- what they say

        static string Greeting(string id, string role, Manner manner)
        {
            if (manner == Manner.Curt) return Pick(id, Curt);
            switch (role)
            {
                case "City Guard": case "Magistracy Guard": case "Levy Guard": return Pick(id, Guard);
                case "Merchant": return Pick(id, Merchant);
                case "Dockhand": case "Sailor": return Pick(id, Dock);
                case "Beggar": return Pick(id, Beggar);
                case "Visitor": return Pick(id, Visitor);
                default: return Pick(id, Folk);
            }
        }

        static string Pick(string seed, string[] lines) => lines[Hash(seed) % lines.Length];

        static readonly string[] Silent =
        {
            "They look straight through you and keep walking.",
            "A shake of the head, eyes down, and they're past you.",
            "\"Not now.\" They don't even slow down.",
            "They clutch their bag a little tighter and hurry on.",
        };
        static readonly string[] Curt = { "What?", "Make it quick.", "Yes?", "I've places to be. What is it?" };
        static readonly string[] Folk =
        {
            "Morning. You've the look of somebody fresh off a boat.",
            "Mind the cobbles, they're slick by the gutters. Something you need?",
            "Another adventurer. The city's full of you lot. Well — what is it?",
            "Lovely day for it, whatever it is. Can I help you?",
            "You're not from round here. Lost?",
        };
        static readonly string[] Dock = { "Mind your feet, there's rope everywhere. What d'you want?", "If you're looking for work, the harbourmaster's the one to ask. If not — yes?", "Smell that? Fish, tar and taxes. Welcome to Vellmark." };
        static readonly string[] Guard = { "Keep it moving, keep it peaceful. What do you need?", "Papers are the Magistracy's business, not mine. Something else?", "Trouble? No? Then what?" };
        static readonly string[] Merchant = { "Come, look, no charge for looking! The tax is only on the buying.", "Best prices on the square — before the levy, anyway.", "Ah, a customer! Or a lost soul. Either way, hello." };
        static readonly string[] Beggar = { "Spare a copper? No? Then spare a word, it's cheaper.", "I know every lane in this city. Knowing's all I've got left." };
        static readonly string[] Visitor = { "Don't ask me, I only got here yesterday myself.", "Isn't it grand? I keep getting lost." };
        static readonly string[] Lead = { "", "Easy. ", "Right — ", "Let me think... ", "Ah, that's simple. " };
        static readonly string[] DontKnow =
        {
            "{what}? Couldn't tell you, sorry. I keep to my own streets.",
            "Never been. Ask somebody else.",
            "Hmm. No, I don't rightly know. A guard might.",
            "No idea, friend. I'm no use to you there.",
        };
        static readonly string[] Unhelpful = { "Do I look like a signpost? Ask a guard.", "Find it yourself. Everyone else did.", "Pay me and maybe I'll remember. No? Then I don't." };
        static readonly string[] WaysUnhelpful = { "Depends. Where?", "...Go on, then. Where?" };
        static readonly string[] Luck =
        {
            "Luck? Bones, then. A cellar off a Rookery lane near the Black Market — two dice against the house. After dark only. You didn't hear it from me.",
            "There's a door down into a cellar in the Rookery. Grub minds it at night. Dice, and no tax on the winnings, because there's no winnings on paper.",
            "Bones. Vesper Kine's place, under the Rookery. Go after dusk and get out when the Cathedral bells ring — the Watch comes down at a quarter past.",
        };
        static readonly string[] News =
        {
            "Ruler's Day's coming. The whole city fills up for the tournament — the inns double their tax for it.",
            "They put another levy on lamp oil. They'll tax the dark next.",
            "The Governor — Lady Dorr — spoke under Aurelian Vane's statue again. All very fine. Bread still went up.",
            "Rennick Hale's the city's champion. His father's statue is on the Avenue of Heroes. Big shoes.",
            "Stay out of the Rookery after dark. There's a market there that isn't on any map — and people who aren't either.",
            "The Guild takes everyone at rank E, whatever you did before. Pay for a trial if you're in a hurry.",
            "Fog came in off the sea three nights running. Fishermen don't like it. Say it's not natural.",
            "Somebody's been taking people out of Lowtown. Grey wagons, at night. Nobody official wants to hear about it.",
            "Sell your junk to Dorrin Vale at the square — he buys anything. The Trade Levy takes its bite, mind.",
            "The Cathedral bells are cracked. Have been for years. The repairs tax goes somewhere, just not to the bells.",
        };
    }
}
