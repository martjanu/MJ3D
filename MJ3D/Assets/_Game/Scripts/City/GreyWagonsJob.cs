using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "Grey Wagons" (the north road): the Garrison's grey wagon waits outside the north gate ("wagon_escort");
    /// by day you ride out with it. On the road it's ambushed — fighters in grey cloaks. When they're down their leader,
    /// Corra Flint (an NPC, there from <see cref="Beaten"/>), makes you look inside: people in chains and sealed crates
    /// glowing violet. Let the wagon roll on (the Garrison's bounty) or let the prisoners run (Lowtown remembers). Either
    /// ends the job. Walk away mid-fight and the ambush melts back into the grass. Added to the Vellmark manager at runtime.
    /// </summary>
    public class GreyWagonsJob : MonoBehaviour
    {
        public const string Quest = "q_ch5_job_grey_wagons";
        public const string Beaten = "ch5_wagons_beaten", Resolved = "ch5_wagons_resolved", Defended = "ch5_wagons_defended", Freed = "ch5_wagons_freed";
        public const string FighterId = "enemy_c5_grey_cloak", WagonSite = "wagon_escort";
        public const string DefendAction = "vm_wagons_defend", FreeAction = "vm_wagons_free";
        /// <summary>Scene objects the builder makes: the wagon (it carries the site) and where the ambush happens.</summary>
        public const string WagonName = "Grey Wagon", AmbushName = "Grey Wagon Ambush";
        public const int GarrisonBounty = 50;
        const float DayFrom = 6f, DayTo = 19f, Near = 45f;

        readonly JobSquad cloaks = new JobSquad();
        Vector3 wagonHome; Quaternion wagonHomeRot; bool homeKnown, moving;
        float nextCheck;

        static GameSession S => GameSession.Current;
        static bool On => S != null && S.Quests.StateOf(Quest) == QuestState.Active;

        void OnEnable()
        {
            JobSite.Handlers[WagonSite] = Escort;
            Dialogue.DialogueActions.Register(DefendAction, () => Resolve(false));
            Dialogue.DialogueActions.Register(FreeAction, () => Resolve(true));
        }

        void OnDisable()
        {
            JobSite.Handlers.Remove(WagonSite);
            Dialogue.DialogueActions.Unregister(DefendAction);
            Dialogue.DialogueActions.Unregister(FreeAction);
        }

        bool Escort(Hero hero)
        {
            var s = S; if (!On || s.Flags.Has(Beaten) || moving || cloaks.Spawned) return false;
            float h = s.Clock != null ? s.Clock.Hour : 12f;
            if (h < DayFrom || h >= DayTo) { UIMessageEvent.Show("The driver is asleep under the wagon. \"We roll by day, guild. Come back at first light.\"", new Color(0.85f, 0.8f, 0.7f)); return true; }
            var wagon = GameObject.Find(WagonName); var ambush = GameObject.Find(AmbushName);
            if (wagon == null || ambush == null) { Debug.LogError("[GreyWagons] no '" + WagonName + "' or '" + AmbushName + "' in the scene."); return true; }
            StartCoroutine(RideOut(wagon.transform, ambush.transform));
            return true;
        }

        IEnumerator RideOut(Transform wagon, Transform ambush)
        {
            moving = true;
            if (!homeKnown) { wagonHome = wagon.position; wagonHomeRot = wagon.rotation; homeKnown = true; }
            UIMessageEvent.Show("The driver cracks the whip. The grey wagon creaks out onto the north road, you walking beside it.", new Color(0.85f, 0.85f, 0.75f));
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(0.9f);
            wagon.SetPositionAndRotation(ambush.position, ambush.rotation);
            GameSession.PlaceHero(ambush.position + ambush.rotation * new Vector3(2.6f, 0f, -1f), ambush.eulerAngles.y);
            yield return new WaitForSeconds(0.4f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            yield return new WaitForSeconds(0.8f);
            if (cloaks.Spawn(FighterId, ambush.position, ambush.eulerAngles.y, 4, 2.8f, transform))
                UIMessageEvent.Show("A whistle from the ditch. Grey cloaks rise out of the long grass ahead — the driver dives under his seat. \"Leave the wagon and walk away!\"", new Color(0.95f, 0.75f, 0.5f));
            moving = false;
        }

        void SendWagonHome()
        {
            var wagon = GameObject.Find(WagonName);
            if (wagon != null && homeKnown) wagon.transform.SetPositionAndRotation(wagonHome, wagonHomeRot);
        }

        static void Resolve(bool free)
        {
            var s = S; if (s == null || s.Flags.Has(Resolved) || !s.Flags.Has(Beaten)) return;
            s.Flags.Set(free ? Freed : Defended, true);
            if (!free) { GuildJobs.GiveGold(GarrisonBounty); UIMessageEvent.Show("The wagon rolls on north. At the gate the Garrison pays " + GarrisonBounty + " gold, and nobody asks what was in it.", new Color(0.9f, 0.8f, 0.6f)); }
            else { s.Flags.Set(FogRunnersJob.LowtownTrust, true); UIMessageEvent.Show("Chains clatter on the road. The prisoners stumble off into the grass after the grey cloaks. The driver will say bandits took them.", new Color(0.75f, 0.85f, 0.95f)); }
            VellmarkStory.Mark(Resolved);
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var hero = Hero.Current;
            if (S == null || hero == null || !cloaks.Spawned) return;
            var ambush = GameObject.Find(AmbushName);
            bool away = ambush != null && Vector3.Distance(hero.transform.position, ambush.transform.position) > Near;
            if (!On || (!cloaks.AllDown && away))
            {
                cloaks.Clear(); SendWagonHome();
                if (On) UIMessageEvent.Show("The grey cloaks melt back into the long grass. The wagon turns round for the gate — it'll try again tomorrow.", new Color(0.85f, 0.8f, 0.7f));
                return;
            }
            if (!cloaks.AllDown) return;
            cloaks.Forget();
            VellmarkStory.Mark(Beaten);
            UIMessageEvent.Show("The last grey cloak goes down. A woman steps out of the grass, hands open. \"Before you call it a job well done — look in the wagon.\"", new Color(0.85f, 0.85f, 0.75f));
        }
    }
}
