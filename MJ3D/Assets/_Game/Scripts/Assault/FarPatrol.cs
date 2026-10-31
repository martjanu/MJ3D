using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Guards walking their round on the far walls (seen from the shore through the spyglass; the title's backdrop): a
    /// lantern-lit figure moving along <see cref="points"/> and back, pausing at each end. No NavMesh: it's scenery.
    /// </summary>
    public class FarPatrol : MonoBehaviour
    {
        public Vector3[] points = new Vector3[0];
        public float speed = 1.4f, pause = 4f;

        int at, dir = 1;
        float waitUntil;

        void Update()
        {
            if (points == null || points.Length < 2 || Time.time < waitUntil) return;
            var target = points[at];
            var d = target - transform.position;
            if (d.sqrMagnitude < 0.04f)
            {
                if (at + dir < 0 || at + dir >= points.Length) { dir = -dir; waitUntil = Time.time + pause; }
                at += dir;
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 5f);
        }
    }
}
