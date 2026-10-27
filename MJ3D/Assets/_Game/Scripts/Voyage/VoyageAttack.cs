using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Voyage
{
    /// <summary>
    /// The fourth night at sea. As the dusk comes on the full moon rises, fog closes round the ship and the ghost galleon
    /// grinds alongside; both ships stop; a plank comes down and the fishmen come across. Three waves while the light
    /// lasts (the clock holds at dusk until the third is beaten: a few, then more, then the frenzied ones with their
    /// tricks). Then full night — and their champion leaps across (<see cref="FishmanBoss"/>). Beaten down to the last
    /// tenth, something hits the Kittiwake from below: the kraken (<see cref="Kraken"/>). Hold on for a minute while it
    /// tears her apart; then the last sailor standing tells you the only way off is the ghost ship. Cross the plank:
    /// she goes down, and the galleon slides back into the fog with you aboard — the end of Chapter III.
    /// Dying anywhere in it starts again from the first wave.
    /// </summary>
    public class VoyageAttack : MonoBehaviour
    {
        public enum Phase { Calm, Intro, Waves, Nightfall, BossIntro, Boss, KrakenIntro, Hold, Escape, Ending, Done, Abandon, Capsize, Drowned }

        public const string Begun = "ch3_attack_begun", Done = "ch3_chapter_done";
        /// <summary>The champion went over the side: a fall from here starts again at the kraken.</summary>
        public const string KrakenBegun = "ch3_kraken_begun", CrewDeadKey = "ch3_crew_dead";
        /// <summary>Who came across the plank with you (Chapter IV): crew index, plus "ch3_buddy_id:&lt;npc id&gt;" and
        /// "ch3_buddy_role:mage" / "ch3_buddy_role:fighter:&lt;weapon item id&gt;" flags.</summary>
        public const string BuddyKey = "ch3_buddy";
        /// <summary>The NavMesh area of the boarding plank (built-in "Jump"): fishmen cross it, the Kittiwake's crew never do.</summary>
        public const int PlankArea = 2;
        /// <summary>Arms to cut down while you hold her, or she rolls over.</summary>
        public const int ArmsToKill = 3;
        public const float DuskHold = 19.2f, NightHour = 22.2f, HoldSeconds = 60f;
        static readonly int[] WaveSize = { 6, 10, 8 };

        public static VoyageAttack Current { get; private set; }
        public static bool Running => Current != null && Current.phase != Phase.Calm && Current.phase != Phase.Done;
        public static Phase State => Current != null ? Current.phase : Phase.Calm;
        /// <summary>Lanterns dropped on deck, spent bodies: cleared on a restart.</summary>
        public static readonly List<GameObject> Litter = new List<GameObject>();

        public ShipRig Ghost { get; private set; }
        public FishmanBoss Boss { get; private set; }
        public Kraken Kraken { get; private set; }
        public ShipWreckage Wreck { get; private set; }
        public Transform Plank { get; private set; }
        public CrewMember Survivor { get; private set; }
        /// <summary>The survivor ran the plank in the captain's cutscene: he waits on the galleon's deck.</summary>
        public bool SurvivorAcross { get; private set; }
        /// <summary>Seconds you have to get across the plank once the captain has called it (nothing on screen counts them).</summary>
        public const float EscapeSeconds = 20f;
        float escapeEnd;

        Phase phase = Phase.Calm;
        int wave;
        readonly List<EnemyAI> live = new List<EnemyAI>();
        readonly Dictionary<EnemyDefinition, EnemyDefinition> scaled = new Dictionary<EnemyDefinition, EnemyDefinition>();
        Transform root, staging;
        VoyageFog fog;
        float holdEnd, nextTarget;
        bool waveSpawning;

        static GameSession S => GameSession.Current;
        static VoyageManager V => VoyageManager.Current;

        void Awake()
        {
            Current = this;
            root = new GameObject("Boarders").transform; root.SetParent(transform, false);
            var st = new GameObject("Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            DayNightLighting.FullMoon = 0f;
            UI.BossBar.Expedition = null;
            UI.BossBar.ScriptedOn = false;
            Litter.Clear();
            if (Hero.Current != null && Hero.Current.Movement != null && Hero.Current.Movement.Agent != null) Hero.Current.Movement.Agent.areaMask = NavMesh.AllAreas;
        }

        IEnumerator Start()
        {
            fog = new GameObject("Voyage Fog").AddComponent<VoyageFog>();
            fog.transform.SetParent(transform, false);
            yield return null; yield return null;
            var s = S;
            if (s != null && s.Flags.Has(Begun) && !s.Flags.Has(Done))
            {
                // back from a fall: the galleon's alongside, the plank is down
                SetTheStage(true);
                if (s.Flags.Has(KrakenBegun))
                {
                    // ...the boss is beaten, the ones who fell in the waves are gone — again from the moment he goes over
                    int dead = s.Flags.Number(CrewDeadKey, 0);
                    HoldClock(NightHour);
                    yield return new WaitForSeconds(0.8f);
                    // everyone who was still standing when he went over stands again (whatever the fall did to them)
                    foreach (var n in V.Crew)
                    {
                        var cm = n != null ? n.GetComponent<CrewMember>() : null;
                        if (cm == null) continue;
                        bool lost = (dead & (1 << cm.index)) != 0;
                        cm.gameObject.SetActive(!lost);
                        if (!lost) { cm.Restore(V.OnDeck(VoyageMap.DayPost[cm.index % VoyageMap.DayPost.Length])); cm.Fight(true, cm.Captain ? 2400f : 1400f + 100f * (cm.index % 3)); }
                    }
                    BossLanded(V.OnDeck(new Vector3(-2f, 2f, 0f)));
                    BossBeaten(dead);
                    yield break;
                }
                // ...again from the first wave
                yield return new WaitForSeconds(1.2f);
                StartWaves();
            }
        }

        void Update()
        {
            if (phase != Phase.Hold && UI.BossBar.ScriptedOn) UI.BossBar.ScriptedOn = false;
            var s = S;
            if (s == null || s.Clock == null || V == null || V.Ship == null) return;
            float hour = s.Clock.Hour;
            switch (phase)
            {
                case Phase.Calm:
                    if (Cinematics.Cutscene.Active || s.IsTraveling || Hero.Current == null || !Hero.Current.IsAlive) return;
                    int day = VoyageManager.VoyageDay;
                    if ((day == 4 && hour >= CoastTime.DuskStart + 0.35f) || day >= 5) BeginIntro();
                    break;
                case Phase.Waves:
                    HoldClock(DuskHold);
                    Target();
                    if (!waveSpawning && AllDown()) StartCoroutine(WaveCleared());
                    break;
                case Phase.Boss:
                    HoldClock(NightHour);
                    Target();
                    AllDown();   // (sinks the boss's helpers as they fall)
                    break;
                case Phase.Hold:
                case Phase.Escape:
                    HoldClock(NightHour + 0.3f);
                    Target();
                    AllDown();
                    if (phase == Phase.Hold) HoldUpdate();
                    else EscapeUpdate();
                    break;
                case Phase.Abandon:
                case Phase.Capsize:
                case Phase.Drowned:
                    HoldClock(NightHour + 0.3f);
                    break;
            }
            DayNightLighting.FullMoon = phase == Phase.Calm || phase == Phase.Done ? Mathf.MoveTowards(DayNightLighting.FullMoon, 0f, Time.deltaTime * 0.3f) : 1f;
        }

        void HoldClock(float h)
        {
            var c = S.Clock;
            if (c.Hour > h + 0.01f || c.Hour < CoastTime.DayStart)
            {
                double dayStart = (c.Day - (c.Hour < CoastTime.DayStart ? 2 : 1)) * Survival.GameClock.MinutesPerDay;
                c.SetTotalMinutes(dayStart + h * 60.0);
            }
        }

        // ---------------- the moon comes up ----------------

        void BeginIntro()
        {
            phase = Phase.Intro;
            var c = S.Clock;
            if (c.Hour > CoastTime.DuskStart + 0.6f || c.Hour < CoastTime.DayStart) HoldClock(CoastTime.DuskStart + 0.4f);
            fog.Amount = 0f;
            SpawnGhost(VoyageMap.GhostFar);
            Cinematics.VoyageCutscenes.PlayGhostShip();
        }

        /// <summary>The galleon (walkable: her crew have to cross from her deck), wherever the intro wants her first.</summary>
        void SpawnGhost(Vector3 at)
        {
            if (Ghost != null) return;
            Ghost = ShipRig.Spawn(V.ghostModel != null ? V.ghostModel : V.shipModel, transform, at, VoyageMap.ShipYaw, true, V.ghostModel == null, "Ghost Galleon");
        }

        /// <summary>Called by the intro cutscene's end (and after a fall): everything in place for the fight.</summary>
        public void SetTheStage(bool restart)
        {
            V.SetSailing(false);
            // the hero can't walk across to the galleon: only the plank's own crossing, once the captain says go
            var h = Hero.Current;
            if (h != null) h.Movement.Agent.areaMask = NavMesh.AllAreas & ~(1 << PlankArea);
            fog.Amount = 1f;
            EnsureMoon();
            SpawnGhost(VoyageMap.GhostPos);
            Ghost.transform.SetPositionAndRotation(VoyageMap.GhostPos, Quaternion.Euler(0f, VoyageMap.ShipYaw, 0f));
            Ghost.BuildNavMesh();
            LayPlank();
            if (Wreck == null) Wreck = gameObject.AddComponent<ShipWreckage>();
            Wreck.Build(V);
            HoldClock(DuskHold);
            // the crew drop their lanterns and arm themselves
            for (int i = 0; i < V.Crew.Count; i++)
            {
                var cm = V.Crew[i] != null ? V.Crew[i].GetComponent<CrewMember>() : null;
                if (cm == null) continue;
                if (restart) cm.Restore(V.OnDeck(VoyageMap.DayPost[cm.index % VoyageMap.DayPost.Length]));
                cm.Fight(true, cm.Captain ? 2400f : 1400f + 100f * (cm.index % 3));
                cm.Spared = cm.Captain;
            }
            if (restart)
            {
                foreach (var g in Litter) if (g != null) Destroy(g);
                Litter.Clear();
                foreach (var e in live) if (e != null) Destroy(e.gameObject);
                live.Clear();
            }
        }

        void LayPlank()
        {
            if (Plank != null) return;
            Vector3 a = V.OnDeck(VoyageMap.PlankFoot);
            Vector3 b = Ghost.transform.TransformPoint(ShipRig.B(VoyageMap.GhostPlankFoot.x, VoyageMap.GhostPlankFoot.y, VoyageMap.GhostPlankFoot.z));
            if (NavMesh.SamplePosition(b, out var hit, 3f, NavMesh.AllAreas)) b = hit.position;
            var go = new GameObject("Boarding Plank");
            go.transform.SetParent(transform, false);
            Plank = go.transform;
            Vector3 mid = (a + b) * 0.5f + Vector3.up * 0.45f;
            go.transform.position = mid;
            Vector3 d = b - a;
            go.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(board.GetComponent<Collider>());
            board.name = "Board";
            board.transform.SetParent(go.transform, false);
            board.transform.localScale = new Vector3(2.0f, 0.14f, d.magnitude + 2.6f);
            var m = new Material(Core.ShaderLibrary.Lit); m.SetColor("_BaseColor", new Color(0.2f, 0.19f, 0.16f)); m.SetFloat("_Smoothness", 0.1f);
            board.GetComponent<Renderer>().sharedMaterial = m;
            for (int i = -1; i <= 1; i += 2)
            {
                var cleat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cleat.GetComponent<Collider>());
                cleat.transform.SetParent(go.transform, false);
                cleat.transform.localPosition = new Vector3(0f, 0.08f, i * (d.magnitude * 0.5f + 0.9f));
                cleat.transform.localScale = new Vector3(2.1f, 0.12f, 0.16f);
                cleat.GetComponent<Renderer>().sharedMaterial = m;
            }
            // fishmen walk it (a NavMesh link between the two decks); the hero only once it's time to go
            var link = go.AddComponent<NavMeshLink>();
            link.startPoint = go.transform.InverseTransformPoint(a);
            link.endPoint = go.transform.InverseTransformPoint(b);
            link.width = 1.8f; link.bidirectional = true; link.costModifier = 1f;
            link.area = PlankArea;   // the crew's agents leave this area out: they hold their own deck
            link.UpdateLink();
            var cross = go.AddComponent<PlankCrossing>();
            cross.onKittiwake = a; cross.onGhost = b;
            go.layer = Layers.Interactable;
            var col = go.AddComponent<BoxCollider>(); col.size = new Vector3(2.2f, 0.5f, d.magnitude + 2.6f);
        }

        // ---------------- three waves in the dusk ----------------

        /// <summary>The intro is over: from here, a fall starts again at the first wave.</summary>
        public void StartWaves()
        {
            var s = S;
            phase = Phase.Waves;
            wave = 0;
            s.Flags.Set(Begun, true);
            if (s.Quests.StateOf(VoyageQuests.Boarders) == Quests.QuestState.Unavailable) s.StartQuest(VoyageQuests.Boarders);
            s.TakeCoastCheckpoint();
            StartCoroutine(SpawnWave(0));
        }

        EnemyDefinition Scaled(EnemyDefinition def, bool frenzied)
        {
            if (def == null) return null;
            if (scaled.TryGetValue(def, out var d) && d != null && (d.displayName.StartsWith("Frenzied") == frenzied)) return d;
            d = Instantiate(def); d.name = def.name;
            float k = 1f + 0.2f * 8f;   // every Saltreach job done: as hard as the last nights in the town
            d.maxHealth *= k; d.attackDamage *= k;
            d.relentless = true; d.leashRange = 200f; d.aggroRange = 30f;
            if (frenzied) { d.maxHealth *= FishmanTide.MoonHealth; d.attackDamage *= FishmanTide.MoonDamage; d.moveSpeed *= FishmanTide.MoonSpeed; d.displayName = "Frenzied " + def.displayName; }
            scaled[def] = d;
            return d;
        }

        IEnumerator SpawnWave(int w)
        {
            waveSpawning = true;
            wave = w;
            yield return new WaitForSeconds(w == 0 ? 0.5f : 1.5f);
            UIMessageEvent.Warn(w == 0 ? "They're coming across the plank!" : w == 1 ? "More of them — the galleon's deck is crawling!" : "The frenzied ones — eyes like lamps!");
            int n = WaveSize[w];
            bool frenzied = w == 2;
            var def = Scaled(frenzied && V.deepFishman != null ? V.deepFishman : V.fishman, frenzied);
            for (int i = 0; i < n; i++)
            {
                if (phase != Phase.Waves) break;
                var spot = VoyageMap.GhostDeck[i % VoyageMap.GhostDeck.Length];
                Vector3 p = Ghost.transform.TransformPoint(ShipRig.B(spot.x, spot.y, spot.z));
                if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
                var e = EnemyFactory.Spawn(V.enemyPrefab, def, p, -90f, root, staging);
                if (e != null)
                {
                    live.Add(e);
                    if (!frenzied) { var sk = e.GetComponent<EnemySkillSet>(); if (sk != null) Destroy(sk); }   // the tricks only from the frenzied
                    else FishmanBrain.Frenzied(e);
                    e.Notice(false);
                    VFX.SpellVfx.Burst(p + Vector3.up * 0.5f, 0.6f, new Color(0.4f, 0.8f, 1f));
                }
                yield return new WaitForSeconds(0.7f);
            }
            waveSpawning = false;
        }

        bool AllDown()
        {
            for (int i = live.Count - 1; i >= 0; i--)
                if (live[i] == null || live[i].IsDead)
                {
                    if (live[i] != null && (Boss == null || live[i] != Boss.Enemy)) { Inert(live[i]); StartCoroutine(Sink(live[i].transform)); }
                    live.RemoveAt(i);
                }
            return live.Count == 0;
        }

        /// <summary>A fallen boarder is just scenery: nothing to loot or click, and nobody trips over him (no colliders,
        /// nothing carved out of the deck's NavMesh).</summary>
        static void Inert(EnemyAI e)
        {
            var corpse = e.GetComponent<Interaction.Corpse>(); if (corpse != null) Destroy(corpse);
            foreach (var c in e.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var o in e.GetComponentsInChildren<NavMeshObstacle>(true)) o.enabled = false;
            var rb = e.GetComponent<Rigidbody>(); if (rb != null) rb.isKinematic = true;
        }

        /// <summary>The drowned don't stay down: a few seconds, and they melt through the deck.</summary>
        IEnumerator Sink(Transform t)
        {
            yield return new WaitForSeconds(4.5f);
            if (t == null) yield break;
            Vector3 from = t.position;
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / 1.5f) { t.position = from + Vector3.down * (1.4f * x); yield return null; }
            if (t != null) Destroy(t.gameObject);
        }

        IEnumerator WaveCleared()
        {
            waveSpawning = true;   // hold the check
            var s = S;
            string flag = wave == 0 ? VoyageQuests.Wave1 : wave == 1 ? VoyageQuests.Wave2 : VoyageQuests.Wave3;
            Coast.Chapter3Story.Mark(flag);
            UIMessageEvent.Show(wave < 2 ? "The deck is clear — for now." : "The last of the frenzied ones goes over the side.", new Color(0.8f, 0.9f, 0.85f));
            yield return new WaitForSeconds(4f);
            if (wave < 2) { StartCoroutine(SpawnWave(wave + 1)); yield break; }
            // all three: the light goes, the moon is all there is
            if (s.Quests.StateOf(VoyageQuests.Boarders) == Quests.QuestState.Complete) s.CompleteQuest(VoyageQuests.Boarders);
            phase = Phase.Nightfall;
            waveSpawning = false;
            UIMessageEvent.Show("The last of the dusk drains out of the sky. Now there is only the moon.", new Color(0.75f, 0.82f, 0.95f));
            float from = S.Clock.Hour;
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                float h = Mathf.Lerp(from, NightHour, t / 5f);
                var c = S.Clock; c.SetTotalMinutes((c.Day - 1) * Survival.GameClock.MinutesPerDay + h * 60.0);
                yield return null;
            }
            phase = Phase.BossIntro;
            Cinematics.VoyageCutscenes.PlayBossLeap();
        }

        // ---------------- their champion ----------------

        /// <summary>The boss cutscene ends with him on the Kittiwake's deck.</summary>
        public void BossLanded(Vector3 at)
        {
            var s = S;
            var def = Scaled(V.deepFishman ?? V.fishman, true);
            var bd = Instantiate(def); bd.name = "Moonbound";
            bd.displayName = "The Moonbound"; bd.maxHealth = FishmanBoss.Health; bd.attackDamage = def.attackDamage * 1.4f; bd.scale = FishmanBoss.Scale;
            if (FishmanBoss.Visual != null) bd.visualPrefab = FishmanBoss.Visual;
            bd.attackRange = Mathf.Max(bd.attackRange, 3.4f); bd.xp = 0;
            var e = EnemyFactory.Spawn(V.enemyPrefab, bd, at, 180f, root, staging);
            if (e == null) return;
            var sk = e.GetComponent<EnemySkillSet>(); if (sk != null) Destroy(sk);
            FishmanBrain.Frenzied(e);
            FishmanBoss.Light(e.transform);
            Boss = e.gameObject.AddComponent<FishmanBoss>();
            live.Add(e);
            e.Notice(false);
            UI.BossBar.Expedition = e;
            phase = Phase.Boss;
            if (s.Quests.StateOf(VoyageQuests.Moonbound) == Quests.QuestState.Unavailable) s.StartQuest(VoyageQuests.Moonbound);
        }

        /// <summary>The boss is down to his last tenth: the kraken.</summary>
        public void BossBeaten() => BossBeaten(-1);

        /// <summary>The champion is down. <paramref name="keepDead"/> ≥ 0: a restart from this moment — the ones lost
        /// in the waves are these (as saved), everyone else stands.</summary>
        public void BossBeaten(int keepDead)
        {
            if (phase != Phase.Boss) return;
            phase = Phase.KrakenIntro;
            Coast.Chapter3Story.Mark(VoyageQuests.BossDown);
            var s = S;
            if (s.Quests.StateOf(VoyageQuests.Moonbound) == Quests.QuestState.Complete) s.CompleteQuest(VoyageQuests.Moonbound);
            foreach (var e in live) if (e != null && e != Boss.Enemy && !e.IsDead) e.Damageable.Kill();
            UI.BossBar.Expedition = null;
            // from here a fall starts again with the champion going over the side (the dead stay dead)
            int dead = keepDead;
            if (dead < 0)
            {
                dead = 0;
                foreach (var n in V.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && (!cm.Alive || !cm.gameObject.activeInHierarchy)) dead |= 1 << cm.index; }
            }
            s.Flags.Set(KrakenBegun, true);
            s.Flags.SetNumber(CrewDeadKey, dead);
            s.TakeCoastCheckpoint();
            Cinematics.VoyageCutscenes.PlayKraken();
        }

        /// <summary>The arms come up all round her (the kraken cutscene's last shot, and its end).</summary>
        public void PrepareKraken()
        {
            if (Kraken == null) Kraken = gameObject.AddComponent<Kraken>();
            Kraken.Rise(V, Wreck);
        }

        /// <summary>Cutscenes hide the live fishmen (their actors play instead).</summary>
        public void ShowBoarders(bool on)
        {
            foreach (var e in live) if (e != null) e.gameObject.SetActive(on);
        }

        /// <summary>The fog closes in (the intro cutscene).</summary>
        public void FogIn() { if (fog != null) fog.Amount = 1f; EnsureMoon(); }

        Transform moon;
        public Vector3 MoonPosition => VoyageMap.ShipPos + new Vector3(-170f, 110f, -280f);   // low astern, over the wake
        /// <summary>The full moon itself: a big pale disc low in the sky, ahead and to port.</summary>
        void EnsureMoon()
        {
            if (moon != null) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Full Moon";
            q.transform.SetParent(transform, false);
            q.transform.position = MoonPosition;
            q.transform.localScale = Vector3.one * 34f;
            var m = new Material(VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 2f));
            m.SetColor("_BaseColor", new Color(0.85f, 0.92f, 1.2f, 1f));
            q.GetComponent<Renderer>().sharedMaterial = m;
            var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(q.transform, false);
            core.transform.localScale = Vector3.one * 0.42f;
            core.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var cm = new Material(Core.ShaderLibrary.Unlit); cm.SetColor("_BaseColor", new Color(0.92f, 0.95f, 1f));
            core.GetComponent<Renderer>().sharedMaterial = cm;
            moon = q.transform;
        }

        void LateUpdate()
        {
            if (moon == null) return;
            var cam = Camera.main;
            if (cam != null) moon.rotation = Quaternion.LookRotation(moon.position - cam.transform.position);
            moon.gameObject.SetActive(phase != Phase.Calm || DayNightLighting.FullMoon > 0.05f);
        }

        /// <summary>The kraken cutscene ends: the boss is gone, the tentacles are up — hold on.</summary>
        public void KrakenRisen()
        {
            if (Boss != null) { live.Remove(Boss.Enemy); Destroy(Boss.gameObject); Boss = null; }
            PrepareKraken();
            Kraken.BeginAssault();
            // one of them will live through it and come with you (any sailor still standing, by chance); the captain
            // won't fall either — he means to go down with her
            Survivor = null;
            var standing = new List<CrewMember>();
            foreach (var n in V.Crew)
            {
                var cm = n != null ? n.GetComponent<CrewMember>() : null;
                if (cm != null && cm.Alive && !cm.Captain) standing.Add(cm);
            }
            if (standing.Count > 0) Survivor = standing[Random.Range(0, standing.Count)];
            foreach (var n in V.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null) cm.Spared = cm == Survivor || cm.Captain; }
            if (Survivor == null)
            {
                // nobody left but the captain: then he's the one
                foreach (var n in V.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && cm.Captain) { Survivor = cm; cm.Spared = true; } }
            }
            phase = Phase.Hold;
            holdEnd = Time.time + HoldSeconds;
            var s = S;
            if (s.Quests.StateOf(VoyageQuests.HoldShip) == Quests.QuestState.Unavailable) s.StartQuest(VoyageQuests.HoldShip);
            Wreck.StartSinking(HoldSeconds + 40f);
        }

        public float HoldLeft => phase == Phase.Hold ? Mathf.Max(0f, holdEnd - Time.time) : 0f;

        /// <summary>
        /// The Kittiwake's strength while you hold her (0..1). It runs out at a time set by how many of the arms you
        /// still have to cut down: 3 left → at 40 s, 2 → 48 s, 1 → 54 s; with all three down she lasts the minute.
        /// </summary>
        public float ShipHealth
        {
            get
            {
                if (phase != Phase.Hold || Kraken == null) return 1f;
                int left = Mathf.Max(0, ArmsToKill - Kraken.Killed);
                float lasts = left >= 3 ? 40f : left == 2 ? 48f : left == 1 ? 54f : 80f;
                float t = HoldSeconds - HoldLeft;
                return Mathf.Clamp01(1f - t / lasts);
            }
        }

        void HoldUpdate()
        {
            int killed = Kraken != null ? Kraken.Killed : 0;
            float hp = ShipHealth;
            UI.BossBar.ScriptedOn = true;
            UI.BossBar.ScriptedValue = hp;
            UI.BossBar.ScriptedLabel = "The Kittiwake  ·  tentacles cut down " + Mathf.Min(killed, ArmsToKill) + "/" + ArmsToKill;   // (no clock on screen: the bar is the clock)
            if (hp <= 0f) { UI.BossBar.ScriptedOn = false; StartCoroutine(Capsize()); return; }
            if (Time.time >= holdEnd)
            {
                UI.BossBar.ScriptedOn = false;
                if (killed >= ArmsToKill) { phase = Phase.Abandon; Cinematics.VoyageCutscenes.PlayAbandon(); }
                else StartCoroutine(Capsize());
            }
        }

        /// <summary>Too much of her stove in: the Kittiwake rolls over on her side, and everyone on her deck goes into the sea.</summary>
        IEnumerator Capsize()
        {
            phase = Phase.Capsize;
            UIMessageEvent.Warn("She's taken too much — the Kittiwake is rolling over!");
            if (Kraken != null) Kraken.Calm(true);
            var ship = V.Ship.transform;
            var hero = Hero.Current;
            var people = new List<Transform>();
            if (hero != null)
            {
                hero.Movement.Stop(); hero.Movement.AcceptInput = false; hero.Movement.Agent.enabled = false;
                hero.Damageable.Invulnerable = true;
                people.Add(hero.transform);
            }
            foreach (var n in V.Crew)
            {
                var cm = n != null ? n.GetComponent<CrewMember>() : null;
                if (cm == null || !cm.Alive || !cm.gameObject.activeInHierarchy) continue;
                var ag = cm.GetComponent<NavMeshAgent>(); if (ag != null) ag.enabled = false;
                people.Add(cm.transform);
            }
            foreach (var e in live) if (e != null && !e.IsDead) { if (e.Agent != null) e.Agent.enabled = false; people.Add(e.transform); }
            var local = new List<Vector3>(); var slide = new List<float>(); var falling = new List<bool>(); var fallFrom = new List<Vector3>();
            foreach (var p in people) { local.Add(ship.InverseTransformPoint(p.position)); slide.Add(0f); falling.Add(false); fallFrom.Add(Vector3.zero); }
            Quaternion r0 = ship.rotation;
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.8f);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, 0.3f, ship.position);
            float[] fallT = new float[people.Count];
            for (float t = 0f; t < 4.2f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 3.2f);
                float roll = 115f * k * k;
                ship.rotation = r0 * Quaternion.Euler(0f, 0f, -roll);
                ship.position = new Vector3(ship.position.x, VoyageMap.ShipPos.y - 2.5f * k, ship.position.z);
                for (int i = 0; i < people.Count; i++)
                {
                    var p = people[i]; if (p == null) continue;
                    if (!falling[i])
                    {
                        if (roll > 14f) slide[i] += Time.deltaTime * (2f + roll * 0.12f);
                        var lp = local[i] + Vector3.right * slide[i];
                        if (lp.x > 8.2f) { falling[i] = true; fallFrom[i] = ship.TransformPoint(lp); fallT[i] = 0f; }
                        else p.position = ship.TransformPoint(lp);
                    }
                    else
                    {
                        fallT[i] += Time.deltaTime;
                        Vector3 f = fallFrom[i] + Vector3.right * fallT[i] * 3f;
                        f.y = Mathf.Max(VoyageMap.SeaLevel - 2.2f, fallFrom[i].y - 4.9f * fallT[i] * fallT[i]);
                        if (p.position.y > VoyageMap.SeaLevel && f.y <= VoyageMap.SeaLevel) VFX.SpellVfx.Burst(new Vector3(f.x, VoyageMap.SeaLevel + 0.2f, f.z), 2f, new Color(0.8f, 0.9f, 0.95f));
                        p.position = f;
                    }
                }
                yield return null;
            }
            UIMessageEvent.Warn("The sea closes over the Kittiwake — and over you.");
            yield return new WaitForSeconds(0.6f);
            if (hero != null) { hero.Damageable.Invulnerable = false; hero.Damageable.Kill(); }
        }

        /// <summary>The abandon-ship cutscene is over: the survivor sticks with you, the captain holds the wheel, the plank is open.</summary>
        public void EscapeBegins() => StartCoroutine(AbandonShip());

        IEnumerator AbandonShip()
        {
            phase = Phase.Escape;
            var s = S;
            Coast.Chapter3Story.Mark(VoyageQuests.HeldOn);
            if (s.Quests.StateOf(VoyageQuests.HoldShip) == Quests.QuestState.Complete) s.CompleteQuest(VoyageQuests.HoldShip);
            if (s.Quests.StateOf(VoyageQuests.Abandon) == Quests.QuestState.Unavailable) s.StartQuest(VoyageQuests.Abandon);
            if (Plank != null) Plank.GetComponent<PlankCrossing>().Open = true;
            // the survivor is already across, shouting for you; the arms keep coming. Twenty seconds, and she's gone.
            escapeEnd = Time.time + EscapeSeconds;
            if (Kraken != null) Kraken.BeginEscape();
            yield break;
        }

        void EscapeUpdate()
        {
            if (phase != Phase.Escape || Time.time < escapeEnd) return;
            var pc = Plank != null ? Plank.GetComponent<PlankCrossing>() : null;
            if (pc != null && pc.Crossing) return;   // already on the plank: they make it
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            phase = Phase.Drowned;
            if (pc != null) pc.Open = false;
            Cinematics.VoyageCutscenes.PlayDrowned();
        }

        /// <summary>The drowned cutscene is over: she took you down with her (back to the moment the champion went over).</summary>
        public void DrownedEnds()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            if (Cinematics.CutsceneGallery.Active) return;   // the gallery only shows it: the hero isn't killed for real
            hero.Damageable.Invulnerable = false;
            hero.Damageable.Kill();
        }

        /// <summary>The captain's cutscene: the survivor has run the plank — he waits on the galleon, out of reach.</summary>
        public void SurvivorCrossed(Vector3 onGhost, Vector3 face)
        {
            SurvivorAcross = true;
            if (Survivor == null) return;
            Survivor.WaitAt(onGhost, face);
        }

        /// <summary>The hero is across: the end.</summary>
        public void HeroAcross()
        {
            if (phase != Phase.Escape) return;
            phase = Phase.Ending;
            Coast.Chapter3Story.Mark(VoyageQuests.Escaped);
            var s = S;
            if (s.Quests.StateOf(VoyageQuests.Abandon) == Quests.QuestState.Complete) s.CompleteQuest(VoyageQuests.Abandon);
            Cinematics.VoyageCutscenes.PlaySinking();
        }

        public void Finished()
        {
            phase = Phase.Done;
            var s = S;
            s.Flags.Set(Done, true);
            RememberBuddy(s);
            s.ClearCoastCheckpoint();
        }

        /// <summary>Whoever came across with you is your companion from now on: their name and what they fight with.</summary>
        void RememberBuddy(GameSession s)
        {
            var b = Survivor;
            if (b == null) return;
            s.Flags.SetNumber(BuddyKey, b.index);
            var npc = b.GetComponent<Npc.NpcBrain>();
            string id = npc != null && npc.Definition != null ? npc.Definition.id : b.name;
            s.Flags.Set(BuddyKey + "_id:" + id, true);
            s.Flags.Set(BuddyKey + "_role:" + (b.Caster ? "mage" : "fighter:" + CrewMember.Weapons[b.index % CrewMember.Weapons.Length]), true);
        }

        /// <summary>The boss calls more of them across (two frenzied fishmen from the galleon's deck).</summary>
        public void Reinforce(int n)
        {
            if (Ghost == null || V == null) return;
            var def = Scaled(V.deepFishman ?? V.fishman, true);
            for (int i = 0; i < n; i++)
            {
                var spot = VoyageMap.GhostDeck[Random.Range(0, VoyageMap.GhostDeck.Length)];
                Vector3 p = Ghost.transform.TransformPoint(ShipRig.B(spot.x, spot.y, spot.z));
                if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
                var e = EnemyFactory.Spawn(V.enemyPrefab, def, p, -90f, root, staging);
                if (e == null) continue;
                live.Add(e);
                FishmanBrain.Frenzied(e);
                e.Notice(false);
            }
        }

        static readonly List<Damageable> people = new List<Damageable>();
        /// <summary>The living people (hero and crew) within <paramref name="r"/> of a point on the same deck.</summary>
        public static List<Damageable> People(Vector3 c, float r)
        {
            people.Clear();
            float r2 = r * r;
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && Mathf.Abs(hero.transform.position.y - c.y) < 2.4f && Flat2(hero.transform.position - c) <= r2) people.Add(hero.Damageable);
            if (V != null)
                foreach (var n in V.Crew)
                {
                    var cm = n != null ? n.GetComponent<CrewMember>() : null;
                    if (cm == null || cm.Body == null || !cm.Alive) continue;
                    if (Mathf.Abs(cm.transform.position.y - c.y) < 2.4f && Flat2(cm.transform.position - c) <= r2) people.Add(cm.Body);
                }
            return people;
        }
        static float Flat2(Vector3 v) { v.y = 0f; return v.sqrMagnitude; }

        // ---------------- who goes for whom ----------------

        public static void OnCrewDown(CrewMember cm)
        {
            if (Current == null) return;
            UIMessageEvent.Warn(cm.DisplayName + " goes down!");
        }

        /// <summary>Every fishman goes for the nearest living person: the hero or one of the crew.</summary>
        void Target()
        {
            if (Time.time < nextTarget) return;
            nextTarget = Time.time + 0.4f;
            var hero = Hero.Current;
            foreach (var e in live)
            {
                if (e == null || e.IsDead) continue;
                Damageable best = null;
                float bd = hero != null && hero.IsAlive ? (hero.transform.position - e.transform.position).sqrMagnitude : float.MaxValue;
                foreach (var n in V.Crew)
                {
                    var cm = n != null ? n.GetComponent<CrewMember>() : null;
                    if (cm == null || !cm.Fighting || !cm.Alive || cm.Wounded || cm.Body == null) continue;
                    if (Mathf.Abs(cm.transform.position.y - e.transform.position.y) > 2.2f) continue;
                    float d = (cm.transform.position - e.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; best = cm.Body; }
                }
                e.AltTarget = best;
                e.Notice(false);
            }
        }

        // ---------------- testing ----------------

        /// <summary>The gallery and test scenes: jump straight to a part of the night.</summary>
        public void DebugJump(Phase to)
        {
            StopAllCoroutines();
            var s = S;
            if (to >= Phase.Waves && to != Phase.Done) s.Flags.Set(Begun, true);   // (a fall in a test restarts like the real thing)
            switch (to)
            {
                case Phase.Intro: phase = Phase.Calm; BeginIntro(); break;
                case Phase.Waves: SetTheStage(false); StartWaves(); break;
                case Phase.BossIntro:
                    SetTheStage(false); phase = Phase.BossIntro; HoldClock(NightHour);
                    Cinematics.VoyageCutscenes.PlayBossLeap(); break;
                case Phase.Boss: SetTheStage(false); HoldClock(NightHour); BossLanded(V.OnDeck(new Vector3(-2f, 2f, 0f))); break;
                case Phase.KrakenIntro:
                    SetTheStage(false); HoldClock(NightHour); BossLanded(V.OnDeck(new Vector3(-2f, 2f, 0f))); BossBeaten(); break;
                case Phase.Hold:
                    SetTheStage(false); HoldClock(NightHour); BossLanded(V.OnDeck(new Vector3(-2f, 2f, 0f))); phase = Phase.KrakenIntro;
                    s.Flags.Set(KrakenBegun, true); s.Flags.SetNumber(CrewDeadKey, 0); s.TakeCoastCheckpoint();
                    KrakenRisen(); break;
                case Phase.Abandon:
                case Phase.Drowned:
                    SetTheStage(false); HoldClock(NightHour); PrepareKraken(); Kraken.BeginAssault(); Wreck.StartSinking(60f);
                    Survivor = null;
                    foreach (var n in V.Crew)
                    {
                        var cm = n != null ? n.GetComponent<CrewMember>() : null;
                        if (cm == null) continue;
                        if (cm.index == 3) Survivor = cm;
                        else if (!cm.Captain) cm.gameObject.SetActive(false);   // by now the arms have taken the rest
                    }
                    foreach (var n in V.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && cm.gameObject.activeSelf) cm.Fight(true, 2400f); }
                    if (Survivor != null) Survivor.Spared = true;
                    if (to == Phase.Abandon) { phase = Phase.Abandon; Cinematics.VoyageCutscenes.PlayAbandon(); }
                    else
                    {
                        // straight into it, as EscapeUpdate does when the twenty seconds run out: an "escape" with no time
                        // left never fired while the scene's own kraken scene was still playing (the gallery showed that instead)
                        phase = Phase.Drowned;
                        if (Plank != null) Plank.GetComponent<PlankCrossing>().Open = false;
                        Cinematics.VoyageCutscenes.PlayDrowned();
                    }
                    break;
                case Phase.Ending:
                    SetTheStage(false); HoldClock(NightHour); PrepareKraken(); Wreck.StartSinking(60f);
                    Survivor = null;
                    foreach (var n in V.Crew) { var cm = n != null ? n.GetComponent<CrewMember>() : null; if (cm != null && cm.index == 1) Survivor = cm; }
                    phase = Phase.Escape; HeroAcross(); break;
            }
        }

        /// <summary>Test scenes: jump straight to the fourth evening at sea.</summary>
        public static void SetupTestEvening()
        {
            var s = S;
            if (s == null) return;
            int day0 = s.Clock.Day - 4;
            s.Flags.Set(VoyageManager.OnBoard, true);
            s.Flags.SetNumber(VoyageManager.Day0Key, day0);
            s.Clock.SetTotalMinutes((s.Clock.Day - 1) * Survival.GameClock.MinutesPerDay + (CoastTime.DuskStart + 0.3f) * 60.0);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; Litter.Clear(); }
    }
}
