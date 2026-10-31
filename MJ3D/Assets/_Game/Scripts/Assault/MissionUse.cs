using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Something in a mission to use, by holding still at it for <see cref="holdSeconds"/> after clicking it (a valve
    /// turned, the winch house's door barred, the winch wound, a powder keg taken and set, a ward stone broken by
    /// channelling): a ring fills over it while held; walk off and it stops. Only in its stage of its mission, and only
    /// once <see cref="Ready"/> allows (the mission script decides). <see cref="Done"/> when finished; reset per stage.
    /// </summary>
    public class MissionUse : MonoBehaviour, IInteractable
    {
        public MissionRun run;
        public int stage;
        public float holdSeconds = 2f;
        public string verb = "Use", doneLine;
        public Audio.SfxKind sound = Audio.SfxKind.Lever;

        public System.Func<bool> Ready;
        public string notReadyLine;
        public bool Done { get; private set; }
        public System.Action<MissionUse> Finished;

        float held = -1f;
        Light glow;

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !Done && run != null && run.Running && run.StageIndex == stage;
        public float Progress => held < 0f ? 0f : Mathf.Clamp01(held / Mathf.Max(0.01f, holdSeconds));

        void Start()
        {
            glow = new GameObject("Use Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 1.8f;
            glow.type = LightType.Point; glow.range = 4f; glow.intensity = 1.6f; glow.color = new Color(1f, 0.9f, 0.55f); glow.shadows = LightShadows.None;
        }

        public void ResetUse() { Done = false; held = -1f; }

        public void Interact(Hero hero)
        {
            if (!CanInteract) return;
            if (Ready != null && !Ready()) { if (!string.IsNullOrEmpty(notReadyLine)) UIMessageEvent.Show(notReadyLine, new Color(0.9f, 0.8f, 0.6f)); return; }
            held = 0f;
            hero.Movement.Stop();
            Audio.AudioDirector.Play(sound, 0.7f, 1f, transform.position);
            UIMessageEvent.Show(verb + "...", new Color(0.85f, 0.85f, 0.75f));
        }

        void Update()
        {
            if (glow != null) glow.enabled = CanInteract;
            if (held < 0f || Done) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || !CanInteract || (hero.transform.position - transform.position).sqrMagnitude > InteractRange * InteractRange * 1.6f
                || hero.Movement.Agent.velocity.sqrMagnitude > 0.5f) { held = -1f; return; }
            held += Time.deltaTime;
            if (held < holdSeconds) return;
            held = -1f;
            Done = true;
            if (!string.IsNullOrEmpty(doneLine)) UIMessageEvent.Show(doneLine, new Color(0.85f, 0.95f, 0.75f));
            Finished?.Invoke(this);
        }
    }
}
