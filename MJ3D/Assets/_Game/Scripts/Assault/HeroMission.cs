using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The hero's mission (design §4, §15 and the user's answers): 1. down the pipe, the sewer's walkways, patrols and the
    /// blind crawlers, the dark stretches (Ember lights the way), a smugglers' cache with a powder keg — rolled to the
    /// rusted grate and lit with Ember: the tremor; 2. the flooding tunnel — two valves while the water rises, the grate
    /// ahead jams, the water to his chin and a breath clock, then Vaelor's portal pulls him out onto a Ring II street;
    /// 3. Ring II's back streets (most guards ran south to Ezra) to the winch house; 4. clear it, bar the door, hold it
    /// until the violet flash and the ward breaks, then wind the winch: the Iron Gate opens.
    /// </summary>
    public class HeroMission : MonoBehaviour
    {
        public MissionRun run;
        public MissionUse keg, grate, valveA, valveB, barDoor, winch;
        public RisingWater flood;
        public MissionWaves sewerThings, streets, winchHouse, doorBreakers;
        public GameObject grateBars, exitGrate, wardShimmer;
        public Transform pullOut;
        public float holdSeconds = 25f;

        bool haveKeg, jammed, barred, wardDown;
        float barredAt;

        void Start()
        {
            if (run != null) run.StageStarted += OnStage;
            if (keg != null) keg.Finished += u => { haveKeg = true; UIMessageEvent.Show("A powder keg, dry under its oilcloth. You roll it ahead of you along the walkway.", new Color(0.9f, 0.85f, 0.7f)); };
            if (grate != null)
            {
                grate.Ready = () => haveKeg && EmberLit();
                grate.notReadyLine = "A rusted grate, solid. Something to blow it with — and a flame to light it.";
                grate.Finished += u => StartCoroutine(Tremor());
            }
            if (valveA != null) valveA.Finished += u => Valves();
            if (valveB != null) valveB.Finished += u => Valves();
            if (barDoor != null) barDoor.Finished += u => { barred = true; barredAt = Time.time; doorBreakers?.Begin(); UIMessageEvent.Show("The bar drops into its brackets. Fists, then axes, on the other side.", new Color(0.9f, 0.85f, 0.7f)); };
            if (winch != null) { winch.Ready = () => wardDown; winch.notReadyLine = "The ward still holds the gate. Hold the door — wait for Vaelor."; winch.Finished += u => StartCoroutine(Opened()); }
        }

        void OnDestroy() { if (run != null) run.StageStarted -= OnStage; }

        static bool EmberLit()
        {
            var h = Hero.Current;
            var l = h != null ? h.GetComponent<HeroLight>() : null;
            return l != null && l.LitRange > 0.1f;
        }

        void OnStage(int stage)
        {
            foreach (var u in new[] { keg, grate, valveA, valveB, barDoor, winch }) u?.ResetUse();
            sewerThings?.Clear(); streets?.Clear(); winchHouse?.Clear(); doorBreakers?.Clear();
            haveKeg = false; jammed = false; barred = false; wardDown = false;
            if (grateBars != null) grateBars.SetActive(stage == 0);
            if (exitGrate != null) exitGrate.SetActive(true);
            if (wardShimmer != null) wardShimmer.SetActive(true);
            flood?.ResetWater();
            switch (stage)
            {
                case 0: sewerThings?.Begin(); UIMessageEvent.Show("The pipe, the dark, the smell. Find a way through to the rusted grate under the first wall.", new Color(0.85f, 0.85f, 0.75f)); break;
                case 1: if (flood != null) flood.Rising = true; UIMessageEvent.Show("Water. Coming in fast behind you. Two valves ahead — turn them.", new Color(0.7f, 0.85f, 1f)); break;
                case 2: streets?.Begin(); UIMessageEvent.Show("Ring II, in the rain. Most of the garrison has run south. The winch house is by the Iron Gate.", new Color(0.85f, 0.85f, 0.75f)); break;
                case 3: winchHouse?.Begin(); UIMessageEvent.Show("The winch house. Clear it, bar the door, and hold until the ward is gone.", new Color(0.85f, 0.85f, 0.75f)); break;
            }
        }

        IEnumerator Tremor()
        {
            Audio.AudioDirector.Play(Audio.SfxKind.Fire, 0.6f, 1.6f, grate.transform.position);
            UIMessageEvent.Show("The fuse catches from your flame. Run!", new Color(1f, 0.7f, 0.4f));
            yield return new WaitForSeconds(2.2f);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 1f, 0.7f, grate.transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 1f, 0.9f, grate.transform.position);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.8f);
            if (grateBars != null) grateBars.SetActive(false);
            Canopy.CanopyFire.Add(transform, grate.transform.position, 1.2f, 1f, true, false);
            UIMessageEvent.Show("The grate's gone. Above you, the whole street must have felt that.", new Color(1f, 0.8f, 0.5f));
            yield return new WaitForSeconds(1.5f);
            run.CompleteStage();
        }

        void Valves()
        {
            if (valveA == null || valveB == null || !valveA.Done || !valveB.Done || jammed) return;
            jammed = true;
            UIMessageEvent.Show("The flow slows — and the grate ahead won't lift. Jammed. The water keeps coming.", new Color(0.7f, 0.85f, 1f));
            StartCoroutine(Drowning());
        }

        IEnumerator Drowning()
        {
            if (flood != null) { flood.secondsToChin = 10f; flood.Rising = true; }
            float t = 0f;
            while (t < 7f && run != null && run.Running && run.StageIndex == 1) { if (flood == null || flood.AtChin) t += Time.deltaTime; yield return null; }
            if (run == null || !run.Running || run.StageIndex != 1) yield break;
            yield return Cinematics.AssaultMissionScenes.PulledOut(pullOut);
            run.CompleteStage();
        }

        void Update()
        {
            if (run == null || !run.Running) return;
            if (run.StageIndex == 3 && barred && !wardDown && Time.time - barredAt >= holdSeconds)
            {
                wardDown = true;
                doorBreakers?.Clear();
                if (wardShimmer != null) wardShimmer.SetActive(false);
                PortalCast.Open(transform.position + new Vector3(60f, 50f, 120f), Vector3.down, PortalCast.Fold, 6f, 2.5f);
                UIMessageEvent.Show("A violet flash to the north-east — and the shimmer over the gate goes out. The ward's broken. The winch!", new Color(0.82f, 0.72f, 1f));
            }
        }

        IEnumerator Opened()
        {
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 1f, 0.8f, winch.transform.position);
            UIMessageEvent.Show("The chains run, the counterweights drop, and the Iron Gate grinds up.", new Color(0.9f, 0.85f, 0.7f));
            yield return new WaitForSeconds(1.5f);
            run.CompleteStage();
        }
    }
}
