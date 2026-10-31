namespace Ashvale.Assault
{
    /// <summary>
    /// The mosquito fever (design §10): each bite adds to it; full, the hero has a fever (blurred edges, slow stamina)
    /// until a jungle herb, the camp's draught or a healing potion clears it. Below the line it fades by itself, slowly.
    /// Pure numbers (tested); <see cref="HeroFever"/> runs them.
    /// </summary>
    public class FeverMeter
    {
        public const float PerBite = 0.12f, SickAt = 1f, FadePerSecond = 0.004f;
        /// <summary>Stamina comes back this much slower with a fever.</summary>
        public const float SickStaminaRegen = 0.45f;

        public float Value { get; private set; }
        public bool Sick { get; private set; }

        public FeverMeter(float value = 0f, bool sick = false) { Value = value < 0f ? 0f : value > SickAt ? SickAt : value; Sick = sick || Value >= SickAt; }

        /// <summary>A bite. True when it just tipped into a fever.</summary>
        public bool Bite()
        {
            if (Sick) return false;
            Value += PerBite;
            if (Value < SickAt) return false;
            Value = SickAt;
            Sick = true;
            return true;
        }

        /// <summary>Time passing: the bites fade unless it's a fever (that needs the cure).</summary>
        public void Tick(float dt)
        {
            if (Sick || dt <= 0f) return;
            Value -= FadePerSecond * dt;
            if (Value < 0f) Value = 0f;
        }

        public void Cure() { Value = 0f; Sick = false; }
    }
}
