using System.Collections;
using Ashvale.Combat;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The old mine's rotten roof (Chapter VIII): every so often, somewhere near the hero, the timbers creak, grit
    /// trickles down, and a moment later rock comes down on that spot. Stand clear of the dust and it's only noise.
    /// Deeper levels fall more often. Added to the mine by <see cref="MineFeatures"/>.
    /// </summary>
    public class RockFalls : MonoBehaviour
    {
        const float Radius = 2.6f, Warning = 1.6f;
        float next;

        void OnEnable() => next = Time.time + Random.Range(30f, 60f);

        void Update()
        {
            var dm = DungeonManager.Current;
            var hero = Hero.Current;
            bool caves = CavesManager.Current != null;
            if ((dm == null && !caves) || (dm != null && dm.IsLoading) || hero == null || !hero.IsAlive || Time.time < next || Cinematics.Cutscene.Active) return;
            float gap = dm != null ? Mathf.Lerp(80f, 35f, (dm.CurrentFloor - 1) / 4f) : 55f;
            next = Time.time + Random.Range(gap * 0.7f, gap * 1.3f);
            // near him, ahead or beside, on the floor of the tunnel
            Vector2 r = Random.insideUnitCircle * 4f;
            Vector3 at = hero.transform.position + new Vector3(r.x, 0f, r.y);
            if (!NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) return;
            StartCoroutine(Fall(hit.position));
        }

        IEnumerator Fall(Vector3 at)
        {
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.7f, Random.Range(0.55f, 0.7f), at + Vector3.up * 3f);
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 0.4f, 0.9f, at);
            AI.BossTelegraphs.Circle(at, Radius, Warning, new Color(0.6f, 0.55f, 0.45f));
            for (int i = 0; i < 3; i++) VFX.SpellVfx.Burst(at + Vector3.up * 3.2f + Random.insideUnitSphere * 0.8f, 0.5f, new Color(0.5f, 0.46f, 0.4f));
            yield return new WaitForSeconds(Warning);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, Random.Range(0.5f, 0.65f), at);
            for (int i = 0; i < 5; i++) VFX.SpellVfx.Burst(at + new Vector3(Random.Range(-1.5f, 1.5f), 0.3f, Random.Range(-1.5f, 1.5f)), 1.1f, new Color(0.45f, 0.4f, 0.35f));
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.35f);
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && (hero.transform.position - at).sqrMagnitude < Radius * Radius)
            {
                var info = DamageInfo.Simple(28f, DamageType.Physical, gameObject);
                info.hitPoint = at; info.stunSeconds = 0.8f;
                hero.Damageable.ApplyDamage(info);
                Core.UIMessageEvent.Warn("Rock from the roof! It catches you on the shoulder.");
            }
        }
    }
}
