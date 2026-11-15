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
        public enum Kind { HollowTree, UnderRock, OverturnedCart, ThickBush }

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
        static void ResetStatics() { Inside = null; leftAt = -99f; }

        Renderer[] heroRenderers;
        float healthIn, enteredAt;

        /// <summary>Its mark floats over it, seen from far off and through the trees (the user, 2026-11-10).</summary>
        void Start() => HidingMark.Attach(this);

        public string Label => kind == Kind.HollowTree ? "Hollow Tree" : kind == Kind.UnderRock ? "Hollow Under the Rock" : kind == Kind.ThickBush ? "Thick Bush" : "Overturned Cart";

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive) return;
            if (Inside == this) { OpenSleep(); return; }
            if (Inside != null) return;
            // just out of a bush, the next clicks are for walking away: the right-click that brought him out fell on the
            // bush again (he is standing in it) and put him straight back in (the user, 2026-11-15: "and I can't get
            // out of them at all"). A click on a bush then is a click on the ground under it
            if (kind == Kind.ThickBush && !MayGoIn(Time.time - leftAt))
            {
                var cam = Camera.main;
                if (cam != null && PlayerMovement.PickGround(GameInput.MouseRay(cam), 300f, out var ground, hero.transform.position.y)) hero.Movement.MoveTo(ground.point);
                return;
            }
            known = SeenGoingIn(hero.transform.position);
            Enter(hero);
            if (known) UIMessageEvent.Warn("They saw you crawl in. They're coming for this very spot.");
            // once in, the choice is his: lie hidden, or sleep (the user, 2026-11-15: "having gone in I can choose to
            // hide or to sleep")
            else if (StarTiers.On) OpenSleep();
        }

        /// <summary>How near a pursuer must be, with him in sight, to see where he went to ground (m).</summary>
        public const float SeenWithin = 15f;
        /// <summary>Did someone see him go in (plain rule, for the tests)? Only a man who has him in sight from close by.</summary>
        public static bool Known(bool seesHim, float distance) => seesHim && distance <= SeenWithin;
        bool known;

        /// <summary>He may crawl in with the hunt on his heels (the user, 2026-11-14: "if they plainly saw me get into the
        /// hiding place, they know I'm there; if they had fallen back a way when I got in, they no longer know where I
        /// am"): it only saves him from those who didn't see it.</summary>
        static bool SeenGoingIn(Vector3 hero)
        {
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && Known(h.SeesHero, Vector3.Distance(h.transform.position, hero))) return true;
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
                               : kind == Kind.ThickBush ? "You push into the thick of the bush and lie flat under the leaves."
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
            // they saw him go in: the first of them to reach the place has him out by the collar
            if (known)
            {
                bool stillAfter = false;
                foreach (var h in HunterSenses.All)
                {
                    if (h == null || h.IsBody || !h.Ai.IsAggro) continue;
                    stillAfter = true;
                    if ((h.transform.position - transform.position).sqrMagnitude < 3.4f * 3.4f) { Leave(hero, "A hand closes on your collar. They saw you go in."); return; }
                }
                if (!stillAfter) known = false;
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

        /// <summary>How long after coming out of a hiding place a bush won't take him in again (seconds).</summary>
        public const float OutFor = 4f;
        /// <summary>May a bush take him in (plain rule, for the tests)? Not for a few seconds after he came out of one.</summary>
        public static bool MayGoIn(float sinceOut) => sinceOut >= OutFor;
        static float leftAt = -99f;

        void Leave(Hero hero, string line)
        {
            Inside = null; leftAt = Time.time;
            if (heroRenderers != null) foreach (var r in heroRenderers) if (r != null) r.enabled = true;
            heroRenderers = null;
            if (hero == null) return;
            // (out of a bush: clear of its leaves, so the next click is not on the bush he stands in)
            var bushCover = GetComponent<WildwoodCover>();
            Vector3 off = transform.position + transform.forward * (bushCover != null ? bushCover.radius + 1.2f : 1.6f);
            if (UnityEngine.AI.NavMesh.SamplePosition(off, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) off = hit.position;
            hero.transform.position = off;
            if (hero.Movement.Agent != null) { hero.Movement.Agent.enabled = true; hero.Movement.Warp(off); }
            hero.Movement.AcceptInput = true;
            if (!string.IsNullOrEmpty(line)) UIMessageEvent.Show(line, new Color(0.8f, 0.9f, 1f));
            // (never set down on a scrap of ground with no way off it)
            if (WildwoodManager.Current != null) WildwoodManager.Current.Unstrand(hero);
        }

        void OnDisable() { if (Inside == this) Leave(Hero.Current, null); }
    }
}
