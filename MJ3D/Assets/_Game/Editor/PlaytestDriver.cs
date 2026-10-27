using System.Text;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Editor-only helpers for scripted play-tests (called from MCP execute_code while in Play mode): talk to an NPC
    /// through the real dialogue graph and pick choices by their text, put down the enemies a job spawned, read quest
    /// states. Never used by the game itself.
    /// </summary>
    public static class PlaytestDriver
    {
        public static NpcBrain Npc(string id)
        {
            foreach (var n in NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == id) return n;
            return null;
        }

        /// <summary>Talk to <paramref name="npcId"/> and take, in order, the choice whose text contains each pick.
        /// Returns a transcript (node ids, lines, choices), or where it went wrong.</summary>
        public static string Talk(string npcId, params string[] picks)
        {
            var hero = Hero.Current;
            var npc = Npc(npcId);
            if (hero == null || npc == null) return "TALK " + npcId + ": " + (hero == null ? "no hero" : "not present");
            var r = hero.GetComponent<HeroDialogue>().Runner;
            var sb = new StringBuilder("TALK " + npcId + ":");
            if (!r.Start(npc.Definition.dialogue)) return sb.Append(" no entry node passes").ToString();
            sb.Append(" [" + r.Node.id + "]");
            foreach (var pick in picks)
            {
                int idx = -1;
                for (int i = 0; i < r.Choices.Count; i++) if (r.Choices[i].text.Contains(pick)) { idx = i; break; }
                if (idx < 0)
                {
                    sb.Append(" MISSING '" + pick + "' among:");
                    foreach (var c in r.Choices) sb.Append(" '" + c.text + "'");
                    r.End();
                    return sb.ToString();
                }
                sb.Append(" > " + pick);
                r.Choose(idx);
                if (!r.IsActive) break;
                sb.Append(" [" + r.Node.id + "]");
            }
            if (r.IsActive)
            {
                sb.Append(" — offers:"); foreach (var c in r.Choices) sb.Append(" '" + c.text + "'");
                r.End();
            }
            // as DialogueWindow does when a talk closes: a cutscene the choice asked for, then any story scene earned
            if (!string.IsNullOrEmpty(r.RequestedCutscene))
            {
                sb.Append(" ▶ cutscene " + r.RequestedCutscene);
                var id = r.RequestedCutscene; r.RequestedCutscene = null;
                Cinematics.StoryCutscenes.Play(id);
            }
            Cinematics.StoryDirector.PlayPending();
            return sb.ToString();
        }

        /// <summary>Put down every living enemy under the Vellmark manager (a job's fight). How many.</summary>
        public static int KillJobEnemies()
        {
            var vm = City.VellmarkManager.Current; if (vm == null) return 0;
            int n = 0;
            foreach (var e in vm.GetComponentsInChildren<AI.EnemyAI>())
                if (!e.IsDead) { e.Damageable.Invulnerable = false; e.Damageable.HealthFloor = 0f; e.Damageable.ApplyDamage(Combat.DamageInfo.Simple(1e7f, Combat.DamageType.Physical, Hero.Current != null ? Hero.Current.gameObject : null)); n++; }
            return n;
        }

        public static string Quests(params string[] ids)
        {
            var s = GameSession.Current; if (s == null) return "no session";
            var sb = new StringBuilder();
            foreach (var id in ids) sb.Append(id.Replace("q_ch5_", "") + "=" + s.Quests.StateOf(id) + " ");
            return sb.ToString();
        }

        /// <summary>A scene smoke check: skips a playing cutscene, then reports the scene, whether the hero stands on
        /// the NavMesh, how many people are up (and any whose schedule spot is missing here), and the active quests.</summary>
        public static string Smoke()
        {
            var s = GameSession.Current; var h = Hero.Current;
            var sb = new StringBuilder(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " t" + Time.time.ToString("F0"));
            if (Cinematics.Cutscene.Active) { Cinematics.Cutscene.Current.Skip(); sb.Append(" (skipped a cutscene)"); }
            if (h != null) sb.Append(" hero " + h.transform.position.ToString("F0") + (UnityEngine.AI.NavMesh.SamplePosition(h.transform.position, out _, 0.6f, UnityEngine.AI.NavMesh.AllAreas) ? " on NavMesh" : " OFF NAVMESH")
                                     + (h.gameObject.activeInHierarchy ? "" : " (hidden)"));
            else sb.Append(" NO HERO");
            int people = 0; foreach (var n in NpcBrain.All) if (n != null) people++;
            sb.Append(" · people " + people);
            if (s != null)
            {
                sb.Append(" · active:");
                foreach (var q in s.Quests.All) if (q.Def != null && s.Quests.StateOf(q.Def.id) == Ashvale.Quests.QuestState.Active) sb.Append(" " + q.Def.id);
            }
            return sb.ToString();
        }

        /// <summary>Set a story flag the way the game does (Flag objectives hear it).</summary>
        public static void Flag(params string[] flags)
        {
            var s = GameSession.Current; if (s == null) return;
            foreach (var f in flags) { s.Flags.Set(f, true); s.Quests.OnKeyEvent(Ashvale.Quests.ObjectiveKind.Flag, f); }
        }

        /// <summary>Count <paramref name="n"/> kills of an enemy id toward Kill objectives (no fight).</summary>
        public static void Kill(string enemyId, int n)
        {
            var s = GameSession.Current; if (s == null) return;
            for (int i = 0; i < n; i++) s.Quests.OnKill(enemyId);
        }

        /// <summary>Walk up to an NPC (placed in front of them) and talk: see <see cref="Talk"/>.</summary>
        public static string TalkTo(string npcId, params string[] picks)
        {
            var n = Npc(npcId);
            if (n != null) GameSession.PlaceHero(n.transform.position + n.transform.forward * 2f, n.transform.eulerAngles.y + 180f);
            return Talk(npcId, picks);
        }

        public static void Place(Vector3 at, float yaw = 0f) => GameSession.PlaceHero(at, yaw);

        public static void PlaceNear(string objectOrSpot, float back = 2.2f)
        {
            var go = GameObject.Find(objectOrSpot);
            if (go == null) go = GameObject.Find("Spot " + objectOrSpot);
            if (go != null) GameSession.PlaceHero(go.transform.position + go.transform.forward * back, go.transform.eulerAngles.y + 180f);
        }
    }
}
