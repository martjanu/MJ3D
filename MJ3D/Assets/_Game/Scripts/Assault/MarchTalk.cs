namespace Ashvale.Assault
{
    /// <summary>
    /// The Three talking as they walk (design §15: about 15 short exchanges along the way, over their heads; the game
    /// doesn't stop): about the dead, the jungle, the plan, small jokes. Each exchange is said once, when the walkers
    /// reach its point on the route (<see cref="JungleWalker"/>). The lines are Claude's; the user corrects them.
    /// </summary>
    public static class MarchTalk
    {
        public struct Say { public string who, line; public Say(string w, string l) { who = w; line = l; } }

        static Say S(string who, string line) => new Say(who, line);

        /// <summary>Day 1, the river lowlands: one exchange per route stop (the stop's index), in order.</summary>
        public static readonly Say[][] Lowlands =
        {
            new[] { S("Vaelor", "Stay out of the deep water. Anything that floats and has eyes, isn't a log."), S("Ezra", "And if it's a log with eyes?") },
            new[] { S("Ezra", "I've been bitten eleven times. I'm counting."), S("Nyx", "You're counting out loud.") },
            new[] { S("Nyx", "Dora would hate this. Wet feet, no kitchen."), S("Ezra", "Dora would cook the crocodile."), S("Vaelor", "...She would.") },
            new[] { S("Ezra", "Leeches. On my legs. Why is it always my legs?"), S("Nyx", "They know quality.") },
            new[] { S("Nyx", "Mosquitoes the size of my hand. If you start shivering, tell me. There's a leaf for it."), S("Ezra", "A leaf. For a fever. Out here.") },
            new[] { S("Ezra", "When we're done I'm sleeping on a ship for a month. Dry. Upright. No trees."), S("Vaelor", "Ships are mostly trees.") },
            new[] { S("Vaelor", "The bank rises ahead. We camp up there, above the water.") },
        };

        /// <summary>Day 2, the high forest and the ridge.</summary>
        public static readonly Say[][] HighForest =
        {
            new[] { S("Vaelor", "Higher ground today. Drier. The cats like it too."), S("Ezra", "Cats. Big cats?"), S("Nyx", "Don't look behind you.") },
            new[] { S("Nyx", "Someone built here. Long before the Capital. Look at the stone."), S("Vaelor", "An older kingdom. Nobody remembers its name.") },
            new[] { S("Ezra", "If one more snake drops on me I'm going back to the swamp."), S("Nyx", "That's two snakes. You were asleep for the first.") },
            new[] { S("Vaelor", "The ridge is close. From there you'll see it. Don't let it frighten you."), S("Ezra", "Too late.") },
            new[] { S("Nyx", "Beetles. Don't hit the shell, hit underneath. Or let him burn them."), S("Vaelor", "With pleasure.") },
            new[] { S("Ezra", "Tomas taught me a knot for this. For hanging a pack off a branch."), S("Nyx", "...Show me tonight."), S("Ezra", "Tonight.") },
            new[] { S("Vaelor", "Down to the shore by dusk. No fire tonight. They'll be watching the water.") },
        };
    }
}
