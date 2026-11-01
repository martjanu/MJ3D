using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// A crossbowman on one of the Keep's balconies over the gardens (design part 4: "crossbowmen shoot from the Keep's
    /// balconies"). Out of reach of a blade: he marks where his bolt will land and looses it, again and again, while the
    /// avenue is held. When the captain at the Great Doors falls, the balconies empty (they run inside).
    /// </summary>
    public class BalconyShooter : MonoBehaviour
    {
        public float damage = 70f, every = 4.5f, reach = 45f;
        public bool Active { get; set; }

        GameObject look;
        float next;

        void Start()
        {
            var src = Resources.Load<GameObject>("Visuals/" + ThroneLooks.Crossbow);
            if (src != null)
            {
                look = Instantiate(src, transform);
                look.transform.localPosition = Vector3.zero;
                foreach (var c in look.GetComponentsInChildren<Collider>()) Destroy(c);
                Player.KayKitRig.Ensure(look);
            }
            next = Time.time + Random.Range(2f, every);
        }

        /// <summary>The captain fell: he steps back inside.</summary>
        public void Leave() { Active = false; if (look != null) look.SetActive(false); }

        void Update()
        {
            if (!Active || Cinematics.Cutscene.Active || Time.time < next) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            Vector3 d = hero.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > reach) return;
            next = Time.time + every * Random.Range(0.85f, 1.2f);
            if (look != null) look.transform.rotation = Quaternion.LookRotation(d);
            Vector3 c = hero.transform.position + Random.insideUnitSphere.normalized * 0.6f; c.y = hero.transform.position.y;
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 1.4f, 1.0f, new Color(1f, 0.85f, 0.45f));
            StartCoroutine(Loose(c));
        }

        System.Collections.IEnumerator Loose(Vector3 c)
        {
            yield return new WaitForSeconds(0.85f);
            Audio.AudioDirector.Play(Audio.SfxKind.Musket, 0.35f, 1.8f, transform.position);   // the crossbow's snap
            yield return new WaitForSeconds(0.15f);
            VFX.SpellVfx.Bolt(transform.position + Vector3.up * 1.4f, c + Vector3.up * 0.2f, new Color(0.85f, 0.8f, 0.7f), false);
            ShadowBoss.HitInfo(c, 1.4f, DamageInfo.Simple(damage * EnemyAI.GlobalDamageMultiplier, DamageType.Physical, gameObject));
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.4f, 1.6f, c);
        }
    }
}
