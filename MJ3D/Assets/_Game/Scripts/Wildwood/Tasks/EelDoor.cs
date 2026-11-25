using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The eel-catcher's door, and her house behind it (the user, 2026-11-14: "let me go into the house of the one who
    /// has the quest: a save zone; I can go in with no stars, otherwise a message that it's locked, probably because of
    /// the stars; some food in there, and water to fill up from, since she has a butt"). Ysbet bars it from inside.
    /// With no star up she lets him in: a click on the house or the door walks him in (the way over the threshold is
    /// simply there for him), the leaf swings open as he comes up and shuts behind him. With any star up it stays
    /// barred, and a click on the house says why. From inside it always opens.
    /// <para>Under her roof he is safe: nobody of the hunt sees or hears him (<see cref="HeroInside"/>), the hounds lose
    /// his scent, the word of where he is stops going round, and the game is saved as he comes in. Her larder, her
    /// water butt and a spare bed are his to use (the builder places them).</para>
    /// </summary>
    public class EelDoor : MonoBehaviour, IInteractable
    {
        /// <summary>The leaf that swings (hinged at its own origin), and what bars the doorway while it's shut.</summary>
        public Transform leaf;
        public GameObject block;
        /// <summary>The way over the threshold (a NavMesh link): there only while the door stands open.</summary>
        public GameObject way;
        /// <summary>The whole house as something to click (the user, 2026-11-14: "when I click on the house I should go
        /// in", and "I mustn't be able to click the bed through the wall"): on while he is outside, so a click anywhere
        /// on the house is a click on the door (it walks him in, or says why it is barred) and nothing inside can be
        /// clicked through the walls; off while he is inside.</summary>
        public GameObject houseClick;
        /// <summary>The house: its middle, and half its inside (x across, z deep), in the house's own space.</summary>
        public Transform house;
        public Vector2 inside = new Vector2(5f, 4f);
        /// <summary>How far the leaf swings open (degrees about its hinge), and the number the save is known by.</summary>
        public float openAngle = -105f;
        public const int SaveSpot = 39;

        /// <summary>The hero is under her roof (nobody hunts him there).</summary>
        public static bool HeroInside { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => HeroInside = false;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        OcclusionGroup shell;
        float nextPlates;
        readonly Collider[] found = new Collider[24];
        bool open, wasInside, passable;
        float swing, nextSave, nextWord, nextCheck;

        /// <summary>How near the door he has to be for the leaf to swing open before him (m).</summary>
        public const float SwingsWithin = 2.6f;

        /// <summary>Does the door open to him (plain rule, for the tests)? From inside always; from outside with no star up.</summary>
        public static bool Opens(bool fromInside, int stars) => fromInside || stars <= 0;

        void OnDisable() { if (wasInside) { HeroInside = false; wasInside = false; } }

        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive) return;
            var wm = WildwoodManager.Current;
            int stars = wm != null && wm.Search != null ? wm.Search.Stars : 0;
            if (!Opens(Within(hero.transform.position), stars))
            {
                if (Time.time >= nextWord)
                {
                    nextWord = Time.time + 2f;
                    Audio.AudioDirector.Play(Audio.SfxKind.Refuse, 0.6f, 0.9f, transform.position);
                    UIMessageEvent.Warn(World.HeroPronouns.Fill("Locked: barred from inside. She won't open to a {man} the whole fen is looking for. Lose your stars first."));
                }
                return;
            }
            // nobody else comes in (the user, 2026-11-14: "no other NPC may enter that house"): it is unbarred for him
            // alone, and not while one of the hunt stands near enough to follow him through
            if (!Within(hero.transform.position) && SomeoneNear(transform.position))
            {
                if (Time.time >= nextWord) { nextWord = Time.time + 2f; UIMessageEvent.Warn("Not with one of them so near: she won't unbar it while anyone could follow you in."); }
                return;
            }
            // it is unbarred: a click on the door walks him through it
            Pass(true);
            var move = hero.GetComponent<PlayerMovement>();
            if (move != null && house != null)
                move.MoveTo(house.TransformPoint(new Vector3(0f, 0f, Within(hero.transform.position) ? inside.y + 2.2f : inside.y - 1.8f)));
        }

        /// <summary>Unbar the doorway (the way over the threshold is there, the bar is not), or bar it.</summary>
        void Pass(bool on)
        {
            passable = on;
            if (block != null && block.activeSelf == on) block.SetActive(!on);
            if (way != null && way.activeSelf != on) way.SetActive(on);
        }

        /// <summary>How near one of the hunt may be for the door to stay shut (m).</summary>
        public const float NobodyWithin = 12f;
        static bool SomeoneNear(Vector3 at)
        {
            foreach (var h in HunterSenses.All)
                if (h != null && !h.IsBody && !h.Animal && (h.transform.position - at).sqrMagnitude < NobodyWithin * NobodyWithin) return true;
            return false;
        }

        /// <summary>Is this spot inside the house's walls?</summary>
        public bool Within(Vector3 world)
        {
            if (house == null) return false;
            Vector3 l = house.InverseTransformPoint(world);
            return Mathf.Abs(l.x) < inside.x && Mathf.Abs(l.z) < inside.y && Mathf.Abs(l.y) < 4f;
        }

        void Update()
        {
            var hero = Hero.Current;
            bool isIn = hero != null && hero.IsAlive && Within(hero.transform.position);
            var wm0 = WildwoodManager.Current;
            // is it unbarred to him now? From inside always, from outside with no star up; never while one of the hunt
            // is near enough to follow him through (looked at four times a second)
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.25f;
                int stars = wm0 != null && wm0.Search != null ? wm0.Search.Stars : 0;
                bool may = hero != null && hero.IsAlive && Opens(isIn, stars);
                Pass(may && !SomeoneNear(transform.position));
                if (houseClick != null) { bool want = !isIn; if (houseClick.activeSelf != want) houseClick.SetActive(want); }
            }
            // the leaf swings open before him as he comes up to it, and shuts behind him
            bool wantOpen = passable && hero != null && Vector3.Distance(hero.transform.position, transform.position) < SwingsWithin;
            if (wantOpen != open)
            {
                open = wantOpen;
                Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, open ? 0.8f : 0.5f, open ? 0.95f : 0.75f, transform.position);
            }
            swing = Mathf.MoveTowards(swing, open ? 1f : 0f, Time.deltaTime * 2.6f);
            if (leaf != null) leaf.localRotation = Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, swing), 0f);

            var wm = WildwoodManager.Current;
            if (isIn && wm != null)
            {
                // under her roof: out of sight and scent, and nobody the wiser
                wm.InCover = true; wm.Trail.Break();
                if (!wasInside && Time.time >= nextSave && wm.Search != null && wm.Search.Stars <= 0 && !Cinematics.Cutscene.Active)
                {
                    nextSave = Time.time + 20f;
                    if (wm.SaveAt(SaveSpot)) UIMessageEvent.Show("Ysbet's roof over your head, and the bar across the door. Nobody will look for you here. Game saved.", new Color(0.85f, 0.9f, 0.75f));
                }
            }
            if (isIn != wasInside) { wasInside = isIn; HeroInside = isIn; }
            // the inside is seen only from inside (the user, 2026-11-14): from outside the house stays solid, whatever
            // it hides, and nobody's name hangs over the roof
            if (shell == null && house != null) shell = house.GetComponent<OcclusionGroup>();
            if (shell != null && shell.Solid == isIn) { shell.Solid = !isIn; nextPlates = 0f; }
            if (Time.time >= nextPlates && house != null)
            {
                nextPlates = Time.time + 1f;
                int n = Physics.OverlapBoxNonAlloc(house.TransformPoint(Vector3.up * 1.2f), new Vector3(inside.x, 1.6f, inside.y), found, house.rotation, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var plate = found[i].transform.Find("Name Plate");
                    if (plate != null && plate.gameObject.activeSelf != isIn) plate.gameObject.SetActive(isIn);
                }
            }
        }
    }
}
