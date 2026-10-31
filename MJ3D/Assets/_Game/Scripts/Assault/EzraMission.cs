using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Ezra's mission (design §4 and the user's answers): first the reeds (a short scene: the tremor under the water, then
    /// Nyx's wave from the wall); 1. break the Water Gate and hold the gatehouse square against four waves — spears,
    /// crossbows on the wall, a mixed rush, a sergeant with a shield wall — with the Water Gate leader and a few rebels out
    /// of the reeds beside him, until Vaelor's violet flash; 2. cut up the gate street through the knights to the Iron
    /// Gate, and kill its captain within the clock (the knights keep coming; the captain's death ends his part).
    /// </summary>
    public class EzraMission : MonoBehaviour
    {
        public MissionRun run;
        public Damageable gate;
        public GameObject gateBars;
        public MissionWaves holdout, street;
        public RebelAlly[] rebels = new RebelAlly[0];
        public Transform captainAt;
        public EnemyDefinition captainKind;
        public EnemyAI enemyPrefab;

        EnemyAI captain;
        bool reedsShown, gateBroken, flashed;

        void Start()
        {
            if (run != null) run.StageStarted += OnStage;
            if (gate != null) gate.Died += OnGateBroken;
        }

        void OnDestroy()
        {
            if (run != null) run.StageStarted -= OnStage;
            if (gate != null) gate.Died -= OnGateBroken;
        }

        void OnStage(int stage)
        {
            holdout?.Clear(); street?.Clear();
            if (captain != null) Destroy(captain.gameObject);
            captain = null;
            flashed = false;
            foreach (var r in rebels) if (r != null) r.gameObject.SetActive(false);
            if (stage == 0)
            {
                gateBroken = false;
                if (gate != null) gate.Revive();
                if (gateBars != null) gateBars.SetActive(true);
                if (!reedsShown) { reedsShown = true; StartCoroutine(Cinematics.AssaultMissionScenes.InTheReeds()); }
                UIMessageEvent.Show("Break the Water Gate's bars.", new Color(0.95f, 0.75f, 0.45f));
            }
            else
            {
                if (gateBars != null) gateBars.SetActive(false);
                foreach (var r in rebels) if (r != null) r.gameObject.SetActive(true);   // they hold the Water Gate behind him
                street?.Begin();
                captain = enemyPrefab != null && captainKind != null && captainAt != null ? Dungeon.EnemyFactory.Spawn(enemyPrefab, captainKind, captainAt.position, 0f, transform, null) : null;
                if (captain != null) UI.BossBar.Expedition = captain;   // the bar shows while he's close
            }
        }

        void OnGateBroken()
        {
            if (gateBroken || run == null || run.StageIndex != 0) return;
            gateBroken = true;
            if (gateBars != null) gateBars.SetActive(false);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 1f, 0.9f, gate.transform.position);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.5f);
            UIMessageEvent.Show("The bars give with a scream of iron. The square fills with shouting. Out of the reeds behind you come the rebels.", new Color(0.95f, 0.75f, 0.45f));
            foreach (var r in rebels) if (r != null) { r.gameObject.SetActive(true); }
            holdout?.Begin();
        }

        void Update()
        {
            if (run == null || !run.Running) return;
            if (run.StageIndex == 0 && gateBroken && holdout != null && holdout.Done && !flashed)
            {
                flashed = true;
                StartCoroutine(Flash());
            }
            if (run.StageIndex == 1 && captain != null && captain.IsDead)
            {
                captain = null;
                street?.Clear();
                UIMessageEvent.Show("The captain goes down at the foot of the Iron Gate. The knights still coming falter. You stand at the gate and wait for it to open.", new Color(0.95f, 0.75f, 0.45f));
                run.CompleteStage();
            }
        }

        IEnumerator Flash()
        {
            var hero = Hero.Current;
            Vector3 sky = (hero != null ? hero.transform.position : transform.position) + new Vector3(30f, 45f, 60f);
            PortalCast.Open(sky, Vector3.down, PortalCast.Fold, 6f, 2.5f);
            UIMessageEvent.Show("A violet flash over the rooftops. Vaelor's signal: go.", new Color(0.82f, 0.72f, 1f));
            yield return new WaitForSeconds(2.5f);
            run.CompleteStage();
        }
    }
}
