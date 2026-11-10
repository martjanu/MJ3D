using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Region 1's two tasks, watched from the hero's place (<see cref="WildTasks"/>): the Alder (it starts when he comes
    /// to its bank; done when he stands on the far side, by the ford or by raft) and the bridge's post (it starts when
    /// he comes near it; done when he's over the Cleft).
    /// </summary>
    public class RoadTasks : MonoBehaviour
    {
        WildwoodRegion region;
        WildwoodMap.Channel alder, cleft;
        float next;

        void Awake()
        {
            region = GetComponent<WildwoodRegion>();
            var s = WildwoodMap.Of(WildwoodStory.Road);
            alder = s.Find(WildwoodMap.Alder); cleft = s.Find(WildwoodMap.Cleft);
        }

        /// <summary>Somebody sees him or is after him.</summary>
        static bool Hunted()
        {
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && (h.SeesHero || (h.Ai != null && h.Ai.IsAggro))) return true;
            return false;
        }

        /// <summary>(Not in the region's first moments: the hero is put at its start a frame or two after it wakes.)</summary>
        void OnEnable() => next = Time.time + 2f;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.3f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return;
            Vector2 p = WildwoodGround.Local(region, hero.transform.position);
            if (!WildTasks.Has(WildTasks.RiverCrossed))
            {
                float bank = alder.Distance(p.x, p.y, out _), side = p.y - alder.ZAt(p.x);
                if (side < 0f && bank < 20f)
                    WildTasks.Reach(WildTasks.QRiver, "The Alder. Brown, fast, and deeper than you are tall. You're not wading that. There has to be a way across somewhere.");
                else if (side > alder.width * 0.5f + 2f)
                    WildTasks.Finish(WildTasks.QRiver, WildTasks.RiverCrossed, "Across the Alder. The dogs will have to find their own way over.");
            }
            WildTasks.NoticeGear(hero);
            if (!WildTasks.Has(WildTasks.PostPassed))
            {
                float side = p.y - cleft.ZAt(p.x);
                float toPost = (p - WildwoodMap.BridgePost).magnitude;
                if (side < 0f && toPost < 42f && !WildTasks.Has(WildTasks.PostSeen) && GameSession.Current != null
                    && GameSession.Current.Quests.StateOf(WildTasks.QPost) == Quests.QuestState.Unavailable && !Cinematics.CutsceneGallery.Testing)
                {
                    // its scene, the first time he comes near with nobody after him: he looks the post over, and the task is his.
                    // With the hunt on his heels there's no time to look: he gets the thought alone, once he's right up against it.
                    if (!Hunted()) Cinematics.BridgePostScene.Play();
                    else if (toPost < 16f)
                    {
                        WildwoodStory.Mark(WildTasks.PostSeen);
                        WildTasks.Reach(WildTasks.QPost, "One bridge over the Cleft, and the watch sitting on it, a bar across its far end. They lift it for their own without a glance. In a warden's cap and tabard...");
                    }
                }
                else if (side > cleft.width * 0.5f + 5f)
                    WildTasks.Finish(WildTasks.QPost, WildTasks.PostPassed, "Over the Cleft, under their noses.");
            }
        }
    }
}
