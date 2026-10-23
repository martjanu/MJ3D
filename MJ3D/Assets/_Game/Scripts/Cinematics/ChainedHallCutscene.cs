using System.Collections;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Ghost;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter IV: you come down out of the hold onto the gallery of a vast hall. The camera takes it in — the grand
    /// stairs, the four pillars with their glowing seals, the chains, and in the middle a man hanging in them, rimed
    /// with frost. He lifts his head. He's glad to see you. His name is Ezra Holloway; the ship's quartermaster sealed
    /// him here, and he wants him to pay. Four seals, four relics of the old crew. (Nothing yet says what he really is.)
    /// </summary>
    public class ChainedHallCutscene : StoryScene
    {
        public static void Play() => Launch<ChainedHallCutscene>("The Chained Hall");

        Player.Hero hidden;
        const string Ezra = "Ezra Holloway";

        protected override IEnumerator Run()
        {
            yield return null;
            var st = ChainedHallStage.Current;
            var dm = DungeonManager.Current;
            if (st == null || dm == null || dm.Layout == null) yield break;
            var L = dm.Layout;
            hidden = Player.Hero.Current;
            Vector3 heroAt = hidden != null ? hidden.transform.position : ChainedHall.Arrival(L);
            if (hidden != null) hidden.gameObject.SetActive(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.GhostShip;
            StartCoroutine(cs.Fade(Color.black, 0f, 1.6f));
            var hero = HeroActor(heroAt);
            Vector3 ezra = st.EzraPos;
            Face(hero, ezra);
            float pitch = Pitch("npc_c4_ezra");

            // 1 — the hall opens up below the gallery: the stairs, the pillars, the dark
            Vector3 hh = Head(hero);
            Vector3 over = hh + (hero.position - ezra).normalized * 2.2f + Vector3.up * 1.4f;
            yield return cs.Shot(() => over, () => over + Vector3.up * 0.6f, () => hh + Vector3.down * 1.5f, () => ezra + Vector3.up * 1.2f, 46f, 52f, 4.5f, 0.002f);
            yield return cs.Say(heroName, "A hall... down here? It's bigger than the ship.", HeroPitch, 0.9f);

            // 2 — round the pillars: black timber, iron bands, the seals' runes crawling with light
            for (int i = 0; i < 2; i++)
            {
                Vector3 pc = ChainedHall.PillarCentre(L, i == 0 ? 0 : 3);
                Vector3 from = pc + new Vector3(i == 0 ? -6f : 6f, 2.5f, i == 0 ? -5f : 5f);
                Vector3 to = pc + new Vector3(i == 0 ? -3f : 3f, 4.5f, i == 0 ? -6.5f : 6.5f);
                yield return cs.Shot(() => from, () => to, () => pc + Vector3.up * 3.3f, () => pc + Vector3.up * 2.4f, 40f, 38f, 3.2f, 0.001f);
            }
            // 3 — along a chain, to the man hanging in the middle of them
            Vector3 p0 = ChainedHall.PillarCentre(L, 1);
            Vector3 along = Vector3.Lerp(p0, ezra, 0.25f) + Vector3.up * 3.6f;
            yield return cs.Shot(() => along, () => Vector3.Lerp(along, ezra + Vector3.up * 2.2f + Vector3.left * 2.5f, 0.75f), () => ezra + Vector3.up * 1.6f, () => ezra + Vector3.up * 1.4f, 42f, 34f, 4f, 0.001f);
            AudioDirector.Play(SfxKind.Creak, 0.6f, 0.6f, ezra);
            // 4 — he lifts his head
            Vector3 face = ezra + Vector3.left * 3.2f + Vector3.up * 1.7f;
            yield return cs.Shot(() => face, () => face + Vector3.right * 0.6f, () => ezra + Vector3.up * 1.45f, () => ezra + Vector3.up * 1.5f, 36f, 32f, 1.2f, 0f);
            yield return cs.Say(Ezra, "...Another living soul. Down here. Don't be afraid — look at me. I couldn't hurt a fly.", pitch, 1.2f);
            yield return cs.Say(Ezra, "My name is Ezra Holloway. I sailed on this ship, once, when she was a ship and not... this.", pitch, 1.2f);
            Vector3 two = (Head(hero) + ezra + Vector3.up * 1.45f) * 0.5f + new Vector3(0f, 4f, -9f);
            yield return cs.Shot(() => two, () => two + Vector3.right * 1.5f, () => ezra + Vector3.up * 1.2f, () => ezra + Vector3.up * 1.2f, 44f, 42f, 0.8f, 0f);
            yield return cs.Say(Ezra, "Her quartermaster put me in these chains. He sealed them with the crew's own things, and he left me to the cold and the dark.", pitch, 1.3f);
            yield return cs.Say(Ezra, "Every chain drinks from me. Can you see it? Every day a little more. And every day he's out there somewhere, laughing.", pitch, 1.3f);
            yield return cs.Say(heroName, "What do you need?", HeroPitch, 0.7f);
            yield return cs.Say(Ezra, "Four pillars, four seals. Each was set with something of the crew's — the Bosun's whistle, the Captain's compass, the Chaplain's rosary, the Gunner's flint.", pitch, 1.4f);
            yield return cs.Say(Ezra, "Find them. Press each to its pillar, and the seal breaks. Free me, and I'll see he pays for every year he took.", pitch, 1.3f);
            yield return cs.Say(Ezra, "The stairs behind me go deeper — three ways. And the first thing... someone up on deck may have it without knowing. Go carefully. This ship remembers everything.", pitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 0.7f);
        }

        protected override void Finish()
        {
            if (hidden != null) hidden.gameObject.SetActive(true);
            AudioDirector.MusicOverride = null;
            ChainedHallStage.BeginQuest();
            UIMessageEvent.Show("New main quest: The Four Seals. The hall below the stairs is safe — you can change your spells and read a teleport scroll there.", new Color(1f, 0.85f, 0.55f));
        }
    }
}
