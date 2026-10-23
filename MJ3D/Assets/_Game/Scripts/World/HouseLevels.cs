using System.Collections.Generic;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// A house with storeys (Saltreach): while the hero is inside, everything above the floor they stand on is
    /// hidden — upstairs and the roof while on the ground floor, the roof while upstairs, the ground floor too
    /// while down in the cellar — so the 45° camera always sees the room the hero is in. Inner walls of the hero's
    /// own floor hide while they stand between the camera and the hero. Works with <see cref="BuildingInterior"/>,
    /// which hides the outer walls facing the camera.
    /// </summary>
    [RequireComponent(typeof(BuildingInterior))]
    public class HouseLevels : MonoBehaviour
    {
        [Tooltip("Height of the upper floor above this object's origin (0 = single storey).")]
        public float upperFloorY;
        [Tooltip("Cellar floor below the origin (0 = no cellar), e.g. -2.6.")]
        public float cellarFloorY;
        public Renderer[] roof = new Renderer[0];
        public Renderer[] upper = new Renderer[0];
        public Renderer[] ground = new Renderer[0];
        public Renderer[] cellar = new Renderer[0];
        [Tooltip("Furniture and clutter: drawn only while the hero is inside (nobody sees it through the roof).")]
        public Renderer[] contents = new Renderer[0];
        [Tooltip("Search spots (furniture you can open) and the floor each is on: only those on the hero's floor can be clicked.")]
        public Collider[] picks = new Collider[0];
        public int[] pickLevels = new int[0];
        [Header("Inner walls")]
        public Renderer[] partitions = new Renderer[0];
        [Tooltip("Local normal of each inner wall (either side).")]
        public Vector3[] partitionNormals = new Vector3[0];
        [Tooltip("Floor of each inner wall: 1 cellar, 2 ground, 3 upper.")]
        public int[] partitionLevels = new int[0];

        BuildingInterior bi;
        int shown = -99;   // 0 outside, 1 cellar, 2 ground, 3 upper
        Transform cam;

        void Awake() => bi = GetComponent<BuildingInterior>();

        int[] contentFloor = new int[0];

        void Start()
        {
            // which floor each piece of furniture stands on (1 cellar, 2 ground, 3 upper)
            contentFloor = new int[contents.Length];
            for (int i = 0; i < contents.Length; i++)
                contentFloor[i] = contents[i] != null ? FloorAt(contents[i].bounds.min.y + 0.05f) : 2;
            Apply(0);
        }

        int FloorAt(float worldY)
        {
            float y = worldY - transform.position.y;
            return cellarFloorY < -0.1f && y < -1.2f ? 1 : upperFloorY > 0.1f && y > upperFloorY - 0.6f ? 3 : 2;
        }

        // people, monsters, bodies, dropped things and finds on a floor other than the hero's: hidden while the hero is inside
        readonly List<Renderer> hiddenOthers = new List<Renderer>();
        readonly List<Billboard> hiddenPlates = new List<Billboard>();
        float nextOthers;
        static readonly List<Component> loose = new List<Component>();
        static float nextLooseScan;

        void HideOthers(int level)
        {
            if (Time.time < nextOthers) return;
            nextOthers = Time.time + 0.2f;
            foreach (var r in hiddenOthers) if (r != null) r.enabled = true;
            hiddenOthers.Clear();
            foreach (var b in hiddenPlates) if (b != null) b.HiddenByShip = false;
            hiddenPlates.Clear();
            if (level == 0) return;
            if (Time.time >= nextLooseScan)
            {
                nextLooseScan = Time.time + 1f;
                loose.Clear();
                loose.AddRange(FindObjectsByType<Interaction.Corpse>(FindObjectsSortMode.None));
                loose.AddRange(FindObjectsByType<Interaction.DroppedPile>(FindObjectsSortMode.None));
                loose.AddRange(FindObjectsByType<Coast.SaltStash>(FindObjectsSortMode.None));
                loose.AddRange(FindObjectsByType<GroundLantern>(FindObjectsSortMode.None));
            }
            foreach (var n in Npc.NpcBrain.All) if (n != null) HideIfElsewhere(n.transform, level);
            foreach (var e in AI.EnemyAI.All) if (e != null) HideIfElsewhere(e.transform, level);
            foreach (var c in loose) if (c != null) HideIfElsewhere(c.transform, level);
        }

        void HideIfElsewhere(Transform t, int level)
        {
            if (!bi.Contains(t.position) || FloorAt(t.position.y + 0.1f) == level) return;
            foreach (var b in t.GetComponentsInChildren<Billboard>()) { b.HiddenByShip = true; hiddenPlates.Add(b); }
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                if (r.enabled && r.GetComponent<Billboard>() == null) { r.enabled = false; hiddenOthers.Add(r); }
        }

        void OnDisable()
        {
            foreach (var r in hiddenOthers) if (r != null) r.enabled = true;
            hiddenOthers.Clear();
            foreach (var b in hiddenPlates) if (b != null) b.HiddenByShip = false;
            hiddenPlates.Clear();
        }

        void Update()
        {
            var hero = Hero.Current;
            int level = 0;
            if (hero != null && bi != null && bi.Contains(hero.transform.position))
            {
                float y = transform.InverseTransformPoint(hero.transform.position).y;
                level = cellarFloorY < -0.1f && y < -1.2f ? 1 : upperFloorY > 0.1f && y > upperFloorY - 0.6f ? 3 : 2;
            }
            if (level != shown) Apply(level);
            HideOthers(level);
            if (level == 0 || partitions == null || partitions.Length == 0) return;
            if (cam == null) { var c = Camera.main; if (c == null) return; cam = c.transform; }
            for (int i = 0; i < partitions.Length; i++)
            {
                var r = partitions[i];
                if (r == null) continue;
                int pl = i < partitionLevels.Length ? partitionLevels[i] : 2;
                if (pl != level) { r.enabled = Visible(pl, level); continue; }
                // an inner wall between the camera and the hero is hidden
                Vector3 n = transform.TransformDirection(i < partitionNormals.Length ? partitionNormals[i] : Vector3.forward);
                Vector3 p = r.bounds.center;
                float sh = Vector3.Dot(n, hero.transform.position - p), sc = Vector3.Dot(n, cam.position - p);
                r.enabled = !(sh * sc < 0f);
            }
        }

        static bool Visible(int partLevel, int heroLevel)
        {
            if (heroLevel == 0) return false;   // nobody sees inner walls through the roof
            if (partLevel == 3) return heroLevel == 3;
            if (partLevel == 2) return heroLevel != 1;
            return heroLevel == 1;
        }

        void Apply(int level)
        {
            shown = level;
            Set(roof, level == 0);
            Set(upper, level == 0 || level == 3);
            Set(ground, level != 1);
            Set(cellar, level == 1);
            // furniture: only what stands on the hero's own floor (nothing at all from outside)
            for (int i = 0; i < contents.Length; i++)
                if (contents[i] != null) contents[i].enabled = level != 0 && (i >= contentFloor.Length || contentFloor[i] == level);
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] != null)
                {
                    // a two-digit code is two floors (stairs: 23 = ground or upper, 12 = cellar or ground)
                    int pl = i < pickLevels.Length ? pickLevels[i] : 2;
                    picks[i].enabled = level != 0 && (pl == level || (pl >= 10 && (pl / 10 == level || pl % 10 == level)));
                }
            for (int i = 0; i < partitions.Length; i++)
                if (partitions[i] != null) partitions[i].enabled = Visible(i < partitionLevels.Length ? partitionLevels[i] : 2, level);
        }

        /// <summary>Show or hide a group. A hidden floor's colliders go too, so a click on the floor below isn't caught
        /// by the invisible floor above it (the hero would walk upstairs). The NavMesh is baked, so walking is unaffected.</summary>
        static void Set(Renderer[] rs, bool on)
        {
            if (rs == null) return;
            foreach (var r in rs)
            {
                if (r == null) continue;
                r.enabled = on;
                if (r.TryGetComponent<Collider>(out var c)) c.enabled = on;
            }
        }
    }
}
