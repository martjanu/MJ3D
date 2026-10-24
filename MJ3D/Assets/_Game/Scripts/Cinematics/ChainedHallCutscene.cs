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
            // while he talks the camera never sits still: it drifts round him, pushes in, pulls back, looks up at him
            Vector3 toHero = hero.position - ezra; toHero.y = 0f;
            float yh = Mathf.Atan2(toHero.x, toHero.z) * Mathf.Rad2Deg;   // the hero's side of him
            Vector3 faceAt = Vector3.up * 1.45f;
            string l1 = "...Another living soul. Down here. Don't be afraid — look at me. I couldn't hurt a fly.";
            Move(cs.Orbit(() => ezra, yh - 35f, yh - 20f, 4.6f, 3.6f, 1.9f, 1.75f, faceAt, 38f, 32f, Dur(l1, 1.2f)));
            yield return cs.Say(Ezra, l1, pitch, 1.2f);
            string l2 = "My name is Ezra Holloway. I sailed on this ship, once, when she was a ship and not... this.";
            Move(cs.Orbit(() => ezra, yh + 15f, yh + 55f, 4.0f, 4.3f, 1.7f, 2.0f, faceAt, 36f, 38f, Dur(l2, 1.2f)));
            yield return cs.Say(Ezra, l2, pitch, 1.2f);
            Vector3 two = (Head(hero) + ezra + faceAt) * 0.5f + new Vector3(0f, 4f, -9f);
            string l3 = "Her quartermaster put me in these chains. He sealed them with the crew's own things, and he left me to the cold and the dark.";
            Move(cs.Shot(() => two, () => two + Vector3.right * 3f + Vector3.down * 0.8f, () => ezra + Vector3.up * 1.2f, () => ezra + Vector3.up * 1.3f, 44f, 40f, Dur(l3, 1.3f), 0.002f));
            yield return cs.Say(Ezra, l3, pitch, 1.3f);
            // low, looking up at him along a chain while it drinks
            Vector3 pil = ChainedHall.PillarCentre(L, 2); Vector3 toPil = pil - ezra; toPil.y = 0f; toPil.Normalize();
            Vector3 low = ezra + toPil * 4.2f + Vector3.Cross(Vector3.up, toPil) * 1.8f + Vector3.up * 0.5f;
            string l4 = "Every chain drinks from me. Can you see it? Every day a little more. And every day he's out there somewhere, laughing.";
            Move(cs.Shot(() => low, () => low + toPil * 0.8f + Vector3.up * 0.9f, () => ezra + Vector3.up * 1.9f, () => ezra + Vector3.up * 1.5f, 38f, 30f, Dur(l4, 1.3f), 0.001f));
            yield return cs.Say(Ezra, l4, pitch, 1.3f);
            // the reverse: over his shoulder onto you
            Vector3 dirH = toHero.normalized, sideH = Vector3.Cross(Vector3.up, dirH);
            Vector3 ots = ezra - dirH * 1.6f + sideH * 1.1f + Vector3.up * 2.3f;
            string l5 = "What do you need?";
            Move(cs.Shot(() => ots, () => ots + dirH * 0.5f, () => Head(hero), () => Head(hero), 16f, 12f, Dur(l5, 0.7f), 0.002f));   // (you stand up on the gallery: a long lens)
            yield return cs.Say(heroName, l5, HeroPitch, 0.7f);
            // a slow wide circle: the four pillars round him
            string l6 = "Four pillars, four seals. Each was set with something of the crew's — the Bosun's whistle, the Captain's compass, the Chaplain's rosary, the Gunner's flint.";
            Move(cs.Orbit(() => ezra, yh + 70f, yh + 160f, 8.5f, 7.5f, 5.2f, 4.2f, Vector3.up * 1.2f, 48f, 46f, Dur(l6, 1.4f)));
            yield return cs.Say(Ezra, l6, pitch, 1.4f);
            string l7 = "Find them. Press each to its pillar, and the seal breaks. Free me, and I'll see he pays for every year he took.";
            Move(cs.Orbit(() => ezra, yh + 10f, yh - 5f, 5.0f, 3.4f, 1.8f, 1.7f, faceAt, 38f, 32f, Dur(l7, 1.3f)));
            yield return cs.Say(Ezra, l7, pitch, 1.3f);
            // up and back over him: the three stairs going down behind
            string l8 = "The stairs behind me go deeper — three ways. And the first thing... someone up on deck may have it without knowing. Go carefully. This ship remembers everything.";
            Vector3 craneFrom = ezra + dirH * 4.2f + Vector3.up * 2.4f, craneTo = ezra + dirH * 6f + Vector3.up * 7.5f;
            Vector3 beyond = ezra - dirH * 9f;
            Move(cs.Shot(() => craneFrom, () => craneTo, () => ezra + faceAt, () => beyond + Vector3.up * 0.5f, 34f, 50f, Dur(l8, 1.4f) + 0.7f, 0.001f));
            yield return cs.Say(Ezra, l8, pitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 0.7f);
        }

        Coroutine cam;
        /// <summary>Start a camera move that runs under the next line (stops the one before).</summary>
        void Move(IEnumerator shot) { if (cam != null) StopCoroutine(cam); cam = StartCoroutine(shot); }
        /// <summary>About how long cs.Say takes for a line (fade in + typing + hold + fade out).</summary>
        static float Dur(string text, float hold) => 0.25f + text.Length / 34f + hold + 0.3f;

        protected override void Finish()
        {
            if (hidden != null) hidden.gameObject.SetActive(true);
            AudioDirector.MusicOverride = null;
            ChainedHallStage.BeginQuest();
            UIMessageEvent.Show("New main quest: The Four Seals. The hall below the stairs is safe — you can change your spells and read a teleport scroll there.", new Color(1f, 0.85f, 0.55f));
        }
    }
}
