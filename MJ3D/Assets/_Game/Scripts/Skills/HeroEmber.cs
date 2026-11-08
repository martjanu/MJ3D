using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Skills
{
    /// <summary>
    /// Ember (Chapter VI): a small flame kept burning on the hero's hand. Cast once to light it, again to put it out.
    /// While it burns it lights the dark around him, singes whoever stands close and costs mana every second; when the
    /// mana runs out it gutters out by itself.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroEmber : MonoBehaviour
    {
        public const float Radius = 2.2f, LightRange = 7f, TickSeconds = 0.5f;
        /// <summary>Chapter X: Vaelor's book read on top of the Pit's Ember: a wider light and singe, less mana.</summary>
        public const float UpgradedRadius = 3f, UpgradedLightRange = 11f, UpgradedManaShare = 0.6f;
        public static bool Upgraded => Canopy.CanopyStory.Has(Canopy.CanopyStory.EmberUpgraded);
        public bool Lit { get; private set; }

        Hero hero;
        SkillDefinition spell;
        Light glow;
        GameObject flame;
        float nextTick;

        public static bool IsLit(Hero h) => h != null && h.TryGetComponent(out HeroEmber e) && e.Lit;

        public static void Toggle(Hero h, SkillDefinition s)
        {
            if (h == null) return;
            var e = h.GetComponent<HeroEmber>() ?? h.gameObject.AddComponent<HeroEmber>();
            if (e.Lit) e.PutOut(false); else e.Light(s);
        }

        void Awake() => hero = GetComponent<Hero>();

        void Light(SkillDefinition s)
        {
            spell = s;
            Lit = true;
            if (glow == null)
            {
                var go = new GameObject("Ember Light");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0.35f, 1.3f, 0.3f);
                glow = go.AddComponent<Light>();
                glow.type = LightType.Point; glow.color = new Color(1f, 0.6f, 0.25f); glow.range = LightRange; glow.intensity = 2.4f; glow.shadows = LightShadows.None;
                flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(flame.GetComponent<Collider>());
                flame.name = "Ember Flame"; flame.transform.SetParent(go.transform, false); flame.transform.localScale = Vector3.one * 0.14f;
                var r = flame.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var m = new Material(VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 1f));
                m.SetColor("_BaseColor", new Color(1f, 0.55f, 0.2f, 0.9f));
                r.sharedMaterial = m;
            }
            glow.range = Upgraded ? UpgradedLightRange : LightRange;
            glow.gameObject.SetActive(true);
            nextTick = Time.time + TickSeconds;
            // its crackle lives on the flame: heard while it burns, gone the moment it's put out (2026-11-08, the user: the
            // one-shot fireplace recording played on after the flame was out)
            Audio.FireSound.Add(glow.gameObject, Audio.FireSound.Size.Torch);
            UIMessageEvent.Show("A small flame wakes on your palm.", new Color(1f, 0.75f, 0.45f));
        }

        void PutOut(bool starved)
        {
            Lit = false;
            if (glow != null) glow.gameObject.SetActive(false);
            UIMessageEvent.Show(starved ? "The flame gutters out. Nothing left to feed it." : "You close your hand on the flame.", new Color(0.8f, 0.7f, 0.6f));
        }

        void Update()
        {
            if (!Lit) return;
            if (hero == null || !hero.IsAlive) { PutOut(false); return; }
            if (glow != null) glow.intensity = 2.2f + Mathf.Sin(Time.time * 11f) * 0.25f + Mathf.Sin(Time.time * 4.3f) * 0.15f;
            if (Time.time < nextTick) return;
            nextTick = Time.time + TickSeconds;
            if (!hero.Mana.Spend(spell.manaPerSecond * TickSeconds * (Upgraded ? UpgradedManaShare : 1f))) { PutOut(true); return; }
            // it singes whoever stands close
            var near = CombatQuery.InSphere(transform.position, Upgraded ? UpgradedRadius : Radius, Layers.EnemyMask);
            var info = DamageInfo.Simple(spell.baseDamage * hero.SpellPower * TickSeconds, DamageType.Fire, gameObject);
            for (int i = 0; i < near.Count; i++) near[i].ApplyDamage(info);
        }

        void OnDisable() { if (Lit) { Lit = false; if (glow != null) glow.gameObject.SetActive(false); } }
    }
}
