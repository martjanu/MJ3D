using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// The light the hero carries: a point light fed by the off-hand item (torch, lantern). Torches burn
    /// fuel (durability) while carried in the dungeon. Without a light the hero only gets a faint
    /// "eyes adjusted" glow underground. L sets a placeable light (lantern) down on the floor.
    /// </summary>
    public class HeroLight : MonoBehaviour
    {
        [SerializeField] float glowRange = 3.2f;
        [SerializeField] float glowIntensity = 0.35f;
        [SerializeField] Color glowColor = new Color(0.6f, 0.65f, 0.8f);

        Light point;
        HeroInventory inv;
        float flicker;
        bool inDungeon;

        public bool HasLight => inv != null && inv.CarriedLight != null;

        void Awake()
        {
            inv = GetComponent<HeroInventory>();
            var go = new GameObject("Carried Light");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.35f, 1.6f, 0.2f);
            point = go.AddComponent<Light>();
            point.type = LightType.Point;
            point.shadows = LightShadows.None;
            point.range = glowRange;
            point.intensity = glowIntensity;
            point.color = glowColor;
        }

        void Update()
        {
            if (inv == null) return;
            inDungeon = DungeonManager.Current != null;
            var session = World.GameSession.Current;
            bool dark = inDungeon || (session != null && session.Clock != null && session.Clock.IsNight);
            var it = inv.CarriedLight;
            if (it != null)
            {
                var d = it.Definition;
                flicker += Time.deltaTime * 9f;
                float f = d.burnSeconds > 0f ? 1f + Mathf.Sin(flicker) * 0.06f + Mathf.Sin(flicker * 2.7f) * 0.04f : 1f;
                point.enabled = dark;
                point.range = d.lightRange;
                point.intensity = d.lightIntensity * f;
                point.color = d.lightColor;
                if (inDungeon && d.burnSeconds > 0f && d.maxDurability > 0f)
                    inv.BurnLight(Time.deltaTime * d.maxDurability / d.burnSeconds);
                if (inDungeon && d.placeable && GameInput.PlaceLightPressed) PlaceDown();
            }
            else
            {
                point.enabled = inDungeon;
                point.range = glowRange;
                point.intensity = glowIntensity;
                point.color = glowColor;
            }
        }

        void PlaceDown()
        {
            var dm = DungeonManager.Current;
            if (dm == null || dm.IsLoading) return;
            var it = inv.TakeCarriedLight();
            if (it == null) return;
            var pos = transform.position + transform.forward * 0.7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) pos = hit.position;
            dm.PlaceLight(it, pos);
            UIMessageEvent.Show("You set the " + it.Definition.displayName + " down.", new Color(0.9f, 0.86f, 0.7f));
        }
    }
}
