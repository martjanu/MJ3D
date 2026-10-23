using Ashvale.AI;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Creates graybox enemies from one shared prefab + an <see cref="EnemyDefinition"/>. The instance is
    /// configured under an inactive staging parent so Awake runs only once everything is set.
    /// </summary>
    public static class EnemyFactory
    {
        public static EnemyAI Spawn(EnemyAI prefab, EnemyDefinition def, Vector3 position, float yaw, Transform parent, Transform inactiveStaging)
        {
            // Snap onto the NavMesh so the agent always attaches (cells near walls are eroded by agent radius).
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) position = hit.position;
            var e = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), inactiveStaging);
            e.name = def.displayName;
            e.transform.localScale = Vector3.one * def.scale;

            var body = e.transform.Find("Body");
            if (body != null && def.bodyMaterial != null && body.TryGetComponent(out Renderer br)) br.sharedMaterial = def.bodyMaterial;

            var tele = e.transform.Find("Telegraph");
            if (tele != null)
            {
                float d = def.isRanged ? 1.6f : (def.attackRange + 0.5f) * 2f / def.scale;
                tele.localScale = new Vector3(d, 0.01f, d);
            }

            if (def.visualPrefab != null)
            {
                foreach (var n in new[] { "Body", "Facing" }) { var c = e.transform.Find(n); if (c != null && c.TryGetComponent(out Renderer r)) r.enabled = false; }
                var vis = Object.Instantiate(def.visualPrefab, e.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; vis.transform.localScale = Vector3.one;
                if (def.visualTint != Color.white) CharacterVisual.Tint(vis, def.visualTint);   // a tint overrides every untextured colour, so the Chapter IV models keep their own
                if (e.GetComponent<Player.CharacterAnimator>() == null) e.gameObject.AddComponent<Player.CharacterAnimator>();
            }
            else if (def.creature != CreatureKind.None)
            {
                foreach (var n in new[] { "Body", "Facing" }) { var c = e.transform.Find(n); if (c != null && c.TryGetComponent(out Renderer r)) r.enabled = false; }
                CreatureVisual.Build(def.creature, e.transform, def.color, 1f, def.creatureModel);
            }
            e.Apply(def);
            EnemySkillSet.Attach(e);   // bosses and elites get their special moves
            SpookyEnemy.Attach(e);     // Chapter IV: fear auras, shades through walls, the rag man, the lurker
            e.transform.SetParent(parent, true);   // activates: Awake/OnEnable run with the final setup
            return e;
        }
    }
}
