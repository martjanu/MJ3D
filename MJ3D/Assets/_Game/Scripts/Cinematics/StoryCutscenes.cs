using System.Collections;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Story cutscenes started by id (dialogue effects "PlayCutscene").</summary>
    public static class StoryCutscenes
    {
        public const string Rune = "rune", Love = "love", Orb = "orb";

        public static void Play(string id)
        {
            if (Cutscene.Active) return;
            switch (id)
            {
                case Rune: RuneCutscene.Play(); break;
                case Love: LoveCutscene.Play(); break;
                case Orb: OrbCutscene.Play(); break;
                default: Debug.LogWarning("[Story] unknown cutscene " + id); break;
            }
        }
    }

    /// <summary>
    /// Before the last quest: at dusk Old Fennick takes the hero to the cave yard to look at the orb — bigger every
    /// night, nobody understands it. The hero will go down and see. When Fennick has gone, the pale traveller
    /// steps out of the dusk and quietly gives the Blue Flame Rune, with a little too much knowledge and a few
    /// violet sparks as he leaves. Skip = same end: rune in the pack, flags set, the stranger gone.
    /// </summary>
    public class RuneCutscene : StoryScene
    {
        public const string RuneGiven = "rune_given";
        public const string StrangerId = "npc_aldric";
        /// <summary>Where they stand: on the path below the orb, on the village side.</summary>
        static Vector3 Yard => OrbView(8.5f);
        Transform hero, fennick, stranger;

        public static void Play() => Launch<RuneCutscene>("Rune");

        protected override IEnumerator Run()
        {
            Vector3 orb = SkyOrb.Anchor;
            Vector3 back = OrbToVillage, side = Vector3.Cross(Vector3.up, back);
            hero = HeroActor(OrbView(8.5f, 0.9f));
            fennick = Villager("Old Fennick", OrbView(8.7f, -0.9f), new Color(0.55f, 0.5f, 0.45f), 0.94f);
            stranger = Villager("Stranger", OrbView(17f, -7f), new Color(0.24f, 0.2f, 0.32f), 1.04f);
            stranger.gameObject.SetActive(false);
            Face(hero, orb); Face(fennick, orb);

            AudioDirector.MusicOverride = IsNight ? MusicKind.TownNight : MusicKind.TownDay2;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 2f));

            // 1 — low behind them: two small figures under the dark thing over the hill
            yield return cs.Shot(() => Yard + back * 6f + side * 2f + Vector3.up * 0.8f, () => Yard + back * 4.5f + side * 1.5f + Vector3.up * 1.1f,
                                 () => orb + Vector3.down * 1.5f, () => orb, 50f, 44f, 5f);
            // 2 — they talk: over the hero's shoulder on Fennick, then back
            StartCoroutine(TurnTo(fennick, hero.position, 0.8f, 0.4f));
            StartCoroutine(cs.Shot(() => OverShoulder(hero, fennick, 1.5f, 2.6f, 1.95f), () => OverShoulder(hero, fennick, 1.3f, 2.2f, 1.9f),
                                   () => Head(fennick, 1.35f), () => Head(fennick, 1.4f), 38f, 32f, 6f, 0.015f));
            yield return cs.Say("Old Fennick", "Look at it. Bigger every day. The birds left last week, and the dogs won't stop whining.", Pitch("npc_fennick"), 1.4f);
            yield return cs.Say("Old Fennick", "Selwyn says it isn't anything. Elowen says it's a judgement. I say it showed up the week the Queen started screaming.", Pitch("npc_fennick"), 1.4f);
            StartCoroutine(TurnTo(hero, fennick.position, 0.6f));
            StartCoroutine(cs.Shot(() => OverShoulder(fennick, hero, -1.5f, 2.5f, 1.9f), () => OverShoulder(fennick, hero, -1.3f, 2.1f, 1.85f),
                                   () => Head(hero), () => Head(hero), 36f, 32f, 9f, 0.015f));
            yield return cs.Say(heroName, "What is it?", HeroPitch, 0.8f);
            yield return cs.Say("Old Fennick", "Nobody knows, lad. Nobody. And Brannoc wants you down on the fifth floor.", Pitch("npc_fennick"), 1.1f);
            yield return cs.Say(heroName, "Then I'll go down and see. If she's tied to that thing, killing her might end it.", HeroPitch, 1.2f);
            yield return cs.Say("Old Fennick", "Aye. Go. I'll keep my eyes on the sky... and my hand on a bottle.", Pitch("npc_fennick"), 1.1f);

            // 3 — Fennick shuffles off; the hero looks up again
            StartCoroutine(Walk(fennick, fennick.position, OrbView(18f, -3f), 7f));
            StartCoroutine(TurnTo(hero, orb, 1.2f, 0.8f));
            yield return cs.Shot(() => hero.position + new Vector3(1.6f, 1.3f, -2.4f), () => hero.position + new Vector3(1.2f, 1.1f, -1.8f),
                                 () => hero.position + Vector3.up * 1.5f, () => orb, 38f, 34f, 3.5f, 0.015f);

            // 4 — the stranger
            stranger.gameObject.SetActive(true);
            Vector3 stop = hero.position + new Vector3(-1.6f, 0f, -1.2f);
            StartCoroutine(Walk(stranger, stranger.position, stop, 4.5f));
            yield return cs.Shot(() => stranger.position + new Vector3(-2.5f, 1.4f, 3.5f), () => stop + new Vector3(-1.8f, 1.5f, 2.6f),
                                 () => stranger.position + Vector3.up * 1.5f, () => stop + Vector3.up * 1.5f, 42f, 36f, 4.5f, 0.02f);
            StartCoroutine(TurnTo(hero, stranger.position, 0.5f));
            Face(stranger, hero.position);
            StartCoroutine(cs.Shot(() => OverShoulder(hero, stranger, 1.5f, 2.6f, 1.95f), () => OverShoulder(hero, stranger, 1.3f, 2.2f, 1.9f),
                                   () => Head(stranger, 1.5f), () => Head(stranger, 1.55f), 36f, 28f, 16f, 0.015f));
            yield return cs.Say("Aldric", "Forgive me. I couldn't help overhearing. Sound carries" + (IsNight ? ", at night." : " up here."), Pitch(StrangerId), 1.2f);
            yield return cs.Say("Aldric", "You brought me the crystal and the silk, and asked for nothing. Let me return the kindness.", Pitch(StrangerId), 1.2f);
            SpellVfx.Burst(stranger.position + Vector3.up * 1.1f + stranger.forward * 0.5f, 0.8f, new Color(0.35f, 0.8f, 1f));
            yield return cs.Say("Aldric", "A Blue Flame Rune. Her silk laughs at ordinary fire; it will not laugh at this. When her last web falls, break it.", Pitch(StrangerId), 1.4f);
            yield return cs.Say(heroName, "How do you know about her webs?", HeroPitch, 0.8f);
            yield return cs.Say("Aldric", "I read a great deal. Good luck, {name}. I mean that more than you know.".Replace("{name}", heroName), Pitch(StrangerId), 1.2f);

            // 5 — he walks into the dusk; a few violet sparks where he was
            StartCoroutine(Walk(stranger, stranger.position, stranger.position + back * 6f - side * 5f, 4f));
            yield return cs.Shot(() => hero.position + new Vector3(1.2f, 1.6f, 1.8f), () => hero.position + new Vector3(1.5f, 1.7f, 2.2f),
                                 () => stranger.position + Vector3.up * 1.2f, () => stranger.position + Vector3.up * 1.2f, 40f, 40f, 2.6f, 0.01f);
            SpellVfx.Burst(stranger.position + Vector3.up, 1.2f, new Color(0.62f, 0.3f, 1f));
            stranger.gameObject.SetActive(false);
            yield return Cutscene.Wait(1.2f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            var s = GameSession.Current;
            if (s != null)
            {
                s.Flags.Set(RuneGiven, true);
                s.Flags.Set(SkyOrb.Stage3, true);
                s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, RuneGiven);
            }
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv != null && !AI.SpiderQueen.HasRune(inv) && Services.TryGet(out GameDatabase db))
            {
                var def = db.FindItem(AI.SpiderQueen.RuneItemId);
                if (def != null) inv.Add(new ItemInstance(def));
            }
            GameSession.PlaceHero(OrbView(8.5f, 0.9f), Mathf.Atan2(-OrbToVillage.x, -OrbToVillage.z) * Mathf.Rad2Deg);
            UIMessageEvent.Show("You received the Blue Flame Rune. Brannoc is waiting at the guild.", new Color(0.55f, 0.85f, 1f));
            if (Cutscene.Current != null) Cutscene.Current.StartCoroutine(FadeIn(Cutscene.Current));
        }

        static IEnumerator FadeIn(Cutscene c) { yield return c.Fade(Color.black, 0f, 0.6f); }
    }

    /// <summary>
    /// After the date: the two of them on the bench by the well as the sun goes down, a laugh, a long look;
    /// she leaves with a wave and he stays, watching her go — he's fallen for her. Skip = same flags.
    /// </summary>
    public class LoveCutscene : StoryScene
    {
        static readonly Vector3 Bench = new Vector3(-3.2f, 0f, 2.6f);
        Transform hero, love;

        public static void Play() => Launch<LoveCutscene>("Love");

        protected override IEnumerator Run()
        {
            Vector3 well = Vector3.zero;
            hero = HeroActor(Bench + new Vector3(0.45f, 0f, 0f));
            love = Villager(Romance.Name, Bench + new Vector3(-0.45f, 0f, 0f), Romance.Cloth, 0.95f);
            Face(hero, well + new Vector3(0f, 0f, -6f)); Face(love, well + new Vector3(0f, 0f, -6f));
            AudioDirector.MusicOverride = IsNight ? MusicKind.TownNight : MusicKind.TownDay2;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.8f));
            if (VFX.PostFx.Instance != null) VFX.PostFx.Instance.SetCinematic(0.15f, 0.05f);

            yield return cs.Shot(() => Bench + new Vector3(-2f, 1.3f, -6.5f), () => Bench + new Vector3(-0.6f, 1.2f, -4.2f),
                                 () => Bench + Vector3.up * 1.1f, () => Bench + Vector3.up * 1.15f, 42f, 36f, 4.5f);
            string lp = Romance.NpcId;
            StartCoroutine(cs.Shot(() => Bench + new Vector3(2.8f, 1.35f, -2.2f), () => Bench + new Vector3(2.2f, 1.3f, -1.6f),
                                   () => love.position + Vector3.up * 1.3f, () => love.position + Vector3.up * 1.35f, 34f, 30f, 14f, 0.012f));
            StartCoroutine(TurnTo(love, hero.position, 0.7f, 0.3f));
            yield return cs.Say(Romance.Name, "You know, when you first came off that cart, I thought you'd last a day.", Pitch(lp), 1.1f);
            StartCoroutine(TurnTo(hero, love.position, 0.6f));
            yield return cs.Say(heroName, "A day? That's generous.", HeroPitch, 0.7f);
            yield return cs.Say(Romance.Name, "I'm a generous person. Ask anyone. ...Don't ask Odo.", Pitch(lp), 1.2f);
            yield return cs.Say(Romance.Name, (IsNight ? "Thank you. For tonight." : "Thank you. For today.") + " I haven't laughed like that since before the Hollow woke up.", Pitch(lp), 1.4f);
            yield return cs.Shot(() => hero.position + new Vector3(-1.4f, 1.45f, -1.6f), () => hero.position + new Vector3(-1.1f, 1.45f, -1.2f),
                                 () => hero.position + Vector3.up * 1.4f, () => hero.position + Vector3.up * 1.45f, 30f, 26f, 2.8f, 0.01f);
            // she gets up and goes, with a wave over her shoulder
            Vector3 away = Bench + new Vector3(-7f, 0f, 6f);
            StartCoroutine(Walk(love, love.position, away, 6f));
            StartCoroutine(TurnTo(hero, away, 2.5f, 0.5f));
            StartCoroutine(SayAfter(1.4f, Romance.Name, "Come back in one piece, {name}. That's an order.".Replace("{name}", heroName), Pitch(lp), 1.2f));
            yield return cs.Shot(() => hero.position + new Vector3(1.2f, 1.2f, -2.2f), () => hero.position + new Vector3(0.9f, 1.25f, -1.8f),
                                 () => love.position + Vector3.up * 1.2f, () => love.position + Vector3.up * 1.2f, 40f, 36f, 6f, 0.01f);
            yield return cs.Title("", "He didn't hear a word Fennick said all " + (IsNight ? "evening." : "day."), 1.6f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            var s = GameSession.Current;
            if (s != null) { s.Flags.Set(Romance.InLove, true); s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, Romance.InLove); }
            GameSession.PlaceHero(Bench + new Vector3(0.6f, 0f, -0.8f), 180f);
            if (Cutscene.Current != null) Cutscene.Current.StartCoroutine(Unfade(Cutscene.Current));
        }

        static IEnumerator Unfade(Cutscene c) { yield return c.Fade(Color.black, 0f, 0.5f); }
    }

    /// <summary>
    /// Right after the bones are handed in: the hero steps out on the Hollow path and the air above it tears —
    /// a black orb with a violet rim blooms out of nothing and hangs there, humming. Skip = same end (orb there).
    /// </summary>
    public class OrbCutscene : StoryScene
    {
        public const string SeenFlag = "orb_scene_seen";
        Transform hero;
        Vector3 returnPos;
        float returnYaw;

        public static void Play()
        {
            var h = Hero.Current;
            var s = Launch<OrbCutscene>("Orb");
            if (h != null) { s.returnPos = h.transform.position; s.returnYaw = h.transform.eulerAngles.y; }
        }

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 orb = SkyOrb.Anchor;
            Vector3 back = OrbToVillage, side = Vector3.Cross(Vector3.up, back);
            Vector3 spot = OrbView(7f, 0.6f);
            hero = HeroActor(spot);
            Face(hero, OrbGround);
            var sky = SkyOrb.Current;
            if (sky != null) sky.ReplayGrowth(0f);
            AudioDirector.MusicOverride = IsNight ? MusicKind.TownNight : MusicKind.TownDay2;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));

            // 1 — the hero on the path, the empty air over the Hollow (camera low behind him, open grass)
            yield return cs.Shot(() => spot + back * 4.5f + side * 1.4f + Vector3.up * 1.3f, () => spot + back * 3.4f + side * 1.1f + Vector3.up * 1.5f,
                                 () => hero.position + Vector3.up * 1.4f, () => orb, 46f, 44f, 2.6f, 0.01f);
            // 2 — the air tears: violet sparks, a rumble, and it blooms (wide, from the grass beside the path)
            AudioDirector.Play(SfxKind.BossRoar, 0.45f, 0.5f);
            cs.Shake(0.4f);
            for (int i = 0; i < 5; i++) SpellVfx.Burst(orb + Random.insideUnitSphere * 1.4f, 0.7f, new Color(0.65f, 0.35f, 1f));
            if (sky != null) sky.Crackle = 0.4f;
            yield return cs.Shot(() => OrbView(10f, -2.5f) + Vector3.up * 1.4f, () => OrbView(9.5f, -2.2f) + Vector3.up * 1.6f,
                                 () => orb + Vector3.down * 1.2f, () => orb, 48f, 44f, 3.6f, 0.03f);
            if (sky != null) sky.Crackle = 0f;
            // 3 — on his face, the orb's light on him
            Face(hero, OrbGround);
            StartCoroutine(cs.Shot(() => hero.position - back * 2.6f - side * 0.6f + Vector3.up * 1.35f, () => hero.position - back * 2.2f - side * 0.5f + Vector3.up * 1.4f,
                                   () => Head(hero, 1.4f), () => Head(hero, 1.45f), 34f, 30f, 5f, 0.015f));
            yield return cs.Say(heroName, "What... is that?", HeroPitch, 0.9f);
            yield return cs.Say(heroName, "It's right over the path to the Hollow. Brannoc needs to see this.", HeroPitch, 1.1f);
            yield return cs.Fade(Color.black, 1f, 0.9f);
        }

        protected override void Finish()
        {
            var s = GameSession.Current;
            if (s != null) { s.Flags.Set(SeenFlag, true); s.Flags.Set(SkyOrb.Stage1, true); }
            if (SkyOrb.Current != null) SkyOrb.Current.Crackle = 0f;
            if (returnPos != Vector3.zero) GameSession.PlaceHero(returnPos, returnYaw);
            UIMessageEvent.Warn("A dark orb has appeared over the Hollow...");
            if (Cutscene.Current != null) Cutscene.Current.StartCoroutine(Unfade(Cutscene.Current));
        }

        static IEnumerator Unfade(Cutscene c) { yield return c.Fade(Color.black, 0f, 0.6f); }
    }

    /// <summary>
    /// Story scenes play the moment a quest is handed in: the bones bring the orb, and the rune scene comes as
    /// soon as both the third main quest and the stranger's favour are done. Waits for the dialogue to close.
    /// </summary>
    public static class StoryDirector
    {
        const string QBones = "q_main_bones", QDeeper = "q_main_deeper", QStranger = "q_main_stranger";
        const string StrangerHelped = "stranger_helped";
        static string pending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            pending = null;
            EventBus.Unsubscribe<Quests.QuestUpdatedEvent>(OnQuest);
            EventBus.Subscribe<Quests.QuestUpdatedEvent>(OnQuest);
        }

        static void OnQuest(Quests.QuestUpdatedEvent e)
        {
            if (e.quest == null || e.objective != -1 || e.quest.State != Quests.QuestState.TurnedIn || e.quest.Def == null) return;
            string id = e.quest.Def.id;
            if (id == QBones) pending = StoryCutscenes.Orb;
            else if (id == QDeeper || id == QStranger) pending = StoryCutscenes.Rune;
            else return;
            if (!UI.DialogueWindow.IsOpen) PlayPending();   // otherwise the dialogue window calls it on close
        }

        /// <summary>Play the waiting scene if its story conditions hold (called when a dialogue closes).</summary>
        public static void PlayPending()
        {
            string id = pending;
            pending = null;
            var s = GameSession.Current;
            if (id == null || s == null || Cutscene.Active || CutsceneGallery.Testing) return;
            if (id == StoryCutscenes.Orb && s.Flags.Has(OrbCutscene.SeenFlag)) return;
            if (id == StoryCutscenes.Rune && (s.Flags.Has(RuneCutscene.RuneGiven) || s.Quests.StateOf(QDeeper) != Quests.QuestState.TurnedIn
                                              || (!s.Flags.Has(StrangerHelped) && s.Quests.StateOf(QStranger) != Quests.QuestState.TurnedIn))) return;
            StoryCutscenes.Play(id);
        }
    }
}
