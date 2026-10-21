using Ashvale.World;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// The great lamp at the top of the lighthouse. The keeper lights it every dusk and puts it out at sunrise:
    /// a warm glow that lights the gallery and the breakwater below, and a slow beam sweeping the sea.
    /// </summary>
    public class LighthouseLamp : MonoBehaviour
    {
        public Light glow, beam;
        public Transform beamPivot;
        public Renderer flame;
        public float turnSpeed = 24f;

        void Update()
        {
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool lit = CoastTime.IsDark(hour);
            if (glow != null) glow.enabled = lit;
            if (beam != null) beam.enabled = lit;
            if (flame != null) flame.enabled = lit;
            if (lit && beamPivot != null) beamPivot.Rotate(0f, turnSpeed * Time.deltaTime, 0f, Space.World);
            if (lit && glow != null) glow.intensity = 3.2f + Mathf.Sin(Time.time * 7f) * 0.08f;
        }
    }
}
