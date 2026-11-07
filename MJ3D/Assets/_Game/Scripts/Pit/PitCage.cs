using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A hanging cage on a cage floor with someone still alive in it (2026-11-07, <see cref="PitFloors"/>,
    /// <see cref="PitWorld.CagedPrisoner"/>). He calls out when the hero comes near. Right-click it and the hero wrenches
    /// the door open: the prisoner drops down, joins the floor (kind, and in the hero's debt) and gives him what he hid
    /// in his rags (<see cref="PitWorld.StashOf"/>).
    /// </summary>
    public class PitCage : MonoBehaviour, IInteractable
    {
        PitManager manager;
        int floor;
        Transform figure;
        float nextCall;
        bool opening;

        static readonly string[] Calls =
        {
            "Hey! Down there! Get me out of this thing!",
            "Please... the door. Just the door. I'll make it worth your while.",
            "They hung me up here for stealing bread. Bread!",
            "You can reach the latch. I can't. Please.",
        };

        public void Init(PitManager m, int floor)
        {
            manager = m; this.floor = floor;
            var prefab = PitLooks.Visual("pr_beaten_" + (1 + Mathf.Abs(floor) % 5), out _);
            if (prefab != null)
            {
                var g = Instantiate(prefab, transform, false);
                g.name = "Caged";
                g.transform.localPosition = new Vector3(0f, 1.24f, 0f);
                g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                figure = g.transform;
            }
            nextCall = Time.time + Random.Range(2f, 6f);
        }

        void Update()
        {
            var hero = Hero.Current;
            if (figure == null || hero == null || opening || Time.time < nextCall) return;
            var d = hero.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > 9f) return;
            nextCall = Time.time + Random.Range(18f, 30f);
            UIMessageEvent.Show("A voice from the cage: “" + Calls[Random.Range(0, Calls.Length)] + "”", new Color(0.8f, 0.76f, 0.68f));
            var to = hero.transform.position - figure.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) figure.rotation = Quaternion.LookRotation(to);
        }

        public float InteractRange => 1.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => manager != null && !manager.Aboard && !opening && figure != null;

        public void Interact(Hero hero)
        {
            if (hero == null || !CanInteract || PitHero.Busy) return;
            StartCoroutine(Open(hero));
        }

        IEnumerator Open(Hero hero)
        {
            opening = true;
            var anim = hero.GetComponentInChildren<Animator>();
            for (int i = 0; i < 3; i++)
            {
                AnimCue.Fire(anim, "Chop", "Interact");
                Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.6f, Random.Range(0.8f, 1f), transform.position + Vector3.up * 1.6f);
                yield return new WaitForSeconds(0.5f);
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.7f, 0.9f, transform.position);
            // the door hangs open now, and he drops down beside the hero
            var room = transform.parent;
            PitKit.Put(room, "PK_HangCageOpen", transform.localPosition, transform.localEulerAngles.y);
            var at = transform.position + (hero.transform.position - transform.position).normalized * 0.9f;
            var p = manager.World.FreeCaged(floor);
            var pp = manager.SpawnOne(p, at);
            string gift = manager.World.StashOf(floor + 1000);
            manager.DropOnFloor(floor, at + Vector3.right * 0.4f, new DishData { id = gift, portions = 1f, sector = -1 });
            if (pp != null) pp.Bark("Thank you. Thank you. Here — it's all I had. I won't forget you.");
            UIMessageEvent.Show("He drops from the cage, legs buckling, and presses something into your hand: " + PitItems.Name(gift) + ".", new Color(0.85f, 0.8f, 0.7f));
            Destroy(gameObject);
        }
    }
}
