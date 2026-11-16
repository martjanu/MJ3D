using System.Collections.Generic;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// What Emberfall's people have to tell (the user, 2026-11-16: "an NPC must have a big base of things to tell, and
    /// seldom repeat what was told"): twenty tales each, their own, asked for with "Heard any news?"
    /// (<see cref="FolkTalk"/>). One not yet told is picked each time; what was told is kept in the save (a bit per
    /// tale, <c>ch8_tales_</c> + the person's id), and only when all twenty are told does the round begin again, never
    /// with the one just heard. The tales keep to what each can know: they hint at the Three, they don't give the secret
    /// room away, and nobody knows what the government does with the crystal.
    /// </summary>
    public static class EmberfallTales
    {
        public const string ToldPrefix = "ch8_tales_", LastPrefix = "ch8_tale_last_";

        static readonly Dictionary<string, string[]> tales = new Dictionary<string, string[]>
        {
            { GreyspineStory.WrenNpc, new[]
            {
                "My brother could fold the air at twelve. One step from the well to the tower door. Master Ilvane pretended not to be impressed.",
                "Our mother kept bees up here. Bees, at this height. They died every winter and she started again every spring.",
                "I was nine when Vaelor left. He said a month. I kept his bed made for a year.",
                "People ask if I'm as good as he was. I'm not. I'm more careful, which is worth more than they think.",
                "The posters came up with a salt merchant. Three faces. I knew one of them before I could read the words under it.",
                "Vaelor hated the cold. A mountain boy who hated the cold. He said the first thing he'd do with magic was never have chilblains again.",
                "He drew maps of everything. The village, the mine, the passes. Said a place isn't yours till you can draw it from memory.",
                "Mother's medallion had a crack across the back. He wore it anyway. Said a thing that's been broken once knows how to hold.",
                "The house they gave you was a shepherd's. He went down to the lowlands for a wife and didn't come back. That's most of our empty houses.",
                "I practise on the lake ice at night. If something goes wrong, there's only the fish to tell.",
                "The lowlanders think mages are born. We aren't. We're taught, here, by a bad-tempered old man with a stick.",
                "When the mine was open you could hear the hammers from my window. I thought everyone's home sounded like that.",
                "They took Hilde's husband for the mine. Said it was a levy, two years. That was six years ago.",
                "I wrote to my brother every month for three years and sent none of it. Where would I send it?",
                "The crystal makes my teeth ache. Ilvane says that's sense, not weakness. I'm not sure he's right.",
                "You walk like someone who's been hunted. I'm not asking. I'm only saying it shows.",
                "Nobody here says the word 'rebel'. We say 'the ones who left'. It's safer, and it's kinder.",
                "Vaelor taught me to read weather off the high crossing. A clean edge on the ridge at dusk: don't go up tomorrow.",
                "I want to do something that matters. Mending frostbite and lighting lamps matters, I know. It isn't what I meant.",
                "If you meet a man who folds the air and frowns while he does it, tell him his sister is taller than him now.",
            } },
            { GreyspineStory.BramNpc, new[]
            {
                "Forty winters I've walked these mountains. The mountain's tried to kill me every one of them. Nothing personal in it.",
                "Never trust blue ice with your weight and never trust white ice with your eyes. That's half of what I know.",
                "I took a magistrate's surveyor up once. He wanted to measure the peak. The peak didn't want measuring. I brought back his instruments.",
                "A yeti's no monster. It's an animal with a bad temper and a long memory. Go round it and it'll forget you by spring.",
                "You can tell a blizzard's coming when the rams come down. They're never wrong. I am, sometimes.",
                "The high crossing takes one in three who try it without the gear. With the gear, one in ten. Those are good odds, up here.",
                "My father guided before me. He's still up there, under the second ice wall. I nod when I pass.",
                "Wet kills quicker than cold. A dry man at dusk is better off than a soaked one at noon.",
                "The springs with moss on them are sweet. The ones with nothing growing, leave alone. The mine got into the rock.",
                "Lowlanders ask why we stay. I ask them why they'd live somewhere a man can walk in on you without being out of breath.",
                "I've carried eleven people down off that crossing. Seven of them alive. I count all eleven.",
                "A fire, three sticks, your back to a rock. I've slept through worse nights than this on less.",
                "The old road round the mountains is easy walking. That's why the soldiers like it.",
                "Vaelor Morne asked me about the far edge when he was a boy. Every ledge. I thought he was only curious.",
                "Snow goggles. People laugh at them till the second day, when they can't open their eyes.",
                "There was a lake where the mine's spoil heap is. I caught my first trout in it. Violet mud, now.",
                "Rope's cheap. A man who won't carry rope has decided his neck's cheap too.",
                "The mountain's quiet this year. No avalanches to speak of. I don't like it when it saves things up.",
                "I don't guide any more. My knees decided that, not me. Now I write lists for people with better knees.",
                "If you get over, don't look back from the far edge. It looks closer than it is, and that's when men turn round.",
            } },
            { GreyspineStory.HildeNpc, new[]
            {
                "Wolf for the lining, bear for the weight, ram's fleece where it touches skin. That's a cloak that'll bury you warm.",
                "My mother stitched with bone needles. I use steel. She'd say that's why my seams don't sing.",
                "Yeti fur doesn't hold frost. Shake it and it falls off like flour. I've made one cloak of it in my life.",
                "They took my Aldric for the mine. A levy, the clerk said, and smiled. I've still got the paper.",
                "A cat pelt's the softest thing on this mountain and tears if you look at it wrong. Mittens, only.",
                "You can tell a lowlander's coat by the buttons. Buttons! As if your fingers will work up there.",
                "I sew for the refugees for nothing. Don't tell Gerd, he'll say I'm ruining trade.",
                "Fur wants fat worked into it or it cracks by midwinter. I use ram tallow. It smells. You stop minding.",
                "The girl Wren came to me for a cloak in her brother's colour. I didn't ask why. I matched it exactly.",
                "Every winter I say it's my last at this bench. Then somebody comes in blue to the ears.",
                "The crystal dust got into the pelts when the mine ran. Whole bales gone grey and brittle. We burned them.",
                "Aldric carved the handle of these shears. I've had the blades replaced twice. They're still his shears.",
                "A hat's worth two shirts. All your warmth goes out of the top of you, like a chimney.",
                "The soldiers who came for the levy wore wool. Good wool. They were shivering by the well and too proud to ask.",
                "Bears are fat this year. That means a hard winter or a good autumn, and it was a poor autumn.",
                "I can't make you brave. I can make it so that being brave doesn't cost you your toes.",
                "There's a way of tying a cloak so the wind can't get its fingers in. Come here. No, like this.",
                "My grandmother dressed the guides that found the high crossing. That's how long we've been at this.",
                "If you find anything of the men they took down there, anything with a name on it, bring it to me first.",
                "Boots before cloak. Always. A warm man who can't walk is a warm corpse by morning.",
            } },
            { GreyspineStory.OdranNpc, new[]
            {
                "Mountain iron's poor stuff till you've folded it nine times. Then there's nothing better this side of the sea.",
                "I shod the mine's ponies for eleven years. They went down sleek and came up blind. I shod them anyway.",
                "A crampon that breaks kills you slower than a rope that breaks. Gives you time to think about who made it.",
                "The forge burns blue when there's crystal in the charcoal. I sieve it three times. It still gets in.",
                "They wanted chains from me. Ankle chains, by the gross. I said the forge was cold. It was cold for a month.",
                "Silver's too soft for tools and too dear for nails. Good for one thing: it doesn't mind the frost.",
                "My father's anvil came up the mountain on a sledge pulled by eight men. It's not going down again.",
                "An ice axe wants a pick you can shave with and a shaft you can lean your life on. Most people get one of the two.",
                "I can tell who made a blade by how it rings. Lowland work rings like a dropped pan.",
                "Stone picks bounce off silver. People don't believe me till they've jarred their teeth loose.",
                "The grey soldiers carried swords with no maker's mark. A smith who won't sign his work knows what it's for.",
                "Vaelor Morne came in here as a boy and lit my forge by looking at it. I told him to get out and come back when he could do it properly.",
                "Pitons. Dull little things. I make them better than my swords, because nobody thanks you for a piton unless it holds.",
                "The bellows-boy I had went down to Vellmark. Says he's a locksmith. A locksmith. Nine years I taught him.",
                "Quench in snowmelt, not well water. The well's got something in it since the mine. Makes the edge brittle.",
                "Every winter the hinges in this village freeze and every winter I'm the most popular man in it for a week.",
                "There's iron left in the old mine, good veins of it, and nobody'll go down. I don't blame them. I still want the iron.",
                "I don't make arrowheads any more. No reason. I just stopped being asked, and then I stopped wanting to.",
                "You want to know a man, look at his tools. Yours have been used hard and looked after. That'll do.",
                "Bring me ore and I'll make you something that comes back down the mountain with you.",
            } },
            { GreyspineStory.SefaNpc, new[]
            {
                "Rope's alive. It stretches, it sulks, it dries out. Treat it like a mule and it'll treat you like one.",
                "The goggles are slate with a slit cut in them. Ugly. My grandmother's pattern. Nobody's improved on it.",
                "A gas mask's a wet rag and a prayer, mostly. Mine have charcoal in them. That's the difference between a cough and a funeral.",
                "I learned knots from a sailor who'd come as far from the sea as he could get. He never said why.",
                "People pay for the cloak and haggle over the rope. The rope's the one they'll be hanging from.",
                "I map by counting steps. Four thousand to the mine mouth. Never drew a line in my life I hadn't walked.",
                "The miners made their own charts, on rag, and hid them from the overseers. I've seen two. Beautiful things.",
                "Wolf gut makes the best lashing. Don't make that face. You'll be glad of it at the ice wall.",
                "I was in the mine once. As a girl, on a dare. Twenty paces. I can still smell it.",
                "There's bad air in the low drifts. Yellow, and it sits. If your lamp gutters, you've already stayed too long.",
                "Vaelor used to buy cord from me and never say what for. Miles of it, over the years.",
                "Hemp for rope, flax for thread, nettle if you're desperate. We've been desperate. Nettle's not so bad.",
                "A knot you can't untie with cold hands is the wrong knot, however well it holds.",
                "I don't like the tower. Nothing against Ilvane. I just don't like a building that hums.",
                "The refugee woman, Agna. She flinches at the sound of chain. I keep mine wrapped in sacking now.",
                "Everything I make is for getting somebody home. I've never once sold a thing for getting somebody there.",
                "Test a rope by hanging on it over something soft. Then test it again over something that isn't.",
                "The government's surveyors bought six of my masks and never paid. I count that as a fair price for them leaving.",
                "Snow blindness doesn't hurt till the night after. Then it's like sand under the lids for three days.",
                "If you're going down the far side, double the rope and leave it. A man who goes back for his rope gets neither.",
            } },
            { GreyspineStory.IlvaneNpc, new[]
            {
                "Magic is attention, held. Everything else is ornament. Most of my pupils wanted the ornament.",
                "The crystal doesn't make power. It bends it, the way water bends a stick. One should ask what it's being bent toward.",
                "I have taught thirty-one mages in this tower. Four were good. One was Vaelor Morne, and he was not obedient.",
                "Blue crystal sings a fifth above the violet. If you can't hear it, don't be ashamed. Most can't. Most are safer for it.",
                "Cold sharpens the mind until it numbs it. A mage works in the narrow hour between.",
                "The government sent a man to ask what the violet stone could do. I told him the truth: I don't know. He seemed pleased.",
                "A warmth aura is the first thing I teach. It's hard to be subtle when your hands are shaking.",
                "Ice is only water that has made up its mind. There's a lesson in that for the young, and they never take it.",
                "They mined it all. Every seam worth the name. A mountain's worth of stone that bends power, gone down the road in sealed carts.",
                "I do not know what they do with it. I have six theories and I dislike all of them.",
                "Vaelor folded space before he could shave. I told him it was showing off. It was, and it was also extraordinary.",
                "The tower was built over a spring. The first mages liked the sound. The spring is violet now. I had it capped.",
                "Wren has patience where her brother had brilliance. In the end patience builds more. Don't tell her I said so.",
                "A spell is a promise you make to the world. Break enough of them and it stops listening.",
                "The shards left in the mine are worth study. They are also worth leaving alone. I manage to believe both.",
                "People think a mage's tower is for looking down on them. It's for getting above the smoke so one can think.",
                "I was young when the mine opened. We were told it would make the village rich. It made a number of other people rich.",
                "There is a kind of silence in the deep rock after a discharge. I have heard it once. Magic does not cross it.",
                "My best pupil left with two strangers and a quarrel half finished. I have had fifteen years to win it and haven't.",
                "Bring me blue crystal and I will teach you something. Bring me violet and I will teach you to put it down.",
            } },
            { GreyspineStory.GerdNpc, new[]
            {
                "Salt, oil, needles, iron pots. Four things this mountain can't make and can't do without. That's my whole trade.",
                "I lost a mule and forty weight of lamp oil on the pass last spring. I mourn the mule. I dream about the oil.",
                "Prices go up with the snow line. I don't set them. The mountain does, and I'm only its clerk.",
                "The soldiers on the low road take a tenth of every load and call it a toll. Last year it was a twentieth.",
                "I've sold the same pickaxe four times. They buy it, look at the mine, and sell it back to me by evening.",
                "Bread's dear because flour comes up on a man's back. You're eating someone's knees, if you think about it.",
                "A trader hears everything. A good trader repeats a quarter of it. I'm a very good trader.",
                "The furs go down, the salt comes up. If the road closes we'll be the warmest hungry people in the kingdom.",
                "Vellmark's raised the harbour tax again. That's two hundred miles off and it's put a penny on my candles.",
                "They used to pay the miners in tokens you could only spend at the company store. I kept one. For remembering.",
                "Odran thinks I cheat him on charcoal. I do, a little. He cheats me on nails. It keeps us friends.",
                "A stranger came through in the autumn asking who'd been buying rope. I told him sheep farmers. We've no sheep farmers.",
                "Flint's the best thing I sell and nobody thanks me for it. They thank Hilde for the cloak. Try lighting a cloak.",
                "My wife says I'd sell the roof if the price was right. I've had offers. The price wasn't right.",
                "The crystal carts never bought so much as a loaf here. Brought their own food, their own water, their own silence.",
                "There's a rumour the road will be shut to anyone without a paper. I've started collecting papers.",
                "I give the refugees credit. It's bad business. I'll thank you not to mention it where the other traders can hear.",
                "Dry sticks are worth more than silver above the snow line. I'll buy what you gather and sell what you forgot to.",
                "Everything up here is either too heavy to carry or too dear not to. I stand in the middle and take a little off both.",
                "You've the look of a customer who'll come back. That's the best look a customer can have.",
            } },
            { GreyspineStory.RefugeeANpc, new[]
            {
                "Harrowfield had forty houses and a mill. I say 'had'. I'm still learning to say it.",
                "They came before dawn, in grey. No shouting. That was the worst of it, how quiet they were about it.",
                "My brother ran for the river. I ran for the hills. I think about that choice every morning.",
                "We grew barley. Nothing grows up here but stubbornness, and I've planted some of that.",
                "The officer read from a paper. 'Harbouring.' Harbouring who? We hadn't seen a stranger since the spring fair.",
                "I walked eleven days. Ate bark the last three. A woman in a fur hat opened her door and didn't ask one question.",
                "Down there you can see a man coming for a mile. I never thought I'd miss being able to see trouble coming.",
                "My girl would be six. She's with my wife's people on the coast. I tell myself the coast is safe.",
                "They burned the granary first. Not the houses. The granary. Somebody had thought about it.",
                "A neighbour of mine pointed out which houses. He was standing with the soldiers. He looked at his boots the whole time.",
                "I can plough, sow, reap and thatch. Up here that makes me a man who carries wood for other people.",
                "There were posters on the mill door for a year. Three faces. I never saw any of them in my life.",
                "Odran lets me work the bellows for my supper. It's honest. My arms ache in a way I recognise.",
                "The cold here's clean, at least. Down there the cold came with damp and with men knocking on doors.",
                "Somebody told the soldiers something to save his own roof. I don't hate him. I'd like to. I haven't the strength.",
                "I dream about the mill wheel. Just the sound of it. I wake up and it's the wind in the palisade.",
                "People here share out what they've got without making a speech about it. I didn't know places like this were left.",
                "If the government's truly hunting three rebels, they've burned a lot of barley looking.",
                "I keep the key to my house. There isn't a door for it now. I keep it anyway.",
                "When this is over I'm going back. I don't know what 'this' is, or what 'over' looks like. But I'm going back.",
            } },
            { GreyspineStory.RefugeeBNpc, new[]
            {
                "Two years below. You stop counting days down there. You count lamp fills. Four to a shift.",
                "The dust was violet and it got into the bread. You could taste it. Like a coin held under the tongue.",
                "They chained us by the ankle at night, six to a bar. You learned to turn over together.",
                "There was a boy on my bar who sang. Low, so the overseer wouldn't hear. Old harvest songs. He stopped in the second winter.",
                "The crystal hums before it's cut. You feel it in your back teeth. The old hands could find a seam by it with their eyes shut.",
                "I was taken for a debt. Nine silver. My husband's, and he was already dead.",
                "On the fourth level the water turned. Men who drank from it went strange, then went quiet. We were told it was fever.",
                "An overseer gave me his gloves once. Just handed them over and walked on. I never worked out why.",
                "They said the vein had run dry. Then they sealed the lower shafts with the charges, in the afternoon, between shifts. Between shifts for them.",
                "I was on the upper level, carrying. That's all. That's the whole reason I'm standing here.",
                "You could hear knocking for two days afterwards. Then you couldn't. I don't sleep on my left side any more: that's the ear I had to the rock.",
                "I can't be near chain. Sefa wraps hers in sacking for my sake. Nobody asked her to.",
                "There's something still moving in the deep hall. Not men. Something that grew out of the stone they left.",
                "The carts went out sealed and under guard. Not one of us ever saw where to. We dug it and never learned what for.",
                "My hands still go to the shape of a pick handle when I'm not thinking. I sit on them, sometimes.",
                "The barracks were on the second level. If their things are still there... names scratched in the bunks. We all did that.",
                "I climbed out through the prisoners' tunnel. We'd dug it with spoons and a broken drill. It took a year and a half.",
                "Eleven of us came up that tunnel. I know where four are. I'd give a great deal to know about the other six.",
                "Daylight hurt for a month. I wore a rag over my eyes and people here led me about like a blind woman, and never laughed.",
                "If you go down, and you find them, you don't have to bring anything back. Only tell me where they're lying.",
            } },
        };

        /// <summary>How many tales this person has (0: not one of Emberfall's).</summary>
        public static int Count(string npcId) => npcId != null && tales.TryGetValue(npcId, out var t) ? t.Length : 0;

        public static string Tale(string npcId, int index) => tales[npcId][index];

        /// <summary>
        /// Which tale to tell next (plain rule, tested): one not yet told (<paramref name="told"/>: a bit per tale), chosen
        /// by <paramref name="roll"/>; when all are told the round begins again, with any but <paramref name="last"/>.
        /// Returns the tale's index and the told-set afterwards.
        /// </summary>
        public static int Pick(int count, int told, int last, int roll, out int toldAfter)
        {
            int all = count >= 31 ? int.MaxValue : (1 << count) - 1;
            told &= all;
            if (told == all) told = count > 1 && last >= 0 && last < count ? 1 << last : 0;   // a new round: only the one just heard stays out
            int free = 0;
            for (int i = 0; i < count; i++) if ((told & (1 << i)) == 0) free++;
            int k = free > 0 ? Mathf.Abs(roll) % free : 0, pick = 0;
            for (int i = 0; i < count; i++)
            {
                if ((told & (1 << i)) != 0) continue;
                if (k-- == 0) { pick = i; break; }
            }
            toldAfter = told | (1 << pick);
            return pick;
        }

        /// <summary>The next thing this person tells (null when they're not one of Emberfall's): remembered in the save.</summary>
        public static string Next(string npcId)
        {
            int n = Count(npcId);
            if (n == 0) return null;
            var s = GameSession.Current;
            if (s == null) return tales[npcId][0];
            int pick = Pick(n, s.Flags.Number(ToldPrefix + npcId), s.Flags.Number(LastPrefix + npcId, -1), Random.Range(0, 100000), out int after);
            s.Flags.SetNumber(ToldPrefix + npcId, after);
            s.Flags.SetNumber(LastPrefix + npcId, pick);
            return tales[npcId][pick];
        }
    }
}
