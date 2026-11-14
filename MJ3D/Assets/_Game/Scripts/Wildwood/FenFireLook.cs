using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// How the fen fire looks and sounds (<see cref="FenFire"/> adds it at runtime):
    /// <list type="bullet">
    /// <item>Flames on every burning cell: tall in the trees, low in the grass and reeds. Embers fly, and smoke billows
    /// and drifts north. A few flickering lights follow the hottest places.</item>
    /// <item>Behind the front, the ground goes to ash (one mesh of burnt cells). Bushes, grass and reeds burn away, with
    /// their cover. The trees go black: their charred models where the builder placed them, darkened otherwise. Burnt
    /// cells smoulder for a while.</item>
    /// <item>Sound (the user: "many things burning and crackling"): the roar from the nearest flames, growing with the
    /// fire; the six nearest burning places crackling on their own; wood snapping, trunks creaking, a tree crashing
    /// down when one burns through; the reeds' rush as they catch near him.</item>
    /// </list>
    /// </summary>
    public class FenFireLook : MonoBehaviour
    {
        const int CrackleVoices = 6, Lights = 4;
        /// <summary>The undergrowth that burns away.</summary>
        static readonly string[] Burns = { "FK_Bush", "FK_BushThick", "FK_TallGrass", "FK_Reeds", "FK_Cattails", "FK_Fern", "FK_Flowers", "FK_Mushrooms" };

        FenFire fire;
        ParticleSystem flames, smoke, embers;
        readonly List<int> burning = new List<int>();
        readonly Dictionary<int, float> burntAt = new Dictionary<int, float>();
        CellFire[] seen;
        readonly Dictionary<int, List<GameObject>> plants = new Dictionary<int, List<GameObject>>();
        readonly Dictionary<int, List<Transform>> trees = new Dictionary<int, List<Transform>>();
        readonly Dictionary<int, List<WildwoodCover>> covers = new Dictionary<int, List<WildwoodCover>>();
        GroundGrowth growth;
        WildGrowth wildGrowth;
        Mesh ash; MeshFilter ashFilter;
        AudioSource roar;
        readonly AudioSource[] crackle = new AudioSource[CrackleVoices];
        readonly Light[] glow = new Light[Lights];
        float nextScan, nextEvent, nextFall, nextAsh, nextLights;
        bool ashDirty;
        MaterialPropertyBlock charBlock;

        public void Bind(FenFire f)
        {
            fire = f;
            var g = f.Grid;
            seen = new CellFire[g.width * g.depth];
            flames = Particles("Fen Flames", VfxAssets.Flame, VfxBlend.Additive, 1.6f, 7000);
            smoke = Particles("Fen Smoke", VfxAssets.Smoke, VfxBlend.Alpha, 1f, 3000);
            embers = Particles("Fen Embers", VfxAssets.Spark, VfxBlend.Additive, 3f, 1500);
            var fsheet = flames.textureSheetAnimation; fsheet.enabled = true; fsheet.numTilesX = 4; fsheet.numTilesY = 4;
            var ssheet = smoke.textureSheetAnimation; ssheet.enabled = true; ssheet.numTilesX = 4; ssheet.numTilesY = 4;
            var col = smoke.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(new Color(0.35f, 0.3f, 0.26f), 0f), new GradientColorKey(new Color(0.18f, 0.17f, 0.16f), 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.15f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var fcol = flames.colorOverLifetime; fcol.enabled = true;
            var fg = new Gradient();
            fg.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.62f, 0.22f), 0f), new GradientColorKey(new Color(1f, 0.32f, 0.06f), 0.55f), new GradientColorKey(new Color(0.45f, 0.08f, 0.03f), 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fcol.color = fg;
            // the ash: one mesh over the burnt cells, a hand's breadth over the ground
            var ag = new GameObject("Fen Ash");
            ag.transform.SetParent(transform, false); ag.transform.position = Vector3.zero; ag.transform.rotation = Quaternion.identity;
            ashFilter = ag.AddComponent<MeshFilter>();
            var mr = ag.AddComponent<MeshRenderer>();
            var m = new Material(ShaderLibrary.Lit) { name = "Fen Ash" };
            m.SetColor("_BaseColor", new Color(0.075f, 0.068f, 0.062f)); m.SetFloat("_Smoothness", 0.05f);
            mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ash = new Mesh { name = "Fen Ash", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            ashFilter.sharedMesh = ash;
            // what stands in the band, by cell
            var region = f.Region != null ? f.Region.transform : transform.parent;
            if (region != null)
            {
                var treesRoot = region.Find("Trees");
                if (treesRoot != null)
                    foreach (Transform t in treesRoot)
                    {
                        if (!t.name.StartsWith("FK_") || !f.CellOf(t.position, out int x, out int z)) continue;
                        int i = z * g.width + x;
                        if (t.Find("Trunk") != null) Add(trees, i, t);
                        else if (System.Array.IndexOf(Burns, t.name) >= 0) Add(plants, i, t.gameObject);   // (rocks and logs stay)
                    }
                growth = region.GetComponentInChildren<GroundGrowth>(true);   // the ground's grass and shrubs burn with it
                wildGrowth = region.GetComponentInChildren<WildGrowth>(true);
                foreach (var c in region.GetComponentsInChildren<WildwoodCover>(true))
                    if (f.CellOf(c.transform.position, out int x, out int z)) Add(covers, z * g.width + x, c);
            }
            for (int k = 0; k < CrackleVoices; k++) crackle[k] = Voice("Fire Crackle " + k, SfxKind.FireCrackle);
            roar = Voice("Fire Roar", SfxKind.FireRoar);
            for (int k = 0; k < Lights; k++)
            {
                var l = new GameObject("Fire Glow " + k).AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.type = LightType.Point; l.range = 20f; l.color = new Color(1f, 0.55f, 0.22f); l.shadows = LightShadows.None; l.intensity = 0f;
                glow[k] = l;
            }
            charBlock = new MaterialPropertyBlock();
        }

        static void Add<T>(Dictionary<int, List<T>> map, int i, T v) { if (!map.TryGetValue(i, out var l)) map[i] = l = new List<T>(); l.Add(v); }

        ParticleSystem Particles(string name, string tex, VfxBlend blend, float intensity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max;
            main.startLifetime = 1f; main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(tex, blend, intensity);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        AudioSource Voice(string name, SfxKind kind)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = RecordedClips.Sfx(kind) ?? SynthClips.Sfx(kind);
            s.loop = true; s.playOnAwake = false; s.dopplerLevel = 0f;
            s.spatialBlend = 0.45f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1f; s.maxDistance = 500f;   // loudness is ours; the blend pans
            s.pitch = Random.Range(0.9f, 1.08f);
            return s;
        }

        /// <summary>A loaded game where the fen burned already: everything burnt at once, no flames.</summary>
        public void ShowBurnt()
        {
            var g = fire.Grid;
            for (int z = 0; z < g.depth; z++)
                for (int x = 0; x < g.width; x++)
                {
                    int i = z * g.width + x;
                    seen[i] = g.StateAt(x, z);
                    if (seen[i] == CellFire.Burnt) { Strip(i); Char(i); }
                }
            CharCamp();
            ashDirty = true; RebuildAsh();
        }

        void Update()
        {
            if (fire == null || fire.Grid == null) return;
            var g = fire.Grid;
            var hero = Hero.Current;
            Vector3 hp = hero != null ? hero.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            float vol = GameSettings.MasterVolume * GameSettings.EffectsVolume;
            if (Time.time >= nextScan) { nextScan = Time.time + FireGrid.Step; Scan(g, hp); Sound(g, hp, vol); }
            if (shown.Count > 0) Emit(g);
            if ((g.BurntCount == 0 || g.Active) && !WildwoodStory.Has(FenFire.BurnedFlag)) CampFire();   // their own fire burns on in the ring
            Smoulder(g);
            if (Time.time >= nextAsh && ashDirty) { nextAsh = Time.time + 0.75f; RebuildAsh(); }
            if (Time.time >= nextLights) { nextLights = Time.time + 0.6f; PlaceLights(g, hp); }
            for (int k = 0; k < Lights; k++) if (glow[k].enabled) glow[k].intensity = 3.2f * (0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 5f, k * 3.1f));
        }

        /// <summary>Which cells burn now; what changed since the last look (plants burn away, trees go black, the reeds rush).</summary>
        void Scan(FireGrid g, Vector3 hp)
        {
            burning.Clear(); shown.Clear();
            for (int z = 0; z < g.depth; z++)
                for (int x = 0; x < g.width; x++)
                {
                    int i = z * g.width + x;
                    var s = g.StateAt(x, z);
                    if (s == CellFire.Burning) burning.Add(i);
                    // (the band is 600 m wide now: the flames are drawn where he can see them)
                    if (s == CellFire.Burning && (fire.CellWorld(x, z) - hp).sqrMagnitude < DrawWithin * DrawWithin) shown.Add(i);
                    if (s == seen[i]) continue;
                    var was = seen[i]; seen[i] = s;
                    if (s == CellFire.Burning)
                    {
                        Strip(i);   // the undergrowth goes up at once
                        if (g.FuelAt(x, z) == Fuel.Reeds && (fire.CellWorld(x, z) - hp).sqrMagnitude < 25f * 25f && Random.value < 0.15f)
                            AudioDirector.Play(SfxKind.Gather, 0.5f, Random.Range(1.3f, 1.6f), fire.CellWorld(x, z));   // the reeds' dry rush as they catch
                    }
                    else if (s == CellFire.Burnt)
                    {
                        burntAt[i] = Time.time; ashDirty = true; Char(i);
                        if (!campCharred && g.BurntCount > 20) CharCamp();
                        if (g.FuelAt(x, z) == Fuel.Tree && Time.time >= nextFall && (fire.CellWorld(x, z) - hp).sqrMagnitude < 55f * 55f && trees.ContainsKey(i) && Random.value < 0.35f)
                        {
                            nextFall = Time.time + 5f;
                            AudioDirector.Play(SfxKind.TreeFall, 0.9f, Random.Range(0.85f, 1f), fire.CellWorld(x, z));   // burnt through, a tree comes down
                        }
                    }
                }
        }

        bool campCharred;
        static readonly string[] CampThings = { "FK_Tent", "FK_LogPile", "FK_Stump", "FK_CampRing" };

        /// <summary>The party's camp, where it began, is burnt black and stays so (the user, 2026-11-14: "the camp they set
        /// alight has to be there on the map, and afterwards simply be burnt"): its tent, its logs, its stumps, its ring.</summary>
        void CharCamp()
        {
            campCharred = true;
            var region = fire.Region != null ? fire.Region.transform : transform.parent;
            if (region == null) return;
            Vector3 c = fire.CampWorld;
            charBlock.SetColor("_BaseColor", new Color(0.07f, 0.06f, 0.055f));
            foreach (Transform t in region)
            {
                if ((t.position - c).sqrMagnitude > 9f * 9f) continue;
                bool camp = false; foreach (string n in CampThings) if (t.name.StartsWith(n)) camp = true;
                if (!camp) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(charBlock);
            }
        }

        void Strip(int i)
        {
            if (plants.TryGetValue(i, out var ps)) foreach (var p in ps) if (p != null) p.SetActive(false);
            if (covers.TryGetValue(i, out var cs)) foreach (var c in cs) if (c != null) c.gameObject.SetActive(false);
            if (growth != null) { var g = fire.Grid; growth.Burn(fire.CellWorld(i % g.width, i / g.width), fire.cell * 0.5f); }
            if (wildGrowth != null) { var g = fire.Grid; wildGrowth.Burn(fire.CellWorld(i % g.width, i / g.width), fire.cell * 0.5f); }
        }

        /// <summary>A tree burnt out: its charred model (a "Charred" child the builder placed) or, without one, blackened.</summary>
        void Char(int i)
        {
            if (!trees.TryGetValue(i, out var ts)) return;
            foreach (var t in ts)
            {
                if (t == null) continue;
                var charred = t.Find("Charred");
                if (charred != null)
                {
                    charred.gameObject.SetActive(true);
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(charred)) r.enabled = false;
                    continue;
                }
                charBlock.SetColor("_BaseColor", new Color(0.07f, 0.06f, 0.055f));
                foreach (var r in t.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(charBlock);
            }
        }

        /// <summary>Flames, smoke and embers are drawn for the burning cells within this of the hero (m).</summary>
        public const float DrawWithin = 90f;
        readonly List<int> shown = new List<int>();

        void Emit(FireGrid g)
        {
            var burning = shown;
            float dt = Time.deltaTime;
            int n = Mathf.Min(520, Mathf.CeilToInt(burning.Count * 15f * dt));
            var ep = new ParticleSystem.EmitParams();
            for (int k = 0; k < n; k++)
            {
                int i = burning[Random.Range(0, burning.Count)];
                int x = i % g.width, z = i / g.width;
                bool tree = g.FuelAt(x, z) == Fuel.Tree, peat = g.FuelAt(x, z) == Fuel.Peat;
                float left = g.BurnLeft(x, z) / FireGrid.BurnTime(g.FuelAt(x, z));
                Vector3 p = fire.CellWorld(x, z) + new Vector3(Random.Range(-1f, 1f) * g.cell * 0.5f, 0f, Random.Range(-1f, 1f) * g.cell * 0.5f);
                p.y += tree ? Random.Range(0.3f, 6.5f) : peat ? Random.Range(0f, 2.2f) : Random.Range(0f, 0.6f);
                ep.position = p;
                ep.velocity = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(1.2f, 2.6f), Random.Range(0.2f, 0.8f));
                ep.startSize = (tree ? Random.Range(2.2f, 4.2f) : peat ? Random.Range(1.6f, 3.2f) : Random.Range(1.0f, 2.2f)) * Mathf.Lerp(0.6f, 1.15f, left);
                ep.startLifetime = Random.Range(0.6f, 1.1f);
                ep.rotation = Random.Range(0f, 360f);
                ep.startColor = Color.white;
                flames.Emit(ep, 1);
            }
            int s = Mathf.Min(60, Mathf.CeilToInt(burning.Count * 0.9f * dt));
            for (int k = 0; k < s; k++)
            {
                int i = burning[Random.Range(0, burning.Count)];
                Vector3 p = fire.CellWorld(i % g.width, i / g.width) + Vector3.up * Random.Range(1f, 4f);
                ep.position = p;
                // up, and a little north on the wind: it thins out within some 15 m of its flame (it drifted 25 m and more)
                ep.velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.4f, 2.4f), Random.Range(0.5f, 1.3f));
                ep.startSize = Random.Range(3.5f, 6.5f);
                ep.startLifetime = Random.Range(5f, 8f);
                ep.rotation = Random.Range(0f, 360f);
                ep.startColor = Color.white;
                smoke.Emit(ep, 1);
            }
            int e = Mathf.Min(40, Mathf.CeilToInt(burning.Count * 0.6f * dt));
            for (int k = 0; k < e; k++)
            {
                int i = burning[Random.Range(0, burning.Count)];
                ep.position = fire.CellWorld(i % g.width, i / g.width) + Vector3.up * Random.Range(0.5f, 4f);
                ep.velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(2f, 5f), Random.Range(0f, 2f));
                ep.startSize = Random.Range(0.08f, 0.18f);
                ep.startLifetime = Random.Range(1f, 2.5f);
                ep.startColor = new Color(1f, 0.6f, 0.2f);
                embers.Emit(ep, 1);
            }
        }

        Light campLight; AudioSource campCrackle;

        /// <summary>Before the torch falls: the party's own fire in the ring at their camp, by night.</summary>
        void CampFire()
        {
            var s = World.GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool night = Stealth.Daylight(hour) < 0.6f;
            if (campLight == null)
            {
                campLight = new GameObject("Camp Fire Light").AddComponent<Light>();
                campLight.transform.SetParent(transform, false);
                campLight.transform.position = fire.CampWorld + Vector3.up * 1.2f;
                campLight.type = LightType.Point; campLight.range = 9f; campLight.color = new Color(1f, 0.58f, 0.25f); campLight.shadows = LightShadows.None;
                FireSound.Add(campLight.gameObject, FireSound.Size.Hearth);
            }
            campLight.enabled = night;
            campLight.GetComponent<FireSound>().enabled = night;
            if (!night) return;
            campLight.intensity = 2.4f * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, 1.7f));
            if (Random.value > 0.5f) return;
            var ep = new ParticleSystem.EmitParams();
            ep.position = fire.CampWorld + new Vector3(Random.Range(-0.3f, 0.3f), 0.15f, Random.Range(-0.3f, 0.3f));
            ep.velocity = new Vector3(0f, Random.Range(0.8f, 1.4f), 0f);
            ep.startSize = Random.Range(0.5f, 0.9f); ep.startLifetime = Random.Range(0.5f, 0.8f); ep.rotation = Random.Range(0f, 360f); ep.startColor = Color.white;
            flames.Emit(ep, 1);
        }

        /// <summary>Burnt cells glow and smoke a little for half a minute.</summary>
        void Smoulder(FireGrid g)
        {
            if (burntAt.Count == 0 || Random.value > 0.5f) return;
            var ep = new ParticleSystem.EmitParams();
            int tries = 3;
            foreach (var kv in burntAt)
            {
                if (tries-- <= 0) break;
                if (Time.time - kv.Value > 30f || Random.value > 0.2f) continue;
                Vector3 p = fire.CellWorld(kv.Key % g.width, kv.Key / g.width) + new Vector3(Random.Range(-1f, 1f), 0.2f, Random.Range(-1f, 1f));
                ep.position = p; ep.velocity = new Vector3(0f, Random.Range(0.6f, 1.2f), 0.3f);
                ep.startSize = Random.Range(1.5f, 3f); ep.startLifetime = Random.Range(3f, 5f); ep.startColor = new Color(1f, 1f, 1f, 0.6f);
                smoke.Emit(ep, 1);
            }
            if (burntAt.Count > 800)
            {
                var old = new List<int>();
                foreach (var kv in burntAt) if (Time.time - kv.Value > 30f) old.Add(kv.Key);
                foreach (int k in old) burntAt.Remove(k);
            }
        }

        void RebuildAsh()
        {
            ashDirty = false;
            var g = fire.Grid;
            var v = new List<Vector3>(); var t = new List<int>(); var n = new List<Vector3>();
            float h = g.cell * 0.5f + 0.15f;
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] != CellFire.Burnt || g.FuelAt(i % g.width, i / g.width) == Fuel.None) continue;
                Vector3 c = fire.CellWorld(i % g.width, i / g.width) + Vector3.up * 0.04f;
                int b = v.Count;
                v.Add(c + new Vector3(-h, 0f, -h)); v.Add(c + new Vector3(-h, 0f, h)); v.Add(c + new Vector3(h, 0f, h)); v.Add(c + new Vector3(h, 0f, -h));
                for (int k = 0; k < 4; k++) n.Add(Vector3.up);
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            ash.Clear();
            ash.SetVertices(v); ash.SetNormals(n); ash.SetTriangles(t, 0);
            ash.RecalculateBounds();
        }

        void PlaceLights(FireGrid g, Vector3 hp)
        {
            for (int k = 0; k < Lights; k++)
            {
                if (burning.Count == 0) { glow[k].enabled = false; continue; }
                // the burning places nearest him, spread out a little
                int best = -1; float bd = float.MaxValue;
                for (int tries = 0; tries < 24; tries++)
                {
                    int i = burning[Random.Range(0, burning.Count)];
                    float d = (fire.CellWorld(i % g.width, i / g.width) - hp).sqrMagnitude * (1f + k * 0.6f);
                    if (d < bd) { bd = d; best = i; }
                }
                glow[k].enabled = true;
                glow[k].transform.position = fire.CellWorld(best % g.width, best / g.width) + Vector3.up * 3f;
            }
        }

        readonly List<int> near = new List<int>();

        void Sound(FireGrid g, Vector3 hp, float vol)
        {
            if (burning.Count == 0)
            {
                if (roar.isPlaying) roar.Stop();
                foreach (var c in crackle) if (c.isPlaying) c.Stop();
                return;
            }
            // the nearest burning places
            near.Clear(); near.AddRange(burning);
            if (near.Count > 300) near.RemoveRange(300, near.Count - 300);
            near.Sort((a, b) => (fire.CellWorld(a % g.width, a / g.width) - hp).sqrMagnitude.CompareTo((fire.CellWorld(b % g.width, b / g.width) - hp).sqrMagnitude));
            Vector3 nearest = fire.CellWorld(near[0] % g.width, near[0] / g.width);
            float dn = Vector3.Distance(new Vector3(hp.x, 0f, hp.z), new Vector3(nearest.x, 0f, nearest.z));
            // the roar: from the nearest flames, louder the bigger the fire
            float size = Mathf.Clamp01(burning.Count / 60f);
            roar.transform.position = nearest + Vector3.up * 2f;
            roar.volume = vol * 0.95f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 110f, dn))) * Mathf.Lerp(0.35f, 1f, size);
            if (!roar.isPlaying) { roar.time = Random.Range(0f, roar.clip.length * 0.9f); roar.Play(); }
            // each of the nearest burning places crackles on its own
            for (int k = 0; k < CrackleVoices; k++)
            {
                var c = crackle[k];
                int idx = k * 3 < near.Count ? near[k * 3] : -1;   // every third, so they're not all in one spot
                if (idx < 0) { if (c.isPlaying) c.Stop(); continue; }
                Vector3 p = fire.CellWorld(idx % g.width, idx / g.width);
                float d = Vector3.Distance(hp, p);
                float v = vol * 0.7f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 30f, d)));
                c.transform.position = p + Vector3.up * (g.FuelAt(idx % g.width, idx / g.width) == Fuel.Tree ? 3f : 0.5f);
                c.volume = v;
                if (v > 0.001f && !c.isPlaying) { c.time = Random.Range(0f, c.clip.length * 0.9f); c.Play(); }
                else if (v <= 0.001f && c.isPlaying) c.Stop();
            }
            // single sounds in the burning: wood snapping, a trunk creaking
            if (Time.time >= nextEvent)
            {
                nextEvent = Time.time + Random.Range(0.5f, 1.4f);
                int i = near[Random.Range(0, Mathf.Min(near.Count, 40))];
                Vector3 p = fire.CellWorld(i % g.width, i / g.width);
                if ((p - hp).sqrMagnitude < 50f * 50f)
                {
                    bool tree = g.FuelAt(i % g.width, i / g.width) == Fuel.Tree;
                    if (tree && Random.value < 0.3f) AudioDirector.Play(SfxKind.TreeCreak, 0.55f, Random.Range(0.85f, 1.05f), p + Vector3.up * 3f);
                    else AudioDirector.Play(SfxKind.WoodSnap, Random.Range(0.35f, 0.65f), Random.Range(0.9f, 1.2f), p + Vector3.up);
                }
            }
        }

        void OnDisable()
        {
            if (roar != null) roar.Stop();
            foreach (var c in crackle) if (c != null) c.Stop();
        }
    }
}
