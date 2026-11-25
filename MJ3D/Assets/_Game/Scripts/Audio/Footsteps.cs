using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Audio
{
    /// <summary>
    /// The hero's footsteps (2026-10-27): one step every <see cref="Stride"/> metres walked on the ground, its sound by
    /// what is underfoot. On terrain that is the strongest painted layer there; on anything else the name of the
    /// floor's material (planks / deck → wood, flagstone / cobble / quay / brick → stone, sand, grass; dirt otherwise).
    /// Added by <see cref="Player.Hero"/> at runtime, so no scene or prefab has to change.
    /// </summary>
    public class Footsteps : MonoBehaviour
    {
        const float Stride = 0.78f, Volume = 0.32f;
        static readonly RaycastHit[] hits = new RaycastHit[8];
        readonly Dictionary<int, SfxKind> byCollider = new Dictionary<int, SfxKind>();
        Vector3 lastPos;
        float walked;

        void OnEnable() { lastPos = transform.position; walked = 0f; }

        void Update()
        {
            var p = transform.position;
            var d = p - lastPos; lastPos = p;
            float dy = Mathf.Abs(d.y); d.y = 0f;
            float step = d.magnitude;
            if (step > 2f || dy > 2f) { walked = 0f; return; }       // a warp or a scene move, not a step
            if (step < 0.0005f) { walked = Mathf.Min(walked, Stride * 0.5f); return; }   // standing: the next step comes soon
            walked += step;
            if (walked < Stride) return;
            walked -= Stride;
            if (!Ground(p, out var kind)) return;
            if (Wildwood.WildwoodManager.Current != null && ForestStep(p, kind)) return;
            if (Pit.PitHero.WaterSlow < 0.999f) { AudioDirector.Play(SfxKind.Splash, 0.22f, Random.Range(1.15f, 1.4f), p); return; }   // a flooded floor of the Pit
            AudioDirector.Play(kind, Volume, Random.Range(0.92f, 1.08f), p);
        }

        Player.Hero hero;
        /// <summary>The Wildwood underfoot: wading splashes (instead of a step), and on the forest floor now and then a
        /// twig snaps, far more often when running (the design's "branches cracking underfoot, louder when running").</summary>
        bool ForestStep(Vector3 p, SfxKind kind)
        {
            if (Wildwood.WildwoodWater.HeroIn) { AudioDirector.Play(SfxKind.Splash, 0.42f, Random.Range(1.2f, 1.45f), p); return true; }   // (louder: wading is heard, 2026-11-19)
            if (kind != SfxKind.StepGrass && kind != SfxKind.StepDirt) return false;
            if (hero == null) hero = GetComponent<Player.Hero>();
            bool running = hero != null && hero.IsRunning;
            if (Random.value < (running ? 0.2f : 0.04f)) AudioDirector.Play(SfxKind.TwigSnap, running ? 0.5f : 0.3f, Random.Range(0.9f, 1.1f), p);
            return false;
        }

        bool Ground(Vector3 p, out SfxKind kind)
        {
            kind = SfxKind.StepDirt;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.6f, Vector3.down, hits, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < bestD) { bestD = hits[i].distance; best = i; }
            }
            if (best < 0) return false;                               // in the air (a jump, a cutscene lift)
            var h = hits[best];
            if (h.collider is TerrainCollider tc) { kind = OnTerrain(tc.GetComponent<Terrain>(), h.point); return true; }
            int id = h.collider.GetInstanceID();
            if (!byCollider.TryGetValue(id, out kind))
            {
                var r = h.collider.GetComponent<Renderer>();
                bool seen = r != null && r.enabled && r.sharedMaterial != null;
                kind = Surface(seen ? r.sharedMaterial.name : null, h.collider.name);
                byCollider[id] = kind;
            }
            return true;
        }

        static SfxKind OnTerrain(Terrain t, Vector3 at)
        {
            if (t == null || t.terrainData == null || t.terrainData.alphamapLayers == 0) return SfxKind.StepGrass;
            var td = t.terrainData;
            var local = at - t.transform.position;
            int x = Mathf.Clamp(Mathf.RoundToInt(local.x / td.size.x * (td.alphamapWidth - 1)), 0, td.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(local.z / td.size.z * (td.alphamapHeight - 1)), 0, td.alphamapHeight - 1);
            var w = td.GetAlphamaps(x, z, 1, 1);
            int top = 0;
            for (int i = 1; i < td.alphamapLayers; i++) if (w[0, 0, i] > w[0, 0, top]) top = i;
            var layer = td.terrainLayers[top];
            if (layer == null) return SfxKind.StepGrass;
            return ByName(layer.name + " " + (layer.diffuseTexture != null ? layer.diffuseTexture.name : ""));
        }

        /// <summary>A built floor: its material says what it is (a stone bridge is stone); when the material says nothing,
        /// or there is none (an invisible walk box: piers, decks, house floors, stair ramps), the object's own name; stone if
        /// that says nothing either.</summary>
        public static SfxKind Surface(string material, string objectName)
        {
            if (material != null) { var k = ByName(material); if (k != SfxKind.StepDirt || material.ToLowerInvariant().Contains("dirt")) return k; }
            string own = objectName.ToLowerInvariant();
            var byName = own.Contains("floor") ? SfxKind.StepWood : ByName(own);   // the walk boxes under house floors are timber
            return byName == SfxKind.StepDirt && material == null ? SfxKind.StepStone : byName;
        }

        /// <summary>Surface from a material / terrain layer name.</summary>
        public static SfxKind ByName(string name)
        {
            string s = name.ToLowerInvariant();
            if (s.Contains("plank") || s.Contains("wood") || s.Contains("deck") || s.Contains("timber") || s.Contains("board") || s.Contains("pier")
                || s.Contains("jetty") || s.Contains("gangplank") || s.Contains("bridge") || s.Contains("ship") || s.Contains("hull")) return SfxKind.StepWood;
            if (s.Contains("sand") && !s.Contains("sandstone")) return SfxKind.StepSand;
            if (s.Contains("snow") || s.Contains("drift")) return SfxKind.StepSnow;
            if (s.Contains("grass") || s.Contains("moss") || s.Contains("meadow") || s.Contains("leaves")) return SfxKind.StepGrass;
            if (s.Contains("stone") || s.Contains("flag") || s.Contains("cobble") || s.Contains("quay") || s.Contains("brick") || s.Contains("rock") || s.Contains("tile") || s.Contains("paving") || s.Contains("marble") || s.Contains("concrete") || s.Contains("temple")) return SfxKind.StepStone;
            return SfxKind.StepDirt;
        }
    }
}
