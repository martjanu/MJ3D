using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// "You died" overlay. For now it revives the hero at a respawn point after a short delay;
    /// step 5 replaces this with the real death reset (restore the pre-dungeon snapshot, back to town).
    /// </summary>
    public class DeathScreen : MonoBehaviour
    {
        [SerializeField] HUD hud;
        [SerializeField] Transform respawnPoint;
        [SerializeField, Range(0.5f, 10f)] float delay = 3f;

        Image overlay;
        Text title;
        float diedAt = -1f;

        void Start()
        {
            if (hud == null) hud = FindFirstObjectByType<HUD>();
            overlay = UIFactory.Image("Death Overlay", hud.Canvas.transform, new Color(0f, 0f, 0f, 0f));
            UIFactory.Fill(overlay.rectTransform);
            title = UIFactory.Text("Title", overlay.transform, "You died", 72, new Color(0.8f, 0.1f, 0.1f, 0f));
            UIFactory.Fill(title.rectTransform);
            overlay.gameObject.SetActive(false);
        }

        /// <summary>Placeholder until the step 5c death reset: dungeon floor stairs, or the town start.</summary>
        Vector3 RespawnPosition()
        {
            if (respawnPoint != null) return respawnPoint.position;
            var dm = Dungeon.DungeonManager.Current;
            if (dm != null) return dm.RespawnPosition;
            var sp = World.SpawnPoint.Find(World.GameSession.ArriveNewGame);
            return sp != null ? sp.transform.position : Vector3.zero;
        }

        void OnEnable() => EventBus.Subscribe<PlayerDiedEvent>(OnDied);
        void OnDisable() => EventBus.Unsubscribe<PlayerDiedEvent>(OnDied);

        void OnDied(PlayerDiedEvent _)
        {
            diedAt = Time.time;
            overlay.gameObject.SetActive(true);
        }

        void Update()
        {
            if (diedAt < 0f) return;
            float t = Time.time - diedAt;
            var current = Hero.Current;
            if (t > 0.5f && current != null && current.IsAlive)
            {
                // Revived or reset (the GameSession handles what happens after death).
                diedAt = -1f;
                overlay.gameObject.SetActive(false);
                return;
            }
            float a = Mathf.Clamp01(t / 1.2f);
            overlay.color = new Color(0f, 0f, 0f, a * 0.75f);
            title.color = new Color(0.8f, 0.1f, 0.1f, a);
            if (t >= delay && World.GameSession.Current == null)   // test scenes without a session
            {
                diedAt = -1f;
                overlay.gameObject.SetActive(false);
                var hero = Hero.Current;
                if (hero != null) hero.Revive(RespawnPosition());
            }
        }
    }
}
