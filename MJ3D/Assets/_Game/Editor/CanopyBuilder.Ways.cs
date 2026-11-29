using System.Collections.Generic;
using Ashvale.Canopy;
using Unity.AI.Navigation;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The ways between the camp's levels (design, "Answers, part 4": a rope lift, spiral stairs and rope ladders round
    /// the trunks, zip lines down to lower trees, one way, and branch jumps): spiral stairs round the Command and Mess
    /// trunks from the decks to the middle band, a rope ladder down the Armoury trunk, and two zip lines, from the Mess
    /// deck to the Bat Tree and from the Training deck to the Old Fig. The zip lines are one-way "Zip" links.
    /// </summary>
    public static partial class CanopyBuilder
    {
        static readonly System.Collections.Generic.List<(Vector3 a, Vector3 b)> zips = new System.Collections.Generic.List<(Vector3, Vector3)>();

        static void Ways(Transform walk)
        {
            zips.Clear();
            Spiral(walk, CanopyMap.Command, CanopyMap.DeckY, CanopyMap.MidY - 3f, 60f, 6.5f);
            Spiral(walk, CanopyMap.Mess, CanopyMap.DeckY, CanopyMap.MidY + 1f, 290f, 6f);
            // a rope ladder down the Armoury trunk to its ring in the middle band
            var t = CanopyMap.Armoury;
            Vector3 top = t.Point(300f, t.trunk + 1.1f), foot = t.Point(300f, t.trunk + 1.1f, CanopyMap.MidY - 1f);
            links.Add((top, foot, "Ladder"));
            if (Kit("CK_Ladder", walk, foot + (new Vector3(t.at.x, foot.y, t.at.y) - foot).normalized * 0.8f, Quaternion.LookRotation(foot - new Vector3(t.at.x, foot.y, t.at.y)), new Vector3(1f, (top.y - foot.y) / 5f, 1f)) == null)
                Look(PrimitiveType.Cube, "Ladder", walk, (top + foot) / 2f, new Vector3(0.7f, top.y - foot.y, 0.12f), plank);
            // zip lines, one way, down to lower trees
            Zip(walk, CanopyMap.Mess, CanopyMap.BatTree, CanopyMap.MidY - 6f, 7f);
            Zip(walk, CanopyMap.Training, CanopyMap.BoarTree, CanopyMap.MidY - 2f, 8.5f);
        }

        /// <summary>Stairs winding down outside a deck's rim from the deck to the tree's ring below, about 26° steep:
        /// walkway treads (walkable, solid) with the kit's tread on each; a short landing at each end. They end at
        /// <paramref name="endDeg"/>, away from the branches that leave the ring.</summary>
        static void Spiral(Transform walk, CanopyMap.Tree t, float fromY, float toY, float endDeg, float ringR)
        {
            var root = new GameObject(t.name + " Stairs").transform; root.SetParent(walk, false);
            float r = t.deck + 1.4f, drop = fromY - toY, perStep = 0.55f;
            int steps = Mathf.CeilToInt(drop / (perStep * 0.5f));
            float degPerStep = perStep / (2f * Mathf.PI * r) * 360f;
            endDeg = ClearEnd(t, fromY, toY, endDeg, steps, degPerStep, perStep * 0.5f);
            float startDeg = endDeg - steps * degPerStep;
            Landing(root, t.Point(startDeg, t.deck - 0.8f, fromY), t.Point(startDeg, r, fromY));
            for (int i = 0; i < steps; i++)
            {
                float a0 = startDeg + i * degPerStep, a1 = a0 + degPerStep;
                float y0 = Mathf.Lerp(fromY, toY, i / (float)steps), y1 = Mathf.Lerp(fromY, toY, (i + 1f) / steps);
                Vector3 p0 = t.Point(a0, r, y0), p1 = t.Point(a1, r, y1);
                var w = Walkway(root, "Stair", p0, p1, 1.6f, plank, 0.12f);
                Skin(w, "CK_StairStep", (p0 + p1) / 2f, Quaternion.LookRotation(p1 - p0) * Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            }
            Landing(root, t.Point(endDeg, r, toY), t.Point(endDeg, ringR - 0.8f, toY));
        }

        /// <summary>The nearest end angle to <paramref name="wanted"/> at which no stair passes under a bridge while it's
        /// still within head height of the deck (the Mess stairs ran under the Kitchen bridge 2 m down and the hero couldn't
        /// get past: the user, 2026-11-27), and no stair near the foot crosses a branch leaving the ring.</summary>
        static float ClearEnd(CanopyMap.Tree t, float fromY, float toY, float wanted, int steps, float degPerStep, float dropPerStep)
        {
            const float Headroom = 3.2f, Clear = 12f;
            int near = Mathf.CeilToInt(Headroom / dropPerStep);
            bool Free(float a, IEnumerable<float> ways) { foreach (var w in ways) if (Mathf.Abs(Mathf.DeltaAngle(a, w)) < Clear) return false; return true; }
            for (int k = 0; k <= 180; k++)
                foreach (float end in k == 0 ? new[] { wanted } : new[] { wanted + k, wanted - k })
                {
                    float start = end - steps * degPerStep;
                    bool ok = true;
                    for (int i = 0; i <= near && ok; i++) ok = Free(start + i * degPerStep, LeavingAt(t, fromY)) && Free(end - i * degPerStep, LeavingAt(t, toY));
                    if (!ok) continue;
                    if (k > 0) Debug.Log("[Canopy] " + t.name + " stairs: end turned from " + wanted.ToString("0") + "° to " + Mathf.Repeat(end, 360f).ToString("0") + "° to clear the bridges and branches");
                    return end;
                }
            Debug.LogWarning("[Canopy] " + t.name + " stairs: no end angle clears every bridge and branch; kept " + wanted);
            return wanted;
        }

        static void Landing(Transform root, Vector3 a, Vector3 b) => Boards(Walkway(root, "Stair Landing", a, b, 1.6f, plank, 0.12f), a, b, 1.6f);

        /// <summary>A zip line from the edge of one tree's deck down to another's ring: an anchor post at the top, the
        /// rope, and a one-way "Zip" link (he rides it down; there's no way back up it).</summary>
        static void Zip(Transform walk, CanopyMap.Tree from, CanopyMap.Tree to, float toY, float toRing)
        {
            Vector3 dir = new Vector3(to.at.x - from.at.x, 0f, to.at.y - from.at.y).normalized;
            Vector3 a = from.Deck + dir * (from.deck - 1.2f), b = new Vector3(to.at.x, toY, to.at.y) - dir * (toRing - 1.2f);
            zips.Add((a, b));
            if (Kit("CK_ZipAnchor", walk, a + dir * 0.6f, Quaternion.LookRotation(-dir), Vector3.one) == null)
                Look(PrimitiveType.Cylinder, "Zip Anchor", walk, a + dir * 0.6f + Vector3.up * 1.3f, new Vector3(0.3f, 1.3f, 0.3f), plank);
            Vector3 r0 = a + dir * 0.6f + Vector3.up * 2.3f, r1 = b + Vector3.up * 2.2f;
            Rope(walk, "Zip Line", r0, r1, 0.6f);
            // the foot post: its tied-off line and stopping sack face the rope coming down
            if (Kit("CK_ZipPost", walk, b + dir * 0.4f, Quaternion.LookRotation(-dir), Vector3.one) == null)
                Look(PrimitiveType.Cylinder, "Zip Post", walk, b + dir * 0.4f + Vector3.up * 1.2f, new Vector3(0.25f, 1.2f, 0.25f), bark);
        }

        static void ZipLinks(Transform parent, int agent)
        {
            foreach (var (a, b) in zips)
            {
                var g = new GameObject("Zip"); g.transform.SetParent(parent, false);
                g.transform.SetPositionAndRotation((a + b) / 2f, Quaternion.identity);
                var l = g.AddComponent<NavMeshLink>();
                l.agentTypeID = agent; l.startPoint = a - g.transform.position; l.endPoint = b - g.transform.position;
                l.width = 0.8f; l.bidirectional = false; l.area = 0;
            }
        }
    }
}
