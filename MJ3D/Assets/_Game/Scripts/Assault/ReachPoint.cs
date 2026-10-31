using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// A stage goal that is a place: when the body played reaches it during <see cref="stage"/> of <see cref="run"/>,
    /// the stage is done (the bell tower's door, the winch house, a street drain). A soft light marks it.
    /// </summary>
    public class ReachPoint : MonoBehaviour
    {
        public MissionRun run;
        public int stage;
        public float radius = 2.5f;
        public bool marked = true;

        Light mark;

        void Start()
        {
            if (!marked) return;
            mark = new GameObject("Goal Light").AddComponent<Light>();
            mark.transform.SetParent(transform, false);
            mark.transform.localPosition = Vector3.up * 2.5f;
            mark.type = LightType.Point; mark.range = 6f; mark.intensity = 2.5f; mark.color = new Color(1f, 0.85f, 0.45f);
            mark.shadows = LightShadows.None;
        }

        void Update()
        {
            bool live = run != null && run.Running && run.StageIndex == stage;
            if (mark != null) mark.enabled = live;
            if (!live) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            var d = hero.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude <= radius * radius) run.CompleteStage();
        }
    }
}
