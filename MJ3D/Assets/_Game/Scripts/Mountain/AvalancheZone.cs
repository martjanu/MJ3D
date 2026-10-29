using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A slope that lets go (Chapter VIII): now and then, when the hero is near — more often in a blizzard — there's a
    /// crack far up, a growing roar, a white cloud on the slope, and a few seconds later the snow comes down across the
    /// way in a band (<see cref="halfWidth"/> either side of this point, along its right). Caught in it: knocked down,
    /// half buried (slow), wet and hurt. Clear of it: only a lot of noise and powder.
    /// </summary>
    public class AvalancheZone : MonoBehaviour
    {
        public float halfWidth = 7f, length = 26f;
        public float warning = 3.2f;

        float next;
        bool running;

        void OnEnable() => next = Time.time + Random.Range(40f, 90f);

        void Update()
        {
            var hero = Hero.Current;
            if (running || hero == null || Time.time < next || Cinematics.Cutscene.Active) return;
            next = Time.time + 5f;
            float d = Vector3.Distance(hero.transform.position, transform.position);
            if (d > 45f) return;
            var c = MountainClimate.Current;
            float chance = c != null && c.Snow == Survival.Snowfall.Blizzard ? 0.35f : 0.12f;
            if (Random.value > chance) return;
            StartCoroutine(Run());
            next = Time.time + Random.Range(150f, 260f);
        }

        IEnumerator Run()
        {
            running = true;
            Vector3 c = transform.position, along = transform.right, up = c - transform.forward * 30f + Vector3.up * 22f;
            Audio.AudioDirector.Play(Audio.SfxKind.TreeFall, 0.6f, 1.4f, up);   // the crack of the slab breaking, far up
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 1f, 0.45f, up);
            UIMessageEvent.Warn("A crack like a gunshot up the mountain — then a roar. Avalanche! Get clear!");
            for (int i = -2; i <= 2; i++) AI.BossTelegraphs.Circle(c + along * (i * length / 5f), halfWidth, warning, new Color(0.9f, 0.94f, 1f));
            for (float t = 0f; t < warning; t += 0.4f)
            {
                if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.08f + t * 0.05f);
                VFX.SpellVfx.Burst(Vector3.Lerp(up, c, t / warning) + Random.insideUnitSphere * 6f, 3f, Color.white);
                yield return new WaitForSeconds(0.4f);
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 1f, 0.35f, c);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.7f);
            for (int i = -3; i <= 3; i++) VFX.SpellVfx.Burst(c + along * (i * length / 6f) + Vector3.up, 4f, new Color(0.95f, 0.97f, 1f));
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive)
            {
                Vector3 l = transform.InverseTransformPoint(hero.transform.position);
                if (Mathf.Abs(l.x) < length * 0.5f + halfWidth && Mathf.Abs(l.z) < halfWidth)
                {
                    var info = Combat.DamageInfo.Simple(30f, Combat.DamageType.Ice, gameObject);
                    info.stunSeconds = 1.5f; info.slowFactor = 0.4f; info.slowSeconds = 5f; info.hitPoint = hero.transform.position;
                    hero.Damageable.ApplyDamage(info);
                    if (hero.TryGetComponent(out Survival.HeroWetness w)) w.Soak(0.4f);
                    UIMessageEvent.Warn("The snow hits you like a wall and buries you to the chest. Dig out — slowly.");
                }
            }
            yield return new WaitForSeconds(1f);
            running = false;
        }
    }
}
