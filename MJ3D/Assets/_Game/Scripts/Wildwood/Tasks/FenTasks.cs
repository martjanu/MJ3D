using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Region 3's two tasks, and the bog itself. Across the fen's middle lies a belt of quaking bog
    /// (<see cref="WildwoodMap.InBog"/>): the ground takes anyone who walks it blind, slowly at first, then for good.
    /// Only the eel-catcher knows the one safe path. She wants fenwort from the mere's island for her hands; with it
    /// she ties her rags to the old stakes for him (<see cref="stakes"/> shown, <see cref="WildTasks.PathKnown"/>), and
    /// from then on the path bears him. The hunt won't follow into the bog either way (<see cref="HunterSenses"/>).
    /// </summary>
    public class FenTasks : MonoBehaviour
    {
        /// <summary>The stakes with her rags, along the safe path: shown once she's told him.</summary>
        public GameObject stakes;
        public NpcDefinition eelCatcher;
        public Transform eelSpot;

        WildwoodRegion region;
        float next, sinking, nextWarn, wake;
        bool spawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register() => DialogueActions.Register("c7_eel_path", TellThePath);

        void Awake() => region = GetComponent<WildwoodRegion>();

        void OnEnable()
        {
            if (stakes != null) stakes.SetActive(WildTasks.Has(WildTasks.PathKnown));
            wake = Time.time + 2f;   // (the hero is put at the start a frame or two after the region wakes)
            if (spawned || eelCatcher == null || eelSpot == null) return;
            spawned = true;
            var npc = NpcSpawner.Spawn(eelCatcher, transform, eelSpot.position, false);
            npc.transform.rotation = eelSpot.rotation;
        }

        /// <summary>The dialogue took the fenwort: she tells him the path, and ties her rags.</summary>
        static void TellThePath()
        {
            WildTasks.Finish(WildTasks.QEel, WildTasks.HerbGiven);
            WildwoodStory.Mark(WildTasks.PathKnown);
            var s = World.GameSession.Current;
            if (s != null && s.Quests.StateOf(WildTasks.QBog) == Quests.QuestState.Unavailable) s.StartQuest(WildTasks.QBog);
            var me = FindFirstObjectByType<FenTasks>();
            if (me != null && me.stakes != null) me.stakes.SetActive(true);
        }

        /// <summary>The bog takes him here (plain rule, for the tests): in the belt, and either off the path or not knowing it.</summary>
        public static bool Takes(float x, float z, bool pathKnown)
            => z > WildwoodMap.BogSouth && z < WildwoodMap.BogNorth && Mathf.Abs(x) < WildwoodMap.Half && (!pathKnown || WildwoodMap.InBog(x, z));

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || Time.time < wake) { sinking = 0f; return; }
            Vector2 p = WildwoodGround.Local(region, hero.transform.position);
            bool known = WildTasks.Has(WildTasks.PathKnown);
            if (Takes(p.x, p.y, known))
            {
                sinking += Time.deltaTime;
                if (hero.Status != null) hero.Status.ApplySlow(0.42f, 0.4f);
                if (sinking > 1.5f)
                {
                    // it has him: a twentieth of his health a second until he's back on firm ground
                    hero.Damageable.ApplyDamage(DamageInfo.Simple(hero.Damageable.Health.Max * 0.05f * Time.deltaTime, DamageType.Physical, gameObject));
                    if (Time.time >= nextWarn)
                    {
                        nextWarn = Time.time + 5f;
                        Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.6f, 0.6f, hero.transform.position);
                        UIMessageEvent.Warn(known ? "Off the path! The bog has your legs — back to the rags!" : "The ground gives under you, to the knee, to the thigh. Back! Back the way you came!");
                    }
                }
            }
            else sinking = Mathf.Max(0f, sinking - Time.deltaTime * 2f);

            if (Time.time < next) return;
            next = Time.time + 0.4f;
            if (!WildTasks.Has(WildTasks.HerbGiven))
            {
                if (p.y > WildwoodMap.BogSouth - 16f && p.y < WildwoodMap.BogNorth)
                    WildTasks.Reach(WildTasks.QEel, "The ground quakes like a drumskin. Black water in every footprint. Nobody crosses this blind. Nyx wrote of an eel-catcher who knows the way.");
                else if ((p - WildwoodMap.EelHut).magnitude < 26f)
                    WildTasks.Reach(WildTasks.QEel, null);
            }
            if (!WildTasks.Has(WildTasks.BogCrossed) && p.y > WildwoodMap.BogNorth + 6f)
                WildTasks.Finish(WildTasks.QBog, WildTasks.BogCrossed, "Firm ground. You don't look back at the bog. It looks back at you anyway.");
        }
    }
}
