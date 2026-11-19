using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Tracks in the snow (Chapter VIII): a line of prints leading off the way, up into the rocks or the trees. Look at
    /// them and you know what made them; follow them and at the end there's the animal (a pack of it, once a day) —
    /// pelts for Emberfall's furrier. The prints are drawn as soft dents on the snow along <see cref="points"/>.
    /// </summary>
    public class TrackTrail : MonoBehaviour, IInteractable
    {
        public string animal = "Wolf";
        public AI.EnemyDefinition enemy;
        public int count = 2;
        [Tooltip("The trail, from here (local), its last point the den.")]
        public Vector3[] points = new Vector3[0];

        static Material printMat;
        /// <summary>The day this trail's animal was last out, kept in the save (the user, 2026-11-19: "the bear by the
        /// village keeps coming back"; it came again every time the region was loaded).</summary>
        public const string DayPrefix = "ch8_den_";
        string DayKey => DayPrefix + Mathf.RoundToInt(transform.position.x * 10f) + "_" + Mathf.RoundToInt(transform.position.z * 10f);
        int spawnedDay = -1;
        readonly List<AI.EnemyAI> pack = new List<AI.EnemyAI>();

        public float InteractRange => 2.5f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        void Start() => Draw();

        public void Interact(Hero hero)
        {
            string what = animal == "Bear" ? "Big, wide prints, claws in front — a bear, and not long ago." :
                          animal == "Cat" ? "Neat round prints, no claws showing, one paw set exactly in front of the other. A mountain cat." :
                          animal == "Ram" ? "Split hooves, deep and sure on the slope. Wild sheep, a few of them." :
                          animal == "Yeti" ? "Prints as long as your forearm. Something walks upright up here, and it's heavy." :
                          "Wolf tracks, several animals, trotting in a line. Fresh.";
            UIMessageEvent.Show(what + " They lead off the way. Follow them, and you'll find what made them.", new Color(0.85f, 0.9f, 1f));
        }

        void Update()
        {
            if (Time.frameCount % 15 != 0 || enemy == null || points.Length == 0) return;
            var hero = Hero.Current;
            var s = World.GameSession.Current;
            if (hero == null || s == null || s.Clock == null || spawnedDay == s.Clock.Day) return;
            if (s.Flags.Number(DayKey, -1) == s.Clock.Day) { spawnedDay = s.Clock.Day; return; }   // out already today (before a load)
            Vector3 den = transform.TransformPoint(points[points.Length - 1]);
            if ((hero.transform.position - den).sqrMagnitude > 26f * 26f) return;
            spawnedDay = s.Clock.Day;
            s.Flags.SetNumber(DayKey, s.Clock.Day);
            // never twice in the same spot (the user, 2026-11-18: "animals mustn't spawn in the same places; they must spawn
            // at random places"): each day somewhere else round the trail's end, 10 to 35 m off it
            float ang = Random.value * Mathf.PI * 2f, dist = Random.Range(10f, 35f);
            Vector3 roam = den + new Vector3(Mathf.Sin(ang) * dist, 0f, Mathf.Cos(ang) * dist);
            if (NavMesh.SamplePosition(roam + Vector3.up * 10f, out var rh, 20f, NavMesh.AllAreas)) den = rh.position;
            else if (NavMesh.SamplePosition(den, out var hit, 15f, NavMesh.AllAreas)) den = hit.position;   // where it can stand nearest the den
            var spawner = GetComponentInParent<MountainSpawner>();
            if (spawner != null) spawner.SpawnAt(enemy, count, den);
        }

        /// <summary>The prints: small dark-blue dents, left-right, every 0.8 m along the trail, on the ground.</summary>
        void Draw()
        {
            if (printMat == null) printMat = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Alpha, 1f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.3f, 0.38f, 0.52f, 0.75f));
            block.SetColor("_Color", new Color(0.3f, 0.38f, 0.52f, 0.75f));
            Vector3 prev = transform.position;
            bool left = false;
            float size = animal == "Bear" || animal == "Yeti" ? 0.5f : 0.34f;
            foreach (var lp in points)
            {
                Vector3 to = transform.TransformPoint(lp);
                Vector3 d = to - prev; d.y = 0f;
                float len = d.magnitude;
                if (len < 0.01f) continue;
                Vector3 dir = d / len, side = Vector3.Cross(Vector3.up, dir);
                for (float t = 0f; t < len; t += 0.8f)
                {
                    Vector3 p = prev + dir * t + side * (left ? -0.18f : 0.18f);
                    left = !left;
                    if (Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hit, 20f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) p = hit.point;
                    var q = new GameObject("Print");
                    q.transform.SetParent(transform, true);
                    q.transform.position = p + Vector3.up * 0.03f;
                    q.transform.rotation = Quaternion.LookRotation(Vector3.down, dir);
                    q.transform.localScale = new Vector3(size, size * 1.4f, 1f);
                    q.AddComponent<MeshFilter>().sharedMesh = Quad();
                    var r = q.AddComponent<MeshRenderer>();
                    r.sharedMaterial = printMat; r.SetPropertyBlock(block);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                }
                prev = to;
            }
        }

        static Mesh quad;
        static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Print" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.RecalculateNormals();
            return quad;
        }
    }
}
