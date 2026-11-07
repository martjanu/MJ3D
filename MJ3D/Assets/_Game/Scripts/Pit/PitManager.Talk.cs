using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The left mouse button talks (the user, 2026-11-07: no buttons on screen; left talks, right attacks): a left click on
    /// a prisoner walks the hero over and opens <see cref="PitTalk"/>; on Old Corvin or Nyx it opens their own talk. The
    /// right button stays as it always was (walk, attack).
    /// </summary>
    public partial class PitManager
    {
        Coroutine talkWalk;
        public const float TalkReach = 2.3f;

        void TalkInput()
        {
            if (!GameInput.SelectPressed || Aboard || hopping || roping || sleeping || UI.DialogueWindow.IsOpen || Cinematics.Cutscene.Active) return;
            var hero = Hero.Current;
            var cam = Camera.main;
            if (hero == null || !hero.IsAlive || cam == null || !hero.Movement.AcceptInput) return;
            var t = CursorPick.Target(GameInput.MouseRay(cam), 200f);
            if (t == null) return;
            var pp = t.GetComponentInParent<PitPrisoner>();
            if (pp != null && pp.Alive)
            {
                if (pp.Hostile) { PitTalk.Talk(pp); return; }   // a threat, from where they stand
                if (talkWalk != null) StopCoroutine(talkWalk);
                talkWalk = StartCoroutine(WalkToTalk(hero, pp));
                return;
            }
            var npc = t.GetComponentInParent<Npc.NpcBrain>();
            if (npc != null && hero.TryGetComponent(out Interaction.PlayerInteraction pi)) pi.Begin(npc);
        }

        IEnumerator WalkToTalk(Hero hero, PitPrisoner pp)
        {
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                if (pp == null || !pp.Alive || hero == null || !hero.IsAlive || pp.Hostile) { talkWalk = null; yield break; }
                if (GameInput.MovePressed) { talkWalk = null; yield break; }   // he chose to go elsewhere
                var d = pp.transform.position - hero.transform.position; d.y = 0f;
                if (d.magnitude <= TalkReach) break;
                if (hero.Movement.AcceptInput) hero.Movement.MoveTo(pp.transform.position - d.normalized * (TalkReach * 0.7f));
                yield return null;
            }
            talkWalk = null;
            if (pp == null || hero == null) yield break;
            var to = pp.transform.position - hero.transform.position; to.y = 0f;
            if (to.magnitude > TalkReach + 0.5f) yield break;
            hero.Movement.Stop();
            if (to.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(to);
            PitTalk.Talk(pp);
        }
    }
}
