using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Chapter V, Act 3 — Ruler's Day (ashvale-chapter5-story.md, "Act 3 details"). Making rank A gets the festival
    /// announced; it begins a few days later. On Day 1 the Governor speaks in the Market Square at noon. Day 2 (the
    /// morning after the speech) has three tournament rounds at set hours: Sir Otto Grell in the morning, Old Mordecai Venn
    /// at noon and Kael Draven in the evening. Day 3 (the morning after the semi-final) is the final against Rennick Hale.
    /// The city stays open between the events. A missed hour never locks anything: a round is open from its hour on its
    /// day, and on any later day from the morning. Entry: 500 g + city tax at the guild board. Prizes: gold for each
    /// round won, less the guild's cut and the tax, and after the semi-final a weapon for the hero's build. Losing a
    /// round only sends the hero back to the preparation stage, with no extra fee.
    /// Ids are permanent (saves): the flags and numbers below and the quest <see cref="Quest"/>.
    /// </summary>
    public static class RulersDay
    {
        public const string Quest = "q_ch5_rulers_day";
        public const string AnnouncedFlag = "ch5_festival_announced", EnteredFlag = "ch5_tournament_entered", SpeechFlag = "ch5_speech_seen";
        public const string Round1Flag = "ch5_round1_won", Round2Flag = "ch5_round2_won", Round3Flag = "ch5_round3_won", FinalFlag = "ch5_final_reached";
        /// <summary>The scenes: Kael's taunt on Day 1, Rennick under the stands after the semi-final, and the hero telling
        /// him about Corwin at the statue (his dialogue).</summary>
        public const string KaelTauntFlag = "ch5_kael_taunt_seen", RennickTalkFlag = "ch5_rennick_talk_seen", RennickToldFlag = "ch5_rennick_told";
        /// <summary>The city fills up: the eve of Ruler's Day (the day before Day 1) and the festival itself (Day 1 on).
        /// People and the festival dressing come in with these (<see cref="FestivalDressing"/>, NPCs' appearsWithFlag).</summary>
        public const string EveFlag = "ch5_festival_eve", OnFlag = "ch5_festival_on";
        /// <summary>Act 4: Ezra has broken into the final (the chase follows); the chase is over (the hero is caught).</summary>
        public const string EzraFlag = "ch5_ezra_attack_seen", CaughtFlag = "ch5_caught";
        /// <summary>The festival's opening scene has played (Day 1, the morning).</summary>
        public const string OpeningFlag = "ch5_festival_opening_seen";
        /// <summary>Numbers: the calendar day of Day 1, of Day 2 (the morning after the speech) and of Day 3 (the morning after the semi-final).</summary>
        public const string Day1Key = "ch5_festival_day", Day2Key = "ch5_festival_day2", Day3Key = "ch5_festival_day3";
        /// <summary>The herald at the arena gate: "I'm ready for my next fight".</summary>
        public const string NextFightAction = "vm_tournament_next";
        public const int EntryFee = 500, EntryTax = 250, WaitDays = 3;
        public const float SpeechHour = 12f, FinalHour = 15f;
        public static readonly float[] RoundHours = { 9f, 13f, 19f };
        public static readonly int[] RoundPrizes = { 150, 300, 500 };
        public static readonly string[] RoundFlags = { Round1Flag, Round2Flag, Round3Flag };
        /// <summary>The semi-final's prize, one per build (Data/Items, made by VellmarkAct3).</summary>
        public const string WarriorPrize = "item_champions_greatsword", RoguePrize = "item_champions_fang", MagePrize = "item_champions_staff";

        public enum Phase { None, Waiting, Day1, Day2, Day3 }

        static GameSession S => GameSession.Current;

        // ---------------------------------------------------------------- the calendar (pure: tested)

        /// <summary>Where the festival stands. <paramref name="day1"/>, <paramref name="day2"/> and <paramref name="day3"/> are
        /// calendar days, or -1 when not set yet.</summary>
        public static Phase PhaseOf(bool rankA, int day1, int today, bool speechSeen, int day2, bool semiWon, int day3)
        {
            if (!rankA || day1 < 0) return Phase.None;
            if (today < day1) return Phase.Waiting;
            if (!speechSeen || today < day2) return Phase.Day1;
            if (!semiWon || today < day3) return Phase.Day2;
            return Phase.Day3;
        }

        /// <summary>Is tournament round <paramref name="round"/> (0..2) open now? On Day 2 from its hour; on any later day
        /// from the morning; the earlier rounds must be won first.</summary>
        public static bool RoundOpen(int round, int today, float hour, int day2, bool[] won)
        {
            if (round < 0 || round > 2 || day2 < 0 || today < day2) return false;
            for (int i = 0; i < round; i++) if (!won[i]) return false;
            if (won[round]) return false;
            float from = today == day2 ? RoundHours[round] : RoundHours[0];
            return hour >= from;
        }

        /// <summary>The final: from mid-afternoon on Day 3, from the morning on any later day.</summary>
        public static bool FinalOpen(int today, float hour, int day3) => day3 >= 0 && today >= day3 && hour >= (today == day3 ? FinalHour : RoundHours[0]);

        /// <summary>A prize after the guild's quarter and the city's tenth.</summary>
        public static int Net(int prize, out int cut, out int tax) { cut = prize / 4; tax = prize / 10; return prize - cut - tax; }

        // ---------------------------------------------------------------- the save

        static int Num(string key) => S != null && S.Flags.HasNumber(key) ? S.Flags.Number(key) : -1;
        static bool Has(string flag) => S != null && S.Flags.Has(flag);
        static int Today => S != null && S.Clock != null ? S.Clock.Day : 0;
        static float Hour => S != null && S.Clock != null ? S.Clock.Hour : 12f;

        public static Phase Current => S == null ? Phase.None
            : PhaseOf(Has(GuildJobs.RankAFlag), Num(Day1Key), Today, Has(SpeechFlag), Num(Day2Key), Has(Round3Flag), Num(Day3Key));

        public static bool Entered => Has(EnteredFlag);
        /// <summary>The festival is coming or on: the city dresses up, the inn charges more.</summary>
        public static bool Festive => Current != Phase.None;

        /// <summary>How dressed the city is: 0 not at all, 1 announced (the first banners), 2 the eve (stalls going up,
        /// visitors, more guards), 3 the festival.</summary>
        public static int Stage => Has(OnFlag) || Current >= Phase.Day1 ? 3 : Has(EveFlag) ? 2 : Has(AnnouncedFlag) ? 1 : 0;

        /// <summary>The Drowned Gull's city tax on a room: 5 g normally, 10 g while the city fills up, 15 g in the festival.</summary>
        public static int InnTax => Current == Phase.None ? VellmarkStory.InnTax : Current == Phase.Waiting ? VellmarkStory.InnTax * 2 : VellmarkStory.InnTax * 3;

        // ---------------------------------------------------------------- the story

        /// <summary>Rank A: the guild posts Ruler's Day. Day 1 is <see cref="WaitDays"/> days off.</summary>
        public static void Announce()
        {
            var s = S; if (s == null || s.Flags.Has(AnnouncedFlag)) return;
            s.Flags.SetNumber(Day1Key, Today + WaitDays);
            VellmarkStory.Mark(AnnouncedFlag);
            if (s.Quests.StateOf(Quest) == QuestState.Unavailable) s.StartQuest(Quest);
            UIMessageEvent.Show("The guild posts it at once: Ruler's Day in " + WaitDays + " days. The tournament's lists are open — 500 gold, plus tax.", new Color(0.95f, 0.85f, 0.55f));
        }

        /// <summary>Enter the tournament at the guild board: 500 g + 250 g city tax. Returns why not (null = entered).</summary>
        public static string Enter()
        {
            var s = S; var hero = Player.Hero.Current;
            if (s == null || hero == null) return "";
            if (!Has(GuildJobs.RankAFlag)) return "Rank A only.";
            if (Entered) return "You're already on the lists.";
            if (!hero.TryGetComponent(out Player.HeroInventory inv) || inv.Bag.Gold < EntryFee + EntryTax) return "The entry is " + Economy.CityTax.FeeLabel(EntryFee, EntryTax, Economy.CityTax.ArenaLevy) + ".";
            if (!inv.Bag.SpendGold(EntryFee + EntryTax)) return "The entry is " + Economy.CityTax.FeeLabel(EntryFee, EntryTax, Economy.CityTax.ArenaLevy) + ".";
            VellmarkStory.Mark(EnteredFlag);
            UIMessageEvent.Show("Your name goes on the lists: " + Economy.CityTax.FeeLabel(EntryFee, EntryTax, Economy.CityTax.ArenaLevy) + ". Sixteen fighters. Day 2, at the Arena.", new Color(0.95f, 0.85f, 0.55f));
            return null;
        }

        /// <summary>Called by VellmarkManager while the city is loaded (every half second).</summary>
        public static void Tick()
        {
            var s = S; if (s == null || s.Clock == null) return;
            // an older save already at rank A: post the festival now
            if (Has(GuildJobs.RankAFlag) && !Has(AnnouncedFlag)) Announce();
            var phase = Current;
            if (phase != Phase.None && !Has(EveFlag) && Today >= Num(Day1Key) - 1) VellmarkStory.Mark(EveFlag);
            if (phase >= Phase.Day1 && !Has(OnFlag)) VellmarkStory.Mark(OnFlag);
            if (Cinematics.Cutscene.Active || DuelController.Active) return;
            // the chapter's end: a save from there waits at the card; one from the chase (there is none: saving is off
            // while it runs, but a crash leaves the flag) runs it again
            if (Has(CaughtFlag)) { if (!endShown && !UI.StoryScreen.IsOpen) ShowEnd(); return; }
            if (Has(EzraFlag) && !CityChase.Active && !ironsPending) { CityChase.Begin(); return; }
            // Day 1: the festival opens in the morning (or whenever the hero is first out in it), then the speech at noon
            if (phase == Phase.Day1 && !Has(OpeningFlag) && Hour >= 7f && InTheStreets()) Cinematics.FestivalOpeningCutscene.Play();
            else if (phase == Phase.Day1 && !Has(SpeechFlag) && Hour >= SpeechHour && (Has(OpeningFlag) || !InTheStreets())) Cinematics.GovernorSpeechCutscene.PlayOnce();
            // an hour after the speech, Kael finds the hero in the festival crowd
            else if (phase == Phase.Day1 && Has(SpeechFlag) && !Has(KaelTauntFlag) && Hour >= SpeechHour + 1f && Hour < 22f && InTheStreets()) Cinematics.KaelTauntCutscene.Play();
        }

        /// <summary>Out in the city, not inside a building or a job's scene.</summary>
        static bool InTheStreets()
        {
            var h = Player.Hero.Current;
            return h != null && h.gameObject.activeInHierarchy && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameSession.VellmarkScene
                   && VellmarkManager.Current != null && VellmarkManager.Current.HeroDistrict != VellmarkMap.District.None;
        }

        /// <summary>The Governor's speech has been heard (its cutscene's end, or a skip): Day 2 begins tomorrow.</summary>
        public static void SpeechHeard()
        {
            var s = S; if (s == null || Has(SpeechFlag)) return;
            s.Flags.SetNumber(Day2Key, Today + 1);
            VellmarkStory.Mark(SpeechFlag);
        }

        /// <summary>The herald at the arena gate: the next fight, if it's time.</summary>
        public static void NextFight()
        {
            var s = S; if (s == null || DuelController.Active) return;
            if (!Entered) { Herald("Your name isn't on the lists. The guild board takes the entries — " + EntryFee + " gold, plus the city's share."); return; }
            var phase = Current;
            if (phase == Phase.Waiting || phase == Phase.None) { Herald("The lists open on Ruler's Day. Rest, train, and come back then."); return; }
            if (phase == Phase.Day1) { Herald("Today's for the Governor and the festival. The first bouts are tomorrow morning, at nine bells."); return; }
            bool[] won = { Has(Round1Flag), Has(Round2Flag), Has(Round3Flag) };
            if (phase == Phase.Day2)
            {
                for (int r = 0; r < 3; r++)
                {
                    if (won[r]) continue;
                    if (RoundOpen(r, Today, Hour, Num(Day2Key), won)) { Fight(r); return; }
                    float at = Today == Num(Day2Key) ? RoundHours[r] : RoundHours[0];
                    Herald((r == 0 ? "Your first bout" : r == 1 ? "The quarter-final" : "The semi-final") + " is at " + Mathf.RoundToInt(at) + " bells. Not before.");
                    return;
                }
            }
            if (Has(FinalFlag)) { Herald("The final has been fought. Go and rest, champion — if that's what you are."); return; }
            if (FinalOpen(Today, Hour, Num(Day3Key))) { FightFinal(); return; }
            Herald("The final is at " + Mathf.RoundToInt(FinalHour) + " bells, before the Governor's box. Don't be late.");
        }

        static void Herald(string line) => UIMessageEvent.Show("The herald: \"" + line + "\"", new Color(1f, 0.85f, 0.6f));

        static void Fight(int round)
        {
            var spec = round == 0 ? Duels.OttoRound() : round == 1 ? Duels.MordecaiRound() : Duels.KaelRematch();
            DuelController.Begin(spec, won =>
            {
                if (!won || S == null) return;
                VellmarkStory.Mark(RoundFlags[round]);
                int net = Net(RoundPrizes[round], out int cut, out int tax);
                GuildJobs.GiveGold(net);
                UIMessageEvent.Show("Prize: " + RoundPrizes[round] + " gold, less the guild's " + cut + " and " + tax + " city tax.", new Color(1f, 0.85f, 0.35f));
                if (round == 2) SemiFinalWon();
            });
        }

        static void SemiFinalWon()
        {
            var s = S; if (s == null) return;
            s.Flags.SetNumber(Day3Key, Today + 1);
            GivePrizeWeapon();
            UIMessageEvent.Show("The final is tomorrow afternoon, before the Governor's box. Who you face, the herald will tell you then.", new Color(0.95f, 0.85f, 0.55f));
            if (!s.Flags.Has(RennickTalkFlag)) Cinematics.RennickTalkCutscene.Play();
        }

        /// <summary>The semi-final's weapon: for the build the hero fights with (the weapon in hand, else the strongest attribute).</summary>
        static void GivePrizeWeapon()
        {
            var hero = Player.Hero.Current;
            if (hero == null || !hero.TryGetComponent(out Player.HeroInventory inv) || !Services.TryGet(out Items.GameDatabase db)) return;
            var item = db.FindItem(PrizeFor(BuildOf(hero, inv)));
            if (item == null) return;
            inv.Add(new Items.ItemInstance(item, 1));
            UIMessageEvent.Show("The Master of the Lists hands you a champion's weapon: " + item.displayName + ".", new Color(1f, 0.85f, 0.35f));
        }

        /// <summary>Ezra's attack has played (its end or a skip): the arena turns on the hero, and the chase begins.</summary>
        public static void EzraAttacked()
        {
            if (S == null) return;
            VellmarkStory.Mark(EzraFlag);
            // first the irons: the guards get them on his wrists and he breaks away (backlog 55); the chase starts from there
            ironsPending = true;
            Cinematics.ArenaIronsCutscene.Play();
        }

        static bool ironsPending;

        /// <summary>The irons scene is over (its end or a skip): run.</summary>
        public static void ChaseBegins()
        {
            ironsPending = false;
            if (S != null) CityChase.Begin();
        }

        /// <summary>The capture has played (its end or a skip): the city takes everything, the chapter is over. The game
        /// is saved at the chapter's end and the statistics card shows; from that save it shows again, and only the
        /// title is left.</summary>
        public static void Captured()
        {
            var s = S; if (s == null) return;
            if (!Has(CaughtFlag))
            {
                // before they strip him: up to five things hidden, for after the Pit (the user, 2026-11-01)
                var hero = Player.Hero.Current;
                if (keepChosen) { keepChosen = false; TakenAway(keptForPit); keptForPit = null; return; }   // chosen at the chase's end
                if (hero != null && !Cinematics.CutsceneGallery.Testing && hero.TryGetComponent(out Player.HeroInventory inv))
                {
                    UI.KeepFiveWindow.Show(new List<Items.ItemInstance>(inv.AllItems()), kept => TakenAway(kept));
                    return;
                }
                TakenAway(null);
                return;
            }
            ShowEnd();
        }

        static ICollection<Items.ItemInstance> keptForPit;
        static bool keepChosen;

        /// <summary>The five things hidden, chosen at the chase's end before the capture plays (2026-11-06).</summary>
        public static void KeepForThePit(ICollection<Items.ItemInstance> kept) { keptForPit = kept; keepChosen = true; }

        static void TakenAway(ICollection<Items.ItemInstance> kept)
        {
            var s = S; if (s == null) return;
            if (Player.Hero.Current != null) WorldStash.Confiscate(Player.Hero.Current, kept);
            VellmarkStory.Mark(CaughtFlag);
            s.SaveAtChapterEnd();
            ShowEnd();
        }

        /// <summary>The hero has been taken (Chapter V is over).</summary>
        public static bool Caught => Has(CaughtFlag);

        static bool endShown;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEnd() { endShown = false; keepChosen = false; keptForPit = null; ironsPending = false; }

        static void ShowEnd()
        {
            endShown = true;
            var hero = Player.Hero.Current;
            UI.StoryScreen.ShowChapterFiveEnding();   // (reads the hero's level: before hiding)
            if (hero != null) hero.gameObject.SetActive(false);   // in the cart, on the road to the Pit
        }

        public static string PrizeFor(Items.GearRole role) => role == Items.GearRole.Mage ? MagePrize : role == Items.GearRole.Rogue ? RoguePrize : WarriorPrize;

        static Items.GearRole BuildOf(Player.Hero hero, Player.HeroInventory inv)
        {
            var w = inv.Gear[Items.WornSlot.Weapon];
            if (w != null && w.Definition.role != Items.GearRole.Any) return w.Definition.role;
            float str = hero.Stats.Get(Stats.Stat.Strength), dex = hero.Stats.Get(Stats.Stat.Dexterity), intel = hero.Stats.Get(Stats.Stat.Intelligence);
            return intel >= str && intel >= dex ? Items.GearRole.Mage : dex > str ? Items.GearRole.Rogue : Items.GearRole.Warrior;
        }

        static void FightFinal()
        {
            DuelController.Begin(Duels.RennickFinal(), reached =>
            {
                if (!reached || S == null) return;
                VellmarkStory.Mark(FinalFlag);
                Cinematics.EzraAttackCutscene.Play();   // Act 4: the gate bursts
            });
        }
    }
}
