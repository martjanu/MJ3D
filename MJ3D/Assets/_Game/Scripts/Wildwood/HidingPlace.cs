using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A place to vanish into when the whole wood is out after him (a hollow tree, a hollow under a rock, an overturned
    /// cart). He crawls in and stays there for as long as he likes, in real time (the user, 2026-11-10: "a hiding
    /// place must not be a forced sleep; I can hide there, or sleep there too"): nobody sees or hears him, the hounds
    /// lose his scent, word of where he is stops going round, and the search level falls <see cref="FallBoost"/> times
    /// as fast as lying in a bush. A right-click anywhere brings him out. Clicking the place while inside opens the
    /// hidden-sleep window (<see cref="WildwoodManager.HideSleepService"/>), where he picks how many hours to sleep.
    /// Not while someone is watching him. It can be used again and again: before this it worked once, skipped an
    /// hour behind a black screen and took three stars off (the old <see cref="WildwoodStory.HidPrefix"/> flags in
    /// older saves mean nothing now).
    /// </summary>
    public class HidingPlace : MonoBehaviour, IInteractable
    {
        public enum Kind { HollowTree, UnderRock, OverturnedCart }

        /// <summary>Unique within the chapter (saved).</summary>
        public string id;
        public Kind kind;
        /// <summary>The search falls this many times as fast as in a bush while he lies in here.</summary>
        public const float FallBoost = 3f;

        public float InteractRange => 2.4f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;
        /// <summary>(Each one used to work once. Kept for the marks over them and on Nyx's map: never spent now.)</summary>
        public bool Used => false;

        /// <summary>The hiding place the hero lies in right now (null: he's out in the open).</summary>
        public static HidingPlace Inside { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Inside = null;

        Renderer[] heroRenderers;
        float healthIn, enteredAt;

        /// <summary>Its mark floats over it, seen from far off and through the trees (the user, 2026-11-10).</summary>
        void Start() => HidingMark.Attach(this);

        public string Label => kind == Kind.HollowTree ? "Hollow Tree" : kind == Kind.UnderRock ? "Hollow Under the Rock" : "Overturned Cart";

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive) return;
            if (Inside == this) { OpenSleep(); return; }
            if (Inside != null) return;
            if (Watched()) { UIMessageEvent.Warn("Not with them watching! Lose them first."); return; }
            Enter(hero);
        }

        /// <summary>Somebody has him in sight or is after him: no slipping into a hole in front of them.</summary>
        static bool Watched()
        {
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && (h.SeesHero || h.Ai.IsAggro)) return true;
            return false;
        }

        void Enter(Hero hero)
        {
            Inside = this;
            enteredAt = Time.time;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            if (hero.Movement.Agent != null) hero.Movement.Agent.enabled = false;
            hero.transform.position = transform.position;
            heroRenderers = hero.GetComponentsInChildren<Renderer>();
            foreach (var r in heroRenderers) if (r != null) r.enabled = false;
            healthIn = hero.Damageable.Health.Current;
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.6f, 0.8f, transform.position);
            UIMessageEvent.Show((kind == Kind.HollowTree ? "You squeeze into the hollow trunk and pull the dead leaves in after you."
                               : kind == Kind.UnderRock ? "You wriggle into the hollow under the rock, face in the cold earth."
                               : "You crawl under the cart's broken bed and lie still in the dark.")
                               + " Right-click to come out. Click the hiding place to sleep here.", new Color(0.8f, 0.85f, 0.95f));
        }

        void OpenSleep()
            => EventBus.Publish(new ServiceRequestedEvent { serviceId = WildwoodManager.HideSleepService, label = Label, at = transform.position });

        void Update()
        {
            if (Inside != this) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) { Leave(hero, null); return; }
            // he lies still in there whatever else ends (a sleep hands the controls back when it's over)
            hero.Movement.AcceptInput = false;
            hero.transform.position = transform.position;
            var wm = WildwoodManager.Current;
            if (wm != null)
            {
                wm.InCover = true; wm.Trail.Break();
                if (wm.Search != null && !wm.BossFight) wm.Search.Unseen(Time.deltaTime * (FallBoost - 1f), LyingLow.InCover);   // (the manager's own tick is the first share)
            }
            // dragged out: something found him after all (an animal nosing in, the fen's fire)
            float hp = hero.Damageable.Health.Current;
            if (hp < healthIn - 0.01f) { Leave(hero, "Out! Something's found you!"); return; }
            healthIn = hp;
            if (Cinematics.Cutscene.Active) { Leave(hero, null); return; }
            if (Time.time - enteredAt < 0.4f) return;   // (the click that put him in)
            if (GameInput.MovePressed) { Leave(hero, "You ease yourself out and listen. Nothing. Go."); return; }
            if (GameInput.SelectPressed && Camera.main != null
                && Physics.Raycast(Camera.main.ScreenPointToRay(GameInput.MousePosition), out var hit, 300f, ~0, QueryTriggerInteraction.Collide)
                && hit.collider.GetComponentInParent<HidingPlace>() == this) OpenSleep();
        }

        void Leave(Hero hero, string line)
        {
            Inside = null;
            if (heroRenderers != null) foreach (var r in heroRenderers) if (r != null) r.enabled = true;
            heroRenderers = null;
            if (hero == null) return;
            Vector3 off = transform.position + transform.forward * 1.6f;
            if (UnityEngine.AI.NavMesh.SamplePosition(off, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) off = hit.position;
            hero.transform.position = off;
            if (hero.Movement.Agent != null) { hero.Movement.Agent.enabled = true; hero.Movement.Warp(off); }
            hero.Movement.AcceptInput = true;
            if (!string.IsNullOrEmpty(line)) UIMessageEvent.Show(line, new Color(0.8f, 0.9f, 1f));
        }

        void OnDisable() { if (Inside == this) Leave(Hero.Current, null); }
    }
}
