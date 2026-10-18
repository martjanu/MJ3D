using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Interaction;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ashvale.UI
{
    public enum CursorKind { Pointer, Attack, Talk, Use, Loot, Travel, Inspect, Locked, Unavailable }

    /// <summary>
    /// Gilded mouse cursor that tells the player what a click will do: a sword over enemies, a speech
    /// badge over people, a hand for things to use, a bag for loot, stairs for ways in and out, a lens for
    /// signs, a padlock for locked doors and a grey arrow with a red cross when something can't be used
    /// right now (empty corpse, closed shop, busy NPC). Uses the same forgiving pick as clicking
    /// (<see cref="CursorPick"/>). Self-spawning; images in Resources/Cursors.
    /// </summary>
    public class GameCursor : MonoBehaviour
    {
        public static GameCursor Instance { get; private set; }
        public static CursorKind Current { get; private set; } = (CursorKind)(-1);

        static readonly string[] Names = { "pointer", "attack", "talk", "use", "loot", "travel", "inspect", "locked", "unavailable" };
        // click point of each image (pixels from the top-left of the 48 px cursor)
        static readonly Vector2[] Hotspots =
        {
            new Vector2(3, 3), new Vector2(3, 1), new Vector2(2, 2), new Vector2(2, 2), new Vector2(2, 2),
            new Vector2(2, 2), new Vector2(2, 2), new Vector2(2, 2), new Vector2(2, 2)
        };

        Texture2D[] textures;
        Camera cam;
        float nextPick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (Instance != null) return;
            var go = new GameObject("Game Cursor");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameCursor>();
        }

        void Awake()
        {
            Instance = this;
            textures = new Texture2D[Names.Length];
            for (int i = 0; i < Names.Length; i++) textures[i] = Resources.Load<Texture2D>("Cursors/cursor_" + Names[i]);
            Set(CursorKind.Pointer);
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); Current = (CursorKind)(-1); }
        }

        void Update()
        {
            // 20 picks a second is plenty for a cursor and keeps the sphere cast cheap
            if (Time.unscaledTime < nextPick) return;
            nextPick = Time.unscaledTime + 0.05f;
            Set(Resolve());
        }

        CursorKind Resolve()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Time.timeScale <= 0f || GameInput.GameplayBlocked) return CursorKind.Pointer;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return CursorKind.Pointer;
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return CursorKind.Pointer;

            var target = CursorPick.Target(GameInput.MouseRay(cam), 200f);
            if (target == null) return CursorKind.Pointer;

            if (target.gameObject.layer == Layers.Enemy)
            {
                var d = target.GetComponentInParent<Combat.Damageable>();
                if (d != null && !d.IsAlive) return CursorKind.Pointer;
                return hero.Status != null && hero.Status.IsStunned ? CursorKind.Unavailable : CursorKind.Attack;
            }

            var corpse = target.GetComponentInParent<Corpse>();
            if (corpse != null) return corpse.IsEmpty ? CursorKind.Unavailable : CursorKind.Loot;

            var it = target.GetComponentInParent<IInteractable>();
            if (it == null) return CursorKind.Pointer;
            if (!it.CanInteract) return CursorKind.Unavailable;

            var npc = it as NpcBrain;
            if (npc != null) return CursorKind.Talk;

            var door = it as LockedDoor;
            if (door != null) return door.HeroHasKey(hero) ? CursorKind.Use : CursorKind.Locked;

            var doorway = it as Doorway;
            if (doorway != null)
            {
                if (doorway.requiresRegistration && GameSession.Current != null && !GameSession.Current.IsRegistered) return CursorKind.Locked;
                return doorway.kind == Doorway.Kind.Travel ? CursorKind.Travel : CursorKind.Inspect;
            }

            if (it is Stairs) return CursorKind.Travel;

            var service = it as ServicePoint;
            if (service != null && service.needsKeeper && NpcBrain.HasKeeper(service.serviceId) && NpcBrain.KeeperOnDuty(service.serviceId) == null)
                return CursorKind.Unavailable;

            return CursorKind.Use;
        }

        void Set(CursorKind kind)
        {
            if (kind == Current) return;
            var tex = textures[(int)kind];
            if (tex == null) tex = textures[0];
            Cursor.SetCursor(tex, Hotspots[(int)kind], CursorMode.Auto);
            Current = kind;
        }
    }
}
