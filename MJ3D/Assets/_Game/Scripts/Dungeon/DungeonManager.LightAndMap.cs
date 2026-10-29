using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Level;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>Lights the hero sets down, the floor's ambient lighting, night, and the map reveal.</summary>
    public partial class DungeonManager
    {
        // ---------------- light & map ----------------

        float nextExplore;

        /// <summary>Set a carried light down on the floor (remembered in the floor diff).</summary>
        public void PlaceLight(ItemInstance item, Vector3 position)
        {
            SpawnPlacedLight(item, position);
            State.Floor(CurrentFloor).lanterns.Add(new KeyValuePair<string, Vector3>(LanternKey(item), position));
        }

        /// <summary>A set-down lantern as remembered in the floor diff: its id and how much oil is left ("id|oil";
        /// older saves have the id alone = full).</summary>
        public static string LanternKey(ItemInstance item) => item.Definition.id + "|" + item.Durability.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

        public static ItemInstance LanternFromKey(string key, GameDatabase db)
        {
            if (string.IsNullOrEmpty(key) || db == null) return null;
            int bar = key.IndexOf('|');
            var def = db.FindItem(bar < 0 ? key : key.Substring(0, bar));
            if (def == null) return null;
            float dur = -1f;
            if (bar >= 0) float.TryParse(key.Substring(bar + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dur);
            return new ItemInstance(def, 1, Rarity.Common, null, dur);
        }

        void SpawnPlacedLight(ItemInstance item, Vector3 position)
        {
            var go = new GameObject("Placed " + item.Definition.displayName);
            go.transform.SetParent(propsRoot, false);
            go.transform.position = position;
            go.AddComponent<PlacedLight>().Configure(item, CurrentFloor);
        }

        void SpawnPlacedLights(FloorDiff diff)
        {
            Services.TryGet(out GameDatabase db);
            foreach (var l in diff.lanterns)
            {
                var it = LanternFromKey(l.Key, db);
                if (it != null) SpawnPlacedLight(it, l.Value);
            }
        }

        /// <summary>Cells around the hero are marked explored and saved per floor (shown on Tab).</summary>
        void UpdateMap()
        {
            if (IsLoading || Layout == null || Time.time < nextExplore) return;
            nextExplore = Time.time + 0.25f;
            var hero = Hero.Current;
            if (hero == null) return;   // explored cells are always remembered (the map item reveals whole floors)
            var diff = State.Floor(CurrentFloor);
            var chart = IsMine ? Mountain.MineChart.Drawing(this) : null;   // carrying the miner's chart: he draws as he goes
            int cx = Mathf.FloorToInt(hero.transform.position.x / Layout.cellSize);
            int cy = Mathf.FloorToInt(hero.transform.position.z / Layout.cellSize);
            int r = config.exploreRadius;
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= Layout.width || y >= Layout.height) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                    if (diff.explored.Add(y * Layout.width + x) && IsHold) Ghost.HoldChart.MarkSeen(CurrentFloor, Layout, x, y);   // the hold forgets between visits; the chart remembers
                    if (chart != null) chart.explored.Add(y * Layout.width + x);
                }
            if (IsHold) Ghost.HoldChart.NoticeNear(CurrentFloor, Layout, hero.transform.position);   // stairs and chests go in once you've been close
        }

        public static bool HeroHasMap(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.revealsMap) return true;
            return false;
        }

        void ApplyLighting()
        {
            // pitch black underground: only carried/placed lights, campfires and glowing things show anything
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = config.ambientLight;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.fog = false;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.intensity = config.sunIntensity; l.enabled = config.sunIntensity > 0f; }
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
        }

        bool IsNight => GameSession.Current != null && GameSession.Current.Clock != null && GameSession.Current.Clock.IsNight;
        bool nightApplied;

        /// <summary>At night the creatures of the Hollow hit harder; the HUD gets a warning when it turns.</summary>
        void UpdateNight()
        {
            bool night = IsNight;
            EnemyAI.GlobalDamageMultiplier = night ? config.nightDamageMultiplier : 1f;
            if (night != nightApplied)
            {
                nightApplied = night;
                if (night && !IsLoading) UIMessageEvent.Show(IsHold ? "Night falls outside. You can feel it through the hull — they're bolder now." : "Night falls over the Hollow. The creatures grow bolder.", new Color(0.75f, 0.7f, 0.95f));
            }
        }
    }
}
