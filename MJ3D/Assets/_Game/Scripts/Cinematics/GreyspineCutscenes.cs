using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Mountain;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter VIII's scenes (the Greyspine; ashvale-chapter8-design.md, "Cutscenes"). While one plays the mountain holds
    /// still: the animals stop where they are and the hero can't be hurt.
    /// </summary>
    public abstract class GreyScene : StoryScene
    {
        readonly List<AI.EnemyAI> held = new List<AI.EnemyAI>();
        bool heroWasInvulnerable;

        void Start()
        {
            var h = Hero.Current;
            if (h != null) { heroWasInvulnerable = h.Damageable.Invulnerable; h.Damageable.Invulnerable = true; }
            foreach (var e in new List<AI.EnemyAI>(AI.EnemyAI.All))
            {
                if (e == null || e.IsDead || !e.enabled) continue;
                e.enabled = false; held.Add(e);
                var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = true;
            }
        }

        void OnDestroy()
        {
            foreach (var e in held)
            {
                if (e == null) continue;
                e.enabled = true;
                var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = false;
            }
            var h = Hero.Current;
            if (h != null) h.Damageable.Invulnerable = heroWasInvulnerable;
        }

        protected static Vector3 Up(float y) => Vector3.up * y;
        /// <summary>A direction flattened onto the ground and normalised (forward if it was straight up or down).</summary>
        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized; }
        protected static Animator Anim(Transform t) => t != null ? t.GetComponentInChildren<Animator>() : null;
        protected float WrenPitch => Pitch(GreyspineStory.WrenNpc);

        protected Transform HeroHere()
        {
            var h = Hero.Current;
            var t = HeroActor(h != null ? h.transform.position : Vector3.zero);
            if (h != null) t.rotation = h.transform.rotation;
            return t;
        }

        /// <summary>A person of Emberfall, standing where the game has them (null if they aren't out).</summary>
        protected static Transform Person(string npcId)
        {
            foreach (var b in Object.FindObjectsByType<Npc.NpcBrain>(FindObjectsSortMode.None))
                if (b != null && b.Definition != null && b.Definition.id == npcId) return b.transform;
            return null;
        }
    }

    /// <summary>
    /// The secret room (after the mine; the twist): Wren takes him into her brother's house and lifts the boards by the
    /// hearth. Under them, a room of maps and letters: the Three never burned anything — they got people out ahead of
    /// the soldiers, and Emberfall hid and fed them. Then Vaelor's own drafts of the way over the high crossing, with a
    /// line running on, west, to Ashvale. Skip = the same end: Vaelor's map in the pack, the flags set.
    /// </summary>
    public class SecretRoomScene : GreyScene
    {
        public const string Id = "c8_secret_room";
        public static void Play() => Launch<SecretRoomScene>("The Secret Room");

        GameObject hidden;
        BuildingInterior wholeHouse;

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return cs.Fade(Color.black, 1f, 0.8f);
            // inside the guest house (the Mornes' old house), between the long hearth and the door: the boards up, candlelight
            // from below. The hall stays whole for the shot (its roof and near walls lift away for the game's camera)
            var house = GameObject.Find("His House");
            wholeHouse = house != null ? house.GetComponent<BuildingInterior>() : null;
            if (wholeHouse != null) wholeHouse.keepWhole = true;
            Vector3 at = house != null ? house.transform.TransformPoint(new Vector3(-0.6f, 0.1f, 1.9f)) : (Hero.Current != null ? Hero.Current.transform.position : Vector3.zero);
            Vector3 fwd = house != null ? house.transform.forward : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(at + fwd * 0.5f - right * 1.0f);                                        // nearer the door, to the side
            var wren = Actor("V5_wren", "Wren Morne", at - fwd * 0.9f + right * 0.2f, Color.white);     // by the hearth, facing in
            var real = Person(GreyspineStory.WrenNpc);
            if (real != null) { real.gameObject.SetActive(false); hidden = real.gameObject; }
            Face(hero, wren.position); Face(wren, hero.position);
            var candle = new GameObject("Candle").AddComponent<Light>();
            candle.transform.SetParent(actors, false); candle.transform.position = at + Up(0.3f);
            candle.type = LightType.Point; candle.range = 6f; candle.intensity = 2.2f; candle.color = new Color(1f, 0.7f, 0.4f);
            Vector3 mid = (hero.position + wren.position) * 0.5f;
            // from inside the door (the cabin is small: 5 x 4 m), high, looking down at the two of them by the hearth
            Vector3 door = house != null ? house.transform.TransformPoint(new Vector3(2.0f, 0f, 2.6f)) : mid + fwd * 1.8f;
            StartCoroutine(cs.Shot(() => door + Up(2.1f), () => door + Up(1.9f) - fwd * 0.3f,
                                   () => mid + Up(1.0f), () => wren.position + Up(1.3f), 56f, 48f, 14f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            AudioDirector.Play(SfxKind.Creak, 0.7f, 0.9f, at);
            yield return cs.Say("Wren Morne", "Under the boards. He dug it out the winter he turned sixteen, and nobody but me ever came down here.", WrenPitch, 0.7f);
            yield return cs.Say("Wren Morne", "Maps. Letters. The names of every town the government burned — and the ones it meant to burn next.", WrenPitch, 0.6f);
            yield return cs.Say("Wren Morne", "The posters call them murderers. The Sword, the Shadow and the Traveller. They never burned anything. They got people out before the soldiers came.", WrenPitch, 0.8f);
            yield return cs.Say("Wren Morne", "Emberfall hid them. Fed them, healed them, carried their letters. Half the mages in that tower have done it at least once.", WrenPitch, 0.7f);
            Player.AnimCue.Fire(wren, "PickUp", "Interact");
            AudioDirector.Play(SfxKind.Pickup, 0.6f, 0.8f, wren.position);
            yield return cs.Say("Wren Morne", "And this. His own drafts of the way over the high crossing — every wall, every safe drop. Nobody else alive knows it.", WrenPitch, 0.7f);
            yield return cs.Say("Wren Morne", "See the line, running on past the mountains? West. To Ashvale. He'd been planning to go there for years. He never told me why.", WrenPitch, 0.8f);
            yield return cs.Say("Wren Morne", "Take it. And keep the medallion — give it to him when you find him. He'll know it came from me.", WrenPitch, 1.2f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish()
        {
            if (hidden != null) hidden.SetActive(true);
            if (wholeHouse != null) wholeHouse.keepWhole = false;
            if (CutsceneGallery.Active) return;
            var s = GameSession.Current;
            if (s == null) return;
            GreyspineStory.Mark(GreyspineStory.MedallionBrought);
            if (!GreyspineStory.Has(GreyspineStory.MapGiven) && Services.TryGet(out Items.GameDatabase db))
            {
                var hero = Hero.Current;
                var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
                var map = db.FindItem(GreyspineStory.VaelorMapItem);
                if (inv != null && map != null) inv.Add(new Items.ItemInstance(map, 1));
                GreyspineManager.GiveMorneIrons();   // and her brother's old climbing irons, for the ice axe and the crampons
                GreyspineStory.Mark(GreyspineStory.MapGiven);
            }
            UIMessageEvent.Show("Vaelor's map: the safe way down the far side of the high crossing — and on to Ashvale.", new Color(0.95f, 0.85f, 0.6f));
        }
    }
}
