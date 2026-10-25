using Ashvale.Coast;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// Fog lying on the galleon's deck itself (the scene fog does the rest, past her rails): soft sheets at ankle,
    /// knee and waist height drifting aft along her deck, grey by day and gone to black with the light.
    /// </summary>
    public class DeckFog : MonoBehaviour
    {
        Transform[] sheets;
        float[] alpha;
        Material mat;
        Transform ship;

        void Start()
        {
            var m = GhostShipManager.Current;
            ship = m != null && m.Ship != null ? m.Ship.transform : null;
            mat = SeaFog.FogMaterial();
            var rng = new System.Random(41);
            int n = 20;   // lighter than it was: a haze, not a blanket
            sheets = new Transform[n]; alpha = new float[n];
            for (int i = 0; i < n; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "Deck Fog";
                q.transform.SetParent(ship != null ? ship : transform, false);
                float s = 5f + (float)rng.NextDouble() * 6f;
                float y = 3.2f + (i % 4 == 0 ? 1.4f + (float)rng.NextDouble() * 0.8f : 0.15f + (float)rng.NextDouble() * 0.9f);
                q.transform.localPosition = new Vector3(-6.5f + (float)rng.NextDouble() * 13f, y, -16f + (float)rng.NextDouble() * 44f);
                q.transform.localRotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                q.transform.localScale = new Vector3(s, s * 0.7f, 1f);
                var rend = q.GetComponent<Renderer>(); rend.sharedMaterial = mat; rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                sheets[i] = q.transform;
            }
        }

        void Update()
        {
            if (sheets == null) return;
            var s = World.GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            float k = Mathf.Clamp01(World.DayNightLighting.Daylight(hour, CoastTime.DayStart, CoastTime.DuskStart) * 1.6f);
            var c = new Color(0.62f * k, 0.6f * k, 0.6f * k, 0.11f * k * (1f - (GhostShipManager.FogCleared ? 1f : Seals.FogLifted)));   // each broken seal thins it
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            for (int i = 0; i < sheets.Length; i++)
            {
                var p = sheets[i].localPosition;
                p.z -= Time.deltaTime * (0.35f + (i % 3) * 0.12f);
                if (p.z < -18f) p.z += 46f;
                sheets[i].localPosition = p;
                sheets[i].Rotate(0f, 0f, Time.deltaTime * (i % 2 == 0 ? 1.5f : -1.5f), Space.Self);
            }
        }
    }
}
