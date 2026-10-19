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
        public const string DoneFlag = "sandworm_dead";
        public static bool InProgress => worm != null && !done;
        static Sandworm worm;
        static Vector3 start;
        static bool done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { worm = null; done = false; }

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

        static void OnDefeated()
        {
            done = true;
            var s = GameSession.Current;
            var hero = Hero.Current;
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
                    }
                }
                UIMessageEvent.Show("The Great Sandworm is dead!  +" + gold + " gold, +" + xp + " XP", new Color(1f, 0.85f, 0.5f));
            }
            if (DesertManager.Current != null) DesertManager.Current.AfterSandworm();
        }
    }
}
