using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Chapter VI's scene (Scenes/Chapter6 Pit/Pit.unity): runs <see cref="PitWorld"/> in front of the player.
    /// <list type="bullet">
    /// <item>Only the floors around the hero (or the platform he rides) exist, as <see cref="PitRoom"/>s, one
    /// <see cref="FloorHeight"/> apart; the NavMesh is rebuilt when he lands on a floor.</item>
    /// <item>Each morning at <see cref="PlatformHour"/> the platform's run begins: the floors above are worked out at once,
    /// then it comes down into view, waits <see cref="PitTuning.stopSeconds"/> at the hero's floor, and goes on; out of
    /// sight, the rest of the run is worked out at once too.</item>
    /// <item>Riding: the hands panel's button while it's here (or just leaving) and he jumps on. He rides down,
    /// stopping only where someone is alive; at a stop, the button or a right-click on that floor steps him off.</item>
    /// <item>The platform's 6 sectors (<see cref="PitSector"/>): while it waits at his floor (or he rides it) he eats
    /// and drinks there or takes things into his two hands (<see cref="PitHandsHud"/>; no inventory in the Pit, no
    /// pack, and thirst counts). His floor-mates take from it too, a portion at a time: whoever is quicker eats.</item>
    /// <item>The hero's floor is played out: its living as <see cref="PitPrisoner"/>s, its dead as bodies to eat from
    /// (<see cref="PitBody"/>), rats by the zone. The floors only seen through the hole keep stand-ins.</item>
    /// <item>Each midnight is the Pit's night (<see cref="PitWorld.EndDay"/>); on gassing nights he wakes on another floor.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public partial class PitManager : MonoBehaviour
    {
        public static PitManager Current { get; private set; }

        public const float FloorHeight = 5.5f;
        /// <summary>When the platform starts down each day, and how fast it moves (m/s).</summary>
        public const float PlatformHour = 8f, Speed = 3f, RiseSpeed = 9f;

        /// <summary>Floor 1's surface is at y = 0; the Bottom is one floor below the last.</summary>
        public static float FloorY(int floor) => -(floor - 1) * FloorHeight;

        [SerializeField] Material stone, rim, scratch, lamp, figure, platformStone, chain;
        [SerializeField] int groundLayer = 8, wallLayer = 9, interactLayer = 12;
        [SerializeField] EnemyAI enemyPrefab;
        [SerializeField] EnemyDefinition prisonerDef, killerDef, ratDef, guardDef, cookDef, centipedeDef, batDef;
        [SerializeField] NpcDefinition corvinNpc, nyxNpc;

        public PitWorld World { get; private set; }
        public bool Aboard { get; private set; }
        /// <summary>The floor the hero is on (while riding: the platform's last stop).</summary>
        public int HeroFloor => World != null ? World.Data.heroFloor : 1;
        /// <summary>The floor the rooms are built around (where the camera is: riding the slab, the floor it passes).</summary>
        public int ViewFloor => viewFloor >= 0 ? viewFloor : HeroFloor;
        /// <summary>The way out is under way (riding the slab up from the Bottom, or on floor 0): the escape's music.</summary>
        public bool Escaping => (rising && Aboard && PitStory.Has(PitStory.NyxUp)) || (World != null && HeroFloor == 0 && !PitStory.Has(PitStory.Escaped));

        /// <summary>Seconds the slab still waits once he has climbed on.</summary>
        public const float BoardedLeaveSeconds = 12f;
        /// <summary>Riding (backlog 63, 2026-11-08): a stop lasts 12 s; 30 s when someone goes for him during it; after five
        /// stops in a row with nobody going for him, 8 s, until someone does.</summary>
        public const float RiderStopSeconds = 12f, AttackedStopSeconds = 30f, CalmStopSeconds = 8f;
        public const int CalmStopsToShorten = 5;
        int calmStops; bool attackedThisStop; float stopStartedAt;
        float RiderStop() => calmStops >= CalmStopsToShorten ? CalmStopSeconds : RiderStopSeconds;

        /// <summary>He was hit while riding: a stop lengthens to 30 s from its start, and the calm count starts again.</summary>
        void RiderHurt(Combat.DamageResult r, Combat.DamageInfo info)
        {
            if (!Aboard || info.source == null) return;
            calmStops = 0;
            if (run != Run.Stopped || rising) return;
            attackedThisStop = true;
            stopTimer = Mathf.Max(stopTimer, AttackedStopSeconds - (Time.time - stopStartedAt));
        }
        Hero hurtHooked;
        void HookRiderHurt()
        {
            var h = Hero.Current;
            if (h == hurtHooked) return;
            if (hurtHooked != null && hurtHooked.Damageable != null) hurtHooked.Damageable.Damaged -= RiderHurt;
            hurtHooked = h;
            if (h != null && h.Damageable != null) h.Damageable.Damaged += RiderHurt;
        }
        enum Run { Idle, Descending, Stopped }
        Run run;
        int targetFloor, stopFloor;
        float stopTimer;
        bool hopping;
        /// <summary>The hero's own parent (the persistent rig) while he rides: he goes back to it when he steps off.</summary>
        Transform heroParent;
        int lastClockDay;
        NavMeshSurface surface;
        PitPlatform platform;
        readonly Dictionary<int, PitRoom> rooms = new Dictionary<int, PitRoom>();
        float raceTimer;
        int raceTurn;
        Transform staging, actors, companions;
        bool rising;
        NpcBrain nyx;
        int spawnedFloor = -1;
        double nyxLastMinute; float nyxCarry;

        /// <summary>Goes up whenever the platform's dishes, the hands or the floor's things change (panels redraw).</summary>
        public int Version { get; private set; }

        void Awake()
        {
            Current = this;
            surface = GetComponent<NavMeshSurface>();
            var st = new GameObject("Spawn Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
            actors = new GameObject("Actors").transform; actors.SetParent(transform, false);
            companions = new GameObject("Companions").transform; companions.SetParent(transform, false);
            WakeHiddenHero();
        }

        /// <summary>Chapter V's end hides the hero (in the cart, on the road here) and "Continue to Chapter VI" travels with
        /// him hidden: without him the Pit took no spells, gave no rags, saved nothing and showed black (2026-11-06, the
        /// user). He wakes before anything here looks for him; his agent stays off until he's placed on the new NavMesh.</summary>
        static void WakeHiddenHero()
        {
            if (Hero.Current != null) return;
            foreach (var h in FindObjectsByType<Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (h.gameObject.activeSelf) continue;
                if (h.Movement != null && h.Movement.Agent != null) h.Movement.Agent.enabled = false;
                h.gameObject.SetActive(true);
                break;
            }
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Core.GameSpeed.Reset();   // the time speed is the Pit's
            if (hurtHooked != null && hurtHooked.Damageable != null) hurtHooked.Damageable.Damaged -= RiderHurt;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            Survival.HeroSurvival.NoRestHere = false; Survival.HeroSurvival.FatigueRateScale = 1f;
            Audio.AudioDirector.SceneMusicGain = 1f;   // the Pit's depth no longer quiets the music
            PitScenes.RestoreCamera();
            PitHero.StopHands(Hero.Current);   // Chapter VII: the hands show his gear again
        }

        IEnumerator Start()
        {
            yield return null;   // let the hero rig and UI finish their Start
            var s = GameSession.Current;
            if (s == null) yield break;
            if (s.PitState == null)
            {
                s.PitState = PitWorld.NewPit(s.WorldSeed != 0 ? s.WorldSeed ^ 0x5171 : System.Environment.TickCount);
                // thrown in: everything he knew of magic is gone with his belongings (the Pit's spells are learned here)
                if (Hero.Current != null && Hero.Current.TryGetComponent(out Skills.SkillCaster caster)) caster.ForgetAll();
                // and he's in the prisoner's full set, none of which comes off
                DressAsPrisoner(true);
            }
            else if (!PitStory.Has(PitStory.Escaped)) DressAsPrisoner(false);   // a save made before the full set: its missing pieces
            World = new PitWorld(s.PitState);
            lastClockDay = s.Clock.Day;
            PitScenes.SnapLight();   // the light of his floor's depth from the first frame (PitScenes.Darkness)
            Survival.HeroDesertNeeds.ThirstOnly = true;   // water only from the platform
            // he tires down here and only sleep gives it back, a bed best; rested to collapsing in about one Pit day (the user, 2026-11-07)
            Survival.HeroSurvival.NoRestHere = true;
            var surv = Hero.Current != null ? Hero.Current.GetComponent<Survival.HeroSurvival>() : null;
            if (surv != null) Survival.HeroSurvival.FatigueRateScale = Mathf.Clamp(surv.SecondsToCollapse / Mathf.Max(60f, s.Clock.DayLengthSeconds), 0.1f, 1f);
            platform = PitPlatform.Build(transform, this, platformStone, chain, figure, interactLayer);
            platform.gameObject.SetActive(false);
            bool loading = s.ArrivalId == GameSession.ArriveLoad;
            BuildAround(HeroFloor);
            RebuildNavMesh();
            // a save whose spot isn't on his floor (made by the bug that put a gassed sleeper back on the old floor's spot,
            // 2026-11-07): his floor is what the Pit knows, so he wakes on it, near the same place
            bool offFloor = loading && Mathf.Abs(s.LoadPosition.y - (transform.position.y + FloorY(HeroFloor))) > FloorHeight * 0.5f;
            if (offFloor) { PlaceOnFloor(Hero.Current, HeroFloor, new Vector3(s.LoadPosition.x, transform.position.y + FloorY(HeroFloor), s.LoadPosition.z)); }   // (it spawns the floor)
            else if (loading) { GameSession.PlaceHero(s.LoadPosition, s.LoadYaw); SpawnFloor(HeroFloor); }
            else PlaceOnFloor(Hero.Current, HeroFloor, null);
            PitHandsHud.Make(this);
            if (GetComponent<PitNyxNeeds>() == null) gameObject.AddComponent<PitNyxNeeds>();   // her gauges at the Bottom (2026-11-07)
            HandsChanged();
            if (PitStory.Has(PitStory.NyxUp) && !PitStory.Has(PitStory.Escaped)) SpawnNyx(SpotOnFloor(HeroFloor), true);
            s.Arrived("The Pit", HeroFloor == 0 ? "Floor 0" : HeroFloor >= World.Bottom ? "The Bottom" : "Floor " + HeroFloor);
            if (loading && (s.RewindReason == GameSession.PitDeathReason || s.RewindReason == FellReason))
            {
                // died: back at the last save, and shown it — he comes to on the stone (2026-11-07, the user took a death for the gas)
                bool fell = s.RewindReason == FellReason;
                UIMessageEvent.Warn(s.RewindReason);
                s.RewindReason = null;
                if (!PitStory.Has(PitStory.Done) && HeroFloor > 0 && HeroFloor < World.Bottom && !Cinematics.Cutscene.Active) Cinematics.PitWokenScene.PlayAfterDeath(fell);
            }
            if (PitStory.Has(PitStory.Done)) UI.StoryScreen.ShowChapterSixEnding();   // a save made at the chapter's end
            else if (!loading)
            {
                PitScenes.Checkpoint();   // the chapter saved the moment it's loaded (the user, 2026-11-06), before the arrival scene
                PitScenes.Arrived(this);   // thrown in: he comes to on floor 1 (by Corvin)
            }
        }

        // ------------------------------------------------------------------ riders

        /// <summary>A prisoner riding the slab down: hopped on at one stop, off at a later one (runtime only: a save
        /// keeps him on the floor he left).</summary>
        class Rider { public PrisonerData p; public int to; public GameObject vis; }
        readonly List<Rider> riders = new List<Rider>();
        /// <summary>Puts him in the prisoner's set (<see cref="PitItems.PrisonerSet"/>). Thrown in (<paramref name="replace"/>):
        /// whatever was in those slots goes (the Watch took everything already). On a later load: only the pieces he's missing,
        /// into slots that are empty, so a save from before the full set gets the rest without losing anything.</summary>
        static void DressAsPrisoner(bool replace)
        {
            if (Hero.Current == null || !Hero.Current.TryGetComponent(out HeroInventory inv) || !Services.TryGet(out Items.GameDatabase db)) return;
            if (replace)
                foreach (var slot in new[] { Items.WornSlot.Helmet, Items.WornSlot.Face, Items.WornSlot.Chest, Items.WornSlot.Gloves, Items.WornSlot.Boots, Items.WornSlot.Amulet, Items.WornSlot.Ring1, Items.WornSlot.Ring2 })
                {
                    var worn = inv.Gear[slot];
                    if (worn != null && System.Array.IndexOf(PitItems.PrisonerSet, worn.Definition.id) < 0) inv.TakeOffNow(slot);
                }
            foreach (var id in PitItems.PrisonerSet)
            {
                var d = db.FindItem(id);
                if (d == null || Wears(inv, id)) continue;
                var target = inv.Gear.TargetSlot(d);
                if (target != null && inv.Gear[target.Value] == null) inv.WearNow(d);
            }
        }

        static bool Wears(HeroInventory inv, string id)
        {
            for (int i = 0; i < Items.Equipment.SlotCount; i++) { var w = inv.Gear[(Items.WornSlot)i]; if (w != null && w.Definition.id == id) return true; }
            return false;
        }

        static readonly Vector3[] RiderSpots ={ new Vector3(1.3f, 0f, 2.1f), new Vector3(-1.3f, 0f, -2.1f) };

        /// <summary>Riding now (the scenes look at the first).</summary>
        public Transform RiderOnBoard => riders.Count > 0 && riders[0].vis != null ? riders[0].vis.transform : null;
        public bool StoppedAtHero => run == Run.Stopped && !rising && stopFloor == HeroFloor && !Aboard && platform != null && platform.gameObject.activeSelf;

        /// <summary>The slab stopped at a floor in view: riders bound here step off, and someone hungry may hop on.</summary>
        void RidersAt(int floor)
        {
            for (int i = riders.Count - 1; i >= 0; i--) if (riders[i].to <= floor) StepOff(riders[i], floor);
            if (floor >= World.Bottom || riders.Count >= RiderSpots.Length) return;
            if (floor == HeroFloor && !Aboard)
            {
                foreach (var pp in PitPrisoner.Present)
                    if (pp != null && pp.Data.alive && pp.Data.satiety < 0.35f && Random.value < 0.3f) { StartCoroutine(HopAboard(pp)); break; }
                return;
            }
            foreach (var p in World.Data.prisoners)
                if (p.alive && p.floor == floor && p.id != PitWorld.CorvinId && p.satiety < 0.35f && Random.value < 0.15f) { AddRider(p, floor, null); break; }
        }

        int RideTo(int from)
        {
            var stops = new List<int>();
            for (int f = from + 2; f <= Mathf.Min(World.Bottom - 1, from + 12); f++) if (World.Stops(f)) stops.Add(f);
            return stops.Count > 0 ? stops[Random.Range(0, stops.Count)] : Mathf.Min(World.Bottom - 1, from + 1);
        }

        void AddRider(PrisonerData p, int from, GameObject vis)
        {
            if (vis == null)
            {
                vis = Instantiate(PitLooks.Visual(p.look, out _));
                foreach (var c in vis.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            var spot = RiderSpots[riders.Count % RiderSpots.Length];
            vis.transform.SetParent(platform.transform, false);
            vis.transform.localPosition = spot;
            vis.transform.localRotation = Quaternion.LookRotation(-spot.normalized);
            riders.Add(new Rider { p = p, to = RideTo(from), vis = vis });
        }

        /// <summary>A floor-mate at the slab jumps aboard (his live self goes; a rider takes his place).</summary>
        IEnumerator HopAboard(PitPrisoner pp)
        {
            var p = pp.Data; Vector3 from = pp.transform.position; var rot = pp.transform.rotation;
            PitPrisoner.Present.Remove(pp);
            Destroy(pp.gameObject);
            var vis = Instantiate(PitLooks.Visual(p.look, out _), from, rot);
            foreach (var c in vis.GetComponentsInChildren<Collider>()) Destroy(c);
            var spot = RiderSpots[riders.Count % RiderSpots.Length];
            Vector3 to = platform.transform.TransformPoint(spot);
            Audio.PitSounds.Hop(from);
            for (float t = 0f; t < 1f && vis != null; t += Time.deltaTime / 0.5f)
            {
                var q = Vector3.Lerp(from, platform.transform.TransformPoint(spot), t); q.y += Mathf.Sin(t * Mathf.PI) * 0.7f;
                vis.transform.position = q;
                yield return null;
            }
            if (vis == null || platform == null) yield break;
            AddRider(p, HeroFloor, vis);
            Version++;
        }

        void StepOff(Rider r, int floor)
        {
            riders.Remove(r);
            r.p.floor = floor;
            Vector3 at = r.vis != null ? r.vis.transform.position : FloorCenter(floor);
            if (r.vis != null) Destroy(r.vis);
            if (floor == HeroFloor && spawnedFloor == floor && r.p.alive && enemyPrefab != null && prisonerDef != null)
            {
                var def = r.p.temper == 2 || !string.IsNullOrEmpty(r.p.mainHand) ? (killerDef != null ? killerDef : prisonerDef) : prisonerDef;
                PitPrisoner.Spawn(this, r.p, enemyPrefab, def, RimSpot(floor, at), actors, staging);
                Audio.PitSounds.Hop(at);
            }
            Version++;
        }

        /// <summary>Someone from the floor below riding the slab (the gallery's scene).</summary>
        public void AddTestRider()
        {
            if (riders.Count > 0) return;
            foreach (var p in World.Data.prisoners)
                if (p.alive && p.floor != HeroFloor && p.id != PitWorld.CorvinId) { AddRider(p, HeroFloor, null); return; }
        }

        /// <summary>The run goes on out of sight (or night falls): everyone riding is where he was going.</summary>
        void RidersOff()
        {
            foreach (var r in riders) { r.p.floor = r.to; if (r.vis != null) Destroy(r.vis); }
            riders.Clear();
        }

        // ------------------------------------------------------------------ for the scenes (PitScenes)

        public PitPlatform Platform => platform;
        public NpcBrain Nyx => nyx;
        public PitRoom RoomAt(int floor) => rooms.TryGetValue(floor, out var r) ? r : null;
        /// <summary>Build the floors around another one (a scene's camera going down the shaft).</summary>
        public void ViewAround(int floor) => BuildAround(floor);
        /// <summary>Back to the hero's own floors after a scene looked elsewhere.</summary>
        public void ViewHero()
        {
            BuildAround(HeroFloor);
            if (spawnedFloor == HeroFloor && rooms.TryGetValue(HeroFloor, out var r)) r.ShowFigures(false);
        }
        /// <summary>The line under the clock once he has been gassed once (2026-11-07, the user): when the next gassing
        /// comes. Null when there's nothing to show (before the first gas, at the Bottom or floor 0, out of the Pit).</summary>
        public static string NextGasLine(Survival.GameClock clock)
        {
            var m = Current;
            if (m == null || m.World == null || clock == null || !m.World.GasSeen) return null;
            if (m.HeroFloor <= 0 || PitStory.Has(PitStory.Escaped)) return null;   // (at the Bottom too, 2026-11-08: the user missed it there)
            int nights = m.World.NightsToGas;
            int hours = Mathf.CeilToInt(24f - clock.Hour + 24f * (nights - 1));
            string left = hours >= 24 ? hours / 24 + " d " + hours % 24 + " h" : hours + " h";
            return "Next gas in " + left + "  (Day " + (clock.Day + nights) + ", 00:00)";
        }

        /// <summary>Put him on a floor (a gallery scene's setup).</summary>
        public void GoToFloor(int floor) { World.Data.heroFloor = floor; PlaceOnFloor(Hero.Current, floor, null); }
        /// <summary>The slab waiting at a floor with the day's food on it (a scene's setup).</summary>
        public void StagePlatform(int floor)
        {
            if (World.FoodOnPlatform() < 1f) World.LoadPlatform();
            platform.gameObject.SetActive(true);
            platform.transform.position = transform.position + new Vector3(0f, FloorY(floor), 0f);
            run = Run.Stopped; stopFloor = floor; stopTimer = World.Tuning.stopSeconds; rising = false;
            World.Data.platformFloor = floor;
            ContentsChanged();
        }
        /// <summary>Nyx, lying at the Bottom or up and following (a scene's setup).</summary>
        public NpcBrain EnsureNyx(bool up)
        {
            if (nyx == null) SpawnNyx(up ? SpotOnFloor(HeroFloor) : FloorCenter(World.Bottom) + PitRoom.NyxNest, up);
            return nyx;
        }
        /// <summary>The staff of floor 0 as they are now (living ones).</summary>
        public List<EnemyAI> Staff()
        {
            var list = new List<EnemyAI>();
            foreach (var e in EnemyAI.All) if (e != null && !e.IsDead && e.GetComponent<PitPrisoner>() == null && Mathf.Abs(e.transform.position.y - FloorCenter(0).y) < 2f) list.Add(e);
            return list;
        }
        public void SpawnStaffNow() { if (Staff().Count == 0) SpawnStaff(); }

        // ------------------------------------------------------------------ rooms

        /// <summary>The floors near <paramref name="center"/>: one above (the ceiling with its hole), two below (the drop).</summary>
        void BuildAround(int center)
        {
            var want = new HashSet<int>();
            for (int f = center - 1; f <= center + 2; f++) if (f >= 0 && f <= World.Bottom) want.Add(f);
            var gone = new List<int>();
            foreach (var kv in rooms) if (!want.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var f in gone) { Destroy(rooms[f].gameObject); rooms.Remove(f); }
            var look = new PitRoom.Look { stone = stone, rim = rim, scratch = scratch, lamp = lamp, figure = figure, groundLayer = groundLayer, wallLayer = wallLayer, interactLayer = interactLayer, manager = this };
            foreach (var f in want)
                if (!rooms.ContainsKey(f)) rooms[f] = f == 0 ? PitRoom.BuildCeiling(transform, World, look) : PitRoom.Build(transform, World, f, look);
            // the floors above only cast their shadow: the camera looks down through them into this one
            foreach (var kv in rooms)
                foreach (var r in kv.Value.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = kv.Key < center ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            viewFloor = center;
            ShowRope();   // Corvin's rope, if it hangs on a floor in view (PitManager.Rope)
            ClickableOnly(center);
        }

        /// <summary>Only the things on his own floor take a click (2026-11-07, the user: a click on the ground sometimes
        /// sent him somewhere else). The camera looks down through the floor above, so its bed, tap or wall writing caught
        /// the cursor ray before his own ground did (and the floor below's, through the hole), and he set off for them.</summary>
        void ClickableOnly(int floor)
        {
            foreach (var kv in rooms)
            {
                if (kv.Value == null) continue;
                foreach (var col in kv.Value.GetComponentsInChildren<Collider>(true))
                    if (col.gameObject.layer == interactLayer) col.enabled = kv.Key == floor;
            }
        }

        int viewFloor = -1;

        void RebuildNavMesh()
        {
            Physics.SyncTransforms();
            surface.BuildNavMesh();
        }

        /// <summary>A free spot on a floor's ground beside the hole (near <paramref name="near"/> if given).</summary>
        Vector3 SpotOn(int floor, Vector3? near)
        {
            var c = transform.position + new Vector3(0f, FloorY(floor), 0f);
            var want = near ?? c + PitRoom.Spread(new Vector3(-4.5f, 0f, -4.5f));
            want.y = c.y;
            return UnityEngine.AI.NavMesh.SamplePosition(want, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : want;
        }

        void PlaceOnFloor(Hero hero, int floor, Vector3? near)
        {
            PitScenes.SnapLight();
            BuildAround(floor);
            RebuildNavMesh();
            if (hero != null) GameSession.PlaceHero(SpotOn(floor, near), 45f);
            SpawnFloor(floor);
        }

        // ------------------------------------------------------------------ the day and the night

        void Update()
        {
            var s = GameSession.Current;
            if (World == null || s == null) return;
            if (Cinematics.Cutscene.Active) return;   // a scene holds the Pit still: the slab, its timer and the race wait
            if (wokenPending && !sleeping && !UI.DialogueWindow.IsOpen && Hero.Current != null && Hero.Current.IsAlive) { wokenPending = false; Cinematics.PitWokenScene.Play(); }
            while (s.Clock.Day > lastClockDay) { lastClockDay++; Night(); PitStory.CorvinDay(World); }
            PitHero.WaterSlow = !Aboard && World.KindOf(HeroFloor) == FloorKind.Flooded ? 0.7f : 1f;   // wading (2026-11-07)
            NyxTalkTick();
            PrisonerRopesTick();   // prisoners with ropes, seen by day (2026-11-07)
            RopeNotesTick();       // a rope he left that's gone (2026-11-08)
            HookRiderHurt();       // blows while he rides lengthen the stop (backlog 63)
            // Nyx mends in the dark at the Bottom, by the clock (so the time speed hurries it too)
            double nowMin = s.Clock.TotalMinutes;
            if (nyxLastMinute > 0 && nowMin > nyxLastMinute) PitStory.NyxMends(ref nyxCarry, (float)(nowMin - nyxLastMinute));
            nyxLastMinute = nowMin;
            // the slab within two floors above him (or at his floor): time back to its own pace, so it isn't missed
            // (2026-11-07, the user: fast until then, ×1 from about a minute before it's there)
            // (only while it comes down to him: waiting at the top after a run it stood one floor over floor 1 and kept
            // undoing the speed there, 2026-11-08)
            if (Core.GameSpeed.Factor > 1f && run == Run.Descending && !rising && !Aboard && platform != null && platform.gameObject.activeSelf)
            {
                float above = platform.transform.position.y - FloorCenter(HeroFloor).y;
                if (above > -1f && above <= FloorHeight * 2f + 1f) Core.GameSpeed.Reset();
            }
            PitScenes.Watch(this);
            switch (run)
            {
                case Run.Idle:
                    if (World.Data.lastRunDay != World.Data.day && s.Clock.Hour >= PlatformHour && s.Clock.Hour < 22f && HeroFloor != 0) StartRun();
                    break;
                case Run.Descending: Descend(); break;
                case Run.Stopped:
                    stopTimer -= Time.deltaTime;
                    Race();
                    if (stopTimer <= 0f) Leave();
                    break;
            }
            if (Aboard && !hopping && GameInput.MovePressed) RiderClick();
            TalkInput();   // left click: talk (PitManager.Talk)
        }

        void StartRun()
        {
            rising = false;
            World.LoadPlatform();
            // the first day of a lean or a feast run is noticed (PitWorld.SeasonOf)
            var season = World.SeasonOf(World.Data.day);
            if (World.SeasonTurns(World.Data.day) && season != PitWorld.Season.Normal)
                UIMessageEvent.Show(season == PitWorld.Season.Lean ? "Shouts from above: the slab is coming down light today." : "Shouts from above: the slab is coming down heavy today.", new Color(0.85f, 0.8f, 0.7f));
            int hf = HeroFloor;
            for (int f = 1; f < hf; f++) if (World.Stops(f)) World.EatAt(f);   // the floors above, out of sight
            platform.gameObject.SetActive(true);
            platform.transform.position = transform.position + new Vector3(0f, FloorY(hf) + FloorHeight * 2.2f, 0f);
            targetFloor = hf;
            run = Run.Descending;
            Core.GameSpeed.Reset();   // the slab sets off: time back to its own pace, so it is not missed (2026-11-07, the user)
            Audio.PitSounds.PlatformStart(platform.transform.position);
            ContentsChanged();
            UIMessageEvent.Show("Chains rattle somewhere above. The platform is coming down.", new Color(0.85f, 0.8f, 0.7f));
        }

        void Descend()
        {
            float goal = transform.position.y + FloorY(targetFloor);
            var p = platform.transform.position;
            p.y = Mathf.MoveTowards(p.y, goal, (rising ? RiseSpeed : Speed) * Time.deltaTime);
            platform.transform.position = p;
            Audio.PitSounds.PlatformMoving(p, rising ? RiseSpeed : Speed);
            if (Aboard)
            {
                int near = Mathf.Clamp(Mathf.RoundToInt(-(p.y - transform.position.y) / FloorHeight) + 1, rising ? 0 : 1, World.Bottom);
                if (near != viewFloor) BuildAround(near);
                // riding up, floor 0 is drawn as it comes into view, its staff at their work (backlog 66)
                if (rising && near <= 1 && spawnedFloor != 0 && !PitStory.Has(PitStory.Escaped)) SpawnFloor(0);
            }
            else if (!hopping && !rising && targetFloor > HeroFloor && p.y < transform.position.y + FloorY(HeroFloor) - FloorHeight * 1.5f)
            {
                FinishOutOfSight(HeroFloor + 1);   // gone below: the rest of today's run without us
                return;
            }
            else if (!hopping && rising && p.y > transform.position.y + FloorY(HeroFloor) + FloorHeight * 1.5f)
            {
                rising = false; World.Data.platformFloor = 0; platform.gameObject.SetActive(false); run = Run.Idle;   // gone up without him
                return;
            }
            if (Mathf.Approximately(p.y, goal)) Reached(targetFloor);
        }

        void Reached(int floor)
        {
            Audio.PitSounds.PlatformStop(platform.transform.position);
            if (rising)
            {
                run = Run.Stopped; stopFloor = floor; stopTimer = floor == 1 ? 6f : 9999f;   // a moment at floor 1 to get off; floor 0 is the top
                if (Aboard)
                {
                    World.Data.heroFloor = floor;
                    BuildAround(floor);
                    UIMessageEvent.Show(floor == 1 ? "Floor 1 — get off now, or ride on to the top." : "The top. Floor 0: light, heat, the smell of cooking. And guards.", new Color(0.85f, 0.8f, 0.7f));
                    // with Nyx, the way out starts once it has stopped and they've seen the kitchen (backlog 66)
                    if (floor == 0 && NyxCompanion.Current != null && !PitStory.Has(PitStory.Escaped)) StartCoroutine(EscapeOnceSeen());
                }
                return;
            }
            if (floor == HeroFloor || Aboard)
            {
                run = Run.Stopped; stopFloor = floor; raceTimer = 2f;
                stopTimer = Aboard && floor < World.Bottom ? RiderStop() : World.Tuning.stopSeconds;   // riding: 12 s, 8 s after five calm stops (backlog 63)
                stopStartedAt = Time.time; attackedThisStop = false;
                RidersAt(floor);
                ContentsChanged();
                World.Data.platformFloor = floor;
                if (Aboard)
                {
                    World.Data.heroFloor = floor;
                    BuildAround(floor);
                    // the floor's people come alive while it waits: the ones out for him can reach him from the rim (backlog 61)
                    if (floor < World.Bottom) SpawnFloor(floor);
                    UIMessageEvent.Show(floor >= World.Bottom ? "The Bottom." : "Floor " + floor + ". The platform stops — right-click the floor to step off.", new Color(0.85f, 0.8f, 0.7f));
                }
            }
            else FinishOutOfSight(floor);   // he stepped off earlier: the rest of the run without us
        }

        IEnumerator EscapeOnceSeen()
        {
            yield return new WaitForSeconds(1.5f);
            if (Aboard && HeroFloor == 0 && NyxCompanion.Current != null && !PitStory.Has(PitStory.Escaped) && !Cinematics.Cutscene.Active)
                Cinematics.PitEscapeScene.Play();
        }

        void Leave()
        {
            if (rising)
            {
                if (stopFloor == 1) { targetFloor = 0; run = Run.Descending; Audio.PitSounds.PlatformStart(platform.transform.position); }   // on up to floor 0
                return;
            }
            if (Aboard && spawnedFloor == stopFloor) DespawnAll();   // riding on: that floor's people are figures again
            World.EatAt(stopFloor);   // whoever lives there ate while it waited
            if (Aboard) calmStops = attackedThisStop ? 0 : calmStops + 1;   // (backlog 63: five calm stops in a row shorten them)
            if (stopFloor >= World.Bottom)
            {
                // the Bottom: it shudders, and goes back up fast, without stopping
                rising = true; targetFloor = 1; run = Run.Descending;
                Audio.PitSounds.PlatformJolt(platform.transform.position);
                if (HeroFloor >= World.Bottom || Aboard) UIMessageEvent.Show("The platform shudders — and starts up, fast.", new Color(0.85f, 0.8f, 0.7f));
                return;
            }
            int next = World.Bottom;
            for (int f = stopFloor + 1; f <= World.Bottom; f++) if (f == World.Bottom || World.Stops(f)) { next = f; break; }
            targetFloor = next;
            run = Run.Descending;
            Audio.PitSounds.PlatformStart(platform.transform.position);
        }

        void FinishOutOfSight(int from)
        {
            RidersOff();
            for (int f = from; f < World.Bottom; f++) if (World.Stops(f)) World.EatAt(f);
            World.Data.platformFloor = World.Bottom;
            platform.gameObject.SetActive(false);
            run = Run.Idle;
        }

        /// <summary>Midnight: the Pit's night. On gassing nights the hero wakes somewhere else.</summary>
        void Night()
        {
            if (run != Run.Idle && !Aboard && !rising) FinishOutOfSight(Mathf.Max(World.Data.platformFloor, HeroFloor) + 1);
            if (rising && !Aboard) { rising = false; run = Run.Idle; platform.gameObject.SetActive(false); }
            int before = HeroFloor;
            RidersOff();
            World.EndDay();
            ShowRope();            // a rope he left may have been taken in the night (2026-11-07)
            FloorItemsChanged();
            PitStory.NyxNight(World.Tuning);
            if (Survival.HeroPoison.Current != null) Survival.HeroPoison.Current.Cure(World.Tuning.poisonShedPerSleep);   // the night's sleep
            if (HeroFloor != before)
            {
                Core.GameSpeed.Reset();   // gassed: he wakes to time at its own pace (2026-11-07)
                if (Hero.Current != null) Audio.PitSounds.Gas(Hero.Current.transform.position);   // it comes down on his floor as he sleeps
                if (Aboard) { Aboard = false; if (Hero.Current != null) Hero.Current.transform.SetParent(heroParent, true); }
                run = Run.Idle; platform.gameObject.SetActive(false);
                PlaceOnFloor(Hero.Current, HeroFloor, null);
                if (NyxCompanion.Current != null && Hero.Current != null) NyxCompanion.Current.Land(companions, Hero.Current.transform.position - Hero.Current.transform.forward * 1.5f);
                UIMessageEvent.Show("A hiss, a sweet smell, nothing. You wake up somewhere else. Floor " + HeroFloor + ".", new Color(0.8f, 0.85f, 0.75f));
                // he gets up and finds the number (2026-11-06); asleep or in a scene, as soon as that's over (2026-11-07, the
                // user: the scene was lost when he'd gone to sleep himself)
                if (HeroFloor < World.Bottom) wokenPending = true;
            }
            else if (rooms.ContainsKey(HeroFloor))
            {
                // the living may have changed: rebuild the rooms in sight (stand-ins until step D)
                foreach (var r in rooms.Values) Destroy(r.gameObject);
                rooms.Clear();
                BuildAround(HeroFloor);
                RebuildNavMesh();
                SpawnFloor(HeroFloor);
            }
        }

        // ------------------------------------------------------------------ riding

        /// <summary>The platform is at his floor, or just leaving it (within reach below), and he isn't on it.</summary>
        public bool CanBoard
        {
            get
            {
                if (Aboard || hopping || platform == null || !platform.gameObject.activeSelf || Hero.Current == null || !Hero.Current.IsAlive) return false;
                float d = (transform.position.y + FloorY(HeroFloor)) - platform.Top;
                return d > -0.2f && d < 1.4f;
            }
        }

        public void Board(Hero hero)
        {
            if (!CanBoard || hero == null) return;
            StartCoroutine(Hop(hero, true, Vector3.zero));
        }

        /// <summary>Riding, he can't walk: a right-click on a sector opens it, on the floor at a stop steps off there.</summary>
        void RiderClick()
        {
            var cam = Camera.main;
            if (cam == null || Hero.Current == null) return;
            var ray = GameInput.MouseRay(cam);
            if (Physics.Raycast(ray, out var hitS, 200f, 1 << interactLayer, QueryTriggerInteraction.Ignore) && hitS.collider.TryGetComponent(out PitSector sec))
            {
                PitLootPanel.OpenSector(this, sec.Index);
                return;
            }
            if (run != Run.Stopped) return;
            if (!Physics.Raycast(ray, out var hit, 200f, 1 << groundLayer, QueryTriggerInteraction.Ignore)) return;
            if (Mathf.Abs(hit.point.y - (transform.position.y + FloorY(stopFloor))) > 1f) return;   // another floor's ground
            StartCoroutine(Hop(Hero.Current, false, hit.point));
        }

        public bool CanStepOff => Aboard && !hopping && run == Run.Stopped && Hero.Current != null && Hero.Current.IsAlive;

        /// <summary>Step off at the edge nearest where he stands on the platform.</summary>
        public void StepOffNearest()
        {
            if (!CanStepOff) return;
            var h = Hero.Current.transform.position - platform.transform.position; h.y = 0f;
            var edge = platform.transform.position + h.normalized * (PitRoom.HoleHalfX + 1f);
            StartCoroutine(Hop(Hero.Current, false, edge));
        }

        // ------------------------------------------------------------------ the sectors, the hands, the floor

        /// <summary>The platform waits at his floor and he stands beside it.</summary>
        public bool SectorsReachable => !Aboard && run == Run.Stopped && stopFloor == HeroFloor && platform != null && platform.gameObject.activeSelf;
        /// <summary>He can use a sector's window now (beside it at a stop, or riding).</summary>
        public bool CanUseSectors => (Aboard || SectorsReachable) && Hero.Current != null && Hero.Current.IsAlive;

        public void ContentsChanged()
        {
            Version++;
            if (platform != null) platform.ShowDishes(World.Data.platform);
        }

        public void HandsChanged()
        {
            Version++;
            UI.HandsOverride.Changed();
            PitHero.SyncWeapon(Hero.Current, World.Data);
            PitHero.SyncHands(Hero.Current, World.Data);
        }

        public void FloorItemsChanged()
        {
            Version++;
            if (rooms.TryGetValue(HeroFloor, out var r)) r.ShowFloorItems(World);
        }

        public void PutDown(bool main) => PutDown(main ? UI.HandPlace.Main : UI.HandPlace.Off);

        /// <summary>Put a hand's (or a pocket's) thing down: back on the platform if he rides it, else on the floor at his feet.</summary>
        public void PutDown(UI.HandPlace place)
        {
            var hero = Hero.Current;
            if (hero == null || PitHero.Busy) return;
            var it = PitItems.Drop(World.Data, place);
            if (it == null) return;
            if (Aboard)
            {
                var local = platform.transform.InverseTransformPoint(hero.transform.position);
                it.sector = (local.x < 0f ? 0 : 1) + 2 * Mathf.Clamp(Mathf.FloorToInt((local.z + PitPlatform.SizeZ / 2f) / (PitPlatform.SizeZ / 3f)), 0, 2);
                World.Data.platform.Add(it);
                ContentsChanged();
            }
            else
            {
                var local = hero.transform.position - (transform.position + new Vector3(0f, FloorY(HeroFloor), 0f));
                World.Data.floorItems.Add(new FloorItemData { floor = HeroFloor, x = local.x + hero.transform.forward.x * 0.5f, z = local.z + hero.transform.forward.z * 0.5f, item = it, droppedAt = GameSession.Current != null ? GameSession.Current.Clock.TotalMinutes : 0 });   // (untouched a while, 2026-11-07)
                FloorItemsChanged();
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Place);
            HandsChanged();
        }

        /// <summary>While it waits, the living of that floor take from it a portion at a time (whoever is quicker eats).</summary>
        void Race()
        {
            raceTimer -= Time.deltaTime;
            if (raceTimer > 0f) return;
            raceTimer = 3.5f;
            var here = new List<PrisonerData>();
            foreach (var p in World.Data.prisoners) if (p.alive && p.floor == stopFloor && !IsPresent(p)) here.Add(p);   // the present ones walk to it themselves
            if (here.Count == 0) return;
            var who = here[raceTurn++ % here.Count];
            var took = World.PrisonerTakesOne(who) ?? World.PrisonerGrabs(who, Random.value);   // food first, then what else lies there
            if (took == null) return;
            ContentsChanged();
            if (stopFloor == HeroFloor && Random.value < 0.35f)
                UIMessageEvent.Show(who.temper == 2 ? "Someone shoves in and grabs the " + PitItems.Name(took.id).ToLowerInvariant() + "." : "A hand darts out and takes some " + PitItems.Name(took.id).ToLowerInvariant() + ".", new Color(0.8f, 0.7f, 0.6f));
        }

        /// <summary>A short jump onto the platform (to its middle, toward his side) or off it (to the clicked spot).</summary>
        IEnumerator Hop(Hero hero, bool on, Vector3 offPoint)
        {
            hopping = true;
            var t = hero.transform;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            hero.Movement.Agent.enabled = false;
            if (on) { heroParent = t.parent; DespawnAll(); }
            else t.SetParent(heroParent, true);
            Vector3 a = t.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.45f)
            {
                Vector3 b;
                if (on)
                {
                    var toward = a - platform.transform.position; toward.y = 0f;
                    b = platform.transform.position + Vector3.ClampMagnitude(toward, 1.2f);
                }
                else b = SpotOn(stopFloor, offPoint);
                var p = Vector3.Lerp(a, b, x); p.y += Mathf.Sin(x * Mathf.PI) * 0.7f;
                t.position = p;
                var d = b - a; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d);
                yield return null;
            }
            Audio.PitSounds.Hop(t.position);
            if (on)
            {
                var toward = a - platform.transform.position; toward.y = 0f;
                t.position = platform.transform.position + Vector3.ClampMagnitude(toward, 1.2f);
                t.SetParent(platform.transform, true);
                Aboard = true;
                if (run == Run.Stopped && stopTimer > BoardedLeaveSeconds) stopTimer = BoardedLeaveSeconds;   // he's on: it goes in 12 s (2026-11-08, the user)
                if (NyxCompanion.Current != null) NyxCompanion.Current.Ride(platform.transform, platform.transform.position - (t.position - platform.transform.position).normalized * 1.2f);
                UIMessageEvent.Show("You're on the platform. It goes down — only down.", new Color(0.85f, 0.8f, 0.7f));
            }
            else
            {
                Aboard = false;
                World.Data.heroFloor = stopFloor;
                PlaceOnFloor(hero, stopFloor, offPoint);
                if (NyxCompanion.Current != null) NyxCompanion.Current.Land(companions, hero.transform.position - hero.transform.forward * 1.4f);
            }
            hopping = false;
        }

        // ------------------------------------------------------------------ the hero's floor, played out

        static bool IsPresent(PrisonerData p)
        {
            foreach (var pp in PitPrisoner.Present) if (pp != null && pp.Data == p) return true;
            return false;
        }

        /// <summary>His floor's living as prisoners, rats by the zone (the floors only seen keep their stand-ins).</summary>
        void SpawnFloor(int floor)
        {
            DespawnAll();
            spawnedFloor = floor;
            if (enemyPrefab == null || prisonerDef == null) return;
            if (rooms.TryGetValue(floor, out var room)) room.ShowFigures(false);
            if (floor == 0) { SpawnStaff(); return; }
            if (floor >= World.Bottom)
            {
                if (!PitStory.Has(PitStory.BottomReached)) { PitStory.Mark(PitStory.BottomReached); PitStory.TurnIn(PitStory.QuestBottom); UIMessageEvent.Show("The Bottom. Black water, the last links of the chains — and someone breathing in the dark.", new Color(0.75f, 0.72f, 0.85f)); }
                if (!PitStory.Has(PitStory.NyxUp)) SpawnNyx(FloorCenter(floor) + PitRoom.NyxNest, false);
            }
            if (floor == 1 && !PitStory.CorvinAlive(World) && !PitStory.Has(PitStory.CorvinGone))
            {
                // he went in the night, unfed: what's left of him by the wall (and his rope, if he still had it)
                PitStory.Mark(PitStory.CorvinGone);
                if (!PitStory.Has(PitStory.GotRope)) DropOnFloor(1, FloorCenter(1) + new Vector3(-PitRoom.RoomHalf + 1.6f, 0f, PitRoom.RoomHalf - 2f), new DishData { id = PitItems.Rope, portions = 1f, sector = -1 });
                UIMessageEvent.Show("Old Corvin Ash is gone. The guards took him in the night. Only his things are left by the wall.", new Color(0.75f, 0.7f, 0.65f));
            }
            foreach (var p in World.Data.prisoners)
            {
                if (!p.alive || p.floor != floor) continue;
                if (p.id == PitWorld.CorvinId)
                {
                    PitStory.CorvinDay(World);
                    if (corvinNpc != null) { var c = NpcSpawner.Spawn(corvinNpc, actors, SpotOnFloor(floor)); c.Direct(true); }
                    continue;
                }
                var def = p.temper == 2 || !string.IsNullOrEmpty(p.mainHand) ? (killerDef != null ? killerDef : prisonerDef) : prisonerDef;
                PitPrisoner.Spawn(this, p, enemyPrefab, def, SpotOnFloor(floor), actors, staging);
            }
            // the creatures, by the zone (the day and floor pick how many): rats from the Drip down, centipedes in the wet
            // and the rot, bats in the dark of the Hungry and the Bottom; blind fish in the Bottom's pools
            var zone = World.Zone(floor);
            var rng = new Dungeon.SeededRandom(World.Data.seed, "pit/rats:" + World.Data.day + ":" + floor);
            bool bottom = floor >= World.Bottom;
            int rats = bottom ? 0 : zone == PitZone.Ledge ? (rng.Chance(0.2f) ? 1 : 0) : zone == PitZone.Drip ? rng.RangeInclusive(0, 1) : zone == PitZone.Rot ? rng.RangeInclusive(1, 3) : rng.RangeInclusive(0, 2);
            int centipedes = bottom || zone == PitZone.Ledge ? 0 : zone == PitZone.Drip ? (rng.Chance(0.4f) ? 1 : 0) : zone == PitZone.Rot ? rng.RangeInclusive(0, 2) : rng.RangeInclusive(0, 1);
            int bats = bottom ? rng.RangeInclusive(1, 3) : zone == PitZone.Hungry ? rng.RangeInclusive(0, 2) : 0;
            for (int i = 0; i < rats; i++) SpawnCreature(ratDef, floor, rng, Audio.PitSounds.Creature.Rat, 1f, 0.15f);              // a mouthful, and not a clean one
            for (int i = 0; i < centipedes; i++) SpawnCreature(centipedeDef, floor, rng, Audio.PitSounds.Creature.Centipede, 0.5f, 0.4f);   // venom all through it
            for (int i = 0; i < bats; i++) SpawnCreature(batDef, floor, rng, Audio.PitSounds.Creature.Bat, 0.6f, 0.2f);
            if (bottom && rooms.TryGetValue(floor, out var deep) && deep.Pools != null)
            {
                if (fishDay != World.Data.day) { fishDay = World.Data.day; fishCaught = 0; }
                for (int i = fishCaught; i < deep.Pools.Count; i++)
                    PitFish.Spawn(this, actors, deep.transform.TransformPoint(deep.Pools[i]) + Vector3.up * 0.02f, 0.45f, interactLayer, () => fishCaught++);
            }
        }

        // the fish a day's pools still hold (one each; a caught one is back tomorrow)
        int fishDay = -1, fishCaught;

        /// <summary>One prisoner onto his floor now (a caged one let out, 2026-11-07).</summary>
        public PitPrisoner SpawnOne(PrisonerData p, Vector3 at)
        {
            if (enemyPrefab == null || prisonerDef == null || p == null) return null;
            var def = p.temper == 2 || !string.IsNullOrEmpty(p.mainHand) ? (killerDef != null ? killerDef : prisonerDef) : prisonerDef;
            return PitPrisoner.Spawn(this, p, enemyPrefab, def, at, actors, staging);
        }

        void SpawnCreature(EnemyDefinition def, int floor, Dungeon.SeededRandom rng, Audio.PitSounds.Creature voice, float meat, float poison)
        {
            if (def == null) return;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, def, SpotOnFloor(floor), rng.Range(0f, 360f), actors, staging);
            PitCreatureVoice.Attach(e, voice);
            e.GetComponent<Combat.Damageable>().Died += () => StartCoroutine(CreatureBody(e, meat, poison));
        }

        System.Collections.IEnumerator CreatureBody(EnemyAI e, float meat, float poison)
        {
            yield return null;
            if (e == null) yield break;
            if (e.TryGetComponent(out Interaction.Corpse c)) Destroy(c);
            PitBody.Attach(e.gameObject, this, null, meat, poison);
        }

        void DespawnAll()
        {
            for (int i = actors.childCount - 1; i >= 0; i--) Destroy(actors.GetChild(i).gameObject);
            PitPrisoner.Present.Clear();
            if (spawnedFloor >= 0 && rooms.TryGetValue(spawnedFloor, out var room)) room.ShowFigures(true);
            spawnedFloor = -1;
        }

        public void PrisonerDied(PitPrisoner p)
        {
            Version++;
            if (Hero.Current != null && p.Data.floor == HeroFloor && Vector3.Distance(Hero.Current.transform.position, p.transform.position) < 12f)
                UIMessageEvent.Show(p.Data.id == PitWorld.CorvinId ? "Old Corvin Ash is dead." : "A prisoner lies still.", new Color(0.75f, 0.7f, 0.65f));
        }

        /// <summary>The platform waits at this floor right now.</summary>
        public bool PlatformAt(int floor) => run == Run.Stopped && stopFloor == floor && platform != null && platform.gameObject.activeSelf;

        public Vector3 FloorCenter(int floor) => transform.position + new Vector3(0f, FloorY(floor), 0f);

        /// <summary>A random free spot on a floor, away from the hole.</summary>
        public Vector3 SpotOnFloor(int floor)
        {
            for (int i = 0; i < 8; i++)
            {
                var v = new Vector3(Random.Range(-PitRoom.RoomHalf + 1f, PitRoom.RoomHalf - 1f), 0f, Random.Range(-PitRoom.RoomHalf + 1f, PitRoom.RoomHalf - 1f));
                if (Mathf.Abs(v.x) < PitRoom.HoleHalfX + 0.8f && Mathf.Abs(v.z) < PitRoom.HoleHalfZ + 0.8f) continue;
                return SpotOn(floor, FloorCenter(floor) + v);
            }
            return SpotOn(floor, null);
        }

        /// <summary>A place at the hole's edge (to take from the platform), on the side nearest <paramref name="near"/>.</summary>
        public Vector3 RimSpot(int floor, Vector3 near)
        {
            var c = FloorCenter(floor);
            var d = near - c;
            float rx = PitRoom.HoleHalfX + 0.55f, rz = PitRoom.HoleHalfZ + 0.55f;
            var v = Mathf.Abs(d.x) / rx > Mathf.Abs(d.z) / rz ? new Vector3(Mathf.Sign(d.x) * rx, 0f, Mathf.Clamp(d.z + Random.Range(-1f, 1f), -rz + 0.5f, rz - 0.5f))
                                                              : new Vector3(Mathf.Clamp(d.x + Random.Range(-1f, 1f), -rx + 0.5f, rx - 0.5f), 0f, Mathf.Sign(d.z) * rz);
            return c + v;
        }

        /// <summary>A place against the wall nearest <paramref name="near"/> (the tally marks).</summary>
        public Vector3 WallSpot(int floor, Vector3 near)
        {
            var c = FloorCenter(floor);
            var d = near - c;
            float w = PitRoom.RoomHalf - 0.7f;
            var v = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x) * w, 0f, Mathf.Clamp(d.z, -w, w)) : new Vector3(Mathf.Clamp(d.x, -w, w), 0f, Mathf.Sign(d.z) * w);
            return c + v;
        }

        public PitBody BodyNear(int floor, Vector3 pos)
        {
            PitBody best = null; float bd = float.MaxValue;
            foreach (var b in FindObjectsByType<PitBody>(FindObjectsSortMode.None))
            {
                if (b.Meat <= 0.001f || Mathf.Abs(b.transform.position.y - FloorCenter(floor).y) > 2f) continue;
                float d = (b.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        public FloorItemData ItemNear(int floor, Vector3 pos, float radius, System.Func<FloorItemData, bool> wants = null)
        {
            var c = FloorCenter(floor);
            foreach (var fi in World.Data.floorItems)
                if (fi.floor == floor && !PitItems.IsEmpty(fi.item) && (c + new Vector3(fi.x, 0f, fi.z) - pos).sqrMagnitude < radius * radius && (wants == null || wants(fi))) return fi;
            return null;
        }

        /// <summary>Game minutes a thing put down lies untouched (2026-11-07, the user: not snatched at once): about half a
        /// minute to a minute of real time at ×1.</summary>
        public const double DroppedWaitMinutes = 60;
        public bool LongDown(FloorItemData fi)
        {
            var s = GameSession.Current;
            return fi.droppedAt <= 0 || s == null || s.Clock.TotalMinutes - fi.droppedAt >= DroppedWaitMinutes;
        }

        public Vector3 FloorPoint(FloorItemData fi) => FloorCenter(fi.floor) + new Vector3(fi.x, 0f, fi.z);

        /// <summary>Something falls to a floor (a dead man's hands).</summary>
        public void DropOnFloor(int floor, Vector3 worldPos, DishData item)
        {
            var local = worldPos - FloorCenter(floor);
            var s = GameSession.Current;
            World.Data.floorItems.Add(new FloorItemData { floor = floor, x = local.x, z = local.z, item = item, droppedAt = s != null ? s.Clock.TotalMinutes : 0 });
            FloorItemsChanged();
        }

        // ------------------------------------------------------------------ Rat Sense

        /// <summary>For a while, everything edible or drinkable in sight shows a mark: green clean, red poisoned (the dead
        /// always red).</summary>
        public void RevealPoison(float seconds)
        {
            int n = 0;
            // only his own floor (2026-11-07, the user: the floor above's food showed through the hole): the slab only
            // while it stands at his floor or he rides it
            float floorY = FloorCenter(HeroFloor).y;
            if (platform != null && platform.gameObject.activeSelf && (Aboard || Mathf.Abs(platform.transform.position.y - floorY) < 1.5f))
                foreach (var kv in platform.Shown) if (kv.Key != null && kv.Value != null && Edible(kv.Value.id)) { Mark(kv.Key.transform, kv.Value.poison > 0.001f, seconds); n++; }
            foreach (var fi in FindObjectsByType<PitFloorItem>(FindObjectsSortMode.None))
                if (fi.Data != null && fi.Data.floor == HeroFloor && Edible(fi.Data.item.id)) { Mark(fi.transform, fi.Data.item.poison > 0.001f, seconds); n++; }
            foreach (var b in FindObjectsByType<PitBody>(FindObjectsSortMode.None))
                if (b.Meat > 0.001f && Mathf.Abs(b.transform.position.y - FloorCenter(HeroFloor).y) < 3f) { Mark(b.transform, true, seconds); n++; }
            // what the floor-mates carry (2026-11-07, the user): a mark over the head of anyone holding food; the dead's
            // meat red, anything else green
            foreach (var pp in PitPrisoner.Present)
            {
                if (pp == null || pp.Data == null || !pp.Data.alive || pp.Data.floor != HeroFloor) continue;
                string food = Edible(pp.Data.offHand) ? pp.Data.offHand : Edible(pp.Data.mainHand) ? pp.Data.mainHand : null;
                if (food == null) continue;
                Mark(pp.transform, food == PitItems.Corpse, seconds, 2.3f); n++;
            }
            UIMessageEvent.Show(n == 0 ? "You sniff the air. Nothing to eat here." : "You sniff the air. Green is clean; red will sicken you.", new Color(0.75f, 0.85f, 0.6f));
        }

        /// <summary>Something to eat or drink (what Rat Sense smells; not a weapon, a scroll, a cure).</summary>
        static bool Edible(string id) => !string.IsNullOrEmpty(id) && (PitItems.UseOf(id) == PitUse.Eat || PitItems.UseOf(id) == PitUse.Drink);

        void Mark(Transform on, bool poisoned, float seconds, float up = 0.45f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.name = "Rat Sense";
            g.transform.SetParent(on, false);
            var lossy = on.lossyScale;
            g.transform.localScale = new Vector3(0.16f / Mathf.Max(0.01f, lossy.x), 0.16f / Mathf.Max(0.01f, lossy.y), 0.16f / Mathf.Max(0.01f, lossy.z));
            g.transform.position = on.position + Vector3.up * up;
            var r = g.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = new Material(VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 1f));
            m.SetColor("_BaseColor", poisoned ? new Color(1f, 0.2f, 0.15f, 0.95f) : new Color(0.35f, 1f, 0.35f, 0.95f));
            r.sharedMaterial = m;
            Destroy(m, seconds + 0.1f);
            Destroy(g, seconds);
        }

        // ------------------------------------------------------------------ Nyx, floor 0, the way out

        /// <summary>Nyx at the Bottom: lying in her nest (talk to her; feed her), or — once she's up — following him.</summary>
        void SpawnNyx(Vector3 at, bool up)
        {
            if (nyxNpc == null) return;
            if (nyx != null) return;
            nyx = NpcSpawner.Spawn(nyxNpc, companions, at, up);
            nyx.Direct(true, up);
            if (up) NyxCompanion.Take(nyx);
            else
            {
                // sitting on the ground in her nest, her back to the corner, facing into the dark; only her eyes show
                var a = nyx.Agent; if (a != null) a.enabled = false;
                nyx.transform.position = at;
                var toMiddle = FloorCenter(World.Bottom) - at; toMiddle.y = 0f;
                if (toMiddle.sqrMagnitude > 0.01f) nyx.transform.rotation = Quaternion.LookRotation(toMiddle);
                var vis = nyx.transform.Find("Visual");
                var anim = nyx.GetComponentInChildren<Animator>();
                if (Player.AnimCue.Has(anim, "SitFloor")) anim.SetTrigger("SitFloor");   // on the floor, as she is
                else { if (anim != null) anim.SetTrigger("Sit"); if (vis != null) vis.localPosition = new Vector3(0f, -0.42f, 0.15f); }   // the chair-sit, lowered to the floor
                PitScenes.Eyes(nyx.transform, PitStory.Has(PitScenes.LampLit) ? 0f : 1f);   // the eyes show only while it's dark by her
            }
        }

        /// <summary>Clean and fed, she stands (her scene: <see cref="Cinematics.NyxStandsScene"/>, which then calls <see cref="NyxUp"/>).</summary>
        public void NyxStood()
        {
            if (nyx == null) return;
            if (Cinematics.CutsceneGallery.Active) { NyxUp(); return; }
            Cinematics.NyxStandsScene.Play();
        }

        /// <summary>On her feet: from here she goes where he goes.</summary>
        public void NyxUp()
        {
            if (nyx == null) return;
            var vis = nyx.transform.Find("Visual");
            if (vis != null) { vis.localRotation = Quaternion.identity; vis.localPosition = Vector3.zero; }
            var anim = nyx.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetTrigger("Stand");
            var a = nyx.Agent;
            if (a != null && !a.enabled) { a.enabled = true; if (a.isOnNavMesh) a.Warp(nyx.transform.position); }
            NyxCompanion.Take(nyx);
        }

        /// <summary>Floor 0's staff: guards and cooks. Alone, he hasn't a chance (they're many, and fresh); with Nyx at his
        /// back it's a fight — mostly hers.</summary>
        void SpawnStaff()
        {
            PitStory.Mark(PitStory.Floor0);
            if (guardDef == null) return;
            bool alone = NyxCompanion.Current == null;
            var spots = new[] { new Vector3(4.6f, 0f, -3.4f), new Vector3(5.5f, 0f, -5.5f), new Vector3(-2f, 0f, 5.5f), new Vector3(3f, 0f, 3f), new Vector3(-5f, 0f, 0f) };
            for (int s = 0; s < spots.Length; s++) spots[s] = PitRoom.Spread(spots[s]);   // laid out for the old 14 m room
            for (int i = 0; i < spots.Length; i++)
            {
                var template = i < 3 || cookDef == null ? guardDef : cookDef;
                var def = Instantiate(template);
                if (alone) { def.maxHealth *= 3f; def.attackDamage *= 3f; }   // one man against the whole kitchen
                var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, def, FloorCenter(0) + spots[i], 0f, actors, staging);
                e.gameObject.AddComponent<DestroyDefinition>().def = def;
            }
            UIMessageEvent.Show(alone ? Ashvale.World.HeroPronouns.Fill("\u201COne of them got out! Kill {him}!\u201D") : "\u201CWho let — \u201D Nyx is already moving.", new Color(0.9f, 0.6f, 0.5f));
        }

        /// <summary>Living staff on floor 0.</summary>
        public int StaffAlive
        {
            get
            {
                int n = 0;
                foreach (var e in EnemyAI.All) if (e != null && !e.IsDead && e.GetComponent<PitPrisoner>() == null && Mathf.Abs(e.transform.position.y - FloorCenter(0).y) < 2f) n++;
                return n;
            }
        }

        /// <summary>Out through the staff door: the chapter's end (saved, the card, then what comes next).</summary>
        public void Escape()
        {
            PitStory.Mark(PitStory.Escaped);
            var s = GameSession.Current;
            PitStory.TurnIn(PitStory.QuestEscape);
            PitStory.Mark(PitStory.Done);
            if (s != null) s.SaveAtChapterEnd();
            UI.StoryScreen.ShowChapterSixEnding();
        }
    }
}
