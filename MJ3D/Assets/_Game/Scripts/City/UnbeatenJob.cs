using Ashvale.Core;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "The Unbeaten" (the Arena): Kael Draven, rank A, has never lost a duel, and the B → A tier needs you to
    /// beat him. He fights only at night, when the stands are full — talk to him at the arena gate after dusk ("Let's
    /// give them a show" runs <see cref="DuelAction"/>). The duel itself is <see cref="Duels.KaelDuel"/>; he stands aside
    /// while his duel body fights. Added to the Vellmark manager at runtime.
    /// </summary>
    public class UnbeatenJob : MonoBehaviour
    {
        public const string Quest = GuildJobs.RequiredB, Kael = "npc_c5_kael", DuelAction = "vm_kael_duel";
        const float NightFrom = 18f, NightTo = 2f;

        static GameSession S => GameSession.Current;

        void OnEnable() => Dialogue.DialogueActions.Register(DuelAction, StartDuel);
        void OnDisable() => Dialogue.DialogueActions.Unregister(DuelAction);

        static void StartDuel()
        {
            var s = S; if (s == null || s.Flags.Has(Duels.KaelWonFlag) || DuelController.Active) return;
            if (s.Quests.StateOf(Quest) != QuestState.Active) return;
            float h = s.Clock != null ? s.Clock.Hour : 20f;
            if (h < NightFrom && h >= NightTo)
            {
                // after the stands empty (2–6) it's still dark: "daylight" would be wrong
                UIMessageEvent.Show(h < 6f ? "Kael Draven: \"At this hour? The crowd's gone home to bed. Come back after dusk, rookie.\""
                                           : "Kael Draven: \"In daylight? To empty stands? Come back when the lamps are lit, rookie.\"", new Color(1f, 0.85f, 0.6f));
                return;
            }
            Npc.NpcBrain npc = null;
            foreach (var n in Npc.NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == Kael) npc = n;
            if (npc != null) npc.gameObject.SetActive(false);
            DuelController.Begin(Duels.KaelDuel(), won =>
            {
                if (npc != null) npc.gameObject.SetActive(true);
                if (!won || S == null) return;
                VellmarkStory.Mark(Duels.KaelWonFlag);
                UIMessageEvent.Show("Silence. Then a single pair of hands claps somewhere high in the stands — and the whole arena roars, for you this time.", new Color(0.95f, 0.85f, 0.55f));
            });
        }
    }
}
