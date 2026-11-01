using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Throne
{
    /// <summary>
    /// The crewmate from Chapters III–V, now a clerk in the Keep (design: "He took a desk job in the government"). Whoever
    /// the save's crewmate is (<see cref="Cinematics.HarbourCutscene"/>'s saved id; Jory in a save without one), in a
    /// clerk's coat when that model exists. Found at his desk in the archives; from then on he follows a few steps behind
    /// the hero, out of every fight, up to the door behind the throne.
    /// </summary>
    public class KeepCrewmate : MonoBehaviour
    {
        public const string DefaultId = "npc_c4_jory";

        /// <summary>His id, as the save records him.</summary>
        public static string Id => Cinematics.HarbourCutscene.SavedBuddyId(GameSession.Current) ?? DefaultId;
        public static NpcDefinition Def => Cinematics.HarbourCutscene.FindBuddy(Id) ?? Cinematics.HarbourCutscene.FindBuddy(DefaultId);
        public static string Name => Def != null ? Def.displayName : "Jory";
        public static float Pitch => Cinematics.Cutscene.VoicePitch(Id);
        /// <summary>The clerk's coat over his own model (Resources/Visuals/V5_c12_clerk_&lt;short id&gt;), or null.</summary>
        public static GameObject ClerkLook
        {
            get
            {
                string shortId = Id.StartsWith("npc_c4_") ? Id.Substring("npc_c4_".Length) : Id;
                return Resources.Load<GameObject>("Visuals/V5_c12_clerk_" + shortId);
            }
        }

        NpcBrain npc;
        public bool Following { get; set; }

        /// <summary>Him, standing at <paramref name="at"/> (no brain of his own: this follows the hero when told to).</summary>
        public static KeepCrewmate Spawn(Transform parent, Vector3 at, Vector3 face)
        {
            var def = Def;
            var root = new GameObject("Crewmate (" + Name + ")").transform; root.SetParent(parent, false);
            var brain = def != null ? NpcSpawner.Spawn(def, root, at, walks: true) : null;
            var c = (brain != null ? brain.gameObject : root.gameObject).AddComponent<KeepCrewmate>();
            c.npc = brain;
            if (brain != null)
            {
                brain.Direct(true, walk: false);
                var t = brain.transform;
                t.position = at;
                Vector3 d = face - at; d.y = 0f;
                if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d);
                var look = ClerkLook;
                if (look != null)
                {
                    foreach (Transform child in t) if (child.GetComponentInChildren<Animator>() != null) { child.gameObject.SetActive(false); break; }
                    var v = Instantiate(look, t); v.transform.localPosition = Vector3.zero;
                    KayKitRig.Ensure(v);
                    var ca = t.GetComponent<CharacterAnimator>(); var an = v.GetComponentInChildren<Animator>();
                    if (ca != null && an != null) ca.Bind(an);
                }
            }
            return c;
        }

        public void Warp(Vector3 at)
        {
            if (npc == null || npc.Agent == null) { transform.position = at; return; }
            if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
            npc.Agent.enabled = true;
            npc.Agent.Warp(at);
        }

        void Update()
        {
            if (!Following || npc == null || npc.Agent == null || Cinematics.Cutscene.Active) return;
            var h = Hero.Current;
            if (h == null) return;
            if (!npc.Agent.enabled) npc.Agent.enabled = true;
            if (!npc.Agent.isOnNavMesh) return;
            Vector3 spot = h.transform.position - h.transform.forward * 3.2f;
            float far = (transform.position - h.transform.position).magnitude;
            if (far > 40f) Warp(spot);
            else if (far > 4.5f) { npc.Agent.speed = 3.8f; npc.Agent.SetDestination(spot); }
            else if (npc.Agent.hasPath) npc.Agent.ResetPath();
        }
    }
}
