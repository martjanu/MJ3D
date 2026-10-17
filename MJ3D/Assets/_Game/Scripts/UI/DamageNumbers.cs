using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Pooled floating numbers for hits and heals. Crits are bigger and yellow, damage to the hero is red,
    /// heals are green, immune hits say "Immune".
    /// </summary>
    public class DamageNumbers : MonoBehaviour
    {
        [SerializeField] HUD hud;
        [SerializeField, Range(0.3f, 2f)] float lifetime = 0.85f;
        [SerializeField, Range(0f, 3f)] float rise = 1.2f;

        struct Entry { public Text text; public Vector3 world; public float start; public float scale; }

        readonly List<Entry> active = new List<Entry>(32);
        readonly Stack<Text> pool = new Stack<Text>();
        RectTransform root;
        Camera cam;

        void Start()
        {
            if (hud == null) hud = FindFirstObjectByType<HUD>();
            cam = Camera.main;
            root = UIFactory.Rect("Damage Numbers", hud.Canvas.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UIFactory.Fill(root);
        }

        void OnEnable()
        {
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<HealEvent>(OnHeal);
            EventBus.Subscribe<XpGainedEvent>(OnXp);
        }

        void OnXp(XpGainedEvent e) => Spawn(e.position + Vector3.up * 2.6f, "+" + e.amount + " XP", new Color(0.8f, 0.6f, 1f), 0.9f);

        void OnDisable()
        {
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<HealEvent>(OnHeal);
            EventBus.Unsubscribe<XpGainedEvent>(OnXp);
        }

        void OnDamage(DamageEvent e)
        {
            if (e.immune) { Spawn(e.position, "Immune", new Color(0.75f, 0.75f, 0.75f), 0.9f); return; }
            Color c = e.targetIsPlayer ? new Color(1f, 0.3f, 0.25f) : e.crit ? new Color(1f, 0.85f, 0.2f) : ElementColor(e.type);
            Spawn(e.position, e.crit ? e.amount.ToString("0") + "!" : e.amount.ToString("0"), c, e.crit ? 1.45f : 1f);
        }

        void OnHeal(HealEvent e) => Spawn(e.position, "+" + e.amount.ToString("0"), new Color(0.4f, 1f, 0.45f), 1f);

        static Color ElementColor(DamageType t)
        {
            switch (t)
            {
                case DamageType.Fire: return new Color(1f, 0.55f, 0.2f);
                case DamageType.Ice: return new Color(0.6f, 0.85f, 1f);
                case DamageType.Lightning: return new Color(0.75f, 0.7f, 1f);
                case DamageType.Holy: return new Color(1f, 0.95f, 0.6f);
                case DamageType.Spirit: return new Color(0.6f, 1f, 0.95f);
                case DamageType.Necrotic: return new Color(0.6f, 0.9f, 0.4f);
                case DamageType.Water: return new Color(0.35f, 0.6f, 1f);
                default: return Color.white;
            }
        }

        void Spawn(Vector3 world, string value, Color color, float scale)
        {
            if (root == null) return;
            Text t;
            if (pool.Count > 0) t = pool.Pop();
            else
            {
                t = UIFactory.Text("Number", root, "", 26, Color.white);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;   // match root's bottom-left pivot
            }
            t.gameObject.SetActive(true);
            t.text = value;
            t.color = color;
            var jitter = new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
            active.Add(new Entry { text = t, world = world + jitter, start = Time.time, scale = scale });
        }

        void LateUpdate()
        {
            if (cam == null) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var e = active[i];
                float t = (Time.time - e.start) / lifetime;
                if (t >= 1f)
                {
                    e.text.gameObject.SetActive(false);
                    pool.Push(e.text);
                    active.RemoveAt(i);
                    continue;
                }
                Vector3 screen = cam.WorldToScreenPoint(e.world + Vector3.up * (rise * (1f - (1f - t) * (1f - t))));
                if (screen.z <= 0f) { e.text.enabled = false; continue; }
                e.text.enabled = true;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
                e.text.rectTransform.anchoredPosition = local;
                float pop = t < 0.15f ? Mathf.Lerp(1.4f, 1f, t / 0.15f) : 1f;   // quick pop, then settle
                e.text.rectTransform.localScale = Vector3.one * e.scale * pop;
                var c = e.text.color; c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f; e.text.color = c;
            }
        }
    }
}
