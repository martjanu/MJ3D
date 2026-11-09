using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The Chained Hall (Chapter IV, the hold's floor 4) brought to life: Ezra Holloway in the middle, frost on him,
    /// four chains from the four pillars to his wrists and throat, and his strength crawling along them into the
    /// pillars as pale motes. Each pillar's seal glows until the right crew relic breaks it (<see cref="SealPillar"/>);
    /// then its chain falls. The first time you come down the stairs the hall cutscene plays and the main quest starts.
    /// </summary>
    public class ChainedHallStage : MonoBehaviour
    {
        public static ChainedHallStage Current { get; private set; }
        public NpcBrain Ezra { get; private set; }
        public Vector3 EzraPos { get; private set; }

        FloorLayout L;
        ShipHoldLook look;
        readonly List<Chain> chains = new List<Chain>();
        readonly List<SealPillar> pillars = new List<SealPillar>();
        Material moteMat, frostMat;
        float nextBreath;

        class Chain
        {
            public int seal;
            public Transform root;
            public Vector3 a, b;   // pillar end, Ezra end
            public readonly List<Transform> motes = new List<Transform>();
            public float t;
            public Light rune;
            public readonly List<Vector3> rest = new List<Vector3>();   // every link where it hangs, for putting one back up
            public bool down;
        }

        public static ChainedHallStage Build(FloorLayout layout, ShipHoldLook look, Transform parent)
        {
            var go = new GameObject("Chained Hall");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<ChainedHallStage>();
            st.L = layout; st.look = look;
            st.Setup();
            return st;
        }

        void OnDestroy() { if (Current == this) Current = null; Dialogue.DialogueActions.Unregister("c4_ezra_relics"); }

        static Material Unlit(Color c) => Core.RuntimeMaterials.Unlit(c);

        void Setup()
        {
            Current = this;
            moteMat = Unlit(new Color(0.75f, 0.9f, 1f));
            frostMat = Unlit(new Color(0.78f, 0.88f, 0.95f));
            EzraPos = ChainedHall.CentreWorld(L);
            SpawnEzra();
            for (int i = 0; i < Seals.All.Length; i++) { BuildPillar(i); BuildChain(i); }
            for (int i = 0; i < ChainedHall.Branches.Length; i++) BuildBranch(i);
            Braziers();
            // frost round him: a pale ring on the planks and a cold light
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.name = "Frost"; ring.transform.SetParent(transform, false);
            ring.transform.position = EzraPos + Vector3.up * 0.02f; ring.transform.localScale = new Vector3(4.2f, 0.01f, 4.2f);
            ring.GetComponent<Renderer>().sharedMaterial = frostMat;
            var cold = new GameObject("Cold Light").AddComponent<Light>();
            cold.transform.SetParent(transform, false); cold.transform.position = EzraPos + Vector3.up * 3f;
            cold.type = LightType.Point; cold.color = new Color(0.6f, 0.75f, 1f); cold.intensity = 1.6f; cold.range = 9f; cold.shadows = LightShadows.None;
            StartCoroutine(FirstVisit());
            StartCoroutine(UnfinishedRelease());
        }

        /// <summary>All four seals broken but Ezra still in chains (the game ended between the last seal's scene and his
        /// release): nothing else would ever free him, so his release plays as soon as the hall has loaded.</summary>
        IEnumerator UnfinishedRelease()
        {
            var s = GameSession.Current;
            if (s == null || s.Flags.Has(Escape.FreeFlag) || Seals.Broken() < Seals.All.Length || Cinematics.CutsceneGallery.Active) yield break;
            yield return new WaitForSeconds(0.8f);
            while (Cinematics.Cutscene.Active || (DungeonManager.Current != null && DungeonManager.Current.IsLoading)) yield return null;
            if (Ezra != null && !s.Flags.Has(Escape.FreeFlag)) Cinematics.EzraFreedCutscene.Play(true);
        }

        /// <summary>Iron fire-baskets along the hall's long walls and at the foot of the stairs: the hall is dim, not black.</summary>
        void Braziers()
        {
            var iron = look != null ? look.iron : null;
            var fire = Unlit(new Color(1f, 0.55f, 0.2f));
            var spots = new List<Vector3>();
            float cs = L.cellSize;
            for (int x = 15; x <= 33; x += 6) { spots.Add(new Vector3((x + 0.5f) * cs, 0f, 3.6f * cs)); spots.Add(new Vector3((x + 0.5f) * cs, 0f, 26.4f * cs)); }
            spots.Add(new Vector3(14.6f * cs, 0f, 11.2f * cs)); spots.Add(new Vector3(14.6f * cs, 0f, 18.8f * cs));   // either side of the stairs' foot
            spots.Add(new Vector3(3.4f * cs, ChainedHall.Gallery, 11.6f * cs)); spots.Add(new Vector3(3.4f * cs, ChainedHall.Gallery, 18.4f * cs));   // up on the gallery
            foreach (var p in spots)
            {
                var b = new GameObject("Brazier").transform; b.SetParent(transform, false); b.position = p;
                if (World.PropModels.Local("Galleon/GL_Brazier", b) == null)   // the iron brazier (Blender); primitives if it's missing
                {
                    PropFactory.Primitive(PrimitiveType.Cylinder, "Leg", b, new Vector3(0f, 0.55f, 0f), new Vector3(0.12f, 0.55f, 0.12f), new Color(0.15f, 0.15f, 0.16f));
                    var bowl = PropFactory.Primitive(PrimitiveType.Cylinder, "Bowl", b, new Vector3(0f, 1.15f, 0f), new Vector3(0.7f, 0.12f, 0.7f), new Color(0.15f, 0.15f, 0.16f));
                    if (iron != null) { var r = bowl.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = iron; }
                }
                var f = PropFactory.Primitive(PrimitiveType.Sphere, "Embers", b, new Vector3(0f, 1.32f, 0f), new Vector3(0.55f, 0.28f, 0.55f), Color.white);
                var fr = f.GetComponent<Renderer>(); fr.SetPropertyBlock(null); fr.sharedMaterial = fire; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var l = new GameObject("Fire Light").AddComponent<Light>();
                l.transform.SetParent(b, false); l.transform.localPosition = new Vector3(0f, 1.9f, 0f);
                l.type = LightType.Point; l.color = new Color(1f, 0.58f, 0.28f); l.intensity = 2.2f; l.range = 11f; l.shadows = LightShadows.None;
                l.gameObject.AddComponent<LanternFlicker>();
            }
        }

        void SpawnEzra()
        {
            var c = AI.Chapter4Content.Get();
            if (c == null || c.ezra == null) return;
            var ss = GameSession.Current;
            if (ss != null && ss.Flags.Has(Escape.FreeFlag)) return;   // out of his chains: he walks with you (EzraEscort), or he's gone up
            var parent = new GameObject("Ezra").transform; parent.SetParent(transform, false);
            Ezra = NpcSpawner.Spawn(c.ezra, parent, EzraPos, walks: false);   // in chains: no walking, so no agent to place
            Ezra.Direct(true, walk: false);
            var a = Ezra.Agent;
            Ezra.transform.position = EzraPos;
            Ezra.transform.rotation = Quaternion.LookRotation(Vector3.left);   // facing the stairs you come down
            if (a != null) a.enabled = false;   // he isn't going anywhere
            // frost on him: hair and clothes gone pale, head hanging
            var vis = Ezra.transform.Find("Visual");
            if (vis != null)
            {
                if (c.ezra.visualPrefab == null) CharacterVisual.Tint(vis.gameObject, new Color(0.62f, 0.72f, 0.82f));
                vis.localRotation = Quaternion.Euler(12f, 0f, 0f);
            }
        }

        Vector3 Wrist(int i)
        {
            // fixed to his body, not hanging off his head (2026-10-28): two chains round his chest, two round his waist,
            // each on the side its pillar stands — found on his own skeleton, so it fits whatever size he's drawn at
            Vector3 toPillar = ChainedHall.PillarCentre(L, i) - EzraPos; toPillar.y = 0f; toPillar.Normalize();
            var bone = Bone(i < 2 ? "chest" : "spine");
            if (bone != null) return bone.position + toPillar * 0.12f;
            return EzraPos + toPillar * 0.3f + Vector3.up * (i < 2 ? 1.2f : 0.95f);
        }

        Transform Bone(string name)
        {
            if (Ezra == null) return null;
            foreach (var t in Ezra.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        void BuildPillar(int i)
        {
            var seal = Seals.All[i];
            Vector3 c = ChainedHall.PillarCentre(L, i);
            var go = new GameObject(seal.pillarName);
            go.layer = Layers.Interactable;
            go.transform.SetParent(transform, false);
            go.transform.position = c;
            var col = go.AddComponent<BoxCollider>(); col.size = new Vector3(4f, 5f, 4f); col.center = new Vector3(0f, 2.5f, 0f);
            var p = go.AddComponent<SealPillar>();
            p.stage = this; p.index = i;
            pillars.Add(p);
        }

        void BuildChain(int i)
        {
            var seal = Seals.All[i];
            var s = GameSession.Current;
            Vector3 c = ChainedHall.PillarCentre(L, i);
            Vector3 toEzra = EzraPos - c; toEzra.y = 0f; toEzra.Normalize();
            var ch = new Chain { seal = i, a = c + toEzra * 1.75f + Vector3.up * 3.3f, b = Wrist(i) };
            ch.root = new GameObject("Chain " + seal.key).transform; ch.root.SetParent(transform, false);
            // the seal's rune ring on the pillar and its light
            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ringGo.GetComponent<Collider>());
            ringGo.name = "Rune Ring"; ringGo.transform.SetParent(ch.root, false);
            ringGo.transform.position = c + Vector3.up * 3.3f; ringGo.transform.localScale = new Vector3(3.62f, 0.12f, 3.62f);
            ringGo.GetComponent<Renderer>().sharedMaterial = Unlit(seal.glow);
            ch.rune = new GameObject("Seal Light").AddComponent<Light>();
            ch.rune.transform.SetParent(ch.root, false); ch.rune.transform.position = c + toEzra * 2.2f + Vector3.up * 3.3f;
            ch.rune.type = LightType.Point; ch.rune.color = seal.glow; ch.rune.intensity = 1.4f; ch.rune.range = 7f; ch.rune.shadows = LightShadows.None;
            // the links: a sagging line of iron rings, each turned against the last
            var iron = look != null ? look.iron : null;
            int n = Mathf.CeilToInt(Vector3.Distance(ch.a, ch.b) / 0.15f);
            for (int k = 0; k <= n; k++)
            {
                float t = k / (float)n;
                Vector3 p = Vector3.Lerp(ch.a, ch.b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.9f;
                Vector3 next = Vector3.Lerp(ch.a, ch.b, Mathf.Min(1f, t + 0.01f)) + Vector3.down * Mathf.Sin(Mathf.Min(1f, t + 0.01f) * Mathf.PI) * 0.9f;
                var turn = Quaternion.LookRotation(next - p) * Quaternion.Euler(0f, 0f, k % 2 == 0 ? 0f : 90f);
                var model = World.PropModels.Place("Galleon/GL_ChainLink", ch.root, p, turn);   // an iron link (Blender), long along the chain
                if (model != null) { model.name = "Link"; continue; }
                var link = PropFactory.Primitive(PrimitiveType.Cylinder, "Link", ch.root, Vector3.zero, new Vector3(0.11f, 0.02f, 0.07f), new Color(0.25f, 0.24f, 0.24f));
                link.transform.position = p;
                link.transform.rotation = turn * Quaternion.Euler(90f, 0f, 0f);
                if (iron != null) { var r = link.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = iron; }
            }
            // a shackle round him at that end
            var cuff = World.PropModels.Place("Galleon/GL_Shackle", ch.root, ch.b, Quaternion.identity);
            if (cuff != null) cuff.name = "Shackle";
            else PropFactory.Primitive(PrimitiveType.Cylinder, "Shackle", ch.root, Vector3.zero, new Vector3(0.14f, 0.04f, 0.14f), new Color(0.22f, 0.22f, 0.22f)).transform.position = ch.b;
            for (int m = 0; m < 4; m++)
            {
                var mote = PropFactory.Primitive(PrimitiveType.Sphere, "Drain Mote", ch.root, Vector3.zero, Vector3.one * 0.13f, Color.white);
                var r = mote.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = moteMat;
                mote.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ch.motes.Add(mote.transform);
            }
            ch.t = i * 0.37f;
            foreach (Transform t in ch.root) if (t.name == "Link" || t.name == "Shackle") ch.rest.Add(t.position);
            chains.Add(ch);
            if (s != null && s.Flags.Has(seal.Flag)) Drop(ch, true);
        }

        void BuildBranch(int i)
        {
            Vector3 p = L.CellToWorld(ChainedHall.Branches[i]);
            var go = PropFactory.InteractableRoot(ChainedHall.BranchNames[i], transform, p, new Vector3(3.6f, 1.2f, 4f));
            var wood = new Color(0.22f, 0.17f, 0.12f);
            if (World.PropModels.Local("Galleon/GL_BranchStairs", go.transform) == null)   // the stairs down (Blender): steps, stringers, rope rails, the dark
            {
                for (int k = 0; k < 6; k++)   // steps going down into the dark, eastward
                    PropFactory.Primitive(PrimitiveType.Cube, "Step", go.transform, new Vector3(-0.6f + k * 0.42f, -k * 0.22f + 0.05f, 0f), new Vector3(0.42f, 0.1f, 3.6f), wood);
                PropFactory.Primitive(PrimitiveType.Cube, "Dark", go.transform, new Vector3(1.6f, -1.2f, 0f), new Vector3(2.2f, 0.02f, 3.6f), new Color(0.01f, 0.01f, 0.01f));
            }
            var b = go.AddComponent<BranchStairs>(); b.branch = i;
            var l = new GameObject("Glimmer").AddComponent<Light>();
            l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(-1f, 2.2f, 0f);
            l.type = LightType.Point; l.intensity = 0.8f; l.range = 5f; l.shadows = LightShadows.None;
            l.color = i == 0 ? new Color(0.55f, 0.8f, 0.5f) : i == 1 ? new Color(0.6f, 0.7f, 1f) : new Color(1f, 0.8f, 0.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var ch in chains)
            {
                if (ch.root == null || ch.motes.Count == 0 || !ch.motes[0].gameObject.activeSelf) continue;
                ch.t += dt * 0.35f;
                for (int m = 0; m < ch.motes.Count; m++)
                {
                    float t = Mathf.Repeat(ch.t + m / (float)ch.motes.Count, 1f);
                    // from him to the pillar: his strength being drunk
                    Vector3 p = Vector3.Lerp(ch.b, ch.a, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.9f + Vector3.up * 0.08f;
                    ch.motes[m].position = p;
                    ch.motes[m].localScale = Vector3.one * (0.08f + 0.08f * Mathf.Sin(t * Mathf.PI));
                }
                if (ch.rune != null) ch.rune.intensity = 1.2f + 0.4f * Mathf.Sin(Time.time * 2.3f + ch.seal);
            }
            // his breath steams in the cold
            if (Ezra != null && Time.time >= nextBreath && Seals.Broken() < 4)
            {
                nextBreath = Time.time + Random.Range(2.6f, 3.6f);
                StartCoroutine(Breath(EzraPos + Ezra.transform.forward * 0.35f + Vector3.up * 1.55f));
            }
        }

        IEnumerator Breath(Vector3 at)
        {
            var b = PropFactory.Primitive(PrimitiveType.Sphere, "Breath", transform, Vector3.zero, Vector3.one * 0.1f, Color.white);
            var r = b.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = frostMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vector3 dir = Ezra != null ? Ezra.transform.forward : Vector3.left;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                b.transform.position = at + dir * t * 0.4f + Vector3.up * t * 0.15f;
                b.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, 0.45f, t / 1.2f) * (1f - t / 1.4f);
                yield return null;
            }
            Destroy(b);
        }

        // ---------------- the seals ----------------

        /// <summary>Break seal i (the relic has been spent): the rune dies, the chain falls, Ezra breathes easier.</summary>
        /// <summary>The seal's runes blaze up just before it breaks (the cutscene's first beat).</summary>
        public void Flare(int i)
        {
            foreach (var ch in chains)
                if (ch.seal == i && ch.rune != null) StartCoroutine(FlareRune(ch.rune));
            AudioDirector.Play(SfxKind.Creak, 0.8f, 1.4f, ChainedHall.PillarCentre(L, i));
        }

        IEnumerator FlareRune(Light l)
        {
            float b = l.intensity;
            for (float t = 0f; t < 1.4f && l != null; t += Time.unscaledDeltaTime) { l.intensity = b * (1f + 5f * t / 1.4f) * (0.85f + 0.3f * Mathf.PerlinNoise(t * 9f, 0f)); yield return null; }
        }

        public bool IsBroken(int i) => brokenNow.Contains(i) || (GameSession.Current != null && GameSession.Current.Flags.Has(Seals.All[i].Flag));
        readonly HashSet<int> brokenNow = new HashSet<int>();
        /// <summary>The seal broken most recently here (-1: none yet this visit).</summary>
        public int LastBroken { get; private set; } = -1;

        /// <summary>For his release (4,6): every chain lies on the planks but <paramref name="keep"/>, which hangs taut
        /// from its pillar to him again — the last one holding him, to snap on screen (<see cref="SnapChain"/>).</summary>
        public void OnlyChainLeft(int keep)
        {
            foreach (var ch in chains)
            {
                if (ch.seal == keep)
                {
                    var links = new List<Transform>();
                    foreach (Transform t in ch.root) if (t.name == "Link" || t.name == "Shackle") links.Add(t);
                    for (int k = 0; k < links.Count && k < ch.rest.Count; k++) links[k].position = ch.rest[k];
                    ch.down = false;
                }
                else if (!ch.down) Drop(ch, true);
            }
        }

        /// <summary>The last chain gives way: the crack at the pillar, the iron falling the length of the hall.</summary>
        public void SnapChain(int i)
        {
            foreach (var ch in chains)
                if (ch.seal == i)
                {
                    Vector3 top = ChainedHall.PillarCentre(L, i) + Vector3.up * 3.2f;
                    AudioDirector.Play(SfxKind.ChainSnap, 1f, 0.85f, top);
                    AudioDirector.Play(SfxKind.HitCrit, 0.8f, 0.6f, top);
                    Drop(ch, false);
                }
        }

        /// <summary>Ezra's word after the n-th seal goes.</summary>
        public static string EzraLine(int n) => n == 1 ? "Ahh... One less. I can feel my hands again." : n == 2 ? "Two. The cold's going out of me. Keep going." : n == 3 ? "Three... One more, and I'll stand on my own feet for the first time in a hundred years." : "Free. Free...! Thank you. You don't know what you've done for me.";

        /// <summary>Break a seal: its chain snaps off the pillar and falls. <paramref name="record"/> false = the cutscene
        /// gallery (nothing saved); <paramref name="quiet"/> = the cutscene says Ezra's line itself.</summary>
        public void Break(int i, bool record = true, bool quiet = false)
        {
            if (!brokenNow.Add(i)) return;
            LastBroken = i;
            var seal = Seals.All[i];
            if (record) GameSession.Mark(seal.Flag);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.6f, ChainedHall.PillarCentre(L, i));
            AudioDirector.Play(SfxKind.Thud, 1f, 0.8f, ChainedHall.PillarCentre(L, i));
            AudioDirector.Play(SfxKind.ChainSnap, 1f, 0.85f, ChainedHall.PillarCentre(L, i) + Vector3.up * 3.2f);   // the link giving way at the pillar
            VFX.SpellVfx.Burst(ChainedHall.PillarCentre(L, i) + Vector3.up * 3.3f, 2.5f, seal.glow);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.4f);
            foreach (var ch in chains) if (ch.seal == i) Drop(ch, false);
            int n = record ? Seals.Broken() : Mathf.Max(1, brokenNow.Count);
            if (record && n >= 4) GameSession.Mark("c4_seals_all");
            string who = "Ezra Holloway";
            var col = new Color(0.78f, 0.85f, 0.95f);
            if (quiet) return;
            UIMessageEvent.Show("The " + seal.pillarName.ToLowerInvariant() + " cracks from top to bottom. Its chain drops to the planks with a crash.", new Color(0.9f, 0.85f, 0.7f));
            StartCoroutine(Say(who + ": \"" + EzraLine(n) + "\"", col, 1.4f));
            FogNews(n, 4.5f);
        }

        /// <summary>Up on deck the fog lifts by a quarter for every seal: a line to say so.</summary>
        public void FogNews(int n, float delay) => StartCoroutine(Say(n >= 4 ? "Far above, something gives way. The fog that wrapped the ship is gone." : "A breath of wind comes down the stairs. Up on deck, the fog must be thinning.", new Color(0.75f, 0.85f, 0.95f), delay));

        IEnumerator Say(string text, Color c, float delay) { yield return new WaitForSeconds(delay); UIMessageEvent.Show(text, c); }

        void Drop(Chain ch, bool instant)
        {
            ch.down = true;
            if (ch.rune != null) ch.rune.enabled = false;
            foreach (var m in ch.motes) if (m != null) m.gameObject.SetActive(false);
            var ring = ch.root.Find("Rune Ring");
            if (ring != null) { var r = ring.GetComponent<Renderer>(); r.sharedMaterial = Unlit(new Color(0.08f, 0.08f, 0.09f)); }
            StartCoroutine(Fall(ch, instant));
            if (!instant) StartCoroutine(Clatter(ch));
        }

        IEnumerator Fall(Chain ch, bool instant)
        {
            var links = new List<Transform>();
            foreach (Transform t in ch.root) if (t.name == "Link" || t.name == "Shackle") links.Add(t);
            var start = new List<Vector3>(); foreach (var t in links) start.Add(t.position);
            // it snaps at the pillar: the links there go first, the drop runs along the chain to his wrist
            float span = Mathf.Max(0.1f, Vector3.Distance(ch.a, ch.b));
            var delay = new List<float>();
            foreach (var p in start) delay.Add(Mathf.Clamp01(Vector3.Distance(new Vector3(p.x, ch.a.y, p.z), ch.a) / span) * 0.5f);
            float dur = instant ? 0f : 0.55f;
            for (float t = 0f; t < dur + 0.5f && !instant; t += Time.deltaTime)
            {
                for (int i = 0; i < links.Count; i++)
                {
                    float u = Mathf.Clamp01((t - delay[i]) / dur); u *= u;
                    var p = start[i];
                    links[i].position = new Vector3(p.x, Mathf.Lerp(p.y, 0.05f, u), p.z);
                }
                yield return null;
            }
            for (int i = 0; i < links.Count; i++) { var p = start[i]; links[i].position = new Vector3(p.x, 0.05f, p.z); }
        }

        /// <summary>The iron landing on the planks, from the pillar end to his wrist.</summary>
        IEnumerator Clatter(Chain ch)
        {
            yield return new WaitForSeconds(0.45f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 at = Vector3.Lerp(ch.a, ch.b, k / 3f);
                AudioDirector.Play(SfxKind.Repair, 0.8f, Random.Range(0.55f, 0.7f), at);
                if (k % 2 == 0) AudioDirector.Play(SfxKind.Place, 0.9f, 0.7f, at);
                yield return new WaitForSeconds(0.13f);
            }
        }

        // ---------------- the first visit ----------------

        /// <summary>The first time: the hall's scene plays once you've come close enough to see him — when he's on screen
        /// and within <see cref="SeenRange"/>, not the moment you arrive.</summary>
        IEnumerator FirstVisit()
        {
            yield return new WaitForSeconds(0.6f);
            while (true)
            {
                var s = GameSession.Current;
                if (s == null || s.Flags.Has(Seals.HallSeenFlag)) yield break;
                var hero = Hero.Current;
                var cam = Camera.main;
                var dm = DungeonManager.Current;
                if (hero != null && cam != null && dm != null && !dm.IsLoading && !Cinematics.Cutscene.Active)
                {
                    Vector3 head = EzraPos + Vector3.up * 1.4f;
                    var vp = cam.WorldToViewportPoint(head);
                    float d = Vector3.Distance(new Vector3(hero.transform.position.x, 0f, hero.transform.position.z), new Vector3(EzraPos.x, 0f, EzraPos.z));
                    if (vp.z > 0f && vp.x > 0.08f && vp.x < 0.92f && vp.y > 0.08f && vp.y < 0.92f && d <= SeenRange)
                    {
                        hero.Movement.Stop();
                        Cinematics.ChainedHallCutscene.Play();
                        yield break;
                    }
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        const float SeenRange = 18f;

        /// <summary>The cutscene is over (or skipped): the quest is on.</summary>
        public static void BeginQuest()
        {
            var s = GameSession.Current;
            if (s == null) return;
            s.Flags.Set(Seals.HallSeenFlag, true);
            if (s.Quests.StateOf(Seals.QuestId) == Quests.QuestState.Unavailable) s.StartQuest(Seals.QuestId);
            // anything already done (a seal broken before the quest existed — tests) ticks over
            foreach (var x in Seals.All) if (s.Flags.Has(x.Flag)) s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, x.Flag);
        }
    }

    /// <summary>One of the four pillars: bring its crew relic to break the seal.</summary>
    public class SealPillar : MonoBehaviour, IInteractable
    {
        public ChainedHallStage stage;
        public int index;

        public float InteractRange => 3.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var seal = Seals.All[index];
            var s = GameSession.Current;
            if (s == null || hero == null) return;
            hero.Movement.Stop();
            if (s.Flags.Has(seal.Flag)) { UIMessageEvent.Show("The " + seal.pillarName.ToLowerInvariant() + " is broken. Its chain lies on the planks.", new Color(0.8f, 0.8f, 0.75f)); return; }
            var inv = hero.GetComponent<HeroInventory>();
            ItemDefinition relic = null;
            if (inv != null && Services.TryGet(out GameDatabase db)) relic = db.FindItem(seal.relicId);
            if (relic == null || inv.CountOf(relic) <= 0)
            {
                UIMessageEvent.Show("The " + seal.pillarName + ". Cold pours off it, and the runes round it crawl with light. It wants the " + seal.relicName + ".", new Color(0.78f, 0.84f, 0.92f));
                return;
            }
            inv.RemoveItems(relic, 1);
            UIMessageEvent.Show("You press the " + seal.relicName + " to the runes. They flare — and the light runs out of them like water.", seal.glow);
            if (stage != null) Cinematics.SealBreakCutscene.Play(index, true);   // a short scene: the chain snaps off the pillar
        }
    }

    /// <summary>A stairway out of the far end of the hall, down into one of the three branches.</summary>
    public class BranchStairs : MonoBehaviour, IInteractable
    {
        public int branch;
        float next;
        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        static readonly string[] Lines =
        {
            "Grave-cold air comes up these stairs, and the smell of old bone. Something down there is awake.",
            "Not a sound comes up these stairs. Not a creak, not a drip. The silence is the worst part. Nothing down there can be fought — only slipped past.",
            "Candle-smoke and incense, of all things, drift up from below. And something like singing.",
        };

        public void Interact(Hero hero)
        {
            if (hero == null || Time.time < next) return;
            next = Time.time + 1.5f;
            hero.Movement.Stop();
            var dm = DungeonManager.Current;
            if (dm == null || dm.IsLoading) return;
            if (!AI.EnemyAI.CheckSafeToLeave(hero.transform.position)) return;
            if (!EzraEscort.Near(hero.transform.position)) { UIMessageEvent.Warn(EzraEscort.WaitLine); return; }
            UIMessageEvent.Show(ChainedHall.BranchNames[branch] + ". " + Lines[branch], new Color(0.78f, 0.82f, 0.88f));
            Audio.AudioDirector.Play(Audio.SfxKind.Stairs, 0.8f, 0.9f, transform.position);
            dm.GoToFloor(HoldFloors.BranchStart(branch));
        }
    }
}
