using Ashvale.AI;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// Chapter4Test_Sanity: a small panel (top right, F9 hides it) to try the sanity mechanic — a slider and the
    /// thresholds (100 / 50 / 30 / 15 / 0), a button per haunting of the hold to spawn it in front of you, a button
    /// per fright to fire it on the spot, the three decks of the hold, and god mode for looking around safely.
    /// </summary>
    public class SanityTestPanel : MonoBehaviour
    {
        bool shown = true, god;
        Vector2 scroll;
        Transform spawnRoot, staging;
        GUIStyle box, label, button;

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame) shown = !shown;
            var hero = Hero.Current;
            if (god && hero != null && hero.IsAlive) hero.Damageable.Health.Fill();
        }

        void Styles()
        {
            if (box != null) return;
            box = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.UpperLeft };
            label = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
            button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }

        void OnGUI()
        {
            if (!shown) return;
            Styles();
            var hero = Hero.Current;
            var mind = hero != null ? hero.GetComponent<HeroSanity>() : null;
            const float W = 300f;
            var area = new Rect(Screen.width - W - 14f, 110f, W, Mathf.Min(620f, Screen.height - 130f));
            GUI.Box(area, "", box);
            GUILayout.BeginArea(new Rect(area.x + 8f, area.y + 8f, area.width - 16f, area.height - 16f));
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("SANITY TEST  (F9 hides)", label);
            if (mind != null)
            {
                GUILayout.Label("Sanity: " + Mathf.RoundToInt(mind.Value) + (mind.Broken ? "  — BROKEN (phantoms until 10)" : "") + (mind.InLight ? "" : "  · in the dark"), label);
                float v = GUILayout.HorizontalSlider(mind.Value, 0f, 100f);
                if (Mathf.Abs(v - mind.Value) > 0.5f) mind.Set(v);
                GUILayout.Space(6f);
                GUILayout.BeginHorizontal();
                foreach (var t in new[] { 100, 50, 30, 15, 0 })
                    if (GUILayout.Button(t.ToString(), button)) mind.Set(t == 0 ? 0f : t - 1f);
                GUILayout.EndHorizontal();
                GUILayout.Label("(buttons put you just under each line)", label);
            }
            god = GUILayout.Toggle(god, " God mode (health stays full)");

            GUILayout.Space(8f);
            GUILayout.Label("Spawn in front of you:", label);
            var content = Chapter4Content.Get();
            if (content != null && content.hold != null)
                foreach (var d in content.hold)
                    if (d != null && GUILayout.Button(d.displayName + (d.fearAura > 0f ? "  (aura " + d.fearAura.ToString("0.#") + "/s)" : ""), button)) Spawn(d, content);
            if (content != null && content.phantom != null && GUILayout.Button("Phantom", button)) Spawn(content.phantom, content);

            GUILayout.Space(8f);
            GUILayout.Label("Fire a fright here:", label);
            foreach (FrightKind k in System.Enum.GetValues(typeof(FrightKind)))
                if (GUILayout.Button(k + "  (−" + FrightTrap.Cost[(int)k] + ")", button)) Fright(k);

            var dm = DungeonManager.Current;
            if (dm != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Deck of the hold (now " + dm.CurrentFloor + "):", label);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("1 Gun deck", button)) dm.DebugGoTo(1);
                if (GUILayout.Button("2 Orlop", button)) dm.DebugGoTo(2);
                if (GUILayout.Button("3 Bilge", button)) dm.DebugGoTo(3);
                if (GUILayout.Button("4 Hall", button)) dm.DebugGoTo(HoldFloors.Hall);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("5 Silent", button)) dm.DebugGoTo(HoldFloors.SilentFirst);
                if (GUILayout.Button("8 Still Hall", button)) dm.DebugGoTo(HoldFloors.GreatGhostHall);
                if (GUILayout.Button("9 Dead", button)) dm.DebugGoTo(HoldFloors.DeadFirst);
                if (GUILayout.Button("11 Captain", button)) dm.DebugGoTo(HoldFloors.LichHall);
                if (GUILayout.Button("12 Chapel", button)) dm.DebugGoTo(HoldFloors.Chapel);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+5 bombs", button)) Give(HolyBomb.ItemId, 5);
                if (GUILayout.Button("+bomb makings", button)) { Give(HolyBomb.SaltId, 3); Give(HolyBomb.ClothId, 3); Give("item_lantern_oil", 3); }
                if (GUILayout.Button("+3 glasses", button)) foreach (var g in ChapelStage.GlassIds) Give(g, 1);
                if (GUILayout.Button("+relics", button)) foreach (var sl in Seals.All) Give(sl.relicId, 1);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static void Give(string id, int n)
        {
            var hero = Hero.Current;
            if (hero == null || !Core.Services.TryGet(out GameDatabase db)) return;
            var d = db.FindItem(id); var inv = hero.GetComponent<HeroInventory>();
            if (d != null && inv != null) inv.Bag.Add(new ItemInstance(d, n));
        }

        void Spawn(EnemyDefinition d, Chapter4Content content)
        {
            var hero = Hero.Current;
            if (hero == null || content.enemyPrefab == null) return;
            if (spawnRoot == null)
            {
                spawnRoot = new GameObject("Test Spawns").transform;
                var st = new GameObject("Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(spawnRoot, false);
            }
            Vector3 fwd = hero.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 at = hero.transform.position + fwd.normalized * 7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            var e = EnemyFactory.Spawn(content.enemyPrefab, d, at, Quaternion.LookRotation(-fwd).eulerAngles.y, spawnRoot, staging);
            if (e != null && d.spook == SpookKind.Phantom) e.NoLoot = true;
        }

        void Fright(FrightKind k)
        {
            var hero = Hero.Current;
            if (hero == null) return;
            var go = new GameObject("Test Fright " + k);
            go.transform.position = hero.transform.position;
            var f = go.AddComponent<FrightTrap>();
            f.kind = k;
            Vector3 fwd = hero.transform.forward; fwd.y = 0f;
            f.wallDir = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            f.wallDist = 2.5f;
            Destroy(go, 30f);
        }
    }
}
