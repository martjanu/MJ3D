using System.Collections;
using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// Chapter IV: adrift on the ghost galleon. She lies still at the origin and the sea slides past her (nobody at the
    /// wheel, and still she sails). Fog all round and on her deck too: past her rails there is nothing to see. The days
    /// are a long grey dusk, the nights pitch black. Her deck is safe: the survivor of the Kittiwake set up a tent, a mana
    /// roaster and a water filter on it (the first time: <see cref="Cinematics.GhostIntroCutscene"/>), and he fishes off
    /// the starboard rail all day — once a day he hands over whatever he caught. In the empty deckhouse a black stair
    /// goes down into the hull, fog pouring up out of it (not yet).
    /// </summary>
    public class GhostShipManager : MonoBehaviour
    {
        public const string ArrivedFlag = "ch4_arrived";
        public const string CampFlag = "ch4_camp";
        public const string FishDayKey = "ch4_fish_day";
        public const string BuddyPrefix = "ch3_buddy_id:";
        /// <summary>Mana the roaster takes for each piece of raw food.</summary>
        public const int ManaPerCook = 5;
        public const float Speed = 3.2f;

        public GameObject ghostModel;
        [Tooltip("Chapter IV's survivor, one per sailor who might have come across (npc_c4_*, matched by name to npc_voy_*).")]
        public NpcDefinition[] buddies = new NpcDefinition[0];

        public static GhostShipManager Current { get; private set; }
        public ShipRig Ship { get; private set; }
        public NpcBrain Buddy { get; private set; }
        /// <summary>His food, energy, catch, collapse and death.</summary>
        public BuddyLife Life { get; private set; }
        public NpcDefinition BuddyDef { get; private set; }
        public GameObject Tent { get; private set; }
        public GameObject Roaster { get; private set; }
        public GameObject Filter { get; private set; }

        // where things are on her main deck (the model's own axes: bow at +z, port at -x; the deck runs z -14..27)
        public static readonly Vector2 ArrivalSpot = new Vector2(1.0f, -3.0f);
        public static readonly Vector2 TentSpot = new Vector2(-3.6f, -8.6f);
        public static readonly Vector2 RoasterSpot = new Vector2(-1.0f, -6.4f);
        public static readonly Vector2 FilterSpot = new Vector2(-5.4f, -5.9f);
        public static readonly Vector2 FishSpot = new Vector2(6.2f, 2.6f);
        public static readonly Vector2 HeroRail = new Vector2(-6.1f, -1.0f);
        public static readonly Vector2 CabinCentre = new Vector2(4.3f, 15.4f);
        public static readonly Vector2 CabinSize = new Vector2(4.2f, 6.0f);

        static GameSession S => GameSession.Current;
        readonly List<Light> shipLamps = new List<Light>();
        ParticleSystem wakeL, wakeR, sternWake;
        int announcedDay = -1;
        bool ready;

        void Awake()
        {
            Current = this;
            Survival.HeroDesertNeeds.ThirstOnly = true;
            Survival.HeroSanity.EnterZone();
            WaterFishing.AtSea = true;
            Life = gameObject.AddComponent<BuddyLife>();
            Dialogue.DialogueActions.Register("c4_rod", LendRod);
            Dialogue.DialogueActions.Register("c4_whistle", GiveWhistle);
            Dialogue.DialogueActions.Register("c4_bomb", HolyBomb.Craft);
            Dialogue.DialogueActions.Register("c4_ezra_eat", EzraLife.Eat);
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            Survival.HeroSanity.LeaveZone();
            Survival.HeroDesertNeeds.ThirstOnly = false;
            Survival.HeroDesertNeeds.Sheltered = false;
            WaterFishing.AtSea = false;
            DayNightLighting.StormFog = 0f;
            DayNightLighting.StormViewDistance = 20f;
            if (Hero.Current != null) Hero.Current.RegenMultiplier = 1f;
            foreach (var kv in heroLights) if (kv.Key != null) { kv.Key.range = kv.Value.x; kv.Key.intensity = kv.Value.y; }
            if (zzz != null) Destroy(zzz);
            Dialogue.DialogueActions.Unregister("c4_rod");
            Dialogue.DialogueActions.Unregister("c4_whistle");
            Dialogue.DialogueActions.Unregister("c4_bomb");
            Dialogue.DialogueActions.Unregister("c4_ezra_eat");
            FogCleared = false;   // set by "By Moonlight"; must not follow into the next visit
            DayNightLighting.FullMoon = 0f;
            DayNightLighting.ClearAir = 0f;
        }

        /// <summary>A point on her main deck (the model's own x and z) → world, standing on the deck.</summary>
        public Vector3 OnDeck(Vector2 local)
        {
            if (Ship == null) return new Vector3(local.x, 2f, local.y);
            Vector3 p = Ship.transform.TransformPoint(new Vector3(local.x, 0f, local.y));
            Vector3 top = p + Vector3.up * 12f;
            if (Physics.Raycast(top, Vector3.down, out var hit, 20f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) p = hit.point;
            else p.y = Ship.transform.position.y + 3.2f;
            if (NavMesh.SamplePosition(p, out var nh, 1.5f, NavMesh.AllAreas)) return nh.position;
            return p;
        }

        /// <summary>Which way is out to sea from a spot at her rail (world).</summary>
        public Vector3 Outboard(Vector2 local) => Ship != null ? Ship.transform.TransformDirection(new Vector3(Mathf.Sign(local.x), 0f, 0f)) : Vector3.right;

        public bool CampUp => S != null && S.Flags.Has(CampFlag);

        IEnumerator Start()
        {
            yield return null;
            if (TitleScene.Active) { TitleBackdrop(); yield break; }
            var seaGo = GameObject.Find("Sea");
            if (seaGo != null) { var sea = seaGo.GetComponent<SeaSurface>() ?? seaGo.AddComponent<SeaSurface>(); sea.Flow = new Vector2(0f, -Speed); }
            Ship = ShipRig.Spawn(ghostModel, transform, new Vector3(0f, SaltreachMap.SeaLevel, 0f), 0f, true, true, "The Galleon");
            if (Ship == null) { Debug.LogError("[Ghost] no galleon model"); yield break; }
            // her own green lamps stay dark: nights out here are black
            foreach (var l in Ship.GetComponentsInChildren<Light>(true)) { l.enabled = false; shipLamps.Add(l); }
            SheerRags();
            Physics.SyncTransforms();
            AddStairRamps();
            GhostProps.BuildCabin(this);
            GhostProps.BuildPoopStairs(this);
            BuildCamp();
            Ship.BuildNavMesh();
            ShowCamp(CampUp);
            BuildWake();
            new GameObject("Deck Fog").AddComponent<DeckFog>().transform.SetParent(transform, false);
            if (GetComponent<WaterFishing>() == null) gameObject.AddComponent<WaterFishing>();
            SpawnBuddy();
            if (FindFirstObjectByType<UI.BuddyTradeWindow>() == null)
            {
                var host = FindFirstObjectByType<UI.ShopWindow>(FindObjectsInactive.Include);
                (host != null ? host.gameObject : gameObject).AddComponent<UI.BuddyTradeWindow>();
            }
            if (FindFirstObjectByType<UI.DeckChestWindow>() == null)
            {
                var host = FindFirstObjectByType<UI.ShopWindow>(FindObjectsInactive.Include);
                (host != null ? host.gameObject : gameObject).AddComponent<UI.DeckChestWindow>();
            }
            if (FindFirstObjectByType<UI.BuddyCraftWindow>() == null)
            {
                var host = FindFirstObjectByType<UI.ShopWindow>(FindObjectsInactive.Include);
                (host != null ? host.gameObject : gameObject).AddComponent<UI.BuddyCraftWindow>();
            }

            var session = S;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : GameSession.ArriveChapter4;
            bool first = session != null && !session.Flags.Has(ArrivedFlag);
            if (id == GameSession.ArriveLoad && session != null && session.LoadPosition.sqrMagnitude > 0.01f)
                GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else if (id == GameSession.ArriveScrollDeck)
                GameSession.PlaceHero(OnDeck(TentSpot + new Vector2(1.6f, -1.2f)), 0f);   // the scroll's light sets you down by the tent
            else if (id == GameSession.ArriveFromHold && FindFirstObjectByType<FogStairs>() is FogStairs fs)
                GameSession.PlaceHero(fs.InteractPoint, fs.transform.eulerAngles.y + 180f);   // up out of the dark, at the top of the black stairs
            else
                GameSession.PlaceHero(OnDeck(first ? HeroRail : ArrivalSpot), 0f);
            if (session != null)
            {
                session.Flags.Set(ArrivedFlag, true);
                session.Arrived("The Galleon", "Somewhere in the fog");
                if (!string.IsNullOrEmpty(session.RewindReason)) { UIMessageEvent.Warn(session.RewindReason); session.RewindReason = null; }
            }
            announcedDay = session != null && session.Clock != null ? session.Clock.Day : -1;
            ready = true;
            StartCoroutine(ReturnHoldLanternsSoon(session));
            EndgameOnDeck(session);
            if (!CampUp) StartCoroutine(FirstMorning(session));
        }

        IEnumerator FirstMorning(GameSession session)
        {
            for (float t = 0f; t < 6f && session != null && session.IsTraveling; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSeconds(0.6f);
            if (!CampUp) Cinematics.GhostIntroCutscene.Play();
        }

        /// <summary>
        /// Her stairs: the model's walkable stair surfaces stop short of the decks they lead to (up to two metres
        /// below), so the NavMesh never reached the stern castle, the poop or the forecastle. An unseen ramp over each
        /// flight, from the deck at its foot to the edge of the deck above, carries you up (ship's own coordinates).
        /// </summary>
        void AddStairRamps()
        {
            var root = new GameObject("Stair Ramps").transform;
            root.SetParent(Ship.transform, false);
            void Ramp(Vector3 a, Vector3 b, float width)
            {
                Vector3 d = b - a;
                var go = new GameObject("Hidden_Ramp");
                go.layer = Layers.Ground;
                go.transform.SetParent(root, false);
                var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
                go.transform.localRotation = rot;
                go.transform.localPosition = (a + b) * 0.5f - (rot * Vector3.up) * 0.1f;
                var bc = go.AddComponent<BoxCollider>();
                bc.size = new Vector3(width, 0.2f, d.magnitude + 0.3f);
            }
            // each flight in two pieces: up the steps and over the castle's front wall, then onto its deck
            // (the castle decks bevel up from their front edge; their flat tops are a few metres in)
            foreach (float x in new[] { 5.4f, -5.4f })
            {
                // the stern castle (the flights rise aft, toward -z)
                Ramp(new Vector3(x, 2.0f, -10.0f), new Vector3(x, 4.35f, -15.2f), 1.25f);
                Ramp(new Vector3(x, 4.35f, -15.2f), new Vector3(x * 0.8f, 5.05f, -18.6f), 1.25f);
            }
            foreach (float x in new[] { 4.6f, -4.6f })
            {
                // the forecastle (rising forward, toward +z; she narrows toward the bow)
                Ramp(new Vector3(x, 2.0f, 21.6f), new Vector3(x, 3.75f, 26.6f), 1.25f);
                Ramp(new Vector3(x, 3.75f, 26.6f), new Vector3(x * 0.65f, 4.88f, 31.0f), 1.25f);
            }
            // from the stern castle up to the poop
            Ramp(new Vector3(0f, 5.15f, -23.2f), new Vector3(0f, 8.35f, -28.0f), 1.8f);
            Ramp(new Vector3(0f, 8.35f, -28.0f), new Vector3(0f, 8.48f, -31.2f), 1.8f);
        }

        /// <summary>The intro is over: the camp stands, he goes to his fishing, and the game saves.</summary>
        public void CampMade()
        {
            var s = S;
            if (s != null) s.Flags.Set(CampFlag, true);
            ShowCamp(true);
            if (Life != null) Life.Begin();
            PutBuddyAtRail();
            StartCoroutine(SaveSoon());
        }

        IEnumerator SaveSoon()
        {
            yield return new WaitForSeconds(1.2f);
            var s = S;
            if (s != null && s.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.7f, 0.8f, 0.9f));
            yield return new WaitForSeconds(1.5f);
            UIMessageEvent.Show("The tent, the roaster and the filter stand on the deck. Rest, cook, drink — and look around, if you dare.", new Color(0.75f, 0.85f, 0.95f));
        }

        // ---------------- the camp on her deck ----------------

        void BuildCamp()
        {
            var root = new GameObject("Camp").transform;
            root.SetParent(Ship.transform, false);
            Tent = GhostProps.Tent(root, OnDeck(TentSpot), Ship.transform.TransformDirection(Vector3.right));
            Roaster = GhostProps.Roaster(root, OnDeck(RoasterSpot), Ship.transform.TransformDirection(Vector3.left));
            Filter = GhostProps.Filter(root, OnDeck(FilterSpot), Ship.transform.TransformDirection(Vector3.right));
            Bucket = GhostProps.RopeBucket(root, OnDeck(BucketSpot), Ship.transform.TransformDirection(Vector3.left));
        }

        /// <summary>Behind the title menu (a save in Chapter IV): the galleon in her fog with the camp up and her green
        /// lamps lit, nothing else — no hero, no survivor, no saving. The scene fog comes from <see cref="Update"/> as in play.</summary>
        void TitleBackdrop()
        {
            var seaGo = GameObject.Find("Sea");
            if (seaGo != null) { var sea = seaGo.GetComponent<SeaSurface>() ?? seaGo.AddComponent<SeaSurface>(); sea.Flow = new Vector2(0f, -Speed); }
            Ship = ShipRig.Spawn(ghostModel, transform, new Vector3(0f, SaltreachMap.SeaLevel, 0f), 0f, true, true, "The Galleon");
            if (Ship == null) return;
            SheerRags();
            try { BuildCamp(); ShowCamp(true); } catch (System.Exception e) { Debug.LogWarning("[Ghost] title camp: " + e.Message); }
            BuildWake();
            new GameObject("Deck Fog").AddComponent<DeckFog>().transform.SetParent(transform, false);
            titleBackdrop = true;
        }
        bool titleBackdrop;

        /// <summary>The rope-and-bucket at the port rail, by the filter.</summary>
        public static readonly Vector2 BucketSpot = new Vector2(-6.0f, -6.9f);
        public GameObject Bucket { get; private set; }
        public const string FilterWaterKey = "c4_filter_water", FilterSaltKey = "c4_filter_salt", SkinGivenFlag = "c4_skin_given";
        /// <summary>Filtered water in the filter, in drinks (a bucket of seawater makes 4; filling a waterskin takes 2).</summary>
        public const int BucketDrinks = 4, SkinDrinks = 2, FilterMax = 8;
        /// <summary>This much salt caked on the cloth and the filter clogs: no water gets through until it's scraped off.</summary>
        public const int FilterSaltMax = 40;

        /// <summary>Show or hide the camp's things (the intro builds them before your eyes).</summary>
        public void ShowCamp(bool on)
        {
            foreach (var g in new[] { Tent, Roaster, Filter, Bucket })
                if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            foreach (var g in new[] { Tent, Roaster, Filter, Bucket })
                if (g != null) foreach (var sp in g.GetComponentsInChildren<ServicePoint>(true)) { var c = sp.GetComponent<Collider>(); if (c != null) c.enabled = on; }
        }

        // ---------------- the survivor ----------------

        /// <summary>Which sailor came across with you (the Chapter III flags), as his Chapter IV self.</summary>
        NpcDefinition FindBuddy()
        {
            var s = S;
            string voyId = null;
            if (s != null) foreach (var f in s.Flags.ToList()) if (f.StartsWith(BuddyPrefix)) { voyId = f.Substring(BuddyPrefix.Length); break; }
            string suffix = voyId != null && voyId.StartsWith("npc_voy_") ? voyId.Substring("npc_voy_".Length) : null;
            NpcDefinition fallback = null;
            foreach (var b in buddies)
            {
                if (b == null) continue;
                if (fallback == null || b.id == "npc_c4_jory") fallback = b;
                if (suffix != null && b.id == "npc_c4_" + suffix) return b;
            }
            return fallback;
        }

        void SpawnBuddy()
        {
            BuddyDef = FindBuddy();
            if (BuddyDef == null) return;
            var parent = new GameObject("Survivor").transform; parent.SetParent(transform, false);
            Buddy = NpcSpawner.Spawn(BuddyDef, parent);
            Buddy.Direct(true);
            Buddy.gameObject.AddComponent<BuddyFisher>();
            PutBuddyAtRail();
        }

        GameObject railRod;

        void ShowRailRod(bool on)
        {
            if (on && railRod == null && Ship != null)
            {
                Vector3 p = OnDeck(FishSpot), out_ = Outboard(FishSpot);
                railRod = new GameObject("His Rod (propped)");
                railRod.transform.SetParent(Ship.transform, true);
                railRod.transform.position = p + Vector3.up * 0.02f;
                railRod.transform.rotation = Quaternion.LookRotation(out_);
                railRod.layer = Layers.Interactable;
                // the rod leaning on the rail, its line still out (Blender; a stick and a reel if it's missing)
                if (PropModels.Local("Galleon/GL_RailRod", railRod.transform) == null)
                {
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pole.GetComponent<Collider>());
                    pole.name = "Rod"; pole.transform.SetParent(railRod.transform, false);
                    pole.transform.localPosition = new Vector3(0f, 1.0f, 0.55f); pole.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
                    pole.transform.localScale = new Vector3(0.035f, 1.1f, 0.035f);
                    var wood = new Material(Core.ShaderLibrary.Lit) { color = new Color(0.35f, 0.25f, 0.15f) };
                    pole.GetComponent<Renderer>().sharedMaterial = wood;
                    var reel = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(reel.GetComponent<Collider>());
                    reel.transform.SetParent(railRod.transform, false); reel.transform.localPosition = new Vector3(0.05f, 0.45f, 0.2f);
                    reel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); reel.transform.localScale = new Vector3(0.12f, 0.03f, 0.12f);
                    reel.GetComponent<Renderer>().sharedMaterial = wood;
                }
                var col = railRod.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.9f, 0.3f); col.size = new Vector3(0.8f, 1.8f, 1.2f);
                var fs = railRod.AddComponent<Coast.FishingSpot>();
                fs.rodHere = true; fs.label = "his line"; fs.water = Coast.FishingSpot.Water.Deep; fs.castDistance = 6.5f; fs.range = 2.6f;
            }
            if (railRod != null && railRod.activeSelf != on) railRod.SetActive(on);
        }

        public void PutBuddyAtRail()
        {
            if (Buddy == null) return;
            var p = OnDeck(FishSpot);
            var a = Buddy.Agent;
            if (a != null && a.enabled) a.Warp(p); else Buddy.transform.position = p;
            Buddy.transform.rotation = Quaternion.LookRotation(Outboard(FishSpot));
            var f = Buddy.GetComponent<BuddyFisher>();
            if (f != null) f.Fishing(p, Outboard(FishSpot));
        }

        /// <summary>Once the camp is up he hands you a waterskin — he kept two, one for himself. Lose it and there's no other.</summary>
        void GiveSkin(Hero hero, GameSession s)
        {
            s.Flags.Set(SkinGivenFlag, true);
            if (!Core.Services.TryGet(out Items.GameDatabase db)) return;
            var skin = db.FindItem("item_refill_waterskin");
            var inv = hero.GetComponent<HeroInventory>();
            if (skin == null || inv == null) return;
            if (inv.Bag.Add(new Items.ItemInstance(skin, 1)) <= 0) { UIMessageEvent.Warn("Your bag is full — there was a waterskin for you."); return; }
            UIMessageEvent.Show(BuddyName + ": \"Here — I grabbed two skins off the Kittiwake, one for each of us. Mind it: there's no third. The rope and bucket's at the port rail; filter's next to it.\"", new Color(0.95f, 0.85f, 0.7f));
        }

        /// <summary>The first seal-breaker: the bosun's whistle he picked up on the Kittiwake (or that you take from his body).</summary>
        void GiveWhistle()
        {
            var hero = Hero.Current; var s = S;
            if (hero == null || s == null || s.Flags.Has(Seals.WhistleTakenFlag)) return;
            if (!Core.Services.TryGet(out Items.GameDatabase db)) return;
            var w = db.FindItem(Seals.All[0].relicId);
            var inv = hero.GetComponent<HeroInventory>();
            if (w == null || inv == null) return;
            if (inv.Bag.Add(new Items.ItemInstance(w, 1)) <= 0) { UIMessageEvent.Warn("Your bag is full."); return; }
            s.Flags.Set(Seals.WhistleTakenFlag, true);
            bool dead = Life != null && Life.Dead;
            var col = new Color(0.95f, 0.85f, 0.7f);
            if (dead) UIMessageEvent.Show("You lift the cord over his head. The whistle is ice-cold, and heavier than brass should be.", col);
            else UIMessageEvent.Show(BuddyName + ": \"Found it on deck the day we came aboard. A bosun's whistle. Never blew it — didn't feel right. Take it.\"", col);
            UIMessageEvent.Show("Bosun's Whistle — quest item, in your bags. Press it to the Bosun's Seal.", new Color(1f, 0.85f, 0.55f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 0.9f, hero.transform.position);
        }

        void LendRod()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            string who = BuddyDef != null ? BuddyDef.displayName : "He";
            var inv = hero.GetComponent<HeroInventory>();
            var col = new Color(0.95f, 0.85f, 0.7f);
            if (inv == null) return;
            bool has = false;
            foreach (var it in inv.AllItems()) if (it.Definition.fishingRod) { has = true; break; }
            if (inv.Gear != null && inv.Gear.Weapon != null && inv.Gear.Weapon.Definition.fishingRod) has = true;
            if (has) { UIMessageEvent.Show(who + ": \"You've a rod of your own. Hold it in both hands and cast off the rail.\"", col); return; }
            if (!Core.Services.TryGet(out Items.GameDatabase db)) return;
            var rod = db.FindItem(SaltStash.RodId);
            if (rod != null && inv.Bag.Add(new Items.ItemInstance(rod, 1)) > 0)
                UIMessageEvent.Show(who + ": \"Here — the spare from the galley crate. Hold it in both hands and cast off the rail.\"", col);
            else UIMessageEvent.Warn("Your bag is full.");
        }

        // ---------------- under way ----------------

        void BuildWake()
        {
            Vector3 P(float x, float z) => Ship.transform.TransformPoint(new Vector3(x, 0f, z));
            wakeL = Foam("Wake Port", P(-8.0f, 6f), 50f);
            wakeR = Foam("Wake Starboard", P(8.0f, 6f), 50f);
            sternWake = Foam("Stern Wake", P(0f, -42f), 70f, 5f);
            // the foam goes as dark as everything else at night
            foreach (var ps in new[] { wakeL, wakeR, sternWake }) ps.gameObject.AddComponent<FogByDaylight>().system = ps;
        }

        ParticleSystem Foam(string name, Vector3 at, float rate, float width = 1.2f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, SaltreachMap.SeaLevel + 0.08f, at.z);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f); m.maxParticles = 500; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(0.8f, 0.85f, 0.85f, 0.45f);
            var e = ps.emission; e.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, 0.1f, 36f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); v.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.z = new ParticleSystem.MinMaxCurve(-Speed * 1.05f, -Speed * 0.9f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Alpha, 1f);
            ps.Play();
            return ps;
        }

        // ---------------- every frame: the fog, the safe deck, the days ----------------

        float fogLift = -1f;
        /// <summary>Scenes played with every seal broken (the clear-water and moonlight scenes) ask for clear air whatever the seals say.</summary>
        public static bool FogCleared;

        void Update()
        {
            if (fogLift < 0f) fogLift = Seals.FogLifted;   // (as it was when you came up: no slow clearing on arrival)
            if (FogCleared) fogLift = 1f;
            var s = S;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            float day = DayNightLighting.Daylight(hour, CoastTime.DayStart, CoastTime.DuskStart);
            // fog everywhere, the deck too: a grey wall a few metres past her rails by day, black by night
            // the title menu: she herself stays clear, the fog is a solid grey wall just past her (start ~60 m, end ~125 m)
            // every seal broken in the Chained Hall lifts a quarter of it; all four, and it's gone
            fogLift = Mathf.MoveTowards(fogLift, Seals.FogLifted, Time.deltaTime * 0.25f);
            DayNightLighting.StormFog = Escape.HarbourScene ? 0f : (titleBackdrop ? 1f : 0.8f) * (1f - fogLift);
            DayNightLighting.StormViewDistance = Mathf.Lerp(titleBackdrop ? 110f : 32f, 200f, fogLift);
            DayNightLighting.ClearAir = Escape.HarbourScene ? 1f : fogLift;
            DayNightLighting.StormColor = Color.Lerp(new Color(0.01f, 0.01f, 0.012f), new Color(0.46f, 0.42f, 0.41f), Mathf.Clamp01(day * 1.6f));
            if (!ready) return;
            // her deck is safe: you heal and rest easy aboard
            var hero = Hero.Current;
            Survival.HeroDesertNeeds.Sheltered = true;
            if (hero != null) hero.RegenMultiplier = 2.5f;
            UpdateBuddySleep();
            UpdateBuddyRoutine();
            UpdateEndgame();
            if (BuddyLife.CookedJustNow)
            {
                // he's just cooked his catch: walk him over to the roaster and back (only when you could see it)
                BuddyLife.CookedJustNow = false;
                var bf = Buddy != null && Buddy.gameObject.activeInHierarchy && !BuddyAsleep && Life != null && !Life.Down && !Life.Dead ? Buddy.GetComponent<BuddyFisher>() : null;
                if (bf != null) bf.StartCoroutine(bf.CookTrip(OnDeck(RoasterSpot)));
            }
            if (s != null && CampUp && !s.Flags.Has(SkinGivenFlag) && !Cinematics.Cutscene.Active && hero != null) GiveSkin(hero, s);
            if (s != null && s.Clock != null && s.Clock.Day != announcedDay && hour >= CoastTime.DayStart && hour < CoastTime.DuskStart && !Cinematics.Cutscene.Active)
            {
                announcedDay = s.Clock.Day;
                UIMessageEvent.Show("Another grey day in the fog. Still no land. Still nobody at the wheel.", new Color(0.75f, 0.85f, 0.95f));
                if (CampUp && s.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.7f, 0.8f, 0.9f));
            }
        }

        // ---------------- the rags: sheer, so they don't hide the deck ----------------

        /// <summary>Her torn sails and the rigging go half see-through (ghost rags): from the camera's height they'd
        /// otherwise cover the whole deck.</summary>
        void SheerRags()
        {
            var sh = Core.ShaderLibrary.Lit;
            foreach (var r in Ship.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                bool sail = n.StartsWith("Sails_"), rope = n.StartsWith("Deco_Rigging");
                if (!sail && !rope) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var g = new Material(mats[i]) { name = mats[i].name + " (sheer)" };
                    g.SetFloat("_Surface", 1f); g.SetFloat("_Blend", 0f);
                    g.SetOverrideTag("RenderType", "Transparent");
                    g.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); g.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    g.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); g.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    g.SetFloat("_ZWrite", 0f); g.SetFloat("_AlphaClip", 0f);
                    g.DisableKeyword("_ALPHATEST_ON"); g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    g.SetShaderPassEnabled("ShadowCaster", false);
                    // no sky sheen off the rags (it glowed cyan in the black nights)
                    g.SetFloat("_EnvironmentReflections", 0f); g.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    g.SetFloat("_SpecularHighlights", 0f); g.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    g.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    var c = g.HasProperty("_BaseColor") ? g.GetColor("_BaseColor") : g.color;
                    c.a = sail ? 0.22f : 0.35f;
                    if (g.HasProperty("_BaseColor")) g.SetColor("_BaseColor", c); else g.color = c;
                    mats[i] = g;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---------------- the survivor sleeps: eight hours a day, in the tent ----------------

        GameObject zzz;
        bool buddySleepShown;
        BuddyNeedsPanel needsPanel;

        /// <summary>When he lies down on a given day (0–24 h): a different hour every day.</summary>
        static float SleepStart(int day) => (float)(new System.Random(day * 7919 + 31).NextDouble() * 24.0);
        public const float SleepHours = 8f;

        /// <summary>Hours until he wakes, or 0 if he's up.</summary>
        public float BuddyAsleepFor
        {
            get
            {
                var s = S;
                if (s == null || s.Clock == null || !CampUp || Buddy == null) return 0f;
                if (Life != null && (Life.Down || Life.Dead)) return 0f;
                return SleepLeft(s.Clock.TotalMinutes / 60.0);
            }
        }

        /// <summary>Hours of his sleep still to go at this moment of the game (in hours since the start), 0 if he's up.</summary>
        public static float SleepLeft(double now)
        {
            int d = (int)System.Math.Floor(now / 24.0);
            for (int k = 0; k < 2; k++)
            {
                int dd = d - k;
                double st = dd * 24.0 + SleepStart(dd);
                if (now >= st && now < st + SleepHours) return (float)(st + SleepHours - now);
            }
            return 0f;
        }
        public static bool AsleepAt(double hours) => SleepLeft(hours) > 0f;
        public bool BuddyAsleep => BuddyAsleepFor > 0f;
        public string BuddyName => BuddyDef != null ? BuddyDef.displayName : "He";

        /// <summary>Where he goes in and out of the tent: just in front of it, toward the middle of the deck.</summary>
        Vector3 TentDoor()
        {
            Vector3 t = Tent != null ? Tent.transform.position : OnDeck(TentSpot);
            Vector3 mid = Ship != null ? Ship.transform.position : transform.position; mid.y = t.y;
            Vector3 p = t + (mid - t).normalized * 1.6f;
            return NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas) ? h.position : t;
        }

        float nextStroll, nextAsk;

        /// <summary>His day at the rail, besides fishing: when he's worn out he takes a walk round the deck now and then;
        /// hungry with nothing left to eat, he comes over to you himself and asks for food.</summary>
        void UpdateBuddyRoutine()
        {
            var hero = Hero.Current;
            if (Buddy == null || Life == null || hero == null || !Buddy.gameObject.activeInHierarchy || BuddyAsleep || Life.Down || Life.Dead) return;
            if (Cinematics.Cutscene.Active || UI.DialogueWindow.IsOpen || Buddy.Talking) return;
            var fisher = Buddy.GetComponent<BuddyFisher>();
            if (fisher == null || fisher.Away || fisher.Lying) return;
            if (nextAsk <= 0f) { nextAsk = Time.time + 20f; nextStroll = Time.time + Random.Range(60f, 150f); }
            var s = S;
            // hungry, nothing to eat: he comes to you
            if (Life.Food <= BuddyLife.HungryAt && !BuddyLife.HasFood && Time.time >= nextAsk && s != null)
            {
                nextAsk = Time.time + 240f;
                fisher.StartCoroutine(fisher.AskForFood(hero.transform, () =>
                {
                    var h = Hero.Current;
                    if (h == null || Buddy == null || UI.DialogueWindow.IsOpen || Cinematics.Cutscene.Active) return;
                    s.Flags.Set(BuddyLife.AsksFlag, true);
                    Buddy.Interact(h);
                    StartCoroutine(ClearAskFlag());
                }));
                return;
            }
            // you've seen the Chained Hall and he still has the bosun's whistle: he comes over with it (once; after that it's
            // a choice in his talk)
            if (s != null && s.Flags.Has(Seals.HallSeenFlag) && !s.Flags.Has(Seals.WhistleTakenFlag) && !s.Flags.Has(Seals.WhistleOfferedFlag) && Time.time >= nextAsk)
            {
                nextAsk = Time.time + 60f;
                fisher.StartCoroutine(fisher.AskForFood(hero.transform, () =>
                {
                    var h = Hero.Current;
                    if (h == null || Buddy == null || UI.DialogueWindow.IsOpen || Cinematics.Cutscene.Active) return;
                    s.Flags.Set(Seals.WhistleOfferedFlag, true);
                    s.Flags.Set(Seals.WhistleOfferFlag, true);
                    Buddy.Interact(h);
                    StartCoroutine(ClearFlagSoon(Seals.WhistleOfferFlag));
                }));
                return;
            }
            // worn out at the rod: a slow walk round the deck
            if (Life.Energy < 0.5f && Time.time >= nextStroll)
            {
                nextStroll = Time.time + Random.Range(150f, 300f);
                int n = Random.Range(2, 4);
                var pts = new Vector3[n];
                for (int i = 0; i < n; i++) pts[i] = OnDeck(new Vector2(Random.Range(-4.5f, 4.5f), Random.Range(-8f, 18f)));
                fisher.StartCoroutine(fisher.Stroll(pts));
            }
        }

        /// <summary>Lanterns set down in the hold don't stay there between trips: back on deck, they're in your bags again
        /// (whatever doesn't fit goes in the port sea-chest). Also tidies older saves that had them lying below.</summary>
        // ---------------- the chapter's end: Ezra on deck, the planks, the boat ----------------

        public static readonly Vector2 EzraDeckSpot = new Vector2(-3.8f, 3.2f);
        public static readonly Vector2 BoatSpot = new Vector2(-6.0f, 9.0f);
        static readonly Vector2[] PlankSpots = { new Vector2(2.4f, 12.5f), new Vector2(-2.6f, 16.0f), new Vector2(2.8f, -13.5f) };
        public NpcBrain Ezra { get; private set; }
        GameObject boat;
        MoonDisc moonDisc;

        /// <summary>Arriving with Ezra (the escort over), or any day after: he's on deck, and from the scene on the planks
        /// are loose and the boat can be built.</summary>
        void EndgameOnDeck(GameSession s)
        {
            if (s == null) return;
            if (s.Flags.Has(Escape.EscortFlag))
            {
                s.Flags.Set(Escape.EscortFlag, false);
                s.Flags.Set(Escape.OnDeckFlag, true);   // (the escort quest's objective)
                s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, Escape.OnDeckFlag);   // (setting the flag alone never told the quest: "Bring Ezra Up" stayed open)
                EzraLife.Begin();
            }
            if (Escape.EzraOnDeck) SpawnEzraOnDeck();
            if (Escape.EzraOnDeck && !s.Flags.Has(Escape.FogSceneFlag)) StartCoroutine(FogSceneSoon());
            else BuildEndgameProps();
        }

        IEnumerator FogSceneSoon()
        {
            yield return new WaitForSeconds(1.2f);
            Cinematics.DeckClearCutscene.Play();
        }

        /// <summary>The loose planks (once the scene has told you about the boat) and the boat itself once it's built.</summary>
        public void BuildEndgameProps()
        {
            var s = S;
            if (s == null || !s.Flags.Has(Escape.FogSceneFlag) || s.Flags.Has(Escape.EscapedFlag)) return;
            if (!s.Flags.Has(Escape.BoatFlag) && Escape.PlanksLeft > 0 && FindFirstObjectByType<LoosePlanks>() == null)
                foreach (var p in PlankSpots) LoosePlanks.Build(this, p);
            if (s.Flags.Has(Escape.BoatFlag) && boat == null) boat = ShipsBoat.Build(this, BoatSpot);
        }

        void SpawnEzraOnDeck()
        {
            if (Ezra != null) return;
            var c = AI.Chapter4Content.Get();
            if (c == null || c.ezra == null) return;
            var parent = new GameObject("Ezra").transform; parent.SetParent(transform, false);
            Vector3 p = OnDeck(EzraDeckSpot);
            Ezra = NpcSpawner.Spawn(c.ezra, parent, p);   // made where he stands (he has no schedule spot on deck)
            Ezra.Direct(true);
            var a = Ezra.Agent;
            if (a != null && a.enabled && a.isOnNavMesh) a.Warp(p); else Ezra.transform.position = p;
            Ezra.transform.rotation = Quaternion.LookRotation(Outboard(EzraDeckSpot));
            if (Ship != null) Ezra.transform.SetParent(Ship.transform, true);
        }

        /// <summary>Every frame on deck: his hunger, the moonlit nights.</summary>
        void UpdateEndgame()
        {
            if (Escape.HarbourScene) return;
            DayNightLighting.FullMoon = Escape.MoonNights && !titleBackdrop ? 1f : 0f;
            if (Escape.MoonNights)
            {
                if (moonDisc == null) moonDisc = MoonDisc.Make(transform);
                moonDisc.Follow(Ship != null ? Ship.transform.position : transform.position, Darkness);
            }
            if (Ezra != null && Ezra.Agent != null)
            {
                // lying there when he's collapsed
                var vis = Ezra.transform.Find("Visual");
                if (vis != null) vis.localRotation = EzraLife.Down ? Quaternion.Euler(-80f, 0f, 0f) : Quaternion.identity;
            }
            EzraFaintScene(S);
            if (!Cinematics.Cutscene.Active && EzraLife.Simulate())
            {
                UIMessageEvent.Warn("Ezra is dead. Without him, there's no leaving this ship.");
                EzraLife.MercyAfterReload = true;   // the save you wake in leaves him at least an hour
                var hero = Hero.Current;
                if (hero != null && hero.IsAlive) hero.Damageable.Kill();
            }
        }

        /// <summary>His collapse plays as a scene once each time he goes down (2026-10-31), like your crewmate's.</summary>
        void EzraFaintScene(GameSession s)
        {
            if (s == null || Cinematics.Cutscene.Active || s.IsTraveling || Time.timeSinceLevelLoad < 2.5f || !EzraLife.Down || EzraLife.Dead) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || (hero.TryGetComponent(out Survival.HeroRest rest) && rest.IsBusy)) return;
            int stamp = s.Flags.Number(EzraLife.DownKey, -1);
            if (stamp < 0 || s.Flags.Number(EzraLife.FaintSeenKey, -1) == stamp) return;
            s.Flags.SetNumber(EzraLife.FaintSeenKey, stamp);
            double now = s.Clock != null ? s.Clock.TotalMinutes : stamp;
            Cinematics.EzraFaintCutscene.Play(now - stamp < 15.0, EzraLife.MinutesLeft);
        }

        IEnumerator ReturnHoldLanternsSoon(GameSession session)
        {
            yield return new WaitForSeconds(1f);   // (after the hero's things are all in place)
            ReturnHoldLanterns(session);
        }

        void ReturnHoldLanterns(GameSession session)
        {
            if (session == null || session.Hold == null || !Core.Services.TryGet(out Items.GameDatabase db)) return;
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv == null) return;
            int back = 0, chest = 0;
            foreach (var kv in session.Hold.Floors)
            {
                var list = kv.Value.lanterns;
                foreach (var l in list)
                {
                    var it = Dungeon.DungeonManager.LanternFromKey(l.Key, db);
                    if (it == null) continue;
                    if (inv.Add(it) > 0) back++;
                    else if (BuddyLife.AddTo(WorldStash.DeckChests[0], it)) chest++;
                }
                list.Clear();
            }
            if (back + chest > 0)
                UIMessageEvent.Show("You brought your lanterns back up with you" + (chest > 0 ? " (" + chest + " in the port sea-chest — your bags were full)" : "") + ".", new Color(0.9f, 0.86f, 0.7f));
        }

        IEnumerator ClearFlagSoon(string flag)
        {
            yield return null; yield return null;
            var s = S;
            if (s != null) s.Flags.Set(flag, false);
        }

        IEnumerator ClearAskFlag()
        {
            yield return null; yield return null;
            var s = S;
            if (s != null) s.Flags.Set(BuddyLife.AsksFlag, false);
        }

        void UpdateBuddySleep()
        {
            if (Buddy == null || Cinematics.Cutscene.Active) return;
            if (needsPanel == null) needsPanel = gameObject.AddComponent<BuddyNeedsPanel>();
            bool asleep = BuddyAsleep;
            if (asleep != buddySleepShown)
            {
                buddySleepShown = asleep;
                var fisher = Buddy.GetComponent<BuddyFisher>();
                bool live = ready && Time.timeSinceLevelLoad > 3f && fisher != null && Life != null && !Life.Down && !Life.Dead;
                if (asleep)
                {
                    // bedtime: he walks over to the tent (not a blink) and crawls in
                    if (live && Buddy.gameObject.activeInHierarchy) fisher.StartCoroutine(fisher.GoToBed(TentDoor(), () => { if (Buddy != null && BuddyAsleep) Buddy.gameObject.SetActive(false); }));
                    else Buddy.gameObject.SetActive(false);
                }
                else
                {
                    Buddy.gameObject.SetActive(true);
                    if (live) fisher.StartCoroutine(fisher.WakeUp(TentDoor(), OnDeck(FishSpot), Outboard(FishSpot)));
                    else PutBuddyAtRail();
                }
                var hero = Hero.Current;
                bool near = hero != null && (hero.transform.position - (Tent != null ? Tent.transform.position : transform.position)).sqrMagnitude < 30f * 30f;
                if (near && ready && Time.timeSinceLevelLoad > 3f)
                    UIMessageEvent.Show(asleep ? BuddyName + " reels in, yawns, and crawls into the tent." : BuddyName + " crawls out of the tent, stretches, and goes back to his rod.", new Color(0.75f, 0.85f, 0.95f));
            }
            // while he sleeps his rod stays propped at the rail: you can take it up and fish there yourself
            ShowRailRod(asleep);
            if (asleep && Tent != null && Buddy != null && !Buddy.gameObject.activeSelf)   // only once he's actually crawled in
            {
                if (zzz == null)
                {
                    zzz = new GameObject("Zzz");
                    var tm = zzz.AddComponent<TextMesh>();
                    var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    tm.font = font; zzz.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                    tm.text = "z Z z"; tm.characterSize = 0.09f; tm.fontSize = 48; tm.anchor = TextAnchor.MiddleCenter;
                    tm.color = new Color(0.85f, 0.9f, 1f, 0.9f);
                }
                zzz.SetActive(true);
                zzz.transform.position = Tent.transform.position + Vector3.up * (2.0f + Mathf.Sin(Time.time * 1.6f) * 0.12f);
                var cam = Camera.main;
                if (cam != null) zzz.transform.rotation = Quaternion.LookRotation(zzz.transform.position - cam.transform.position);
            }
            else if (zzz != null && zzz.activeSelf) zzz.SetActive(false);
        }

        // ---------------- your own light: the fog swallows most of it ----------------

        readonly Dictionary<Light, Vector2> heroLights = new Dictionary<Light, Vector2>();

        /// <summary>0 by day, 1 in the black of night out here (no moon, no sky): what's lit is only what you carry.</summary>
        public float Darkness { get; private set; }

        void DimHeroLights()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            foreach (var l in hero.GetComponentsInChildren<Light>(true))
            {
                if (!heroLights.TryGetValue(l, out var orig)) { orig = new Vector2(l.range, l.intensity); heroLights[l] = orig; }
                l.range = orig.x * 0.8f;
                l.intensity = orig.y * 0.95f;
            }
        }

        // ---------------- the nights: pitch black ----------------

        readonly List<Material> glowMats = new List<Material>();
        readonly List<Color> glowBase = new List<Color>();
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        bool glowsCollected;

        void CollectGlows()
        {
            glowsCollected = true;
            if (Ship == null) return;
            foreach (var r in Ship.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                bool any = false;
                foreach (var m in r.sharedMaterials) if (m != null && m.IsKeywordEnabled("_EMISSION") && m.HasProperty(EmissionId)) any = true;
                if (!any) continue;
                foreach (var m in r.materials)   // this ship's own copies (the model's materials stay as they are)
                    if (m != null && m.IsKeywordEnabled("_EMISSION") && m.HasProperty(EmissionId)) { glowMats.Add(m); glowBase.Add(m.GetColor(EmissionId)); }
            }
        }

        /// <summary>After the day/night lighting has had its say: from dusk to dawn there is no light at all out here —
        /// no sky, no ambient, no glow off the dead ship. Only what you carry yourself.</summary>
        void LateUpdate()
        {
            if (!ready || Escape.HarbourScene) return;
            if (!glowsCollected) CollectGlows();
            DimHeroLights();
            var s = S;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            float lit = Mathf.Clamp01(DayNightLighting.Daylight(hour, CoastTime.DayStart, CoastTime.DuskStart) * 1.6f);
            float dark = 1f - lit;
            // from the day Ezra comes up, every night is a full moon: still night, but you can see
            if (Escape.MoonNights) dark *= 0.45f;
            Darkness = dark;
            if (dark <= 0.001f && glowLevel >= 0.999f) return;
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Color.black, dark);
            RenderSettings.reflectionIntensity = Mathf.Lerp(RenderSettings.reflectionIntensity, 0f, dark);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.black, dark);
            var sun = RenderSettings.sun;
            if (sun != null) sun.intensity = Mathf.Lerp(sun.intensity, 0f, dark);
            var cam = Camera.main;
            if (cam != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = Color.Lerp(cam.backgroundColor, Color.black, dark);
            if (Mathf.Abs(glowLevel - lit) > 0.01f)
            {
                glowLevel = lit;
                // the sea too: no foam, no sheen, nothing to see down there at night
                if (seaMat == null) { var sg = GameObject.Find("Sea"); if (sg != null) { seaMat = sg.GetComponent<Renderer>().material; foreach (var id in SeaColours) seaBase.Add(seaMat.HasProperty(id) ? seaMat.GetColor(id) : Color.black); } }
                if (seaMat != null) for (int i = 0; i < SeaColours.Length; i++) if (seaMat.HasProperty(SeaColours[i])) { var c = seaBase[i] * Mathf.Lerp(0.0f, 1f, lit); c.a = seaBase[i].a; seaMat.SetColor(SeaColours[i], c); }
                for (int i = 0; i < glowMats.Count; i++) if (glowMats[i] != null) glowMats[i].SetColor(EmissionId, glowBase[i] * lit);
            }
        }
        float glowLevel = 1f;
        Material seaMat;
        readonly List<Color> seaBase = new List<Color>();
        static readonly string[] SeaColours = { "_DeepColor", "_CrestColor", "_FoamColor", "_SheenColor" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; FogCleared = false; }
    }
}
