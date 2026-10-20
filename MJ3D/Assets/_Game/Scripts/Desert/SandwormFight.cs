using System.Collections;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// The Chapter II opening fight. Spawns the worm, runs the opening cutscene, and owns the rules:
    /// dying during the fight puts the hero back on their feet at the start with full health and the worm
    /// healed ("try again"); winning gives the reward, sets <see cref="DoneFlag"/> and continues the chapter.
    /// A save made mid-fight resumes the fight (no cutscene) when loaded.
    /// </summary>
    public static class SandwormFight
    {
        public const string DoneFlag = "sandworm_dead";            // the first worm kill (full reward)
        public const string EscapedFlag = "sandworm_escaped";      // reached Sunwell with the worm still alive
        const string KillFlag = "sandworm_kill_";                   // + 2, 3, ... for later kills (smaller rewards)
        /// <summary>The worm won't come this close to Sunwell (distance from the village centre).</summary>
        public const float VillageSafe = 88f;
        /// <summary>The opening fight is running (dying restarts it).</summary>
        public static bool InProgress => worm != null && !done;
        /// <summary>Any worm is hunting the hero right now (the opening one or a roaming one).</summary>
        public static bool AnyActive => InProgress || (roamer != null && roamer.Hunting);
        static Sandworm worm, roamer;
        static Vector3 start;
        static bool done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { worm = null; roamer = null; done = false; }

        /// <summary>The opening is over one way or the other: the worm is dead, or the hero made it to Sunwell.</summary>
        public static bool Resolved(GameSession s) => s != null && (s.Flags.Has(DoneFlag) || s.Flags.Has(EscapedFlag));

        /// <summary>The hero reached the village while the opening worm still hunted: it gives up and stays in the dunes.</summary>
        public static void Escape()
        {
            if (!InProgress) return;
            done = true;
            var w = worm; worm = null;
            if (w != null) { w.Defeated -= OnDefeated; w.Retreat(); }
            var s = GameSession.Current;
            if (s != null) s.Flags.Set(EscapedFlag, true);
            UIMessageEvent.Warn("The worm won't come near Sunwell's walls. It sinks back into the dunes... but it's still out there.");
            if (DesertManager.Current != null) DesertManager.Current.AfterSandworm(true);
        }

        /// <summary>A roaming worm hunts the hero out in the open desert (after the opening is over).</summary>
        public static Sandworm SpawnRoamer(Vector3 heroPos)
        {
            if (roamer != null) return roamer;
            Vector2 r = Random.insideUnitCircle.normalized * 28f;
            var w = Spawn(heroPos + new Vector3(r.x, 0f, r.y));
            w.Roaming = true;
            roamer = w;
            w.Defeated += OnRoamerDefeated;
            w.StartFight();
            UIMessageEvent.Warn("The ground trembles... a sandworm has your scent!");
            return w;
        }

        /// <summary>The roaming worm gives up (the hero is near the village, or left it far behind).</summary>
        public static void SendRoamerAway()
        {
            var w = roamer; roamer = null;
            if (w == null) return;
            w.Defeated -= OnRoamerDefeated;
            w.Retreat();
        }

        public static Sandworm Roamer => roamer;

        static int LaterKills(GameSession s)
        {
            int n = 0;
            while (s != null && s.Flags.Has(KillFlag + (n + 2)) && n < 999) n++;
            return n;
        }

        public static Sandworm Spawn(Vector3 near)
        {
            var go = new GameObject("Great Sandworm");
            go.transform.position = Sandworm.Ground(near);
            return go.AddComponent<Sandworm>();
        }

        /// <summary>First arrival: cutscene, then the fight.</summary>
        /// <summary>Where the hero wakes: far out in the dunes south of the village, facing away from it.</summary>
        public static readonly Vector3 WakeSpot = new Vector3(30f, 0f, -245f);   // a long walk from Sunwell: follow the cairns

        public static void Opening(Vector3 heroSpot, float heroYaw)
        {
            done = false;
            heroSpot = Sandworm.Ground(WakeSpot); heroYaw = 170f;   // nothing but sand in sight
            GameSession.PlaceHero(heroSpot, heroYaw);
            // clear rocks and cacti around the waking spot and the worm's dune (camera shots, fight room)
            var scatter = GameObject.Find("Desert Scatter");
            if (scatter != null)
                foreach (Transform c in scatter.transform)
                {
                    Vector3 d = c.position - heroSpot; d.y = 0f;
                    if (d.magnitude < 26f) c.gameObject.SetActive(false);
                }
            var w = Spawn(heroSpot + Vector3.forward * 30f);
            Cinematics.ChapterTwoOpening.Play(heroSpot, heroYaw, w);
        }

        /// <summary>Loaded a save made mid-fight: straight back into it.</summary>
        public static void Resume(Vector3 heroSpot)
        {
            done = false;
            Begin(Spawn(heroSpot + Vector3.forward * 20f), heroSpot);
        }

        public static void Begin(Sandworm w, Vector3 heroSpot)
        {
            if (Cinematics.CutsceneGallery.Active) { if (w != null) Object.Destroy(w.gameObject); return; }   // only watching
            if (w == null) w = Spawn(heroSpot + Vector3.forward * 20f);
            worm = w; start = heroSpot; done = false;
            w.Defeated -= OnDefeated; w.Defeated += OnDefeated;
            w.StartFight();
            UIMessageEvent.Warn("The sandworm dives under the sand. Hit it while it's up — and watch the ground!");
        }

        /// <summary>Called by the session when the hero dies: true = handled here (retry the fight).</summary>
        public static bool HandleDeath()
        {
            if (!InProgress) return false;
            var hero = Hero.Current;
            if (hero == null) return false;
            hero.Revive(Sandworm.Ground(start));
            hero.RestoreAll();
            worm.ResetFight(start + Vector3.forward * 20f);
            worm.StartFight();
            UIMessageEvent.Warn("You stagger back to your feet. The worm circles beneath the sand... Try again.");
            return true;
        }

        static void OnRoamerDefeated()
        {
            roamer = null;
            Reward();
        }

        static void OnDefeated()
        {
            done = true;
            worm = null;
            Reward();
            if (DesertManager.Current != null) DesertManager.Current.AfterSandworm(false);
        }

        /// <summary>The first worm ever killed pays in full; every later one less (only XP, a little gold and its teeth).</summary>
        static void Reward()
        {
            var s = GameSession.Current;
            var hero = Hero.Current;
            bool first = s == null || !s.Flags.Has(DoneFlag);
            if (!first)
            {
                int n = LaterKills(s);
                s.Flags.Set(KillFlag + (n + 2), true);
                if (hero != null)
                {
                    int xp = Mathf.Max(60, 600 / (n + 2)), gold = Random.Range(10, 26);
                    hero.Stats.AddXp(xp);
                    EventBus.Publish(new XpGainedEvent { amount = xp, position = hero.transform.position + Vector3.up * 2f });
                    var inv = hero.GetComponent<HeroInventory>();
                    if (inv != null)
                    {
                        inv.Bag.AddGold(gold);
                        if (Services.TryGet(out GameDatabase db)) { var tooth = db.FindItem("item_worm_tooth"); if (tooth != null) inv.Add(new ItemInstance(tooth, Random.Range(1, 3))); }
                    }
                    UIMessageEvent.Show("Another sandworm slain.  +" + gold + " gold, +" + xp + " XP", new Color(1f, 0.85f, 0.5f));
                }
                return;
            }
            if (s != null) s.Flags.Set(DoneFlag, true);
            if (hero != null)
            {
                const int xp = 600, gold = 250;
                hero.Stats.AddXp(xp);
                EventBus.Publish(new XpGainedEvent { amount = xp, position = hero.transform.position + Vector3.up * 2f });
                var inv = hero.GetComponent<HeroInventory>();
                if (inv != null)
                {
                    inv.Bag.AddGold(gold);
                    if (Services.TryGet(out GameDatabase db))
                    {
                        var water = db.FindItem("item_waterskin"); if (water != null) inv.Add(new ItemInstance(water, 3));
                        var pulp = db.FindItem("item_cactus_pulp"); if (pulp != null) inv.Add(new ItemInstance(pulp, 2));
                        var tooth = db.FindItem("item_worm_tooth"); if (tooth != null) inv.Add(new ItemInstance(tooth, 3));
                    }
                }
                UIMessageEvent.Show("The Great Sandworm is dead!  +" + gold + " gold, +" + xp + " XP", new Color(1f, 0.85f, 0.5f));
            }
        }
    }
}
