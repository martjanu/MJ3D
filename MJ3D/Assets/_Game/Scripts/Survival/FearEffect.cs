using System.Collections;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Fear: the hero wheels round away from what scared him and staggers off, slowly and beyond your control, for
    /// <see cref="Seconds"/>. No attacks or spells while it lasts. Chest ambushes and the hold's jump-scare traps use it.
    /// </summary>
    public static class FearEffect
    {
        public const float Seconds = 2f;

        public static void Strike(Hero hero, Vector3 from)
        {
            if (hero == null || !hero.IsAlive || hero.Status == null) return;
            if (hero.Damageable != null && hero.Damageable.Invulnerable) return;   // shut in a locker, a cutscene
            hero.StartCoroutine(Run(hero, from));
        }

        static IEnumerator Run(Hero hero, Vector3 from)
        {
            Vector3 away = hero.transform.position - from; away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -hero.transform.forward;
            hero.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
            hero.Movement.AcceptInput = false;
            var pc = hero.GetComponent<PlayerCombat>(); if (pc != null) pc.ClearTarget();
            hero.Status.ApplySlow(0.4f, Seconds + 0.2f);
            hero.Status.ApplyFear(Seconds);
            hero.Movement.MoveTo(hero.transform.position + away * 3.5f);
            Core.UIMessageEvent.Show("FEAR — your legs carry you away from it.", new Color(0.8f, 0.85f, 1f));
            yield return new WaitForSeconds(Seconds);
            if (hero != null && hero.IsAlive) { hero.Movement.Stop(); hero.Movement.AcceptInput = true; }
        }
    }
}
