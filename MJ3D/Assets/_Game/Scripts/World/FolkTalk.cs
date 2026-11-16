using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>
    /// Anyone in a town can be asked the way and the news (the user, 2026-11-01): "Something else..." in their talk
    /// opens "Where should I go next?" — answered from your current quest (its step's person, found in this town, with the
    /// way from where you stand) — and "Heard any news?", the town's own rumours. Towns: Ashvale, Sunwell (the Sunscar),
    /// Saltreach, Vellmark, Emberfall (the Greyspine), the canopy camp. Not the Pit or the galleon.
    /// </summary>
    public static class FolkTalk
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() => DialogueRunner.FolkAnswer = Answer;

        /// <summary>The towns, where people talk, laugh and cough (<see cref="Audio.PeopleSounds"/>).</summary>
        public static bool Town(string scene) =>
            scene == GameSession.TownScene || scene == GameSession.DesertScene || scene == GameSession.CoastScene || scene == GameSession.GreyspineScene ||
            scene == GameSession.CanopyScene || scene == GameSession.VellmarkScene || scene == City.VellmarkInteriors.Scene;

        /// <summary>May this person be asked? (Vellmark's plain folk already talk this way, through TownTalk.)</summary>
        public static bool Offers(NpcBrain n) =>
            n != null && n.Definition != null && n.Definition.dialogue != null && Town(SceneManager.GetActiveScene().name);

        static string Answer(string key, string npcId)
        {
            NpcBrain speaker = null;
            foreach (var n in NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == npcId) speaker = n;
            return key == "news" ? News(npcId) : Next(speaker);
        }

        // ---------------------------------------------------------------- the way

        static string Next(NpcBrain speaker)
        {
            var s = GameSession.Current;
            if (s == null) return null;
            string scene = SceneManager.GetActiveScene().name;
            // Vellmark: the city's own way of giving directions (districts, the square, its people by their day)
            if (scene == GameSession.VellmarkScene || scene == City.VellmarkInteriors.Scene)
            {
                if (!City.TownTalk.QuestTarget(out var to, out var what)) return Idle(scene);
                Vector3 from = City.VellmarkInteriors.Current != null ? City.VellmarkInteriors.Current.CityDoor : speaker != null ? speaker.transform.position : to;
                return City.TownTalk.Directions(from, to, what) + ".";
            }
            QuestProgress pick = null;
            foreach (var q in s.Quests.All)
                if (q.Def != null && (q.State == QuestState.Active || q.State == QuestState.Complete) && (pick == null || (q.Def.main && !pick.Def.main))) pick = q;
            if (pick == null) return Idle(scene);
            string who = null, task = null;
            if (pick.State == QuestState.Complete) who = pick.Def.giver;
            else if (pick.Def.objectives != null)
                for (int i = 0; i < pick.Def.objectives.Length && i < pick.Counts.Length; i++)
                {
                    if (s.Quests.ObjectiveDone(pick, i)) continue;
                    var o = pick.Def.objectives[i];
                    if (o.kind == ObjectiveKind.Talk) who = o.key; else task = o.text;
                    break;
                }
            if (who == null && task == null) who = pick.Def.giver;
            if (who != null)
            {
                NpcBrain target = null;
                foreach (var n in NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == who) target = n;
                if (target == speaker && target != null) return "That'd be me. Go on, then — what is it?";
                if (target != null && speaker != null)
                    return target.DisplayName + "? " + Way(speaker.transform.position, target.transform.position) + (string.IsNullOrEmpty(target.Activity.activity) ? "." : " — " + target.Activity.activity + ", last I saw.");
                return "Whoever you're after for \"" + pick.Def.title + "\", they're not here in " + TownName(scene) + " — not that I've seen.";
            }
            return "\"" + task + "\" — that's your errand, is it? I'd start by asking around. Someone always knows more than they let on.";
        }

        /// <summary>"Head north-east, a hundred paces or so".</summary>
        static string Way(Vector3 from, Vector3 to)
        {
            Vector2 d = new Vector2(to.x - from.x, to.z - from.z);
            float m = d.magnitude;
            if (m < 12f) return "Right over there — look about you";
            string[] compass = { "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east" };
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; if (ang < 0f) ang += 360f;
            int paces = Mathf.RoundToInt(m / 0.75f / 50f) * 50;
            return "Head " + compass[Mathf.RoundToInt(ang / 45f) % 8] + ", " + (paces < 100 ? "not a hundred paces" : paces + " paces or so");
        }

        static string TownName(string scene) =>
            scene == GameSession.TownScene ? "Ashvale" : scene == GameSession.DesertScene ? "Sunwell" : scene == GameSession.CoastScene ? "Saltreach"
            : scene == GameSession.GreyspineScene ? "Emberfall" : scene == GameSession.CanopyScene ? "the camp" : "Vellmark";

        static string Idle(string scene)
        {
            switch (TownName(scene))
            {
                case "Ashvale": return "Nothing pressing? Brannoc at the guild always has work for someone who asks.";
                case "Sunwell": return "Nothing to do? Elder Oshane knows what the village needs. Ask him.";
                case "Saltreach": return "Idle hands? The harbour always wants them. Or the keeper at the lighthouse — he talks to anyone who'll listen.";
                case "Emberfall": return "Looking for work? Bram knows the mountain, and Gerd knows everyone's business.";
                case "the camp": return "Bram's the one to ask. He always knows where a pair of hands is wanted.";
                default: return "Looking for work? Odile Sparrow at the Guild's hall hands it out.";
            }
        }

        // ---------------------------------------------------------------- the news

        static readonly string[] Ashvale =
        {
            "Odo says the Hollow's been quiet. Odo says a lot of things.",
            "There's light in the old orb some nights. Sister Elowen won't talk about it.",
            "Garrick's been at the anvil since before dawn. Something's coming, or he thinks it is.",
            "They say the spiders in the Hollow have a queen. Big as a cart, they say.",
            "Marta's stew is the same as yesterday's. That's the news.",
        };
        static readonly string[] Sunwell =
        {
            "The wells are lower every year. Talo counts every bucket now.",
            "A caravan came through from the east, short two camels and a driver.",
            "The temple in the dunes hums at night, the elder says. Nobody goes to listen.",
            "Sandstorms twice this week. The scouts say there's worse out past the red rocks.",
            "Pell's prices went up again. The road's dangerous, he says. The road's always dangerous.",
        };
        static readonly string[] Saltreach =
        {
            "Boats come back lighter than they went out. The sea's taking its share.",
            "The lighthouse went dark three nights running. The keeper swears it wasn't him.",
            "Someone saw lights out on the water, low, moving against the wind.",
            "Fish are scarce and salt's dear. Saltreach lives on both.",
            "Captain Holt's looking for hands. Not many want to go where she's going.",
        };
        static readonly string[] Emberfall =
        {
            "The mine's been shut since the collapse. Some say the dead still dig.",
            "Snow came early on the pass. Bram won't take anyone up without a fur.",
            "The tower mage hasn't come down in a week. Lights up there all night.",
            "Refugees keep coming over from the lowlands, with stories nobody wants to believe.",
            "Odran's forge burns blue some nights. Crystal dust, he says, and won't say where from.",
        };
        static readonly string[] Camp =
        {
            "Kip's been running messages since dawn. Something's moving below the trees.",
            "Fenn says the boats will hold. Fenn says that about every boat.",
            "Dora's stretching the stew again. More mouths every week.",
            "The patrols on the river have doubled. White-and-gold, all of them.",
            "Nobody sleeps well up here. The wind in the canopy sounds like voices.",
        };
        static readonly string[] Vellmark =
        {
            "The Magistracy raised the bread tax again. Lowtown's going hungry, and the Guild's busy.",
            "Ruler's Day's coming. The arena's never been so full of fools with swords.",
            "Somebody's been taking folk from the Rookery at night. Nobody says it out loud.",
            "Crystal carts go north on the high road, sealed, under guard. Nobody knows what for.",
            "The bell-ringer swears there's something nesting in the Cathedral tower.",
        };

        static string News(string npcId)
        {
            string town = TownName(SceneManager.GetActiveScene().name);
            // Emberfall's people each have their own twenty tales, and tell one not told yet (2026-11-16)
            if (town == "Emberfall") { string tale = Mountain.EmberfallTales.Next(npcId); if (tale != null) return tale; }
            var pool = town == "Ashvale" ? Ashvale : town == "Sunwell" ? Sunwell : town == "Saltreach" ? Saltreach : town == "Emberfall" ? Emberfall : town == "the camp" ? Camp : Vellmark;
            int day = GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.Day : 0;
            return pool[City.TownTalk.Hash(npcId + "/" + day) % pool.Length];
        }
    }
}
