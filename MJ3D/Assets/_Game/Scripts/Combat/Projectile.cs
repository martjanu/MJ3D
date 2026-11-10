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
        /// <summary>&gt; 0: a lob that arcs this high over everything and only bursts where it lands.</summary>
        public float arcHeight;
        /// <summary>A second, smaller flame spirals around the projectile (Fireball II).</summary>
        public bool twin;
        /// <summary>White-blue spectral fire instead of the normal flames (Inferno).</summary>
        public bool blueFire;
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
        VFX.VfxEffect trail, twinTrail;
        Transform twinT;
        float baseY;

        void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        /// <summary>The element it deals (duellists learn to dodge what they're hit by most).</summary>
        public DamageType DamageType => spec.damage.type;
        /// <summary>Thrown at enemies (the hero's), not by them.</summary>
        public bool HitsEnemies => (spec.targetMask & Core.Layers.EnemyMask) != 0;

        /// <summary>Hilly ground (Chapter VII's regions set this while one of them is up): projectiles follow the ground
        /// instead of flying dead level. Off everywhere else: flat floors and decks behave as they always did.</summary>
        public static bool HugGround;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHug() => HugGround = false;
        float heightOverGround = 1.2f;

        /// <summary>The walkable ground under a point (terrain, a bridge's deck), looked for a little above it and well below.</summary>
        static bool GroundUnder(Vector3 p, out float y)
        {
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 12f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) { y = hit.point.y; return true; }
            y = 0f; return false;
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
            float ts = Mathf.Clamp((s.visualScale > 0f ? s.visualScale : 0.4f) / 0.45f, 0.5f, 1.6f);
            baseY = s.origin.y;
            heightOverGround = HugGround && GroundUnder(s.origin, out float g0) ? Mathf.Clamp(s.origin.y - g0, 0.6f, 2.5f) : 1.2f;
            trail = s.blueFire ? VFX.SpellVfx.BlueFlames(transform, ts * 0.8f, 30f) : VFX.SpellVfx.Trail(transform, spec.damage.type, s.color, ts);
            if (s.twin)
            {
                if (twinT == null) { twinT = new GameObject("Twin Flame").transform; twinT.SetParent(transform, false); }
                twinT.localPosition = Vector3.right * 1.2f;
                twinTrail = VFX.SpellVfx.Trail(twinT, spec.damage.type, Color.Lerp(s.color, Color.white, 0.45f), ts * 0.5f);
            }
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
            if (twinT != null && twinTrail != null)
            {
                float a = travelled * 2.2f;
                twinT.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.2f, 0f) * 1.3f;
            }
            if (spec.arcHeight > 0f)
            {
                // a lob: flies over everything, bursts where it lands
                travelled += step;
                float k = Mathf.Clamp01(travelled / Mathf.Max(0.1f, spec.maxDistance));
                Vector3 flat = spec.origin + spec.direction * Mathf.Min(travelled, spec.maxDistance);
                flat.y = Mathf.Lerp(baseY, baseY - 1.1f, k) + Mathf.Sin(k * Mathf.PI) * spec.arcHeight;
                transform.position = flat;
                if (k >= 1f) Impact(transform.position, null);
                return;
            }

            // on hills it keeps its height over the ground it flies across (a bridge's boards count): flying dead level
            // from the shooter's own height, it passed over or under anyone standing higher or lower (the user, 2026-11-10)
            Vector3 move = spec.direction * step;
            if (HugGround)
            {
                Vector3 next = transform.position + move;
                if (GroundUnder(next, out float gy)) { next.y = Mathf.MoveTowards(transform.position.y, gy + heightOverGround, step * 1.5f); move = next - transform.position; }
            }
            float reach = move.magnitude;
            if (reach > 0.0001f && Physics.SphereCast(transform.position, spec.radius, move / reach, out var hit, reach, mask, QueryTriggerInteraction.Ignore))
            {
                Impact(hit.point, hit.collider);
                return;
            }

            transform.position += move;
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
                if (spec.blueFire) { VFX.SpellVfx.BlueWildfire(point, spec.explodeRadius * 2.2f); VFX.SpellVfx.Explosion(point, spec.explodeRadius * 0.8f); }
                else if (spec.damage.type == DamageType.Fire) VFX.SpellVfx.Explosion(point, spec.explodeRadius);
                else VFX.SpellVfx.Impact(point, spec.damage.type, Mathf.Clamp(spec.explodeRadius / 1.5f, 1f, 2.5f), spec.color);
                if (spec.damage.type == DamageType.Water) VFX.WaterVfx.Splash(point, spec.explodeRadius * 0.8f);
            }
            else
            {
                if (hitCollider != null && ((1 << hitCollider.gameObject.layer) & spec.targetMask) != 0)
                {
                    var d = hitCollider.GetComponentInParent<Damageable>();
                    if (d != null) { d.ApplyDamage(info); if (spec.onHit != null) spec.onHit(d); }
                }
                VFX.SpellVfx.Impact(point, spec.damage.type, 1f, spec.color);
                if (spec.damage.type == DamageType.Water) VFX.WaterVfx.Splash(point, 0.7f);
            }
            if (trail != null) { trail.transform.position = point; trail.Detach(1.4f); trail = null; }
            if (twinTrail != null) { twinTrail.Detach(1f); twinTrail = null; }
            CombatFx.ReleaseProjectile(this);
        }
    }
}
