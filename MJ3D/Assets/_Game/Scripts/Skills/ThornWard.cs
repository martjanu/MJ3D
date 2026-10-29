using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.Skills
{
    /// <summary>
    /// Ward of Thorns on the hero (<see cref="WildSpells.WardOfThorns"/>): until it runs out (time or strength) it takes
    /// blows in his place (<see cref="Damageable.Intercept"/>), and whoever hits him from close by is pricked back.
    /// A thorny ring glows round him while it holds.
    /// </summary>
    public class ThornWard : MonoBehaviour
    {
        public const float MeleeReach = 3.2f;
        float left, until, thorns;
        Color color;
        Damageable body;
        float nextFx;

        public bool Up => left > 0f && Time.time < until;

        public void Raise(float strength, float seconds, float prick, Color c)
        {
            body = GetComponent<Damageable>();
            left = strength; until = Time.time + seconds; thorns = prick; color = c;
            if (body != null) body.Intercept = Soak;
        }

        bool Soak(DamageInfo info)
        {
            if (!Up) { Drop(); return false; }
            left -= Mathf.Max(0f, info.amount);
            VFX.SpellVfx.Impact(transform.position + Vector3.up, DamageType.Physical, 0.6f, color);
            // a blow from close by: the thorns bite back
            if (info.source != null && (info.source.transform.position - transform.position).sqrMagnitude < MeleeReach * MeleeReach &&
                info.source.TryGetComponent(out Damageable attacker) && attacker != body && attacker.IsAlive)
                attacker.ApplyDamage(DamageInfo.Simple(thorns, DamageType.Physical, gameObject));
            if (left <= 0f) Drop();
            return true;
        }

        void Update()
        {
            if (!Up) { if (body != null && body.Intercept == (System.Func<DamageInfo, bool>)Soak) Drop(); return; }
            if (Time.time >= nextFx) { nextFx = Time.time + 0.35f; VFX.SpellVfx.Burst(transform.position + Vector3.up * 0.2f, 1.1f, color); }
        }

        void Drop()
        {
            left = 0f;
            if (body != null && body.Intercept == (System.Func<DamageInfo, bool>)Soak) body.Intercept = null;
        }
    }
}
