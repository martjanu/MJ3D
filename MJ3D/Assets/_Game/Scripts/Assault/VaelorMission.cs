using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Vaelor's mission (design §4 and the user's answers): 1. fold from roof to roof through Ring I, unseen, to the roof
    /// over Nyx's stretch of shore, and fold her up onto the wall (he opens it: a goal of this stage); 2. follow the dust
    /// rising from a street drain to where the hero is drowning below, open a portal under him in time, then send the
    /// violet "go" flash; 3. fold up the Mage Tower and break the three ward stones on its roof while battle-mages come up
    /// the stairs in pairs. Folds cost mana; crystals on the roofs give it back.
    /// </summary>
    public class VaelorMission : MonoBehaviour
    {
        public MissionRun run;
        public MissionUse foldNyx, pull, flash;
        public MissionUse[] wardStones = new MissionUse[0];
        public MissionWaves mages;
        public ManaCrystal[] crystals = new ManaCrystal[0];
        public ParticleSystem drainDust;
        public GameObject ward;

        void Start()
        {
            if (run != null) run.StageStarted += OnStage;
            if (foldNyx != null) foldNyx.Finished += u => StartCoroutine(Next("Your portal opens on the shore below, and Nyx steps out of it onto the wall top. She doesn't look back."));
            if (pull != null) pull.Finished += u => StartCoroutine(Pulled());
            if (flash != null) { flash.Ready = () => pull == null || pull.Done; flash.notReadyLine = "Not yet. Him first."; flash.Finished += u => StartCoroutine(Flash()); }
            foreach (var w in wardStones) if (w != null) w.Finished += u => StoneBroken();
        }

        void OnDestroy() { if (run != null) run.StageStarted -= OnStage; }

        void OnStage(int stage)
        {
            foldNyx?.ResetUse(); pull?.ResetUse(); flash?.ResetUse();
            foreach (var w in wardStones) if (w != null) { w.ResetUse(); w.gameObject.SetActive(true); }
            foreach (var c in crystals) if (c != null) c.ResetCrystal();
            mages?.Clear();
            if (ward != null) ward.SetActive(true);
            if (drainDust != null) { if (stage == 1) drainDust.Play(); else drainDust.Stop(); }
            if (stage == 2) { mages?.Begin(); UIMessageEvent.Show("The Mage Tower. Fold up to its roof, and break the three stones that feed the ward.", new Color(0.82f, 0.72f, 1f)); }
            if (stage == 1) UIMessageEvent.Show("Dust rising from a street drain to the south: the tremor. He's under there.", new Color(0.82f, 0.72f, 1f));
        }

        IEnumerator Next(string line)
        {
            var hero = Hero.Current;
            if (hero != null) PortalCast.Open(hero.transform.position + hero.transform.forward * 2f, hero.transform.forward, PortalCast.Fold, 1.4f, 1.2f);
            UIMessageEvent.Show(line, new Color(0.82f, 0.72f, 1f));
            yield return new WaitForSeconds(1.5f);
            run.CompleteStage();
        }

        IEnumerator Pulled()
        {
            yield return Cinematics.AssaultMissionScenes.ThePull(pull != null ? pull.transform : null);
            UIMessageEvent.Show("Now the signal.", new Color(0.82f, 0.72f, 1f));
        }

        IEnumerator Flash()
        {
            var hero = Hero.Current;
            Vector3 sky = (hero != null ? hero.transform.position : transform.position) + Vector3.up * 40f;
            PortalCast.Open(sky, Vector3.down, PortalCast.Fold, 6f, 2.5f);
            UIMessageEvent.Show("A violet flash over the rooftops: go.", new Color(0.82f, 0.72f, 1f));
            yield return new WaitForSeconds(2f);
            run.CompleteStage();
        }

        void StoneBroken()
        {
            int left = 0;
            foreach (var w in wardStones) if (w != null && !w.Done) left++;
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.8f, 1.3f);
            if (left > 0) { UIMessageEvent.Show(left + (left == 1 ? " stone left." : " stones left."), new Color(0.82f, 0.72f, 1f)); return; }
            if (ward != null) ward.SetActive(false);
            mages?.Clear();
            UIMessageEvent.Show("The last stone splits. Far to the south the shimmer over the Iron Gate goes out like a candle.", new Color(0.82f, 0.72f, 1f));
            StartCoroutine(WardsPrice());
        }

        /// <summary>The ward's price (the user's change, 2026-10-31): the Towers' ward runs back up into him as it breaks —
        /// violet fire in his veins, his mana burned away. He hides it, and the mission ends; he dies at the Iron Gate.</summary>
        IEnumerator WardsPrice()
        {
            var hero = Hero.Current;
            Vector3 at = hero != null ? hero.transform.position : transform.position;
            yield return new WaitForSeconds(1.2f);
            VFX.SpellVfx.Burst(at + Vector3.up * 1.1f, 1.6f, PortalCast.Fold);
            Audio.AudioDirector.Play(Audio.SfxKind.FireRoar, 0.7f, 1.4f, at);
            Audio.AudioDirector.Play(Audio.SfxKind.HurtHero, 0.8f, 0.8f, at);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.35f);
            if (hero != null && hero.Mana != null) hero.Mana.SetCurrent(0f);
            UIMessageEvent.Show("The broken ward runs back into him: violet fire up both arms. Vaelor staggers, and catches himself.", new Color(0.82f, 0.72f, 1f));
            yield return new WaitForSeconds(2.6f);
            UIMessageEvent.Show("Vaelor: \"It's done. Go.\"", new Color(0.82f, 0.72f, 1f));
            yield return new WaitForSeconds(1.6f);
            run.CompleteStage();
        }
    }
}
