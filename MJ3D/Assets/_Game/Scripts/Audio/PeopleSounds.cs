using Ashvale.Npc;
using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// The towns sound lived in (the user, 2026-11-01): now and then someone near the hero laughs or coughs, and the
    /// person you click answers with a short "hm?" before they speak. CC0 recordings (Sfx/Laugh, Sfx/Greet, Sfx/Cough);
    /// the crowd's murmur and the inns' voices are ambience beds (<see cref="AmbienceKind.Crowd"/>, <see cref="AmbienceKind.Tavern"/>).
    /// </summary>
    public static class PeopleSounds
    {
        const float Near = 16f, MinGap = 14f, MaxGap = 32f;
        static float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => next = 0f;

        /// <summary>Called by the director every few frames: one laugh or cough at a time, from someone near.</summary>
        public static void Tick(Vector3 at, string scene)
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Random.Range(MinGap, MaxGap);
            if (World.TitleScene.Active || Cinematics.Cutscene.Active || UI.DialogueWindow.IsOpen || !World.FolkTalk.Town(scene)) return;
            NpcBrain pick = null; int seen = 0;
            foreach (var n in NpcBrain.All)
            {
                if (n == null || !n.isActiveAndEnabled || n.Talking) continue;
                if (n.Inside || n.Asleep) continue;   // (indoors or in bed: no laugh out of nowhere in the night street, 2026-11-24)
                if ((n.transform.position - at).sqrMagnitude > Near * Near) continue;
                if (Random.Range(0, ++seen) == 0) pick = n;   // any one of them, evenly
            }
            if (pick == null) return;
            float pitch = Cinematics.Cutscene.VoicePitch(pick.Definition != null ? pick.Definition.id : pick.name);
            bool laugh = Random.value < 0.6f;
            AudioDirector.Play(laugh ? SfxKind.Laugh : SfxKind.Cough, laugh ? 0.45f : 0.5f, Mathf.Clamp(pitch, 0.85f, 1.2f), pick.transform.position);
        }

        /// <summary>The one you clicked looks up: "hm?" in their own voice.</summary>
        public static void Greet(NpcBrain npc)
        {
            if (npc == null) return;
            float pitch = Cinematics.Cutscene.VoicePitch(npc.Definition != null ? npc.Definition.id : npc.name);
            AudioDirector.Play(SfxKind.Greet, 0.6f, Mathf.Clamp(pitch, 0.8f, 1.25f), npc.transform.position);
        }
    }
}
