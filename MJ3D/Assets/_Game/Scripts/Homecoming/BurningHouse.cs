using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// A house of Ashvale that can burn (Chapter IX's assault; the user's spec): a battle mage's fireball landing on it
    /// sets it alight. While it burns, the flames and smoke hurt everyone in it or against its walls — the hero, Vaelor
    /// and the army alike; then it stands charred. The builder sets its footprint (world) from the house's renderers.
    /// </summary>
    public class BurningHouse : MonoBehaviour
    {
        public const float BurnSeconds = 50f, DamagePerTick = 28f, TickEvery = 0.5f, Margin = 1.3f, CatchMargin = 1.6f;
        public static readonly List<BurningHouse> All = new List<BurningHouse>();
        static readonly Color Flame = new Color(1f, 0.5f, 0.15f);
        static float lastCry;

        public Vector3 center, size;
        public bool Burning { get; private set; }
        public bool Charred { get; private set; }
        float until, nextTick, nextFx;
        readonly List<GameObject> fx = new List<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); lastCry = 0f; }

        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); Douse(); }

        public bool Inside(Vector3 p, float margin) =>
            Mathf.Abs(p.x - center.x) <= size.x * 0.5f + margin && Mathf.Abs(p.z - center.z) <= size.z * 0.5f + margin;

        /// <summary>A fireball burst here: whatever house it hit catches.</summary>
        public static void FireballAt(Vector3 p)
        {
            foreach (var h in All) if (!h.Burning && !h.Charred && h.Inside(p, CatchMargin)) h.Ignite();
        }

        /// <summary>The assault starts over: the fires go out (what burned stays charred).</summary>
        public static void DouseAll() { foreach (var h in All) h.Douse(); }

        public void Ignite()
        {
            if (Burning || Charred) return;
            Burning = true; until = Time.time + BurnSeconds;
            if (Time.time - lastCry > 8f) { lastCry = Time.time; UIMessageEvent.Warn("A house goes up in flames! Stay clear of the fire and the smoke."); }
            for (int i = 0; i < 3; i++)
            {
                var l = new GameObject("Fire Light").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = center + new Vector3((i - 1) * size.x * 0.3f, size.y * 0.5f + 1f, 0f);
                l.type = LightType.Point; l.color = Flame; l.range = 12f; l.intensity = 3f; l.shadows = LightShadows.None;
                fx.Add(l.gameObject);
                if (i == 1) Audio.FireSound.Add(l.gameObject, Audio.FireSound.Size.Hearth);
            }
            var smoke = new GameObject("Fire Smoke").AddComponent<RuinSmoke>();
            smoke.transform.SetParent(transform, false); smoke.transform.position = center + Vector3.up * size.y; smoke.size = 1.6f;
            fx.Add(smoke.gameObject);
        }

        void Douse()
        {
            if (!Burning) return;
            Burning = false;
            foreach (var g in fx) if (g != null) Destroy(g);
            fx.Clear();
        }

        void Update()
        {
            if (!Burning) return;
            if (Time.time >= until) { Douse(); Char(); return; }
            if (Time.time >= nextFx)
            {
                nextFx = Time.time + 0.3f;
                Vector3 p = center + new Vector3(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(0.1f, 1f) * size.y, Random.Range(-0.5f, 0.5f) * size.z);
                VFX.SpellVfx.Burst(p, Random.Range(0.8f, 1.6f), Flame);
            }
            if (Time.time < nextTick) return;
            nextTick = Time.time + TickEvery;
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && Inside(hero.transform.position, Margin))
                hero.Damageable.ApplyDamage(DamageInfo.Simple(DamagePerTick, DamageType.Fire, gameObject));
            foreach (var e in EnemyAI.All.ToArray())
                if (e != null && !e.IsDead && Inside(e.transform.position, Margin))
                    e.Damageable.ApplyDamage(DamageInfo.Simple(DamagePerTick, DamageType.Fire, gameObject));
            var v = VaelorCompanion.Current;
            if (v != null && Inside(v.transform.position, Margin)) v.Hurt(DamagePerTick);
        }

        /// <summary>Burnt out: the house goes dark with soot.</summary>
        void Char()
        {
            Charred = true;
            var block = new MaterialPropertyBlock();
            int id = Shader.PropertyToID("_BaseColor");
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty(id)) continue;
                r.GetPropertyBlock(block);
                block.SetColor(id, m.GetColor(id) * 0.28f);
                r.SetPropertyBlock(block);
            }
        }
    }
}
