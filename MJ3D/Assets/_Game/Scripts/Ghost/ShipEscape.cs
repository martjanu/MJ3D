using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The end of Chapter IV. Ezra freed from his chains walks out with you (an escort: he can't fight; if he falls you
    /// both wake in the Chained Hall); up on deck the fog is gone, he and your crewmate tell you the only way off is a boat
    /// — planks pried off her own deck, sailcloth, pitch — and only by the light of a full moon, the way you came aboard.
    /// From the day he comes up every night is a full moon. Ezra eats, like your crewmate. The boat built, at night you
    /// lower it and row away; days later you come in to the harbour of the City of Adventurers. End of the chapter.
    /// </summary>
    public static class Escape
    {
        public const string FreeFlag = "c4_ezra_free", EscortFlag = "c4_ezra_escort", OnDeckFlag = "c4_ezra_deck",
                            FogSceneFlag = "c4_fog_scene", BoatFlag = "c4_boat_built", EscapedFlag = "c4_escaped";
        public const string EscortQuest = "q_c4_ezra_up", BoatQuest = "q_c4_boat";
        public const string PlanksKey = "c4_planks_taken", PlankId = "item_ship_plank";
        public const int PlanksOnDeck = 12;
        /// <summary>The boat: planks off her deck, sailcloth for the seams and a sail, pitch to caulk it.</summary>
        public const int BoatPlanks = 10, BoatCloth = 6, BoatPitch = 3;
        public const string ClothId = HolyBomb.ClothId, PitchId = "item_ship_pitch";

        static GameSession S => GameSession.Current;
        static bool Has(string f) => S != null && S.Flags.Has(f);

        public static bool Escorting => Has(EscortFlag);
        /// <summary>Ezra is up on the galleon's deck (until you all leave).</summary>
        public static bool EzraOnDeck => Has(OnDeckFlag) && !Has(EscapedFlag);
        /// <summary>From the day he comes up, every night out here is a full moon.</summary>
        public static bool MoonNights => Has(OnDeckFlag);

        /// <summary>Night by the galleon's clock (the boat can only go then).</summary>
        public static bool IsNight
        {
            get
            {
                float h = S != null && S.Clock != null ? S.Clock.Hour : 12f;
                return h >= Coast.CoastTime.DuskStart + 0.5f || h < Coast.CoastTime.DayStart - 0.5f;
            }
        }

        /// <summary>The harbour scene is running (the galleon's own fog and black nights stand aside).</summary>
        public static bool HarbourScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => HarbourScene = false;

        public static int PlanksLeft => S != null ? Mathf.Max(0, PlanksOnDeck - S.Flags.Number(PlanksKey, 0)) : 0;
    }

    // ---------------------------------------------------------------- the escort, below decks

    /// <summary>
    /// Ezra out of his chains, walking up through the hold behind you. He keeps a few steps behind, can't fight, and the
    /// dead go for him when he's nearer to them than you are. If he falls, you both wake in the Chained Hall. A health bar
    /// hangs over him. The stairs (and a teleport scroll) wait until he's beside you.
    /// </summary>
    public class EzraEscort : MonoBehaviour
    {
        public const float MaxHp = 900f, NearEnough = 9f;
        public static EzraEscort Current { get; private set; }
        /// <summary>He fell: the next floor built (the hall) puts you both at the gallery, him whole again.</summary>
        public static bool WakeInHall;

        NpcBrain brain;
        NavMeshAgent agent;
        Damageable dmg;
        Transform bar, barFill;
        float nextThink, lastHurtMsg;
        bool down;

        public Damageable Damageable => dmg;
        public bool Alive => dmg != null && dmg.IsAlive && !down;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; WakeInHall = false; }

        /// <summary>Is Ezra close enough to come along (always true when you aren't escorting him)?</summary>
        public static bool Near(Vector3 heroPos)
        {
            if (!Escape.Escorting) return true;
            var e = Current;
            if (e == null) return true;
            Vector3 d = e.transform.position - heroPos; d.y = 0f;
            return d.magnitude <= NearEnough;
        }

        public const string WaitLine = "Ezra is too far behind. Wait for him — he can't find the way alone.";

        /// <summary>Spawn him beside the hero on a freshly built floor of the hold (escorting).</summary>
        public static EzraEscort SpawnNear(Transform parent, Vector3 heroPos, Vector3 heroForward)
        {
            var c = Chapter4Content.Get();
            if (c == null || c.ezra == null) return null;
            var root = new GameObject("Ezra (escort)").transform; root.SetParent(parent, false);
            Vector3 p = heroPos - heroForward * 1.6f + Vector3.Cross(Vector3.up, heroForward) * 0.8f;
            if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position; else p = heroPos;
            var npc = NpcSpawner.Spawn(c.ezra, root, p);   // made beside the hero, on the NavMesh
            npc.Direct(true);
            var a = npc.Agent;
            if (a != null) { if (!a.enabled) a.enabled = true; if (a.isOnNavMesh) a.Warp(p); else npc.transform.position = p; }
            return Take(npc);
        }

        /// <summary>Make an NPC (the freed Ezra in the hall) the escort.</summary>
        public static EzraEscort Take(NpcBrain npc)
        {
            if (npc == null) return null;
            var e = npc.GetComponent<EzraEscort>();
            if (e == null) e = npc.gameObject.AddComponent<EzraEscort>();
            return e;
        }

        void Awake()
        {
            Current = this;
            brain = GetComponent<NpcBrain>();
            agent = GetComponent<NavMeshAgent>();
            dmg = GetComponent<Damageable>();
            if (dmg == null) dmg = gameObject.AddComponent<Damageable>();
            dmg.Configure(MaxHp, 2f, 4f, null, CreatureTag.None);
            dmg.Friendly = true;
            dmg.Died += OnDied;
            dmg.Damaged += OnHurt;
            if (brain != null) { brain.Direct(true); brain.BusyMessage = null; }
            if (agent != null) { agent.enabled = true; agent.stoppingDistance = 1.6f; }
            var vis = transform.Find("Visual");
            if (vis != null) vis.localRotation = Quaternion.identity;   // head up now
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (dmg != null) { dmg.Died -= OnDied; dmg.Damaged -= OnHurt; }
            if (bar != null) Destroy(bar.gameObject);
            foreach (var e in EnemyAI.All) if (e != null && dmg != null && e.AltTarget == dmg) e.AltTarget = null;
        }

        void Update()
        {
            UpdateBar();
            if (down || brain == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            var hero = Hero.Current;
            if (hero == null || brain.Talking || Cinematics.Cutscene.Active) return;
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.4f;
                Vector3 to = hero.transform.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d > 40f)
                {
                    // lost (a fall through a hatch, a stuck path): he finds his way to you
                    Vector3 p = hero.transform.position - hero.transform.forward * 1.6f;
                    if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) agent.Warp(hit.position);
                }
                else if (d > 2.6f)
                {
                    agent.speed = Mathf.Clamp(d * 0.6f, 2.2f, 5.6f);
                    agent.SetDestination(hero.transform.position - to.normalized * 1.8f);
                }
                else agent.ResetPath();
                DrawEnemies(hero);
            }
        }

        /// <summary>The dead go for him when he's the nearer of you two.</summary>
        void DrawEnemies(Hero hero)
        {
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.Damageable == null || !e.Damageable.IsAlive || !e.Visible) continue;
                float toMe = (e.transform.position - transform.position).sqrMagnitude;
                float toHero = (e.transform.position - hero.transform.position).sqrMagnitude;
                if (e.AltTarget == null && toMe < 6f * 6f && toMe < toHero && (e.IsAggro || toMe < 4f * 4f)) { e.AltTarget = dmg; e.Notice(false); }
            }
        }

        void OnHurt(DamageResult r, DamageInfo i)
        {
            if (Time.time - lastHurtMsg < 6f) return;
            lastHurtMsg = Time.time;
            UIMessageEvent.Warn(dmg.Health.Current < MaxHp * 0.35f ? "Ezra is badly hurt — get them off him!" : "They're on Ezra!");
        }

        void OnDied()
        {
            if (down) return;
            down = true;
            if (agent != null && agent.enabled) agent.ResetPath();
            UIMessageEvent.Warn("Ezra goes down under them...");
            var dm = DungeonManager.Current;
            if (dm != null) dm.StartCoroutine(BackToHall(dm));
        }

        /// <summary>He fell: the dark takes you both, and you wake in the Chained Hall — the walk up begins again.</summary>
        static IEnumerator BackToHall(DungeonManager dm)
        {
            yield return new WaitForSeconds(1.6f);
            WakeInHall = true;
            if (dm == null) yield break;
            if (dm.CurrentFloor == ChainedHall.Floor) dm.RebuildCurrent(); else dm.GoToFloor(ChainedHall.Floor);
        }

        public void HealFully() { if (dmg != null && dmg.IsAlive) dmg.Heal(MaxHp); }

        // ---------------- his health bar ----------------

        void UpdateBar()
        {
            bool show = dmg != null && dmg.IsAlive && !down;
            if (!show) { if (bar != null) bar.gameObject.SetActive(false); return; }
            if (bar == null)
            {
                bar = new GameObject("Ezra Health").transform;
                var bg = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(bg.GetComponent<Collider>());
                bg.transform.SetParent(bar, false); bg.transform.localScale = new Vector3(1.1f, 0.14f, 1f);
                bg.GetComponent<Renderer>().material = Unlit(new Color(0.05f, 0.05f, 0.05f));
                var fill = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(fill.GetComponent<Collider>());
                fill.transform.SetParent(bar, false); fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                fill.GetComponent<Renderer>().material = Unlit(new Color(0.35f, 0.85f, 0.4f));
                barFill = fill.transform;
            }
            bar.gameObject.SetActive(!Cinematics.Cutscene.Active);
            bar.position = transform.position + Vector3.up * 2.35f;
            var cam = Camera.main;
            if (cam != null) bar.rotation = Quaternion.LookRotation(bar.position - cam.transform.position);
            float k = Mathf.Clamp01(dmg.Health.Current / MaxHp);
            barFill.localScale = new Vector3(1.04f * k, 0.1f, 1f);
            barFill.localPosition = new Vector3(-0.52f * (1f - k), 0f, -0.01f);
            barFill.GetComponent<Renderer>().material.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.85f, 0.4f), k);
        }

        static Material Unlit(Color c) => Core.RuntimeMaterials.Unlit(c);
    }

    // ---------------------------------------------------------------- Ezra on deck: he eats

    /// <summary>
    /// Ezra up on the galleon's deck eats like your crewmate: his food runs down by the hour. Low, he says so; at nothing
    /// he collapses, and eight hours after that (two until 2026-10-31), unfed, he dies — and without him there's no leaving
    /// (a death: you reload, and he then has at least an hour left, like your crewmate).
    /// You feed him from your bags by talking to him ("c4_ezra_eat"): he eats until he's full.
    /// </summary>
    public static class EzraLife
    {
        public const string FoodKey = "c4_efood", TimeKey = "c4_etime", DownKey = "c4_edown", DeadFlag = "c4_ezra_dead",
                            FaintSeenKey = "c4_efaint_seen",   // the collapse scene played for this collapse (its stamp)
                            DownFlag = "c4_ezra_down",          // set while he lies there: his talk is only "Feed him..." (2026-10-31)
                            FeedService = "c4_ezra_feed";
        const float FoodPerHour = 0.045f, DeathHours = 8f, MercyMinutes = 60f;
        /// <summary>Set when his death killed you: the save that loads next leaves him at least <see cref="MercyMinutes"/> (it used to
        /// load him with minutes left, and he died again, 2026-10-31).</summary>
        public static bool MercyAfterReload;

        static GameSession S => GameSession.Current;
        public static float Food => S != null ? S.Flags.Number(FoodKey, 700) / 1000f : 1f;
        public static bool Down => S != null && S.Flags.Number(DownKey, -1) >= 0;
        public static bool Dead => S != null && S.Flags.Has(DeadFlag);
        static double Now => S != null && S.Clock != null ? S.Clock.TotalMinutes : 0.0;
        /// <summary>Game minutes he has left lying there (0 if he's up).</summary>
        public static int MinutesLeft => Down ? Mathf.Max(0, Mathf.RoundToInt(DeathHours * 60f - ((float)Now - S.Flags.Number(DownKey, (int)Now)))) : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { MercyAfterReload = false; warnedAt = -1f; }

        /// <summary>Starts his clock the first time he's on deck.</summary>
        public static void Begin()
        {
            var s = S;
            if (s == null || s.Flags.Number(TimeKey, -1) >= 0) return;
            s.Flags.SetNumber(FoodKey, 700); s.Flags.SetNumber(TimeKey, (int)Now); s.Flags.SetNumber(DownKey, -1);
        }

        static float warnedAt = -1f;

        /// <summary>Run his needs up to now (call every frame on deck). Returns true the moment he dies.</summary>
        public static bool Simulate()
        {
            var s = S;
            if (s == null || Dead || !Escape.EzraOnDeck) return false;
            int last = s.Flags.Number(TimeKey, -1);
            if (last < 0) { Begin(); return false; }
            int now = (int)Now;
            if (now <= last) return false;
            float food = Food;
            int down = s.Flags.Number(DownKey, -1);
            SyncDownFlag(s, down >= 0);
            if (MercyAfterReload)
            {
                MercyAfterReload = false;
                int latest = now - Mathf.RoundToInt(DeathHours * 60f - MercyMinutes);
                if (down >= 0 && down < latest) { down = latest; s.Flags.SetNumber(DownKey, down); }
            }
            if (down >= 0)
            {
                s.Flags.SetNumber(TimeKey, now);
                if (now - down >= DeathHours * 60f) { s.Flags.Set(DeadFlag, true); return true; }
                return false;
            }
            food = Mathf.Max(0f, food - FoodPerHour * (now - last) / 60f);
            s.Flags.SetNumber(FoodKey, Mathf.RoundToInt(food * 1000f));
            s.Flags.SetNumber(TimeKey, now);
            // hungry, he eats what he carries (what you handed him), like your crewmate (2026-10-31)
            if (food <= HungryAt && EatOwn(false) > 0) food = Food;
            if (food <= 0.3f && food > 0f && (warnedAt < 0f || Time.time - warnedAt > 240f))
            {
                warnedAt = Time.time;
                UIMessageEvent.Warn("Ezra is hungry. Bring him something to eat.");
            }
            if (food <= 0f)
            {
                s.Flags.SetNumber(DownKey, now);
                SyncDownFlag(s, true);
                // on deck his collapse plays as a scene (GhostShipManager); below decks you're told here
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameSession.HoldScene)
                    UIMessageEvent.Warn("Up on deck, Ezra has collapsed by the deckhouse — nothing left to eat. Get food into him within eight hours, or he won't get up again.");
            }
            return false;
        }

        public const float HungryAt = 0.6f;

        /// <summary>He eats from his own things until he's full (cooked first; raw fish he roasts). Returns how many he
        /// ate; any food at all gets him up off the deck.</summary>
        public static int EatOwn(bool say)
        {
            var s = S;
            if (s == null || Dead) return 0;
            float food = Food;
            int ate = 0;
            var list = WorldStash.Ezra;
            for (int pass = 0; pass < 2 && food < 0.98f; pass++)
                for (int i = list.Count - 1; i >= 0 && food < 0.98f; i--)
                {
                    var it = list[i];
                    if (it == null || Nourishes(it.Definition) <= 0f) continue;
                    bool cooked = it.Definition.cooksInto == null;
                    if (pass == 0 && !cooked) continue;   // cooked things first
                    while (it.Count > 0 && food < 0.98f) { food = Mathf.Min(1f, food + Nourishes(it.Definition)); it.Count--; ate++; }
                    if (it.Count <= 0) list.RemoveAt(i);
                }
            if (ate == 0) return 0;
            s.Flags.SetNumber(FoodKey, Mathf.RoundToInt(food * 1000f));
            bool wasDown = Down;
            s.Flags.SetNumber(DownKey, -1);
            SyncDownFlag(s, false);
            if (say || wasDown)
                UIMessageEvent.Show(wasDown ? "Ezra stirs, chews, and sits up. \"...Thank you. Not yet, then.\" (" + Mathf.RoundToInt(food * 100f) + "%)"
                                            : "Ezra eats. (" + Mathf.RoundToInt(food * 100f) + "%)", new Color(0.78f, 0.85f, 0.95f));
            return ate;
        }

        static void SyncDownFlag(GameSession s, bool down) { if (s.Flags.Has(DownFlag) != down) s.Flags.Set(DownFlag, down); }

        /// <summary>How much one of these feeds him (raw fish he roasts first, and loses a little).</summary>
        public static float Nourishes(ItemDefinition d)
        {
            if (d == null || !BuddyLife.IsFood(d)) return 0f;
            return d.cooksInto == null ? Mathf.Max(0.15f, BuddyLife.Nourishes(d)) : Mathf.Max(0.15f, BuddyLife.Nourishes(d.cooksInto)) * 0.9f;
        }

        /// <summary>The feed window: one of these goes into him — from your bags (<paramref name="from"/> null), or from a
        /// list of things (what your crewmate carries, what he carries himself); any food at all gets him up off the deck.</summary>
        public static bool Feed(ItemDefinition d, List<ItemInstance> from = null)
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var s = S;
            if (inv == null || s == null || Dead || Nourishes(d) <= 0f) return false;
            if (!TakeOne(d, inv, from)) return false;
            {
                float food = Mathf.Min(1f, Food + Nourishes(d));
                s.Flags.SetNumber(FoodKey, Mathf.RoundToInt(food * 1000f));
                bool wasDown = Down;
                s.Flags.SetNumber(DownKey, -1);
                SyncDownFlag(s, false);
                UIMessageEvent.Show(wasDown ? "Ezra stirs, chews, and sits up. \"...Thank you. Not yet, then.\" (" + Mathf.RoundToInt(food * 100f) + "%)"
                                            : "Ezra eats it slowly, eyes closed. (" + Mathf.RoundToInt(food * 100f) + "%)", new Color(0.78f, 0.85f, 0.95f));
                return true;
            }
        }

        static bool TakeOne(ItemDefinition d, HeroInventory inv, List<ItemInstance> list)
        {
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var it = list[i];
                    if (it == null || it.Definition != d) continue;
                    if (it.Count > 1) it.Count--; else list.RemoveAt(i);
                    return true;
                }
                return false;
            }
            for (int i = 0; i < inv.Bag.Capacity; i++)
            {
                var it = inv.Bag[i];
                if (it == null || it.Definition != d) continue;
                inv.Bag.RemoveAt(i, 1);
                inv.NotifyChanged();
                return true;
            }
            return false;
        }

        /// <summary>He eats from your bags until he's full (cooked food first; raw fish he roasts on the roaster).</summary>
        public static void Eat()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var s = S;
            if (inv == null || s == null) return;
            float food = Food;
            if (food >= 0.98f) { UIMessageEvent.Show("Ezra: \"I'm full, thank you. Keep it for the boat.\"", new Color(0.78f, 0.85f, 0.95f)); return; }
            int ate = 0;
            for (int pass = 0; pass < 2 && food < 0.98f; pass++)
                for (int i = 0; i < inv.Bag.Capacity && food < 0.98f; i++)
                {
                    var it = inv.Bag[i];
                    if (it == null || !BuddyLife.IsFood(it.Definition)) continue;
                    bool cooked = it.Definition.cooksInto == null;
                    if (pass == 0 && !cooked) continue;   // cooked things first
                    while (it != null && it.Count > 0 && food < 0.98f)
                    {
                        float n = cooked ? Mathf.Max(0.15f, BuddyLife.Nourishes(it.Definition)) : Mathf.Max(0.15f, BuddyLife.Nourishes(it.Definition.cooksInto)) * 0.9f;
                        food = Mathf.Min(1f, food + n);
                        inv.Bag.RemoveAt(i, 1); ate++;
                        it = inv.Bag[i];
                    }
                }
            if (ate == 0) { UIMessageEvent.Show("You have nothing he can eat. (Fish, cooked or raw — he'll roast it.)", new Color(0.85f, 0.8f, 0.7f)); return; }
            inv.NotifyChanged();
            s.Flags.SetNumber(FoodKey, Mathf.RoundToInt(food * 1000f));
            bool wasDown = s.Flags.Number(DownKey, -1) >= 0;
            s.Flags.SetNumber(DownKey, -1);
            SyncDownFlag(s, false);
            UIMessageEvent.Show(wasDown ? "Ezra stirs, chews, and sits up. \"...Thank you. Not yet, then.\" (" + Mathf.RoundToInt(food * 100f) + "%)"
                                        : "Ezra eats like a man who hasn't in a hundred years. (" + Mathf.RoundToInt(food * 100f) + "%)", new Color(0.78f, 0.85f, 0.95f));
        }
    }

    // ---------------------------------------------------------------- the boat

    /// <summary>Loose deck planks you pry up for the boat (a few spots on deck, twelve planks all told).</summary>
    public class LoosePlanks : MonoBehaviour, IInteractable
    {
        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => Escape.PlanksLeft > 0;

        public void Interact(Hero hero)
        {
            var s = GameSession.Current;
            if (hero == null || s == null) return;
            hero.Movement.Stop();
            if (Escape.PlanksLeft <= 0) { UIMessageEvent.Show("Nothing loose left here."); return; }
            if (!Services.TryGet(out GameDatabase db)) return;
            var d = db.FindItem(Escape.PlankId);
            var inv = hero.GetComponent<HeroInventory>();
            if (d == null || inv == null) return;
            if (inv.Add(new ItemInstance(d, 1)) <= 0) { UIMessageEvent.Warn("No room in your bags."); return; }
            s.Flags.SetNumber(Escape.PlanksKey, s.Flags.Number(Escape.PlanksKey, 0) + 1);
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.9f, 0.8f, transform.position);
            int left = Escape.PlanksLeft;
            UIMessageEvent.Show("You work a plank loose and wrench it up — rotten at the ends, sound in the middle. (" + left + " more loose on deck)", new Color(0.9f, 0.85f, 0.7f));
            var vis = transform.Find("Planks");
            if (vis != null && left <= 0) vis.gameObject.SetActive(false);
        }

        /// <summary>The loose planks: a few warped boards by the hatch coamings, marked with a little chalk.</summary>
        public static void Build(GhostShipManager m, Vector2 spot)
        {
            if (m == null || m.Ship == null) return;
            Vector3 p = m.OnDeck(spot);
            var root = PropFactory.InteractableRoot("Loose Planks", m.Ship.transform, p, new Vector3(1.8f, 0.5f, 1.2f));
            root.transform.rotation = m.Ship.transform.rotation;
            var vis = new GameObject("Planks").transform; vis.SetParent(root.transform, false);
            if (PropModels.Local("Galleon/GL_LoosePlanks", vis) == null)   // the pried-up boards (Blender); primitives if it's missing
            {
                for (int k = 0; k < 3; k++)
                {
                    var b = PropFactory.Primitive(PrimitiveType.Cube, "Board", vis, new Vector3((k - 1) * 0.34f, 0.06f + (k == 1 ? 0.05f : 0f), 0f), new Vector3(0.3f, 0.05f, 1.6f), new Color(0.42f, 0.32f, 0.22f));
                    b.transform.localRotation = Quaternion.Euler(k == 1 ? 6f : 0f, (k - 1) * 4f, 0f);
                }
                PropFactory.Primitive(PrimitiveType.Cube, "Chalk", vis, new Vector3(0f, 0.13f, 0.5f), new Vector3(0.6f, 0.005f, 0.05f), new Color(0.9f, 0.9f, 0.85f));
            }
            root.AddComponent<LoosePlanks>();
            root.SetActive(Escape.PlanksLeft > 0);
        }
    }

    /// <summary>The boat your crewmate built, slung at the rail. At night (always a full moon now) you can leave in it.</summary>
    public class ShipsBoat : MonoBehaviour, IInteractable
    {
        public float InteractRange => 3f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            if (hero == null) return;
            hero.Movement.Stop();
            if (!Escape.IsNight)
            {
                UIMessageEvent.Show("Ezra: \"Not by day. She let us aboard under a full moon — she'll only let us go under one. Wait for the dark.\"", new Color(0.78f, 0.85f, 0.95f));
                return;
            }
            var m = GhostShipManager.Current;
            if (m == null) return;
            if (m.Life != null && (m.Life.Down || m.Life.Dead)) { UIMessageEvent.Warn("Not without " + m.BuddyName + " — he's in no state to row."); return; }
            if (EzraLife.Down) { UIMessageEvent.Warn("Not without Ezra — he's lying by the deckhouse. Feed him first."); return; }
            EventBus.Publish(new ServiceRequestedEvent { serviceId = LeaveService, point = null, at = transform.position });
        }

        public const string LeaveService = "c4_leave";

        /// <summary>A small clinker-built boat with two oars, hanging from a pair of davits outboard of the rail.</summary>
        public static GameObject Build(GhostShipManager m, Vector2 spot)
        {
            if (m == null || m.Ship == null) return null;
            Vector3 p = m.OnDeck(spot);
            Vector3 outb = m.Outboard(spot);
            var root = PropFactory.InteractableRoot("The Boat", m.Ship.transform, p, new Vector3(2.4f, 1.6f, 2.4f));
            root.transform.rotation = Quaternion.LookRotation(m.Ship.transform.forward);
            var boat = MakeBoat(root.transform, new Color(0.45f, 0.34f, 0.22f));
            boat.localScale = new Vector3(1.7f, 1.35f, 1.35f);   // (as in the scenes: room for three)
            boat.localPosition = root.transform.InverseTransformDirection(outb) * 1.6f + Vector3.up * 0.9f;
            // davits: two bent iron arms over the rail, their falls down to the boat
            Vector3 outLocal = root.transform.InverseTransformDirection(outb); outLocal.y = 0f; outLocal.Normalize();
            for (int k = -1; k <= 1; k += 2)
            {
                if (PropModels.Local("Galleon/GL_Davit", root.transform, outLocal * 0.45f + new Vector3(0f, 0f, k * 1.2f), Quaternion.LookRotation(outLocal)) != null) continue;
                var arm = PropFactory.Primitive(PrimitiveType.Cylinder, "Davit", root.transform, Vector3.zero, new Vector3(0.08f, 1.2f, 0.08f), new Color(0.18f, 0.17f, 0.16f));
                arm.transform.localPosition = root.transform.InverseTransformDirection(outb) * 0.6f + new Vector3(0f, 1.2f, k * 1.2f);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sign(root.transform.InverseTransformDirection(outb).x) * -35f);
            }
            root.AddComponent<ShipsBoat>();
            return root;
        }

        /// <summary>The boat itself (also used in the cutscenes): a hull of planks, three thwarts, two oars.</summary>
        public static Transform MakeBoat(Transform parent, Color wood)
        {
            var b = new GameObject("Boat").transform; b.SetParent(parent, false);
            var dark = wood * 0.7f; dark.a = 1f;
            if (Cinematics.CutsceneProps.BoatHull(b) != null)
            {
                // the Blender boat: its hull, and the oars on their pivots at the thole pins (RowingPose sweeps them)
                for (int side = -1; side <= 1; side += 2)
                {
                    var pivot = new GameObject("Oar").transform; pivot.SetParent(b, false);
                    pivot.localPosition = new Vector3(side * 0.62f, 0.6f, 0.1f);
                    pivot.localRotation = Quaternion.Euler(0f, 0f, side * 75f);
                    Cinematics.CutsceneProps.Oar(pivot);
                }
                return b;
            }
            PropFactory.Primitive(PrimitiveType.Cube, "Bottom", b, new Vector3(0f, 0.05f, 0f), new Vector3(1.0f, 0.08f, 3.0f), dark);
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 3; row++)
                {
                    var plank = PropFactory.Primitive(PrimitiveType.Cube, "Strake", b, new Vector3(side * (0.52f + row * 0.06f), 0.14f + row * 0.13f, 0f), new Vector3(0.06f, 0.14f, 3.1f - row * 0.1f), row % 2 == 0 ? wood : dark);
                    plank.transform.localRotation = Quaternion.Euler(0f, 0f, side * -12f);
                }
            var bow = PropFactory.Primitive(PrimitiveType.Cube, "Stem", b, new Vector3(0f, 0.3f, 1.6f), new Vector3(0.9f, 0.5f, 0.12f), dark);
            bow.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            PropFactory.Primitive(PrimitiveType.Cube, "Transom", b, new Vector3(0f, 0.3f, -1.55f), new Vector3(1.1f, 0.45f, 0.1f), dark);
            for (int t = -1; t <= 1; t++) PropFactory.Primitive(PrimitiveType.Cube, "Thwart", b, new Vector3(0f, 0.36f, t * 0.9f), new Vector3(1.15f, 0.05f, 0.22f), wood);
            for (int side = -1; side <= 1; side += 2)
            {
                // the oar pivots at the gunwale: a short handle inboard (0.35 m, to the rower's hands) and the loom and
                // blade outboard — a centred shaft swept straight through whoever sat amidships
                var oar = new GameObject("Oar").transform; oar.SetParent(b, false);
                oar.localPosition = new Vector3(side * 0.9f, 0.45f, 0.1f);
                oar.localRotation = Quaternion.Euler(0f, 0f, side * 75f);
                PropFactory.Primitive(PrimitiveType.Cylinder, "Loom", oar, new Vector3(0f, -0.6f, 0f), new Vector3(0.05f, 0.95f, 0.05f), wood);
                PropFactory.Primitive(PrimitiveType.Cube, "Blade", oar, new Vector3(0f, -1.45f, 0f), new Vector3(2.6f, 0.2f, 0.4f), wood);
            }
            return b;
        }
    }
}

namespace Ashvale.Ghost
{
    /// <summary>The full moon over the galleon (Chapter IV's last nights): a big pale disc low in the sky, shown at night.</summary>
    public class MoonDisc : MonoBehaviour
    {
        public static MoonDisc Make(Transform parent)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Full Moon";
            q.transform.SetParent(parent, false);
            q.transform.localScale = Vector3.one * 34f;
            var m = new Material(VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 2f));
            m.SetColor("_BaseColor", new Color(0.85f, 0.92f, 1.2f, 1f));
            q.GetComponent<Renderer>().sharedMaterial = m;
            var core = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(q.transform, false);
            core.transform.localScale = Vector3.one * 0.42f;
            core.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var cm = new Material(Core.ShaderLibrary.Unlit); cm.SetColor("_BaseColor", new Color(0.92f, 0.95f, 1f));
            core.GetComponent<Renderer>().sharedMaterial = cm;
            return q.AddComponent<MoonDisc>();
        }

        /// <summary>Keep it low over the ship's port quarter, facing the camera; only in the dark.</summary>
        public void Follow(Vector3 ship, float darkness)
        {
            transform.position = ship + new Vector3(-170f, 110f, -280f);
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            bool show = darkness > 0.05f;
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
        }
    }
}
