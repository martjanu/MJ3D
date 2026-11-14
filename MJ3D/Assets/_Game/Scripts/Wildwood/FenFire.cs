using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The fen fire (design, "The fen fire"; the user's idea, 2026-10-29). A night hunting party camps on the way through
    /// the fen. The first time the hero comes near after dark, one of them drops a torch in the reeds (its scene,
    /// <see cref="Cinematics.FenFireScene"/>), and the fen burns.
    /// <list type="bullet">
    /// <item>The spread is a <see cref="FireGrid"/> over the band (local <see cref="bandMin"/> to <see cref="bandMax"/>):
    /// reeds and grass go fast, the trees slower, the pools never. The wind blows north.</item>
    /// <item>Flames hurt (about 22 % of his health a second: running through the front costs half of it, walking kills). Thick smoke chokes slowly and hides him from the hunters'
    /// eyes. Knee-deep water is safe.</item>
    /// <item>Everyone flees it: the hunters and the animals run from the flames and attack nobody. Seen, he still raises
    /// the stars, but at half the rate. No search parties come while it burns. Anyone caught in it dies, and those
    /// deaths cost him nothing.</item>
    /// <item>It burns itself out. Then <see cref="BurnedFlag"/> is set, and the burnt ground stays for good (a load runs
    /// the same seeded fire to its end again). Dying before that, it starts over the next night.</item>
    /// </list>
    /// The look and the sound are <see cref="FenFireLook"/>.
    /// </summary>
    public class FenFire : MonoBehaviour
    {
        public const string BurnedFlag = "ch7_fen_burned";
        public const float TriggerRange = 40f, FlameDamageShare = 0.22f, SmokeChokeShare = 0.01f;
        /// <summary>How far from a flame its smoke reaches (m).</summary>
        public const float SmokeReach = 20f;

        /// <summary>The burning band, in the region's local space (x, z).</summary>
        public Vector2 bandMin = new Vector2(-60f, -36f), bandMax = new Vector2(60f, 40f);
        public float cell = 2f;
        public int seed = 7303;
        /// <summary>The night party's fire, where the torch falls (local).</summary>
        public Vector3 camp = new Vector3(0f, 0f, -30f);

        public static FenFire Current { get; private set; }
        /// <summary>It's burning right now (a fire this scene started, not yet out).</summary>
        public static bool Burning => Current != null && Current.grid != null && Current.grid.Active && Current.started;

        public FireGrid Grid => grid;
        public WildwoodRegion Region { get; private set; }
        public Vector3 CampWorld => OnGround(transform.parent != null ? transform.parent.TransformPoint(camp) : camp);

        /// <summary>The spot on the region's ground (its hills since 2026-11-10; the old flat floor has none).</summary>
        Vector3 OnGround(Vector3 world)
        {
            if (Region == null) Region = GetComponentInParent<WildwoodRegion>();
            if (Region != null && Region.terrain != null) world.y = WildwoodGround.Y(Region, world);
            return world;
        }
        /// <summary>0..1 how thick the smoke is where the hero stands.</summary>
        public float SmokeAtHero { get; private set; }
        /// <summary>The hero is standing in flames.</summary>
        public bool HeroInFlames { get; private set; }

        FireGrid grid;
        FenFireLook look;
        bool started, done, triggered;
        float acc, nextHurt, choke;
        readonly List<WildwoodWater> waters = new List<WildwoodWater>();

        void OnEnable() { Current = this; }
        void OnDisable()
        {
            if (Current == this) Current = null;
            // he left the fen alive while it still burned (on north, no going back): he lived through it all the same
            var hero = Hero.Current;
            if (started && !done && hero != null && hero.IsAlive && !Cinematics.CutsceneGallery.Testing) { done = true; WildwoodStory.Mark(BurnedFlag); }
        }

        void Start()
        {
            Region = GetComponentInParent<WildwoodRegion>();
            grid = Build();
            look = gameObject.AddComponent<FenFireLook>();
            look.Bind(this);
            if (WildwoodStory.Has(BurnedFlag))
            {
                // burnt in this game already: the same fire, run to its end, laid out at once
                Ignite();
                while ((grid.Active || !AllLit) && grid.Time < 1500f) { LightSpots(); grid.Tick(); }
                started = false; done = true;
                look.ShowBurnt();
            }
        }

        /// <summary>The grid over the band, each cell's fuel from what stands there: the pools are nothing, the trees burn
        /// slowly, reeds and bushes fast, the rest is fen grass.</summary>
        FireGrid Build()
        {
            int w = Mathf.CeilToInt((bandMax.x - bandMin.x) / cell), d = Mathf.CeilToInt((bandMax.y - bandMin.y) / cell);
            var g = new FireGrid(w, d, cell, seed);
            var region = Region != null ? Region.transform : transform.parent;
            waters.Clear();
            if (region != null) waters.AddRange(region.GetComponentsInChildren<WildwoodWater>(true));
            if (region != null)
            {
                foreach (var c in region.GetComponentsInChildren<WildwoodCover>(true))
                    Paint(g, region.InverseTransformPoint(c.transform.position), c.radius + 0.5f, Fuel.Reeds);
                foreach (Transform t in region.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Trunk" && t.parent != null && t.parent.name.StartsWith("FK_")) Paint(g, region.InverseTransformPoint(t.position), 2.2f, Fuel.Tree);
            }
            // the fire runs in fans of fingers right across the band (FireGrid.Fingers): dry peat along them, wet ground
            // between that never catches
            int sx = Mathf.Clamp(Mathf.FloorToInt((camp.x - bandMin.x) / cell), 0, w - 1), sz = Mathf.Clamp(Mathf.FloorToInt((camp.z + 3.5f - bandMin.y) / cell), 0, d - 1);
            var fingers = FireGrid.Fingers(w, d, seed, sx, sz, out spots);
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    if (!fingers[z * w + x]) g.SetFuel(x, z, Fuel.None);
                    else if (g.FuelAt(x, z) == Fuel.Grass) g.SetFuel(x, z, Fuel.Peat);   // (reeds and trees on a finger burn as they are)
                }
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    Vector3 p = CellWorld(x, z);
                    foreach (var wa in waters) if (wa.Contains(p)) { g.SetFuel(x, z, Fuel.None); break; }
                }
            return g;
        }

        void Paint(FireGrid g, Vector3 local, float radius, Fuel f)
        {
            int x0 = Mathf.FloorToInt((local.x - radius - bandMin.x) / cell), x1 = Mathf.FloorToInt((local.x + radius - bandMin.x) / cell);
            int z0 = Mathf.FloorToInt((local.z - radius - bandMin.y) / cell), z1 = Mathf.FloorToInt((local.z + radius - bandMin.y) / cell);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (g.Inside(x, z)) g.SetFuel(x, z, f);
        }

        /// <summary>A cell's middle, in the world (on the ground).</summary>
        public Vector3 CellWorld(int x, int z)
        {
            var local = new Vector3(bandMin.x + (x + 0.5f) * cell, 0f, bandMin.y + (z + 0.5f) * cell);
            return OnGround(transform.parent != null ? transform.parent.TransformPoint(local) : local);
        }

        public bool CellOf(Vector3 world, out int x, out int z)
        {
            Vector3 l = transform.parent != null ? transform.parent.InverseTransformPoint(world) : world;
            x = Mathf.FloorToInt((l.x - bandMin.x) / cell); z = Mathf.FloorToInt((l.z - bandMin.y) / cell);
            return grid != null && grid.Inside(x, z);
        }

        /// <summary>Where the torch lands: the dry reeds just north of the party's fire (the wind carries it from there).</summary>
        public Vector3 IgnitePoint => CampWorld + Vector3.forward * 3.5f;

        /// <summary>The torch falls (the scene calls it at that moment; the gallery too).</summary>
        public void Ignite()
        {
            if (grid == null || started || done) return;
            nextSpot = 0;
            LightSpots();
            started = true;
        }

        /// <summary>The fans' roots, the torch's own first; the next one catches every <see cref="SpotEvery"/> seconds of
        /// the fire's own time (sparks on the wind, along the band to both sides).</summary>
        int[] spots = new int[0];
        int nextSpot;
        public const float SpotEvery = 4f;

        void LightSpots()
        {
            while (nextSpot < spots.Length && grid.Time >= nextSpot * SpotEvery)
            {
                int i = spots[nextSpot++], x = i % grid.width, z = i / grid.width;
                if (grid.FuelAt(x, z) == Fuel.None) grid.SetFuel(x, z, Fuel.Peat);
                grid.Ignite(x, z);
            }
        }
        bool AllLit => nextSpot >= spots.Length;

        void Update()
        {
            if (grid == null || done) return;
            var hero = Hero.Current;
            if (!started)
            {
                if (triggered || hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing) return;
                var s = GameSession.Current;
                float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
                bool night = Stealth.Daylight(hour) < 0.6f;
                Vector3 d = hero.transform.position - CampWorld; d.y = 0f;
                if (night && d.sqrMagnitude < TriggerRange * TriggerRange)
                {
                    triggered = true;
                    Cinematics.FenFireScene.Play();
                }
                return;
            }
            acc += Time.deltaTime;
            while (acc >= FireGrid.Step) { acc -= FireGrid.Step; LightSpots(); grid.Tick(); }
            if (Time.time >= nextHurt) { nextHurt = Time.time + 0.25f; Hurt(hero); }
            if (!grid.Active && AllLit) BurnedOut();
        }

        /// <summary>Four times a second: the flames and the smoke on the hero; the flames on anyone else caught in them.</summary>
        void Hurt(Hero hero)
        {
            HeroInFlames = false;
            SmokeAtHero = 0f;
            if (hero != null && hero.IsAlive)
            {
                Vector3 hp = hero.transform.position;
                SmokeAtHero = Smoke(hp);
                bool wet = WildwoodWater.HeroIn;
                HeroInFlames = !wet && CellOf(hp, out int x, out int z) && grid.StateAt(x, z) == CellFire.Burning;
                if (HeroInFlames && !Cinematics.Cutscene.Active)
                    hero.Damageable.ApplyDamage(Combat.DamageInfo.Simple(hero.Damageable.Health.Max * FlameDamageShare * 0.25f, Combat.DamageType.Fire, gameObject));
                // thick smoke for a while: coughing, a little health and breath each second
                choke = SmokeAtHero > 0.6f && !wet ? choke + 0.25f : Mathf.Max(0f, choke - 0.5f);
                if (choke > 4f && !Cinematics.Cutscene.Active)
                {
                    hero.Damageable.ApplyDamage(Combat.DamageInfo.Simple(hero.Damageable.Health.Max * SmokeChokeShare * 0.25f, Combat.DamageType.Physical, gameObject));
                    hero.Stamina.Drain(2f);
                    if (Random.value < 0.08f) Audio.AudioDirector.Play(Audio.SfxKind.Cough, 0.6f, Random.Range(0.95f, 1.1f), hp);
                }
            }
            // the hunters and the animals caught in it
            foreach (var e in new List<EnemyAI>(EnemyAI.All))
            {
                if (e == null || e.IsDead || !CellOf(e.transform.position, out int ex, out int ez) || grid.StateAt(ex, ez) != CellFire.Burning) continue;
                float hurt = e.Damageable.Health.Max * 0.15f * 0.25f;
                if (e.Damageable.Health.Current <= hurt + 0.5f)
                {
                    var senses = e.GetComponent<HunterSenses>();
                    if (senses != null) senses.BurnedToDeath(); else e.Damageable.Kill();   // the fire's, not his: no stars, no innocents
                }
                else e.Damageable.ApplyDamage(Combat.DamageInfo.Simple(hurt, Combat.DamageType.Fire, gameObject));
            }
        }

        /// <summary>0..1 the smoke at a point: from the burning cells round about, thicker downwind (north) of them.</summary>
        public float Smoke(Vector3 world)
        {
            if (grid == null || !grid.Active) return 0f;
            // smoke keeps to the flames (the user, 2026-11-13: "at most 20 m from the nearest fire: further off the smoke
            // must not simply choke me"): only burning cells within SmokeReach of him count, wherever he stands (outside
            // the band too: it used to be carried 30 m on past the band's edge)
            float fade = 1f;
            Vector3 l = transform.parent != null ? transform.parent.InverseTransformPoint(world) : world;
            int cx = Mathf.FloorToInt((l.x - bandMin.x) / cell), cz = Mathf.FloorToInt((l.z - bandMin.y) / cell);
            float sum = 0f;
            for (int dz = -4; dz <= 8; dz++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int x = cx + dx, z = cz - dz;   // cells south of him (upwind) send their smoke his way
                    if (!grid.Inside(x, z) || grid.StateAt(x, z) != CellFire.Burning) continue;
                    if ((dx * dx + dz * dz) * cell * cell > SmokeReach * SmokeReach) continue;
                    float k = 1f / (1f + 0.15f * (dx * dx + dz * dz));
                    sum += dz >= 0 ? k : k * 0.4f;
                }
            return Mathf.Clamp01(sum / 6f) * fade;
        }

        /// <summary>Is a hunter or an animal at <paramref name="world"/> close enough to the flames to run? Where's the nearest flame.</summary>
        public bool Threatens(Vector3 world, float within, out Vector3 flame)
        {
            flame = world;
            if (!Burning) return false;
            if (!CellOf(world, out int cx, out int cz))
            {
                Vector3 l = transform.parent != null ? transform.parent.InverseTransformPoint(world) : world;
                cx = Mathf.FloorToInt((l.x - bandMin.x) / cell); cz = Mathf.FloorToInt((l.z - bandMin.y) / cell);
            }
            int r = Mathf.CeilToInt(within / cell);
            float best = float.MaxValue;
            for (int z = cz - r; z <= cz + r; z += 2)
                for (int x = cx - r; x <= cx + r; x += 2)
                {
                    if (!grid.Inside(x, z) || grid.StateAt(x, z) != CellFire.Burning) continue;
                    float d = (x - cx) * (x - cx) + (z - cz) * (z - cz);
                    if (d < best) { best = d; flame = CellWorld(x, z); }
                }
            return best <= r * r;
        }

        void BurnedOut()
        {
            done = true; started = false;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            WildwoodStory.Mark(BurnedFlag);
            UIMessageEvent.Show("The fire has burned itself out against the water. Smoke hangs over the black reeds.", new Color(0.9f, 0.8f, 0.7f));
            var wm = WildwoodManager.Current;
            if (wm != null) wm.Persist();
        }
    }
}
