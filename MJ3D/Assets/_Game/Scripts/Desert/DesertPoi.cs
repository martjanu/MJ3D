using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>A place in the desert the world map shows once found (village, oasis, temple, canyon, ruins).</summary>
    public class DesertPoi : MonoBehaviour
    {
        public string id = "poi";
        public string displayName = "Place";
        public string icon = "map_portal";
        public float discoverRadius = 30f;
        [TextArea] public string discoverMessage;

        public bool Discovered => GameSession.Current != null && GameSession.Current.Flags.Has("poi_" + id);

        void Start() { if (DesertManager.Current != null) DesertManager.Current.Register(this); }

        public void CheckDiscovered(Vector3 heroPos)
        {
            if (Discovered) return;
            Vector3 d = heroPos - transform.position; d.y = 0f;
            if (d.magnitude > discoverRadius) return;
            var s = GameSession.Current;
            s.Flags.Set("poi_" + id, true);
            s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, "poi_" + id);
            if (s.Quests.StateOf(DesertManager.FindVillageQuest) == Quests.QuestState.Complete) s.CompleteQuest(DesertManager.FindVillageQuest);   // self-given: done on arrival
            UIMessageEvent.Show("Discovered: " + displayName + (string.IsNullOrEmpty(discoverMessage) ? "" : "  —  " + discoverMessage), new Color(1f, 0.85f, 0.5f));
            Audio.AudioDirector.Play(Audio.SfxKind.QuestDone, 0.6f, 1.2f);
            if (id == "village") Cinematics.SunwellCutscene.Play(heroPos);   // finally: people
        }
    }
}
