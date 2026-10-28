using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Voyage
{
    /// <summary>
    /// The plank between the two ships. The fishmen use it all fight long (a NavMesh link); the hero can only once the
    /// Kittiwake is lost (<see cref="Open"/>): click it and run across, and setting foot on the galleon's deck ends the chapter.
    /// While it's open it glows faintly so it can be found in the chaos.
    /// </summary>
    public class PlankCrossing : MonoBehaviour, IInteractable
    {
        public Vector3 onKittiwake, onGhost;
        bool open, crossing;
        GameObject glow;

        public bool Open
        {
            get => open;
            set
            {
                open = value;
                if (open && glow == null)
                {
                    glow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(glow.GetComponent<Collider>());
                    glow.name = "Plank Glow";
                    glow.transform.SetParent(transform, false);
                    // a thin sheet over the board's top, as long and wide as the board (its mesh's size, so the
                    // Blender plank and the old box both work)
                    var board = transform.Find("Board");
                    var mf = board != null ? board.GetComponentInChildren<MeshFilter>() : null;
                    Vector3 size = mf != null && mf.sharedMesh != null ? Vector3.Scale(mf.sharedMesh.bounds.size, board.localScale) : new Vector3(2f, 0.14f, 4.8f);
                    glow.transform.localScale = new Vector3(size.x + 0.2f, 0.16f, size.z + 0.2f);
                    glow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                    var m = new Material(VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 1f));
                    m.SetColor("_BaseColor", new Color(1f, 0.8f, 0.4f, 0.35f));
                    glow.GetComponent<Renderer>().sharedMaterial = m;
                }
            }
        }

        /// <summary>The hero is on the plank right now.</summary>
        public bool Crossing => crossing;
        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => onKittiwake;
        public bool CanInteract => open && !crossing;

        void Update()
        {
            if (glow == null) return;
            var r = glow.GetComponent<Renderer>();
            float k = 0.25f + 0.2f * Mathf.Sin(Time.time * 4f);
            r.sharedMaterial.SetColor("_BaseColor", new Color(1f, 0.8f, 0.4f, k));
        }

        public void Interact(Hero hero)
        {
            if (!open || crossing || hero == null) return;
            StartCoroutine(Cross(hero));
        }

        IEnumerator Cross(Hero hero)
        {
            crossing = true;
            var agent = hero.GetComponent<NavMeshAgent>();
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            GameInput.GameplayBlocked = true;
            if (agent != null) agent.enabled = false;
            var t = hero.transform;
            Vector3 a = t.position, mid = (onKittiwake + onGhost) * 0.5f + Vector3.up * 0.55f, b = onGhost;
            float len = Vector3.Distance(a, mid) + Vector3.Distance(mid, b);
            float dur = Mathf.Max(0.8f, len / 5.2f);
            for (float x = 0f; x < 1f; x += Time.deltaTime / dur)
            {
                if (hero == null || !hero.IsAlive) { crossing = false; GameInput.GameplayBlocked = false; yield break; }
                Vector3 p = x < 0.5f ? Vector3.Lerp(a, mid, x * 2f) : Vector3.Lerp(mid, b, (x - 0.5f) * 2f);
                p.y += Mathf.Abs(Mathf.Sin(x * Mathf.PI * 7f)) * 0.06f;
                Vector3 d = b - a; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d);
                t.position = p;
                yield return null;
            }
            if (agent != null) { agent.enabled = true; agent.Warp(b); }
            GameInput.GameplayBlocked = false;
            hero.Movement.AcceptInput = true;
            open = false;
            if (glow != null) Destroy(glow);
            if (VoyageAttack.Current != null) VoyageAttack.Current.HeroAcross();
            crossing = false;
        }
    }
}
