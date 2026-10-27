using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "The Ledger" (Crown Hill, the High Ward): Lord Edric Varne's tax ledger was stolen from the Magistracy.
    /// He sends you after the cutpurses who took it: they hole up behind the Harbour Warehouses ("ledger_hideout"). Beat
    /// them, open their strongbox ("ledger_box") and read the ledger: tax money paid to "the deep works", crystal shipped
    /// north. Back at the Magistracy, hand it over whole (his thanks, in gold) or keep the page about the deep works.
    /// Either ends the job. Added to the Vellmark manager at runtime.
    /// </summary>
    public class LedgerJob : MonoBehaviour
    {
        public const string Quest = "q_ch5_job_ledger";
        public const string Briefed = "ch5_ledger_briefed", ThievesBeaten = "ch5_ledger_thieves", Found = "ch5_ledger_found",
                            Resolved = "ch5_ledger_resolved", Returned = "ch5_ledger_returned", PageKept = "ch5_ledger_page";
        public const string CutpurseId = "enemy_c5_cutpurse", HideoutSite = "ledger_hideout", BoxSite = "ledger_box";
        public const string BriefAction = "vm_ledger_briefed", ReturnAction = "vm_ledger_return", KeepPageAction = "vm_ledger_keep_page";
        public const int Thanks = 40;
        const float Near = 40f;

        readonly JobSquad thieves = new JobSquad();
        Vector3 hideout;
        float nextCheck;

        static GameSession S => GameSession.Current;
        static bool On => S != null && S.Quests.StateOf(Quest) == QuestState.Active;

        void OnEnable()
        {
            JobSite.Handlers[HideoutSite] = Hideout;
            JobSite.Handlers[BoxSite] = Box;
            Dialogue.DialogueActions.Register(BriefAction, () => VellmarkStory.Mark(Briefed));
            Dialogue.DialogueActions.Register(ReturnAction, () => Resolve(false));
            Dialogue.DialogueActions.Register(KeepPageAction, () => Resolve(true));
        }

        void OnDisable()
        {
            JobSite.Handlers.Remove(HideoutSite);
            JobSite.Handlers.Remove(BoxSite);
            Dialogue.DialogueActions.Unregister(BriefAction);
            Dialogue.DialogueActions.Unregister(ReturnAction);
            Dialogue.DialogueActions.Unregister(KeepPageAction);
        }

        bool Hideout(Hero hero)
        {
            var s = S; if (!On || s.Flags.Has(ThievesBeaten)) return false;
            if (!s.Flags.Has(Briefed)) { UIMessageEvent.Show("A back door, barred from inside. Lord Varne at the Magistracy should tell you more before you go kicking it in.", new Color(0.85f, 0.8f, 0.7f)); return true; }
            if (thieves.Spawned) return true;
            var site = JobSite.Find(HideoutSite);
            hideout = site.transform.position;
            // the site faces the door; they come out of it into the street
            if (!thieves.Spawn(CutpurseId, hideout, site.transform.eulerAngles.y + 180f, 4, 2.4f, transform)) return true;
            UIMessageEvent.Show("The bar gives. Inside, four faces turn from a card game — and four knives come out. \"The noble sent a dog!\"", new Color(0.95f, 0.75f, 0.5f));
            return true;
        }

        bool Box(Hero hero)
        {
            var s = S; if (!On || s.Flags.Has(Found)) return false;
            if (!s.Flags.Has(ThievesBeaten)) { UIMessageEvent.Show("A strongbox under a tarp. Not with its owners at your back.", new Color(0.9f, 0.8f, 0.6f)); return true; }
            VellmarkStory.Mark(Found);
            UIMessageEvent.Show("Under the coins, a ledger bound in red leather. You read a page before you can stop yourself: tax receipts, district by district — and every month the biggest sum goes to \"the deep works\". Below it, a tally: \"crystal, 40 crates, north road\".", new Color(0.85f, 0.75f, 1f));
            return true;
        }

        static void Resolve(bool keepPage)
        {
            var s = S; if (s == null || s.Flags.Has(Resolved) || !s.Flags.Has(Found)) return;
            s.Flags.Set(keepPage ? PageKept : Returned, true);
            if (!keepPage) { GuildJobs.GiveGold(Thanks); UIMessageEvent.Show("Lord Varne counts the pages, twice, and gives you " + Thanks + " gold for your discretion.", new Color(0.9f, 0.8f, 0.6f)); }
            else UIMessageEvent.Show("He doesn't count the pages. The one about the deep works is folded small in your boot.", new Color(0.8f, 0.75f, 0.95f));
            VellmarkStory.Mark(Resolved);
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var s = S; var hero = Hero.Current;
            if (s == null || hero == null || !thieves.Spawned) return;
            if (!On) { thieves.Clear(); return; }
            // walked off: they bar the door again
            if (!thieves.AllDown && Vector3.Distance(hero.transform.position, hideout) > Near) { thieves.Clear(); return; }
            if (!thieves.AllDown) return;
            thieves.Forget();
            VellmarkStory.Mark(ThievesBeaten);
            UIMessageEvent.Show("The last cutpurse goes down. In the corner, under a tarp: a strongbox.", new Color(0.85f, 0.85f, 0.75f));
        }
    }
}
