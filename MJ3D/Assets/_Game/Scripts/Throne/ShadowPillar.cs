using System.Collections;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// One of the ten pillars of the shadow host (design: "Shadow pillars rise, topped with black flames. Each pillar stands
    /// for one boss. When a boss falls, its pillar cracks and collapses, and her protection weakens"). Built in Blender as
    /// three drums and a brazier cap (Resources/Keep/KP_Pillar*); it rises out of the floor in "The Clerk", burns black
    /// on top while its shadow lives, and when the shadow falls it cracks, the flame gutters out, and the drums come down
    /// with a crash. Placed along the Throne Hall's columns by the Keep builder.
    /// </summary>
    public class ShadowPillar : MonoBehaviour
    {
        public int index;
        public float height = 7f;

        Transform[] drums;
        GameObject flames;
        Light glow;
        bool raised, fallen;

        public bool Raised => raised;
        public bool Fallen => fallen;

        void Awake() => Build();

        void Build()
        {
            if (drums != null) return;
            var parts = new System.Collections.Generic.List<Transform>();
            string[] names = { "KP_PillarBase", "KP_PillarDrum", "KP_PillarDrum", "KP_PillarCap" };
            float y = 0f;
            for (int i = 0; i < names.Length; i++)
            {
                var src = Resources.Load<GameObject>("Keep/" + names[i]);
                GameObject g;
                float h = height / names.Length;
                if (src != null) { g = Instantiate(src, transform, false); }
                else
                {
                    // until the pillar's own pieces are approved: the Keep's approved column, cut into the same drums
                    var col = Resources.Load<GameObject>("Keep/KW_Column");
                    g = col != null ? Instantiate(col, transform, false) : new GameObject(names[i]);
                    g.transform.localScale = new Vector3(1.1f, h / 7f, 1.1f);
                }
                g.name = names[i] + " " + i;
                g.transform.localPosition = Vector3.up * y;
                y += h;
                parts.Add(g.transform);
            }
            drums = parts.ToArray();
            flames = ShadowForm.BlackFlames(transform, Vector3.up * (height + 0.2f), 0.55f, 1.1f, 34f);
            glow = new GameObject("Pillar Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * (height + 0.8f);
            glow.type = LightType.Point; glow.range = 9f; glow.intensity = 2.2f; glow.color = ShadowForm.Rim; glow.shadows = LightShadows.None;
            SetRaised(false);
        }

        /// <summary>Down in the floor (before "The Clerk"), or standing at once (a loaded fight).</summary>
        public void SetRaised(bool up)
        {
            Build();
            raised = up; fallen = false;
            transform.localPosition = new Vector3(transform.localPosition.x, up ? 0f : -height - 0.5f, transform.localPosition.z);
            gameObject.SetActive(up);
            if (flames != null) flames.SetActive(up);
            if (glow != null) glow.enabled = up;
        }

        /// <summary>Rise out of the floor over <paramref name="seconds"/> (the cutscene's shot of them going up).</summary>
        public IEnumerator Rise(float seconds)
        {
            Build();
            gameObject.SetActive(true);
            fallen = false;
            Vector3 p = transform.localPosition;
            float from = -height - 0.5f;
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 0.6f, 0.8f + index * 0.03f, transform.position);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 0.3f, 1.4f, new Color(0.3f, 0.25f, 0.22f));
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                transform.localPosition = new Vector3(p.x, Mathf.Lerp(from, 0f, k), p.z);
                yield return null;
            }
            transform.localPosition = new Vector3(p.x, 0f, p.z);
            raised = true;
            if (flames != null) flames.SetActive(true);
            if (glow != null) glow.enabled = true;
            Audio.AudioDirector.Play(Audio.SfxKind.FireRoar, 0.5f, 0.7f, transform.position + Vector3.up * height);
        }

        /// <summary>Its shadow fell: it cracks, the black flame gutters out, and the drums topple with a crash.</summary>
        public void Collapse()
        {
            if (fallen || !gameObject.activeInHierarchy) return;
            fallen = true;
            StartCoroutine(Falling());
        }

        IEnumerator Falling()
        {
            Vector3 top = transform.position + Vector3.up * height;
            Audio.AudioDirector.Play(Audio.SfxKind.WoodSnap, 0.7f, 0.5f, top);   // stone cracking
            ShadowForm.Burst(top, 1.4f);
            yield return new WaitForSeconds(0.35f);
            if (flames != null) foreach (var ps in flames.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { if (glow != null) glow.intensity = Mathf.Lerp(2.2f, 0f, t / 0.6f); yield return null; }
            if (glow != null) glow.enabled = false;
            // the drums come down: the upper ones tip outward and drop, each landing with its own thud
            Vector3 away = transform.position - transform.parent.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.right;
            away.Normalize();
            for (int i = drums.Length - 1; i >= 1; i--) StartCoroutine(Topple(drums[i], away, 0.15f * (drums.Length - 1 - i)));
            yield return new WaitForSeconds(1.1f);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.9f, 0.7f, transform.position);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.25f);
            VFX.SpellVfx.Burst(transform.position + away * 2f + Vector3.up * 0.4f, 2.4f, new Color(0.45f, 0.4f, 0.36f));
        }

        IEnumerator Topple(Transform d, Vector3 away, float delay)
        {
            yield return new WaitForSeconds(delay);
            Vector3 p0 = d.position; Quaternion r0 = d.rotation;
            Vector3 axis = Vector3.Cross(Vector3.up, away);
            Vector3 land = new Vector3(p0.x, transform.position.y + 0.4f, p0.z) + away * (p0.y - transform.position.y) * 0.8f;
            float seconds = 0.7f + delay;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                d.position = Vector3.Lerp(p0, land, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f - Vector3.up * (k * k) * 0.2f;
                d.rotation = Quaternion.AngleAxis(Mathf.Lerp(0f, 88f, k * k), axis) * r0;
                yield return null;
            }
            d.position = land; d.rotation = Quaternion.AngleAxis(88f, axis) * r0;
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.8f, 0.6f, land);
        }
    }
}
