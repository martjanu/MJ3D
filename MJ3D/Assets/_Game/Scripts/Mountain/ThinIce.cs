using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A frozen pond whose ice is too thin to trust (Chapter VIII): it groans and cracks under the hero, louder the
    /// longer he stays on it, and if he lingers it gives way: he drops into black water and comes out soaked
    /// (<see cref="Survival.HeroWetness"/>). The hole stays open water for a while, then skins over again.
    /// The ice is the <see cref="sheet"/> renderer; the water under it a disabled <see cref="Wildwood.WildwoodWater"/>.
    /// </summary>
    public class ThinIce : MonoBehaviour
    {
        public float radius = 9f;
        public GameObject sheet;
        public Wildwood.WildwoodWater water;
        [Tooltip("Seconds on the ice before it breaks.")]
        public float holds = 4.5f;
        public float refreeze = 120f;

        float onIce, nextCrack, brokenUntil = -1f;
        bool warned;

        void Start() { if (water != null) water.enabled = false; }

        bool HeroOn(Hero hero)
        {
            Vector3 d = hero.transform.position - transform.position;
            return Mathf.Abs(d.y) < 1.5f && new Vector2(d.x, d.z).magnitude < radius;
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            bool on = HeroOn(hero);
            if (brokenUntil > 0f)
            {
                if (Time.time > brokenUntil && !on) Freeze();
                return;
            }
            if (!on) { onIce = Mathf.Max(0f, onIce - Time.deltaTime * 0.5f); return; }
            if (!warned) { warned = true; UIMessageEvent.Warn("The ice groans under your boots. It's thin here."); }
            onIce += Time.deltaTime;
            if (Time.time >= nextCrack)
            {
                float k = Mathf.Clamp01(onIce / holds);
                nextCrack = Time.time + Mathf.Lerp(1.2f, 0.35f, k);
                Audio.AudioDirector.Play(Audio.SfxKind.Creak, Mathf.Lerp(0.35f, 0.9f, k), Random.Range(1.5f, 1.9f), hero.transform.position);   // the ice cracking
            }
            if (onIce >= holds) Break(hero);
        }

        void Break(Hero hero)
        {
            brokenUntil = Time.time + refreeze;
            onIce = 0f;
            if (sheet != null) sheet.SetActive(false);
            if (water != null) water.enabled = true;
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 1f, 0.8f, hero.transform.position);
            VFX.WaterVfx.Splash(hero.transform.position, 1.4f);
            if (hero.TryGetComponent(out Survival.HeroWetness w)) w.Soak(1f);
            hero.Damageable.ApplyDamage(Combat.DamageInfo.Simple(15f, Combat.DamageType.Ice, gameObject));
            UIMessageEvent.Warn("The ice gives way! You go through into water so cold it knocks the breath out of you. Get out, and get to a fire.");
        }

        void Freeze()
        {
            brokenUntil = -1f; warned = false;
            if (sheet != null) sheet.SetActive(true);
            if (water != null) water.enabled = false;
        }
    }
}
