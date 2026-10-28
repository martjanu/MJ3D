using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Ruler's Day's dressing in Vellmark (built by the editor's VellmarkAct3 under "Ruler's Day"): three groups that
    /// come in as the festival nears — the first banners when it's announced, stalls and garlands on the eve, the
    /// whole festival from Day 1 (<see cref="RulersDay.Stage"/>). Checked once a second; nothing is saved here.
    /// </summary>
    public class FestivalDressing : MonoBehaviour
    {
        [Tooltip("Stage 1 (announced), stage 2 (the eve), stage 3 (the festival): each shows from its stage on.")]
        public GameObject[] stages;
        [Tooltip("Act 4: the hero's wanted posters pasted over the banners, from the capture on.")]
        public GameObject wanted;
        float next;
        int shown = -1;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            if (wanted != null && wanted.activeSelf != RulersDay.Caught && !Cinematics.Cutscene.Active) wanted.SetActive(RulersDay.Caught);
            int stage = RulersDay.Stage;
            if (stage == shown || stages == null) return;
            shown = stage;
            for (int i = 0; i < stages.Length; i++) if (stages[i] != null) stages[i].SetActive(stage >= i + 1);
        }
    }
}
