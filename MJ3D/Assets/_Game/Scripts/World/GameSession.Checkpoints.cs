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
    /// <summary>Snapshots the hero is put back to: entering the dungeon, leaving the village, Chapter III dusk and coast checkpoints, the camp.</summary>
    public partial class GameSession
    {
        /// <summary>The hero as they were when they last walked into the dungeon (null in town).</summary>
        public bool HasDungeonEntrySnapshot => dungeonEntry != null;

        SaveData dungeonEntry;
        SaveData villageExit;
        /// <summary>Chapter III: everything as it was when tonight's dusk began. Dying before dawn puts it all back.</summary>
        SaveData duskSnapshot;
        public bool HasDuskSnapshot => duskSnapshot != null;
        public void TakeDuskSnapshot() { if (Hero.Current != null && Hero.Current.IsAlive && !handlingDeath) duskSnapshot = CaptureState(); }
        public void ClearDuskSnapshot() => duskSnapshot = null;

        /// <summary>
        /// A story checkpoint in Saltreach (the keeper sets off home): if the hero or the one being escorted dies,
        /// everything goes back to this moment and the hero stands where they stood. Wins over the dusk snapshot.
        /// </summary>
        SaveData coastCheckpoint;
        public bool HasCoastCheckpoint => coastCheckpoint != null;
        public void TakeCoastCheckpoint() { if (Hero.Current != null && Hero.Current.IsAlive && !handlingDeath) coastCheckpoint = CaptureState(); }
        public void ClearCoastCheckpoint() => coastCheckpoint = null;

        /// <summary>Back to the coast checkpoint (or, without one, to the start of this dusk). False if there is neither.</summary>
        public bool RewindCoast(string why)
        {
            var snap = coastCheckpoint ?? duskSnapshot;
            if (snap == null) return false;
            Flags.Restore(snap.flags);
            RestoreQuests(snap);
            ApplyHeroState(snap);
            Clock.SetTotalMinutes(snap.clockMinutes);
            if (coastCheckpoint != null)
            {
                LoadPosition = new Vector3(snap.posX, snap.posY, snap.posZ);
                LoadYaw = snap.yaw;
                RewindReason = why;
                Travel(string.IsNullOrEmpty(snap.scene) ? CoastScene : snap.scene, ArriveLoad);   // Saltreach, or the ship at sea
            }
            else { RewindReason = why; Travel(CoastScene, ArriveCoastRespawn); }
            return true;
        }

        /// <summary>Shown once after a rewind (what went wrong).</summary>
        public string RewindReason { get; set; }
        bool handlingDeath;

        /// <summary>
        /// Chapter II: remember the hero exactly as they leave Sunwell. Dying anywhere outside (dunes, temple,
        /// canyon) puts everything back to this moment and wakes them in the village. Null while inside.
        /// </summary>
        public void MarkLeftVillage() { if (Hero.Current != null && Hero.Current.IsAlive) { villageExit = CaptureState(); villageExitAtCamp = false; } }
        public void MarkInVillage() { villageExit = null; villageExitAtCamp = false; }
        /// <summary>Slept in the camp tent: dying out in the desert now returns here (as you were after the night).</summary>
        public void MarkCampCheckpoint() { if (SceneManager.GetActiveScene().name == CoastScene) return; if (Hero.Current != null && Hero.Current.IsAlive && HasCamp) { villageExitAtCamp = true; villageExit = CaptureState(); } }
        bool villageExitAtCamp;

        /// <summary>Chapter II camp tent (saved). Null = not pitched.</summary>
        public Vector3? Camp { get; private set; }
        public bool HasCamp => Camp.HasValue;
        public void SetCamp(Vector3 at) => Camp = at;
        public void ClearCamp() { Camp = null; if (villageExitAtCamp) { villageExit = null; villageExitAtCamp = false; } }
        /// <summary>Where the hero wakes after a camp respawn.</summary>
        public Vector3 RespawnPosition { get; private set; }
        public bool HasVillageExitSnapshot => villageExit != null;

        /// <summary>
        /// Chapter VIII (the user, 2026-11-17: "if the player dies he always comes to in the village; all progress is
        /// gone, as in Chapters I and II"): the hero exactly as he walked out of Emberfall's gate. Dying anywhere outside
        /// it (the Snowfields, the passes, the mine, the caves under it) puts everything back to this moment and wakes
        /// him in the village; a fire of his own out there is no checkpoint. Before he has reached Emberfall it is the
        /// moment the climb began, and he wakes at the foot of the mountains. Null while he is inside the village.
        /// </summary>
        SaveData greyspineHome;
        public bool HasGreyspineHome => greyspineHome != null;
        public void MarkGreyspineHome() { if (Hero.Current != null && Hero.Current.IsAlive && !handlingDeath && !IsTraveling) greyspineHome = CaptureState(); }
        public void ClearGreyspineHome() => greyspineHome = null;
        /// <summary>Arriving in the Greyspine after a death there.</summary>
        public const string ArriveGreyspineFell = "greyspine_fell";
        /// <summary>Arriving on Emberfall's square by the chapter's scroll.</summary>
        public const string ArriveGreyspineScroll = "greyspine_scroll";
    }
}
