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
    /// <summary>Dying: recording it, then where and how the hero wakes for each place and chapter.</summary>
    public partial class GameSession
    {
        // ---------------- death ----------------

        void OnPlayerDied(PlayerDiedEvent e)
        {
            Statistics.Deaths++;
            RecordDeathInSave();
            if (!handlingDeath) StartCoroutine(AfterDeath());
        }

        /// <summary>
        /// Every death counts, wherever it happens (a boss fight, a test of nerve at sea, a rewind to a checkpoint):
        /// the count is written straight into the save file, so neither a reload nor a fight that can't be saved
        /// mid-way loses it. Only the death count changes in the file — nothing else of the save is touched.
        /// </summary>
        void RecordDeathInSave()
        {
            if (Cinematics.CutsceneGallery.Testing || StartedInScene || !SaveSystem.Exists()) return;
            var data = SaveSystem.Read();
            if (data == null || data.statistics == null || data.statistics.deaths >= Statistics.Deaths) return;
            data.statistics.deaths = Statistics.Deaths;
            SaveSystem.Write(data);
        }

        /// <summary>
        /// Died in the dungeon: back to the moment you entered it (XP, loot, gold, used potions, floor
        /// progress all revert; time and statistics keep going) and wake up at the cave in town.
        /// Chapter II, died outside Sunwell: back to the moment you left the village, waking in Sunwell.
        /// Died elsewhere: load the last save, or (no save yet) wake at the guild.
        /// </summary>
        IEnumerator AfterDeath()
        {
            handlingDeath = true;
            yield return new WaitForSeconds(deathScreenSeconds);
            handlingDeath = false;
            refreshAfterDeath = true;   // however it comes back, you wake half-fed, half-rested, healed
            var hero = Hero.Current;
            if (hero == null || hero.IsAlive) yield break;

            if (Desert.SandwormFight.HandleDeath()) yield break;   // the Chapter II opening fight just restarts
            if (Desert.VillageSiege.HandleDeath()) yield break;    // the stand at Sunwell restarts too
            if (Cinematics.BossTest.HandleDeath()) yield break;    // a boss test scene: just back on your feet
            if (Homestead.WolvesAtDusk.HandleDeath()) yield break; // Chapter 0: the wolves at dusk start over
            if (Homecoming.TravellerFight.HandleDeath()) yield break;   // Chapter IX: "Prepare yourself", and the Traveller again
            if (Homecoming.AshvaleAssault.HandleDeath()) yield break;   // Chapter IX: the assault starts over at the Hollow's mouth
            if (Homecoming.HerFight.HandleDeath()) yield break;         // Chapter IX: her fight again, from her scene
            if (SceneManager.GetActiveScene().name == JungleScene) Mark(Assault.AssaultStory.JungleFell);   // (no "Not a Scratch")
            if (Assault.MissionRun.HandleDeath()) yield break;          // Chapter XI: that stage of the mission again
            if (Assault.WardensFight.HandleDeath()) yield break;        // Chapter XI: the wardens' fight again
            if (Throne.ShadowHost.HandleDeath()) yield break;          // Chapter XII: that phase of Morwen's fight again

            // Chapter VIII: died in the mountains, the mine or the caves under it: back to the moment he walked out of
            // Emberfall, waking in the village (before he reached it: the moment the climb began, at the mountains' foot)
            string died = SceneManager.GetActiveScene().name;
            if (greyspineHome != null && (died == GreyspineScene || died == Mountain.MineEntrance.Scene || died == Mountain.MineIncident.CavesScene))
            {
                var snap = greyspineHome;
                // the world itself doesn't go back with him: a felled tree stays down, and the animal at a trail's end
                // that was out today doesn't come again today (the user, 2026-11-19: "the bear and the tree by the village
                // keep coming back")
                var kept = Flags.Starting(Mountain.FellableTree.FlagPrefix, Mountain.TrackTrail.DayPrefix);
                Flags.Restore(snap.flags);
                foreach (var f in kept) { int hash = f.IndexOf('#'); if (hash > 0) Flags.SetNumber(f.Substring(0, hash), int.Parse(f.Substring(hash + 1))); else Flags.Set(f, true); }
                Mountain.YetiLair.UndoUnsafeKill(Flags);   // (killed out there but never got home with it: it's back, 2026-11-24)
                RestoreQuests(snap);
                ApplyHeroState(snap);
                // (the miner's chart keeps what he drew: what he saw down there he still knows, the user 2026-11-19: "if I died in
                // the dungeon, the map of where I'd been stays")
                Expeditions.Clear();   // the mine as it was when he left the village
                if (snap.expeditionIds != null && snap.expeditions != null)
                    for (int i = 0; i < snap.expeditionIds.Count && i < snap.expeditions.Count; i++)
                    {
                        var ex = GameStateMapper.RestoreDungeon(snap.expeditions[i]);
                        if (ex != null && !string.IsNullOrEmpty(snap.expeditionIds[i])) Expeditions[snap.expeditionIds[i]] = ex;
                    }
                RewindReason = Flags.Has(Mountain.GreyspineStory.ReachedEmberfall)
                    ? "They carried you in out of the snow. You wake in Emberfall the next morning with nothing of what you found out there: as you were when you walked out of the gate."
                    : "The cold takes you... and you wake at the foot of the mountains the next morning, as you were when the climb began.";
                Clock.SetTotalMinutes(NextMorning(Clock.TotalMinutes));   // (the user, 2026-11-17: "he always wakes in the village, by day")
                Travel(GreyspineScene, ArriveGreyspineFell);
                yield break;
            }
            // ...and died inside Emberfall (thirst, the cold of a hall with no fire): he loses nothing, the village takes
            // him in, and he wakes on its square the next morning (asked, 2026-11-17: "nothing is lost")
            if (died == GreyspineScene && Flags.Has(Mountain.GreyspineStory.ReachedEmberfall) && !StartedInScene && !Cinematics.CutsceneGallery.Testing)
            {
                Mountain.YetiLair.UndoUnsafeKill(Flags);   // (a kill not carried home doesn't stand, 2026-11-24)
                ApplyHeroState(CaptureState());   // (himself as he is: back on his feet, nothing taken)
                RewindReason = "They found you and carried you in. You wake in Emberfall the next morning, sore but alive.";
                Clock.SetTotalMinutes(NextMorning(Clock.TotalMinutes));
                Travel(GreyspineScene, ArriveGreyspineFell);
                yield break;
            }
            // Chapter IV: died in the hold — back to the moment you went down the black stairs, waking at the top of them
            if (SceneManager.GetActiveScene().name == HoldScene && dungeonEntry != null)
            {
                var snap = dungeonEntry;
                dungeonEntry = null;
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Hold = GameStateMapper.RestoreDungeon(snap.hold);   // the hold as it was when you went down
                RewindReason = "You wake at the top of the black stairs, gasping, as if you'd never gone down.";
                Travel(GhostShipScene, ArriveFromHold);
                yield break;
            }
            if (DungeonManager.Current != null && dungeonEntry != null)
            {
                var snap = dungeonEntry;
                dungeonEntry = null;
                Dungeon = snap.dungeon.exists ? GameStateMapper.RestoreDungeon(snap.dungeon) : (Dungeon != null ? Dungeon.Fresh() : null);
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Travel(DungeonManager.Current.Ninth ? AshvaleRuinsScene : TownScene, ArriveFromDungeon);   // (Chapter IX: back in ruined Ashvale)
                yield break;
            }
            // Chapter II: died out in the Sunscar (dunes, temple, canyon) — wake in Sunwell, as you were when you left it
            if (villageExit != null)   // only ever set in Chapter II, by leaving Sunwell
            {
                var snap = villageExit;
                bool atCamp = villageExitAtCamp && snap.hasCamp;
                if (!atCamp) villageExit = null;   // the tent stays a checkpoint until you sleep elsewhere or pack it up
                villageExitAtCamp = atCamp;
                if (snap.dungeon != null && snap.dungeon.exists) Dungeon = GameStateMapper.RestoreDungeon(snap.dungeon);
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Camp = snap.hasCamp ? new Vector3(snap.campX, snap.campY, snap.campZ) : (Vector3?)null;
                RespawnPosition = new Vector3(snap.posX, snap.posY, snap.posZ);
                Travel(DesertScene, atCamp ? ArriveCampRespawn : ArriveVillageRespawn);
                yield break;
            }
            // Chapter III: died in the night in Saltreach — back to the start of this dusk, waking by the fountain
            string here = SceneManager.GetActiveScene().name;
            if ((here == CoastScene || here == VoyageScene) && coastCheckpoint != null && RewindCoast(here == VoyageScene ? "Again. Hold the deck." : "You fall... and wake where it began.")) yield break;
            if (SceneManager.GetActiveScene().name == CoastScene && duskSnapshot != null)
            {
                var snap = duskSnapshot;
                Flags.Restore(snap.flags);
                RestoreQuests(snap);
                ApplyHeroState(snap);
                Clock.SetTotalMinutes(snap.clockMinutes);
                Travel(CoastScene, ArriveCoastRespawn);
                yield break;
            }
            // (a game started straight from a scene in the editor is a throwaway: it never loads the real save slot —
            // a death in the homestead test run used to drop it into the player's own Chapter IV game; nor do the
            // Cutscene Gallery and the boss tests, which a player opens from the title screen)
            // Chapter VI: the Pit has no checkpoint of its own; he comes to at the last save, and is told so (2026-11-07)
            if (Pit.PitManager.Current != null) RewindReason = Pit.PitManager.Current.DeathReason;
            if (!StartedInScene && !Cinematics.CutsceneGallery.Testing && LoadGame()) yield break;
            if (RewindReason == PitDeathReason || RewindReason == Pit.PitManager.FellReason) RewindReason = null;

            // Nothing to go back to (test scenes, or starving before the first save).
            var dm = DungeonManager.Current;
            var spawn = SpawnPoint.Find(ArriveNewGame);
            hero.Revive(dm != null ? dm.RespawnPosition : spawn != null ? spawn.transform.position : hero.transform.position);
            WakeAfterDeath();
        }

        /// <summary>Chapter VIII: a death wakes him at <see cref="WakeHour"/> of the next day.</summary>
        public const float WakeHour = 8f;
        /// <summary>The clock at <see cref="WakeHour"/> on the day after <paramref name="totalMinutes"/>.</summary>
        public static double NextMorning(double totalMinutes) => (System.Math.Floor(totalMinutes / Survival.GameClock.MinutesPerDay) + 1) * Survival.GameClock.MinutesPerDay + WakeHour * 60.0;

        bool refreshAfterDeath;
        /// <summary>Waking from a death (back at the last save or checkpoint): three quarters of his health, full mana and stamina, the poison halved, and food,
        /// energy and water all at half, whatever they were when that save was made.</summary>
        void WakeAfterDeath()
        {
            refreshAfterDeath = false;
            var hero = Hero.Current;
            if (hero == null) return;
            if (hero.TryGetComponent(out Survival.HeroSurvival sv)) sv.Restore(DeathNeeds, 1f - DeathNeeds);
            if (hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Restore(dn.BodyTemp, DeathNeeds);
            // the poison halved, and three quarters of his health (2026-11-07, the user); mana and stamina full
            var pz = Survival.HeroPoison.Current;
            if (pz != null && pz.Value > 0f) pz.Restore(pz.Value * DeathPoison);
            hero.Damageable.Health.SetCurrent(hero.Damageable.Health.Max * DeathHealth);
            hero.Mana.Fill();
            hero.Stamina.Fill();
        }
        public const float DeathNeeds = 0.5f, DeathPoison = 0.5f, DeathHealth = 0.75f;
        public const string PitDeathReason = "Everything goes black. You come to on the stone, aching: they left you for dead.";
    }
}
