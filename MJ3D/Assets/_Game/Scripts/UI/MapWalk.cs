using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.UI
{
    /// <summary>
    /// Right-click a spot on any map (the user, 2026-11-01) and the hero walks there himself, or as near as the ground
    /// lets him: the nearest walkable point to the spot, and if no path reaches it, the end of the closest path. Each
    /// map turns the click into a world point (its own drawing, scale and turn) and hands it here. Walking yourself
    /// (a right-click on the ground) takes over at once, as with the quest arrows.
    /// </summary>
    public static class MapWalk
    {
        static readonly float[] SearchRadii = { 3f, 8f, 20f, 45f };

        /// <summary>The right mouse button went down this frame (over a map: the world doesn't take it, it's over UI).</summary>
        public static bool RightClicked(out Vector2 screen)
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            screen = m != null ? m.position.ReadValue() : Vector2.zero;
            return m != null && m.rightButton.wasPressedThisFrame;
        }

        /// <summary>The local point of a screen click in <paramref name="rect"/> (its turn and slide included), when the
        /// click falls inside <paramref name="view"/> (the visible part of the map).</summary>
        public static bool Local(RectTransform view, RectTransform rect, Vector2 screen, out Vector2 local)
        {
            local = Vector2.zero;
            if (view != null && !RectTransformUtility.RectangleContainsScreenPoint(view, screen, null)) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, null, out local);
        }

        /// <summary>Walk to the world spot (x, z; the height is found on the ground). False with a message when there's no way.</summary>
        /// <summary>In a dungeon: is this spot (or a cell next to it) on the explored map? Elsewhere always.</summary>
        public static bool Known(Vector3 spot)
        {
            var dm = Dungeon.DungeonManager.Current;
            if (dm == null || dm.Layout == null || dm.State == null) return true;
            var L = dm.Layout;
            var diff = dm.IsMine ? Mountain.MineChart.Drawing(dm) : dm.State.Floor(dm.CurrentFloor);
            if (diff == null) return false;
            int cx = Mathf.FloorToInt(spot.x / L.cellSize), cy = Mathf.FloorToInt(spot.z / L.cellSize);
            for (int y = cy - 1; y <= cy + 1; y++)
                for (int x = cx - 1; x <= cx + 1; x++)
                    if (L.InBounds(x, y) && diff.explored.Contains(y * L.width + x)) return true;
            return false;
        }

        public static bool To(Vector3 spot)
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return false;
            var move = hero.Movement;
            var agent = move != null ? move.Agent : null;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh || !move.AcceptInput)
            {
                Core.UIMessageEvent.Show("You can't walk anywhere right now.", new Color(1f, 0.75f, 0.55f));
                return false;
            }
            Vector3 from = hero.transform.position;
            spot.y = from.y;
            // underground, only where he has been: a click on the black of the map isn't a place he knows (the user,
            // 2026-11-19: "I clicked on a black spot and he started walking there")
            if (!Known(spot)) { Core.UIMessageEvent.Show("You haven't been there. Only what's drawn on the map can be walked to.", new Color(1f, 0.75f, 0.55f)); return false; }
            bool found = false; NavMeshHit hit = default;
            foreach (float r in SearchRadii)
                if (NavMesh.SamplePosition(spot, out hit, r, NavMesh.AllAreas)) { found = true; break; }
            if (!found) { Core.UIMessageEvent.Show("There's no ground to walk to there.", new Color(1f, 0.75f, 0.55f)); return false; }
            Vector3 goal = hit.position;
            bool near = false;
            var path = new NavMeshPath();
            if (NavMesh.CalculatePath(agent.nextPosition, goal, NavMesh.AllAreas, path))
            {
                if (path.status == NavMeshPathStatus.PathPartial && path.corners.Length > 0) { goal = path.corners[path.corners.Length - 1]; near = true; }
                else if (path.status == NavMeshPathStatus.PathInvalid) path = null;
            }
            else path = null;
            if (path == null || !move.MoveTo(goal))
            {
                Core.UIMessageEvent.Show("You can't find a way there from here.", new Color(1f, 0.75f, 0.55f));
                return false;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.5f);
            Core.UIMessageEvent.Show(near ? "You can't get all the way there; you'll go as near as the way allows." : "On your way.", new Color(0.9f, 0.85f, 0.6f));
            return true;
        }
    }
}
