using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// The ten heroes to choose from (backlog 1, 2026-11-25): 5 men (looks 0–4) and 5 women (looks 5–9). Look 0 is the
    /// hero as he always was (an old save without a choice gets it). All ten are the same KayKit Rogue body on the shared
    /// rig (Blender/tools/heroes.py), so every move, cutscene and worn item fits them all; a look differs only in its
    /// palette texture and its hair and beard pieces.
    /// <para>So a look is put on by re-skinning a hero body (<see cref="Apply"/>): the body's renderers take the look
    /// prefab's materials, and its pieces (<c>A_hero_NN_*</c>) are copied onto the same bones. Nothing that already holds
    /// the body's animator or bones has to change. Pieces named "hairtop" sit on the crown and hide under a hat
    /// (<see cref="HatOn"/>).</para>
    /// </summary>
    public static class HeroLooks
    {
        public const int Count = 10, Default = 0;
        const string Added = "HeroLook ";

        /// <summary>The look in play: the session's choice, or the default.</summary>
        public static int Current => Clamp(World.GameSession.Current != null ? World.GameSession.Current.HeroLook : Default);

        public static int Clamp(int look) => look >= 0 && look < Count ? look : Default;
        public static bool IsFemale(int look) => Clamp(look) >= 5;
        /// <summary>"Man" or "Woman": the picker's caption.</summary>
        public static string Sex(int look) => IsFemale(look) ? "Woman" : "Man";

        static readonly Texture2D[] portraits = new Texture2D[Count];
        /// <summary>The look's face (Resources/HeroPortraits/hero_01 … hero_10, rendered by Blender/tools/heroes.py): the
        /// title's save line, the save slots and the gallery show it.</summary>
        public static Texture2D Portrait(int look)
        {
            look = Clamp(look);
            if (portraits[look] == null) portraits[look] = Resources.Load<Texture2D>("HeroPortraits/hero_" + (look + 1).ToString("00"));
            return portraits[look];
        }

        /// <summary>A small portrait of the look in a uGUI parent, top-left at (x, y) (null if the picture is missing).</summary>
        public static UnityEngine.UI.RawImage PortraitImage(Transform parent, int look, float x, float y, float size)
        {
            var tex = Portrait(look);
            if (tex == null) return null;
            var go = new GameObject("Hero Portrait", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<UnityEngine.UI.RawImage>();
            img.texture = tex; img.raycastTarget = false;
            return img;
        }

        /// <summary>The look's own prefab in Resources/Visuals: V5_hero for look 0, V5_hero_02 … V5_hero_10.</summary>
        public static string PrefabName(int look)
        {
            look = Clamp(look);
            return look == 0 ? "V5_hero" : "V5_hero_" + (look + 1).ToString("00");
        }

        static readonly GameObject[] cache = new GameObject[Count];
        public static GameObject Prefab(int look)
        {
            look = Clamp(look);
            if (cache[look] == null) cache[look] = Resources.Load<GameObject>("Visuals/" + PrefabName(look));
            return cache[look] != null ? cache[look] : look != 0 ? Prefab(0) : null;
        }

        /// <summary>The part of a renderer's name that is the same on every look ("V_hero_03_Rogue_Body" → "Rogue_Body").</summary>
        public static string Key(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (name.StartsWith(Added)) name = name.Substring(Added.Length);
            if (name.StartsWith("A_")) name = name.Substring(2);
            if (name.StartsWith("V_")) name = name.Substring(2);
            if (!name.StartsWith("hero_")) return name;
            name = name.Substring(5);
            if (name.Length >= 3 && char.IsDigit(name[0]) && char.IsDigit(name[1]) && name[2] == '_') name = name.Substring(3);
            return name;
        }

        static bool IsPiece(Transform t) => t.name.StartsWith("A_hero_");

        /// <summary>Dress a hero body (the in-game hero's Visual, a cutscene actor, the title's hero) as this look.</summary>
        public static void Apply(GameObject body, int look)
        {
            if (body == null) return;
            var src = Prefab(look);
            if (src == null) return;
            // the last look's pieces go
            var all = body.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
                if (t != null && t.name.StartsWith(Added)) { t.gameObject.SetActive(false); t.SetParent(null, false); Object.Destroy(t.gameObject); }
            all = body.GetComponentsInChildren<Transform>(true);
            var bones = new Dictionary<string, Transform>();
            var renderers = new Dictionary<string, Renderer>();
            foreach (var t in all)
            {
                if (!bones.ContainsKey(t.name)) bones[t.name] = t;
                var r = t.GetComponent<Renderer>();
                if (r != null && !IsPiece(t)) renderers[Key(t.name)] = r;
            }
            foreach (var r in src.GetComponentsInChildren<Renderer>(true))
            {
                if (IsPiece(r.transform))
                {
                    var parent = r.transform.parent;
                    if (parent == null || !bones.TryGetValue(parent.name, out var bone)) continue;
                    var copy = Object.Instantiate(r.gameObject, bone, false);
                    copy.name = Added + Key(r.name);
                    continue;
                }
                if (renderers.TryGetValue(Key(r.name), out var mine)) mine.sharedMaterials = r.sharedMaterials;
            }
            HatOn(body, HasHat(body));
        }

        /// <summary>Hide the look's crown pieces (curls on top) while a hat or helmet sits on the head.</summary>
        public static void HatOn(GameObject body, bool hat)
        {
            if (body == null) return;
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(Added) && t.name.Contains("hairtop")) t.gameObject.SetActive(!hat);
        }

        /// <summary>Is a worn hat or helmet on this body? (the worn-gear pieces are named "Worn …" or by their item id under the head)</summary>
        static bool HasHat(GameObject body) => WornGearVisuals.WearsHeadItem(body);
    }
}
