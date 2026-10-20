using Ashvale.Core;
using UnityEngine;

namespace Ashvale.CameraSystem
{
    /// <summary>
    /// Fixed-angle (~45 degrees) follow camera. Z / X rotate the view around the hero in 90 degree steps
    /// (like Don't Starve), the mouse wheel zooms in steps, and <see cref="AddTrauma"/> adds a smooth,
    /// self-decaying camera shake that never touches gameplay transforms.
    /// Put this on the camera object itself.
    /// </summary>
    public class IsoCameraRig : MonoBehaviour
    {
        [SerializeField] Transform target;

        [Header("Angle")]
        [Tooltip("Downward tilt in degrees. 45-50 gives the classic action-RPG look.")]
        [SerializeField, Range(30f, 70f)] float pitch = 48f;
        [SerializeField] float startYaw = 45f;
        [Tooltip("Degrees per Z / X press.")]
        [SerializeField] float rotateStep = 90f;
        [SerializeField, Range(1f, 20f)] float rotateSmooth = 8f;

        [Header("Zoom")]
        [SerializeField] float distance = 20f;
        [SerializeField] float minDistance = 11f;
        [SerializeField] float maxDistance = 30f;
        [Tooltip("Each wheel notch multiplies the distance by this factor (in or out).")]
        [SerializeField, Range(1.01f, 1.5f)] float zoomStep = 1.12f;
        [SerializeField, Range(1f, 20f)] float zoomSmooth = 10f;

        [Header("Follow")]
        [SerializeField, Range(1f, 30f)] float followSmooth = 12f;
        [SerializeField] Vector3 targetOffset = new Vector3(0f, 1f, 0f);

        [Header("Shake")]
        [SerializeField] float maxShakeOffset = 0.35f;
        [SerializeField] float traumaDecay = 1.6f;

        float yaw, targetYaw, currentDistance, trauma, shakeTime;
        Vector3 focus;

        /// <summary>The active gameplay camera (for shake and screen-space UI).</summary>
        public static IsoCameraRig Main { get; private set; }

        public Transform Target { get => target; set { target = value; SnapToTarget(); } }

        void OnEnable() => Main = this;
        void OnDisable() { if (Main == this) Main = null; }

        /// <summary>Current yaw in degrees.</summary>
        public float Yaw => yaw;
        /// <summary>The zoom the camera eases toward (clamped to the wheel range).</summary>
        public float Distance { get => distance; set => distance = Mathf.Clamp(value, minDistance, maxDistance); }

        /// <summary>Add camera shake (0..1). Hits add up; shake = trauma squared, decays over time.</summary>
        public void AddTrauma(float amount) { if (Core.GameSettings.ScreenShake) trauma = Mathf.Clamp01(trauma + amount); }

        void Start()
        {
            yaw = targetYaw = startYaw;
            currentDistance = distance;
            SnapToTarget();
        }

        void LateUpdate()
        {
            if (GameInput.RotateLeftPressed) targetYaw -= rotateStep;
            if (GameInput.RotateRightPressed) targetYaw += rotateStep;

            float wheel = GameInput.Zoom;
            if (wheel > 0.01f) distance = Mathf.Max(minDistance, distance / zoomStep);
            else if (wheel < -0.01f) distance = Mathf.Min(maxDistance, distance * zoomStep);

            float dt = Time.unscaledDeltaTime;
            yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-rotateSmooth * dt));
            currentDistance = Mathf.Lerp(currentDistance, distance, 1f - Mathf.Exp(-zoomSmooth * dt));

            if (target != null)
                focus = Vector3.Lerp(focus, target.position + targetOffset, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));

            Apply(dt);
        }

        /// <summary>Jump straight to the target (teleports, floor changes) instead of gliding.</summary>
        public void SnapToTarget()
        {
            if (target != null) focus = target.position + targetOffset;
            Apply(0f);
        }

        void Apply(float dt)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos = focus - rot * Vector3.forward * currentDistance;

            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - traumaDecay * dt);
                shakeTime += dt * 25f;
                float s = trauma * trauma * maxShakeOffset;
                pos += rot * new Vector3(
                    (Mathf.PerlinNoise(shakeTime, 0.1f) - 0.5f) * 2f * s,
                    (Mathf.PerlinNoise(0.7f, shakeTime) - 0.5f) * 2f * s, 0f);
            }

            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
