using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Combat
{
    /// <summary>Settings for one projectile launch (fireball, spirit bolt, arrow...).</summary>
    public struct ProjectileSpec
    {
        public Vector3 origin;
        public Vector3 direction;
        public float speed;
        public float maxDistance;
        public float radius;
        public int targetMask;
        public float explodeRadius;
        public DamageInfo damage;
        public Color color;
        public float visualScale;
        /// <summary>Optional: called with the creature hit (boss web bolts cocoon the hero).</summary>
        public System.Action<Damageable> onHit;
    }

    /// <summary>
    /// Pooled projectile. Sweeps a sphere each frame against targets and walls; on impact damages the
    /// target or everything in the explosion radius, then returns itself to the pool.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        ProjectileSpec spec;
        float travelled;
        bool live;
        Renderer rend;
        MaterialPropertyBlock block;
        VFX.VfxEffect trail;

        void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        public void Launch(ProjectileSpec s)
        {
            spec = s;
            spec.direction.y = 0f;
            spec.direction = spec.direction.sqrMagnitude > 0.0001f ? spec.direction.normalized : Vector3.forward;
            travelled = 0f;
            live = true;
            transform.position = s.origin;
            transform.rotation = Quaternion.LookRotation(spec.direction);
            transform.localScale = Vector3.one * (s.visualScale > 0f ? s.visualScale : 0.4f);
            // the particle trail is the visual; the graybox sphere stays hidden
            if (rend != null) rend.enabled = false;
            trail = VFX.SpellVfx.Trail(transform, spec.damage.type, s.color, Mathf.Clamp((s.visualScale > 0f ? s.visualScale : 0.4f) / 0.45f, 0.5f, 1.6f));
            if (rend != null && rend.enabled)
            {
                rend.GetPropertyBlock(block);
                block.SetColor(BaseColorId, s.color);
                block.SetColor(EmissionId, s.color * 2f);
                rend.SetPropertyBlock(block);
            }
        }

        void Update()
        {
            if (!live) return;
            float step = spec.speed * Time.deltaTime;
            int mask = spec.targetMask | Layers.WallMask;

            if (Physics.SphereCast(transform.position, spec.radius, spec.direction, out var hit, step, mask, QueryTriggerInteraction.Ignore))
            {
                Impact(hit.point, hit.collider);
                return;
            }

            transform.position += spec.direction * step;
            travelled += step;
            if (travelled >= spec.maxDistance) Impact(transform.position, null);
        }

        void Impact(Vector3 point, Collider hitCollider)
        {
            live = false;
            var info = spec.damage;
            info.hitPoint = point;

            if (spec.explodeRadius > 0f)
            {
                var targets = CombatQuery.InSphere(point, spec.explodeRadius, spec.targetMask);
                for (int i = 0; i < targets.Count; i++) targets[i].ApplyDamage(info);
                if (spec.damage.type == DamageType.Fire) VFX.SpellVfx.Explosion(point, spec.explodeRadius);
                else VFX.SpellVfx.Impact(point, spec.damage.type, Mathf.Clamp(spec.explodeRadius / 1.5f, 1f, 2.5f), spec.color);
            }
            else
            {
                if (hitCollider != null && ((1 << hitCollider.gameObject.layer) & spec.targetMask) != 0)
                {
                    var d = hitCollider.GetComponentInParent<Damageable>();
                    if (d != null) { d.ApplyDamage(info); if (spec.onHit != null) spec.onHit(d); }
                }
                VFX.SpellVfx.Impact(point, spec.damage.type, 1f, spec.color);
            }
            if (trail != null) { trail.transform.position = point; trail.Detach(1.4f); trail = null; }
            CombatFx.ReleaseProjectile(this);
        }
    }
}
