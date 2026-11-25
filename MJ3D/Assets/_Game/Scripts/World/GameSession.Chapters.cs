using System.Collections;
using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Quests;
using Ashvale.CameraSystem;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Save;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>Starting a new game and each chapter, and the rules a chapter sets (attribute cap, spells) — also re-applied on load.</summary>
    public partial class GameSession
    {
        /// <summary>Chapter VI: the Pit (floors, prisoners, the platform), saved with the game; null until the hero is
        /// thrown in (<see cref="Pit.PitWorld"/> runs its rules).</summary>
        public Pit.PitData PitState { get; set; }

        /// <summary>New game from the title screen: name the hero and walk out in front of the guild.</summary>
        public void BeginNewGame(string heroName) => BeginNewGame(heroName, Player.HeroLooks.Default);

        /// <summary>A new game as this hero (<see cref="Player.HeroLooks"/>, chosen on the title's New Game screen).</summary>
        public void BeginNewGame(string heroName, int heroLook)
        {
            SetHeroLook(heroLook);
            HeroName = string.IsNullOrEmpty(heroName) ? "Adventurer" : heroName;
            Epithet = "";   // signed at the Vellmark guild (Chapter V)
            WorldStash.Clear();
            Expeditions.Clear();
            PitState = null;
            villageExit = null; villageExitAtCamp = false; greyspineHome = null; Camp = null;
            Flags.Set(TempleBossV2, true);   // a new game only ever knows the new temple
            Cinematics.Romance.Choose(Flags, WorldSeed != 0 ? WorldSeed : System.Environment.TickCount);
            // the world prologue first (PrologueStage opens Chapter 0 when it ends or is skipped)
            if (Application.CanStreamedLevelBeLoaded(PrologueScene) && Application.CanStreamedLevelBeLoaded(HomesteadScene)) { Travel(PrologueScene, ArrivePrologue); return; }
            if (Application.CanStreamedLevelBeLoaded(HomesteadScene)) { BeginChapter0(); return; }
            Statistics.StartChapter(1, Clock.Day);
            Travel(TownScene, ArriveNewGame);
        }

        /// <summary>The chapter the game is in now, 0 (the Quiet Life) to XI, from the story flags (as the title's save list reads it).</summary>
        public int CurrentChapter()
        {
            bool F(string f) => Flags.Has(f);
            if (F(Throne.ThroneStory.Started)) return 12;
            if (F(Assault.AssaultStory.Started)) return 11;
            if (F(Canopy.CanopyStory.Started)) return 10;
            if (F(Homecoming.HomecomingStory.Started)) return 9;
            if (F(Mountain.GreyspineStory.Started)) return 8;
            if (F(Wildwood.WildwoodStory.Started)) return 7;
            if (F(Pit.PitStory.Started)) return 6;
            if (F("chapter5_started")) return 5;
            if (F("chapter4_started")) return 4;
            if (F("chapter3_started")) return 3;
            if (F("chapter2_started") || F("ch2_arrived")) return 2;
            if (F("chapter0_started") && !F("chapter0_done")) return 0;
            return 1;
        }

        /// <summary>Chapter 0 (the tutorial): a weaker hero — every attribute at 1 with the points to raise them all to 5,
        /// no spells yet (the cellar's books teach them) — on his homestead in the forest. He leaves for Ashvale exactly as
        /// Chapter I used to start him.</summary>
        public void BeginChapter0()
        {
            Flags.Set("chapter0_started", true); Statistics.StartChapter(0, Clock.Day);   // (each chapter's own time and numbers)
            var hero = Hero.Current;
            if (hero != null)
            {
                var st = hero.Stats;
                var attrs = st.CopyBaseAttributes();
                int points = 0;
                for (int i = 0; i < attrs.Length; i++) { points += Mathf.RoundToInt(attrs[i]) - Chapter0StartAttribute; attrs[i] = Chapter0StartAttribute; }
                st.SetState(st.Level, st.Xp, Mathf.Max(0, points), attrs);
                st.AttributeCap = Chapter0AttributeCap;
                var caster = hero.GetComponent<Skills.SkillCaster>();
                if (caster != null) caster.ForgetAll();
                hero.Damageable.Health.Fill(); hero.Mana.Fill(); hero.Stamina.Fill();
            }
            Travel(HomesteadScene, ArriveChapter0);
        }

        /// <summary>Chapter 0 is over: the cart has left the homestead and Chapter I opens as it always did (the newcomer on the cart).</summary>
        public void BeginChapter1()
        {
            Flags.Set("chapter0_done", true); Statistics.StartChapter(1, Clock.Day);   // (each chapter's own time and numbers)
            var hero = Hero.Current;
            if (hero != null) hero.Stats.AttributeCap = 0;
            Quests.RemoveWhere(id => id.StartsWith("q_ch0"));
            Travel(TownScene, ArriveNewGame);
        }

        /// <summary>The attribute cap follows the chapter (a loaded Chapter 0 save keeps it; anything later has none).</summary>
        public void ApplyChapterRules()
        {
            var hero = Hero.Current;
            if (hero != null) hero.Stats.AttributeCap = Flags.Has("chapter0_started") && !Flags.Has("chapter0_done") ? Chapter0AttributeCap : 0;
        }

        /// <summary>After the teleport incident: the hero wakes near a desert village far from home (Chapter II).</summary>
        public void BeginChapter2()
        {
            Flags.Set("chapter2_started", true); Statistics.StartChapter(2, Clock.Day);   // (each chapter's own time and numbers)
            // a new chapter starts with a clean quest log: everything from Ashvale is behind you
            Quests.RemoveWhere(id => !id.StartsWith("q_ch2") && !id.StartsWith("q_ch3"));
            Travel(DesertScene, ArriveChapter2);
        }

        /// <summary>The crossing is over: the hero comes over the last dune above Saltreach (Chapter III).</summary>
        public void BeginChapter3()
        {
            Flags.Set("chapter3_started", true); Statistics.StartChapter(3, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch3"));
            if (HasCamp) Desert.CampTent.PackUp();   // the kit back in the bag: in Saltreach it goes up in the town hall
            if (Hero.Current != null && Hero.Current.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Restore(0f, Mathf.Max(dn.Water, 0.6f));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            Travel(CoastScene, ArriveChapter3);
        }

        /// <summary>Chapter IV: the morning after the Kittiwake went down, aboard the ghost galleon.</summary>
        public void BeginChapter4()
        {
            Flags.Set("chapter4_started", true); Statistics.StartChapter(4, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch4"));
            ClearCoastCheckpoint();
            // the night goes by in the fog: wake at eight the next morning
            double day0 = System.Math.Floor(Clock.TotalMinutes / Survival.GameClock.MinutesPerDay);
            Clock.SetTotalMinutes((day0 + 1) * Survival.GameClock.MinutesPerDay + 8.0 * 60.0);
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            Travel(GhostShipScene, ArriveChapter4);
        }

        /// <summary>Chapter V: off the boat at the arrival pier, on foot in Vellmark (the harbour scene already set the
        /// clock to that morning). The guild's rank points, banked or earned, go with you; the quest log starts clean.</summary>
        public void BeginChapter5()
        {
            Flags.Set("chapter5_started", true); Statistics.StartChapter(5, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch5"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            Travel(VellmarkScene, ArriveChapter5);
        }

        /// <summary>Chapter VI: thrown into the Pit (right after Chapter V's card, or Continue on a save made there). A fresh
        /// Pit; the quest log starts clean; the Pit itself takes his spells and puts him in the rags.</summary>
        public void BeginChapter6()
        {
            Flags.Set(Pit.PitStory.Started, true); Statistics.StartChapter(6, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch6"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Travel(PitScene, ArriveChapter6);
        }

        /// <summary>Chapter VII: out of the Pit's staff door with Nyx and into the Wildwood (right after Chapter VI's card,
        /// or Continue on a save made at its end). The quest log starts clean; the Pit's hands are empty now (his
        /// weapon stays in his hand, the bag is his again); the rags come off from here on; region 1, no stars.</summary>
        public void BeginChapter7()
        {
            Flags.Set(Wildwood.WildwoodStory.Started, true); Statistics.StartChapter(7, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch7"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Flags.SetNumber(Wildwood.WildwoodStory.RegionKey, Wildwood.WildwoodStory.Road);
            Flags.SetNumber(Wildwood.WildwoodStory.StarsKey, 0);
            Flags.SetNumber(Wildwood.WildwoodStory.PeakKey, 0);
            Travel(WildwoodScene, ArriveChapter7);
        }

        /// <summary>Chapter VIII: over the Greyspine (right after Chapter VII's card, or Continue on a save made at its end).
        /// The quest log starts clean except for what carries on; region 1, the grey foothills; nobody hunts him any more.</summary>
        public void BeginChapter8()
        {
            Flags.Set(Mountain.GreyspineStory.Started, true); Statistics.StartChapter(8, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch8"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Flags.SetNumber(Mountain.GreyspineStory.RegionKey, Mountain.GreyspineStory.Foothills);
            Travel(GreyspineScene, ArriveChapter8);
        }

        /// <summary>Chapter IX: Ashvale again (right after Chapter VIII's card, or Continue on a save made at its end). The
        /// quest log starts clean except what carries on; the meadows at the foot of the Greyspine, no stars yet.</summary>
        public void BeginChapter9()
        {
            Flags.Set(Homecoming.HomecomingStory.Started, true); Statistics.StartChapter(9, Clock.Day);   // (each chapter's own time and numbers)
            Quests.RemoveWhere(id => !id.StartsWith("q_ch9"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Flags.SetNumber(Homecoming.HomecomingStory.RegionKey, Homecoming.HomecomingStory.Meadows);
            Flags.SetNumber(Homecoming.HomecomingStory.StarsKey, 0);
            Flags.SetNumber(Homecoming.HomecomingStory.PeakKey, 0);
            Travel(WestlandsScene, ArriveChapter9);
        }

        /// <summary>Chapter X: the camp in the canopy (right after Chapter IX's card, or Continue on a save made at its end).
        /// The quest log starts clean except what carries on; out of Vaelor's teleport onto the camp's deck.</summary>
        public void BeginChapter10()
        {
            Flags.Set(Canopy.CanopyStory.Started, true); Statistics.StartChapter(10, Clock.Day);   // (each chapter's own time and numbers)
            // the user: the arrival is at dusk, the lanterns coming on
            if (Clock != null) Clock.AdvanceHours((18.5f - Clock.Hour + 24f) % 24f);
            Quests.RemoveWhere(id => !id.StartsWith("q_ch10"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Travel(CanopyScene, Canopy.CanopyStory.ArriveCamp);
        }

        /// <summary>Chapter XI: the assault, part one (right after Chapter X's card, or Continue on a save made at its end).
        /// The quest log starts clean except what carries on; the night after the fall, out of the river (the governors'
        /// scene plays first).</summary>
        public void BeginChapter11()
        {
            Flags.Set(Assault.AssaultStory.Started, true); Statistics.StartChapter(11, Clock.Day);   // (each chapter's own time and numbers)
            // the river carried them out at night: they come ashore a little before midnight
            if (Clock != null) Clock.AdvanceHours((23.5f - Clock.Hour + 24f) % 24f);
            Quests.RemoveWhere(id => !id.StartsWith("q_ch11"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Travel(JungleScene, Assault.AssaultStory.ArriveRiver);
        }

        /// <summary>Chapter XII: the assault, part two — the throne (right after Chapter XI's card, or Continue on a save made
        /// at its end). The quest log starts clean except what carries on; dawn in the gardens, through the Golden Gate (a
        /// save from before Vaelor's death sees it first, as a memory: <see cref="Throne.KeepManager"/>).</summary>
        public void BeginChapter12()
        {
            Flags.Set(Throne.ThroneStory.Started, true); Statistics.StartChapter(12, Clock.Day);   // (each chapter's own time and numbers)
            // the night and the rain end at dawn (the user): through the Golden Gate as it breaks
            if (Clock != null) Clock.AdvanceHours((6.2f - Clock.Hour + 24f) % 24f);
            Quests.RemoveWhere(id => !id.StartsWith("q_ch12"));
            villageExit = null; villageExitAtCamp = false; greyspineHome = null;
            PitState = null;
            Survival.SurvivalNeeds.Paused = false;
            Flags.SetNumber(Throne.ThroneStory.LevelKey, Throne.ThroneStory.Gardens);
            StartQuest(Throne.ThroneStory.QuestKeep);
            Travel(KeepScene, Throne.ThroneStory.ArriveGardens);
        }
    }
}
