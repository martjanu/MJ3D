using Ashvale.Core;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The things on the galleon's deck in Chapter IV, built at runtime: the survivor's tent, the mana roaster and the
    /// water filter (each a <see cref="ServicePoint"/>), and the empty deckhouse with the black stair going down, fog
    /// pouring up out of it. Their looks are the galleon's own Blender models (<see cref="PropModels"/>, Galleon/*);
    /// the primitive shapes below only stand in when a model is missing.
    /// </summary>
    public static class GhostProps
    {
        const string Model = "Galleon/";

        static Material Lit(Color c, float emission = 0f) => Core.RuntimeMaterials.Lit(c, 0.15f, 0f, emission);

        static Material Unlit(Color c) => Core.RuntimeMaterials.Unlit(c);

        static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        /// <summary>A clickable thing standing on the deck: an Interactable collider (the click) and a Wall block (the NavMesh walks round it).</summary>
        static GameObject Service(Transform parent, string name, Vector3 at, Vector3 facing, string serviceId, Vector3 size, float range)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing));
            root.layer = Layers.Interactable;
            var box = root.AddComponent<BoxCollider>(); box.center = new Vector3(0f, size.y * 0.5f, 0f); box.size = size;
            var sp = root.AddComponent<ServicePoint>(); sp.serviceId = serviceId; sp.range = range;
            var block = new GameObject("Block"); block.transform.SetParent(root.transform, false);
            block.layer = Layers.Wall;
            var bc = block.AddComponent<BoxCollider>(); bc.center = box.center; bc.size = new Vector3(size.x * 0.9f, size.y, size.z * 0.9f);
            return root;
        }

        public static GameObject Tent(Transform parent, Vector3 at, Vector3 facing)
        {
            var root = Service(parent, "Tent", at, facing, ServicePoint.GalleonTent, new Vector3(2.0f, 1.6f, 2.5f), 3.0f);
            Desert.CampTent.BuildModel(root.transform, false);
            return root;
        }

        /// <summary>The mana roaster: a squat iron box on four feet, runes on its lid that glow when it's charged.</summary>
        public static GameObject Roaster(Transform parent, Vector3 at, Vector3 facing)
        {
            var root = Service(parent, "Mana Roaster", at, facing, ServicePoint.ManaRoaster, new Vector3(1.0f, 1.0f, 0.8f), 2.4f);
            var t = root.transform;
            if (PropModels.Local(Model + "GL_Roaster", t) != null) return root;
            var iron = Lit(new Color(0.16f, 0.17f, 0.19f)); var brass = Lit(new Color(0.55f, 0.42f, 0.2f)); var rune = Lit(new Color(0.35f, 0.55f, 1f), 2.2f);
            for (int i = 0; i < 4; i++) Part(PrimitiveType.Cylinder, t, new Vector3(i % 2 == 0 ? -0.36f : 0.36f, 0.1f, i < 2 ? -0.26f : 0.26f), new Vector3(0.07f, 0.1f, 0.07f), iron);
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.46f, 0f), new Vector3(0.9f, 0.52f, 0.66f), iron);
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.75f, 0f), new Vector3(0.96f, 0.07f, 0.72f), brass);                         // the lid
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.46f, 0.335f), new Vector3(0.6f, 0.3f, 0.02f), Lit(new Color(0.05f, 0.05f, 0.06f)));   // the door
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.79f, 0f), new Vector3(0.5f, 0.012f, 0.06f), rune);
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.79f, 0f), new Vector3(0.06f, 0.012f, 0.42f), rune);
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.795f, 0f), new Vector3(0.2f, 0.006f, 0.2f), rune);
            Part(PrimitiveType.Cylinder, t, new Vector3(0.36f, 0.86f, 0f), new Vector3(0.05f, 0.08f, 0.05f), brass);                   // the charging stud
            return root;
        }

        /// <summary>The water filter: a barrel on a stand, a bucket and rope, a tap and a tin cup.</summary>
        public static GameObject Filter(Transform parent, Vector3 at, Vector3 facing)
        {
            var root = Service(parent, "Water Filter", at, facing, ServicePoint.WaterFilter, new Vector3(1.1f, 1.7f, 1.1f), 2.4f);
            var t = root.transform;
            if (PropModels.Local(Model + "GL_WaterFilter", t) != null) return root;
            var wood = Lit(new Color(0.36f, 0.26f, 0.17f)); var hoop = Lit(new Color(0.2f, 0.2f, 0.22f)); var cloth = Lit(new Color(0.72f, 0.7f, 0.62f));
            for (int i = 0; i < 4; i++) Part(PrimitiveType.Cube, t, new Vector3(i % 2 == 0 ? -0.38f : 0.38f, 0.25f, i < 2 ? -0.38f : 0.38f), new Vector3(0.08f, 0.5f, 0.08f), wood);
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.06f, 0.9f), wood);
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.98f, 0f), new Vector3(0.7f, 0.45f, 0.7f), wood);
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.8f, 0f), new Vector3(0.72f, 0.02f, 0.72f), hoop);
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.18f, 0f), new Vector3(0.72f, 0.02f, 0.72f), hoop);
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.44f, 0f), new Vector3(0.66f, 0.01f, 0.66f), cloth);                      // the cloth on top
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.72f, 0.38f), new Vector3(0.05f, 0.06f, 0.05f), hoop, new Vector3(90f, 0f, 0f));   // the tap
            Part(PrimitiveType.Cylinder, t, new Vector3(0.62f, 0.12f, 0.2f), new Vector3(0.28f, 0.12f, 0.28f), wood);                  // the bucket
            Part(PrimitiveType.Cylinder, t, new Vector3(-0.2f, 0.56f, 0.32f), new Vector3(0.1f, 0.05f, 0.1f), hoop);                 // a tin cup
            return root;
        }

        /// <summary>The survivor's rig at the rail: a spar lashed out over the side, a block, and a bucket on a rope
        /// hanging down toward the water. Haul it up for a bucket of seawater.</summary>
        public static GameObject RopeBucket(Transform parent, Vector3 at, Vector3 outboard)
        {
            var root = Service(parent, "Bucket on a Rope", at, outboard, ServicePoint.RopeBucket, new Vector3(0.9f, 1.6f, 0.9f), 2.4f);
            var t = root.transform;
            if (PropModels.Local(Model + "GL_RopeBucket", t) != null) return root;
            var wood = Lit(new Color(0.38f, 0.28f, 0.18f)); var rope = Lit(new Color(0.62f, 0.55f, 0.4f)); var iron = Lit(new Color(0.2f, 0.2f, 0.22f));
            Part(PrimitiveType.Cube, t, new Vector3(0f, 0.75f, -0.1f), new Vector3(0.12f, 1.5f, 0.12f), wood);                          // the post
            Part(PrimitiveType.Cube, t, new Vector3(0f, 1.5f, 0.45f), new Vector3(0.1f, 0.1f, 1.2f), wood);                             // the spar out over the side
            Part(PrimitiveType.Cube, t, new Vector3(0f, 1.18f, 0.18f), new Vector3(0.06f, 0.06f, 0.75f), wood, new Vector3(-38f, 0f, 0f));   // its brace
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.42f, 1.0f), new Vector3(0.12f, 0.05f, 0.12f), iron, new Vector3(0f, 0f, 90f));   // the block
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.75f, 1.0f), new Vector3(0.02f, 0.66f, 0.02f), rope);                      // the rope down the side
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, -0.05f, 1.0f), new Vector3(0.3f, 0.16f, 0.3f), wood);                      // the bucket
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.04f, 1.0f), new Vector3(0.31f, 0.01f, 0.31f), iron);
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.85f, -0.1f), new Vector3(0.18f, 0.06f, 0.18f), rope);                   // the coil on the post
            return root;
        }

        // ---------------- the deckhouse ----------------

        /// <summary>The empty deckhouse on her starboard side, its door toward the middle of the deck; inside, nothing but
        /// a black stair going down into the hull, fog welling up out of it.</summary>
        public static void BuildCabin(GhostShipManager m)
        {
            var ship = m.Ship.transform;
            Vector3 floor = m.OnDeck(GhostShipManager.CabinCentre);
            var root = new GameObject("Deckhouse").transform;
            root.SetParent(ship, true);
            root.SetPositionAndRotation(new Vector3(floor.x, floor.y, floor.z), ship.rotation);
            float w = GhostShipManager.CabinSize.x, d = GhostShipManager.CabinSize.y, h = 2.8f, th = 0.16f, door = 1.6f, doorH = 2.35f;   // the doorway clears the walkable height (2 m) so you can get in
            var plank = Lit(new Color(0.11f, 0.15f, 0.14f), 0.25f); var trim = Lit(new Color(0.06f, 0.08f, 0.08f));
            var walls = new System.Collections.Generic.List<Renderer>(); var normals = new System.Collections.Generic.List<Vector3>();
            // the house itself is the Blender model (walls, doorway, roof as separate pieces, so the cutaway can hide
            // them one by one); the boxes below are only its colliders then
            var model = PropModels.Local(Model + "GL_Deckhouse", root);
            void Wall(string name, Vector3 pos, Vector3 size, Vector3 normal)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name; go.layer = Layers.Wall;
                go.transform.SetParent(root, false); go.transform.localPosition = pos; go.transform.localScale = size;
                if (model != null) { Object.DestroyImmediate(go.GetComponent<MeshRenderer>()); Object.DestroyImmediate(go.GetComponent<MeshFilter>()); return; }
                go.GetComponent<Renderer>().sharedMaterial = plank;
                walls.Add(go.GetComponent<Renderer>()); normals.Add(normal);
            }
            Wall("Wall Aft", new Vector3(0f, h / 2f, -d / 2f), new Vector3(w + th, h, th), Vector3.back);
            Wall("Wall Fore", new Vector3(0f, h / 2f, d / 2f), new Vector3(w + th, h, th), Vector3.forward);
            Wall("Wall Outboard", new Vector3(w / 2f, h / 2f, 0f), new Vector3(th, h, d + th), Vector3.right);
            // the inboard wall, with the door in it
            float side = (d - door) / 2f;
            Wall("Wall Inboard A", new Vector3(-w / 2f, h / 2f, -(door / 2f + side / 2f)), new Vector3(th, h, side), Vector3.left);
            Wall("Wall Inboard B", new Vector3(-w / 2f, h / 2f, door / 2f + side / 2f), new Vector3(th, h, side), Vector3.left);
            Wall("Lintel", new Vector3(-w / 2f, (doorH + h) / 2f, 0f), new Vector3(th, h - doorH, door), Vector3.left);
            Object.DestroyImmediate(root.Find("Lintel").GetComponent<Collider>());   // nothing to bump into overhead: it must not seal the doorway in the NavMesh
            // the roof, and the trim round its edge
            Renderer roof;
            if (model != null)
            {
                foreach (var (piece, normal) in new[] { ("Aft", Vector3.back), ("Fore", Vector3.forward), ("Outboard", Vector3.right), ("Inboard", Vector3.left) })
                {
                    var r = PropModels.Part(model, "GL_Deckhouse_" + piece);
                    if (r != null) { walls.Add(r); normals.Add(normal); }
                }
                roof = PropModels.Part(model, "GL_Deckhouse_Roof");
            }
            else roof = Part(PrimitiveType.Cube, root, new Vector3(0f, h + 0.08f, 0f), new Vector3(w + 0.5f, 0.16f, d + 0.5f), trim).GetComponent<Renderer>();
            var bi = root.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(w, h, d);
            bi.roof = new[] { roof };
            bi.walls = walls.ToArray(); bi.wallNormals = normals.ToArray();
            bi.hideWhenInside = new GameObject[0];
            bi.below = 0.6f;
            // two sea-chests against the outboard wall: somewhere to keep things safe (4×3 slots each)
            for (int c = 0; c < 2; c++)
            {
                Vector3 local = new Vector3(w / 2f - 0.6f, 0f, (c == 0 ? -1f : 1f) * (d / 2f - 1.1f));
                var box = Dungeon.PropFactory.InteractableRoot(c == 0 ? "Sea-Chest A" : "Sea-Chest B", root, root.TransformPoint(local), new Vector3(1.2f, 1f, 0.9f));
                box.transform.rotation = root.rotation * Quaternion.Euler(0f, -90f, 0f);
                if (PropModels.Local(Model + "GL_SeaChest", box.transform) == null)
                {
                    Part(PrimitiveType.Cube, box.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 0.75f), Lit(new Color(0.32f, 0.22f, 0.12f)));
                    Part(PrimitiveType.Cube, box.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.15f, 0.12f, 0.8f), Lit(new Color(0.45f, 0.35f, 0.15f)));
                }
                var sp = box.AddComponent<World.ServicePoint>();
                sp.serviceId = UI.DeckChestWindow.ServiceId(c);
                sp.range = 2.2f;
            }
        }

        /// <summary>The way down into the hold: up on the poop, two flights above the main deck, at her stern.
        /// The hole is laid along her centreline with its steps running aft; you step to it from the fore side.</summary>
        public static void BuildPoopStairs(GhostShipManager m)
        {
            var ship = m.Ship.transform;
            Vector3 at = m.OnDeck(PoopStairsSpot);
            Vector3 fore = m.OnDeck(PoopStairsSpot + new Vector2(0f, 1.2f)), aft = m.OnDeck(PoopStairsSpot - new Vector2(0f, 1.2f));
            float pitch = -Mathf.Atan2(aft.y - fore.y, 2.4f) * Mathf.Rad2Deg;   // the poop rises a little toward the stern
            var root = new GameObject("Poop Hatch").transform;
            root.SetParent(ship, true);
            root.SetPositionAndRotation(at, ship.rotation * Quaternion.Euler(pitch, 180f, 0f));
            BuildStairs(root, Vector3.zero);
        }

        /// <summary>Where the black stairs open in the poop deck (ship's own x, z).</summary>
        public static readonly Vector2 PoopStairsSpot = new Vector2(0f, -35.6f);

        static void BuildStairs(Transform cabin, Vector3 at)
        {
            var root = new GameObject("Black Stairs").transform;
            root.SetParent(cabin, false);
            root.localPosition = at;
            float hw = 0.75f, len = 2.1f;
            // the hole: black, and the steps going down into it (each one darker than the last)
            Part(PrimitiveType.Quad, root, new Vector3(0f, 0.025f, 0f), new Vector3(hw * 2f, len, 1f), Unlit(Color.black), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 6; i++)
            {
                float k = i / 6f;
                float z = -len / 2f + 0.17f + i * 0.3f;
                var c = Color.Lerp(new Color(0.16f, 0.17f, 0.17f), new Color(0.0f, 0.0f, 0.0f), Mathf.Pow(k, 0.7f));
                Part(PrimitiveType.Quad, root, new Vector3(0f, 0.03f, z), new Vector3(hw * 2f - 0.12f - k * 0.18f, 0.26f, 1f), Unlit(c), new Vector3(90f, 0f, 0f));
                Part(PrimitiveType.Quad, root, new Vector3(0f, 0.031f, z - 0.12f), new Vector3(hw * 2f - 0.12f - k * 0.18f, 0.025f, 1f), Unlit(Color.Lerp(new Color(0.3f, 0.32f, 0.32f), Color.black, Mathf.Pow(k, 0.6f))), new Vector3(90f, 0f, 0f));
            }
            // a low coaming round three sides (open where the steps begin), charred
            if (PropModels.Local(Model + "GL_StairsCoaming", root) == null)
            {
                var coal = Lit(new Color(0.03f, 0.035f, 0.035f));
                Part(PrimitiveType.Cube, root, new Vector3(-hw - 0.06f, 0.16f, 0f), new Vector3(0.12f, 0.32f, len + 0.12f), coal);
                Part(PrimitiveType.Cube, root, new Vector3(hw + 0.06f, 0.16f, 0f), new Vector3(0.12f, 0.32f, len + 0.12f), coal);
                Part(PrimitiveType.Cube, root, new Vector3(0f, 0.16f, len / 2f + 0.06f), new Vector3(hw * 2f + 0.24f, 0.32f, 0.12f), coal);
            }
            // nobody walks into it: a block for the NavMesh, and the click
            var block = new GameObject("Stair Block"); block.transform.SetParent(root, false); block.layer = Layers.Wall;
            var bc = block.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.5f, 0f); bc.size = new Vector3(hw * 2f + 0.2f, 1f, len + 0.2f);
            var click = new GameObject("Black Stairs (click)"); click.transform.SetParent(root, false); click.layer = Layers.Interactable;
            var cc = click.AddComponent<BoxCollider>(); cc.center = new Vector3(0f, 0.3f, 0f); cc.size = new Vector3(hw * 2f + 0.3f, 0.6f, len + 0.3f);
            var fs = click.AddComponent<FogStairs>(); fs.front = new Vector3(0f, 0f, -len / 2f - 0.7f);
            // fog welling up out of the dark
            var fogGo = new GameObject("Fog Rising"); fogGo.transform.SetParent(root, false); fogGo.transform.localPosition = new Vector3(0f, 0.05f, 0.2f);
            var ps = fogGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f); main.maxParticles = 120; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.7f, 0.72f, 0.74f, 0.32f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = 9f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(hw * 1.6f, 0.05f, len * 0.8f);
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); vel.y = new ParticleSystem.MinMaxCurve(0.18f, 0.4f); vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            var r = fogGo.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Alpha, 1f);
            ps.Play();
            fogGo.AddComponent<FogByDaylight>().system = ps;
        }
    }
}
