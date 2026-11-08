using System.Collections;
using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Corvin's rope and hook (2026-11-06, the user): three separate acts, each with its own move —
    /// <list type="number">
    /// <item><b>Hook it:</b> used from a hand or a pocket, he walks to the hole's edge nearest him and throws the hook over
    /// the rim; the rope hangs down to the floor below (it leaves his hands; <see cref="PitData.ropeFloor"/>).</item>
    /// <item><b>Climb down:</b> right-click the hook; hand over hand down the rope, a swing onto the floor below.</item>
    /// <item><b>Tug it down:</b> right-click the rope's end down there; two tugs and the hook jumps loose and falls beside
    /// him, and it's his again. Until then it hangs: if he's set on the moment he lands, he fights first.</item>
    /// </list>
    /// The moves are the hero controller's RopeThrow / RopeClimb / RopeTug (Mixamo's Throwing, Climbing Down Wall and
    /// Pulling A Rope, retargeted onto the KayKit rig: Blender/tools/mixamo_retarget.py, Editor/KayKitAnimations), each
    /// ended by Stand; a controller without them falls back to Attack / Interact / Chop.
    /// </summary>
    public partial class PitManager
    {
        bool roping;
        /// <summary>One of the rope's acts is under way.</summary>
        public bool RopeBusy => roping;
        public const float ClimbSeconds = 4.2f;

        /// <summary>The rope this act is about (one of <see cref="PitData.hung"/>).</summary>
        HungRope cur;
        int RopeFloor => cur != null ? cur.floor : -1;
        Vector3 RopeEdge => cur != null ? new Vector3(cur.x, 0f, cur.z) : Vector3.zero;
        /// <summary>His rope hooked on this floor's rim, if any.</summary>
        HungRope RopeFrom(int floor) { if (World != null) foreach (var r in World.Data.hung) if (r.floor == floor) return r; return null; }
        void Unhang(HungRope r) { if (r == null || World == null) return; World.Data.hung.Remove(r); if (cur == r) cur = null; }

        /// <summary>The rim's inner edge nearest a point (room space), and the way out of the hole from it.</summary>
        static void EdgeNear(Vector3 local, out Vector3 edge, out Vector3 outward)
        {
            bool alongX = Mathf.Abs(local.x) / PitRoom.HoleHalfX > Mathf.Abs(local.z) / PitRoom.HoleHalfZ;
            if (alongX)
            {
                outward = new Vector3(Mathf.Sign(local.x), 0f, 0f);
                edge = new Vector3(outward.x * PitRoom.HoleHalfX, 0f, Mathf.Clamp(local.z, -PitRoom.HoleHalfZ + 0.6f, PitRoom.HoleHalfZ - 0.6f));
            }
            else
            {
                outward = new Vector3(0f, 0f, Mathf.Sign(local.z));
                edge = new Vector3(Mathf.Clamp(local.x, -PitRoom.HoleHalfX + 0.6f, PitRoom.HoleHalfX - 0.6f), 0f, outward.z * PitRoom.HoleHalfZ);
            }
        }

        static Vector3 OutwardOf(Vector3 edge) =>
            Mathf.Abs(Mathf.Abs(edge.x) - PitRoom.HoleHalfX) < 0.01f ? new Vector3(Mathf.Sign(edge.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(edge.z));

        /// <summary>Where he stands at the rope (on the floor beside the rim; world space).</summary>
        public Vector3 RopeStand(int floor) => FloorCenter(floor) + RopeEdge + OutwardOf(RopeEdge) * 0.75f;

        bool CanRope(Hero hero, out string why)
        {
            why = null;
            if (hero == null || !hero.IsAlive || World == null) why = "";
            else if (Aboard || hopping || roping || PitHero.Busy) why = "";
            else if (HeroFloor < 1) why = "Not up here.";
            return why == null;
        }

        IEnumerator WalkTo(Hero hero, Vector3 to, float seconds = 8f)
        {
            hero.Movement.AcceptInput = true;
            hero.Movement.MoveTo(to);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                var d = hero.transform.position - to; d.y = 0f;
                if (d.magnitude < 0.45f || hero.Movement.HasArrived) break;
                yield return null;
            }
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
        }

        static void Face(Hero hero, Vector3 dir) { dir.y = 0f; if (dir.sqrMagnitude > 0.001f) hero.transform.rotation = Quaternion.LookRotation(dir); }

        static Animator Anim(Hero hero) => hero != null ? hero.GetComponentInChildren<Animator>() : null;

        // ------------------------------------------------------------------ 1. to the edge, and which way

        int ropeChoice = -2;   // -2 waiting, -1 down, 0 let it be, 1 up
        PitRopeChoice choiceUi;

        /// <summary>Used from a hand or a pocket (2026-11-07, the user): he walks to the hole's edge nearest him and two
        /// arrows show over his head; the one clicked is where the rope goes, and he climbs.</summary>
        public void HookRope(HandPlace from)
        {
            var hero = Hero.Current;
            if (!CanRope(hero, out var why)) { if (!string.IsNullOrEmpty(why)) UIMessageEvent.Warn(why); return; }
            // another of his ropes may hang elsewhere (2026-11-08, the user); only one to a rim
            StartCoroutine(HookRoutine(hero, from));
        }

        /// <summary>An arrow clicked: 1 up, -1 down, 0 never mind.</summary>
        public void RopeChosen(int dir) { if (ropeChoice == -2) ropeChoice = dir; }

        /// <summary>Up to floor 0 there's no climbing (a grate over the kitchen's hole: that way out is the story's).</summary>
        public bool CanRopeUp => HeroFloor > 1;
        public bool CanRopeDown => HeroFloor < World.Bottom;

        IEnumerator HookRoutine(Hero hero, HandPlace from)
        {
            roping = true;
            int floor = HeroFloor;
            var c = FloorCenter(floor);
            EdgeNear(hero.transform.position - c, out var edge, out var outward);
            yield return WalkTo(hero, c + edge + outward * 0.75f);
            Face(hero, -outward);
            ropeChoice = -2;
            choiceUi = PitRopeChoice.Show(this, CanRopeUp, CanRopeDown);
            bool hurt = false;
            System.Action<Combat.DamageResult, Combat.DamageInfo> onHit = (r, i) => hurt = true;   // a blow ends the choosing
            hero.Damageable.Damaged += onHit;
            while (ropeChoice == -2 && hero != null && hero.IsAlive && !hurt) yield return null;
            if (hero != null) hero.Damageable.Damaged -= onHit;
            if (choiceUi != null) Destroy(choiceUi.gameObject);
            int dir = ropeChoice == -2 ? 0 : ropeChoice;
            ropeChoice = 0;
            if (dir == 0 || hero == null || !hero.IsAlive) { if (hero != null) hero.Movement.AcceptInput = hero.IsAlive; roping = false; yield break; }
            if (dir > 0) { yield return UpRoutine(hero, from, edge, outward); yield break; }

            // down: the hook over this floor's rim, and straight down it
            AnimCue.Fire(Anim(hero), "RopeThrow", "Attack");
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.8f, 0.8f, hero.transform.position);
            yield return new WaitForSeconds(0.5f);
            if (RopeFrom(floor) != null) { UIMessageEvent.Warn("A rope already hangs from this floor."); AnimCue.Fire(Anim(hero), "Stand", null); hero.Movement.AcceptInput = true; roping = false; yield break; }
            PitItems.UseUpOne(World.Data, from);   // out of his hands: it hangs now
            cur = new HungRope { floor = floor, x = edge.x, z = edge.z };
            World.Data.hung.Add(cur);
            if (!World.Data.ropeNotes.Contains(floor)) World.Data.ropeNotes.Add(floor);   // he knows where he left it
            ShowRope();
            ClickableOnly(HeroFloor);
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.7f, 1.3f, c + edge);   // the iron bites the stone
            HandsChanged();
            yield return new WaitForSeconds(0.4f);
            AnimCue.Fire(Anim(hero), "Stand", null);   // (the throw's clip is longer than the throw)
            roping = false;
            yield return ClimbRoutine(hero);
        }

        /// <summary>Up: the hook thrown up over the rim of the floor above, hand over hand up the rope, over the edge, and
        /// the rope pulled up after him.</summary>
        IEnumerator UpRoutine(Hero hero, HandPlace from, Vector3 edge, Vector3 outward)
        {
            int below = HeroFloor, above = below - 1;
            var anim = Anim(hero);
            var t = hero.transform;
            AnimCue.Fire(anim, "RopeThrow", "Attack");   // the throw, up
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.9f, 0.75f, t.position);
            yield return new WaitForSeconds(0.6f);
            PitItems.UseUpOne(World.Data, from);
            HandsChanged();
            cur = RopeFrom(above);   // (if one of his already hangs there, the throw catches beside it: that one stays)
            var up = new HungRope { floor = above, x = edge.x, z = edge.z };
            if (cur == null) { World.Data.hung.Add(up); }
            cur = up;
            ShowRope();
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.7f, 1.3f, FloorCenter(above) + edge);
            yield return new WaitForSeconds(0.6f);
            // onto the rope, his face to the wall of the hole, and up
            Face(hero, outward);
            hero.Movement.Agent.enabled = false;
            AnimCue.Fire(anim, "RopeClimb", "Interact");
            Vector3 low = FloorCenter(below) + edge - outward * 0.35f + Vector3.up * 0.6f, top = FloorCenter(above) + edge - outward * 0.35f;
            Vector3 a = t.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.5f) { var p = Vector3.Lerp(a, low, x); p.y += Mathf.Sin(x * Mathf.PI) * 0.2f; t.position = p; yield return null; }
            float nextCreak = 0f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / (ClimbSeconds * 1.25f))   // up is slower than down
            {
                t.position = Vector3.Lerp(low, top, Mathf.SmoothStep(0f, 1f, x));
                if (x >= nextCreak) { Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.35f, Random.Range(0.85f, 1.1f), t.position); nextCreak += 0.17f; }
                if (SlabThrough(t.position)) { yield return Fall(hero); yield break; }
                yield return null;
            }
            // over the edge onto the floor above
            World.Data.heroFloor = above;
            Vector3 land = FloorCenter(above) + edge + outward * 0.9f;
            a = t.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.5f) { var p = Vector3.Lerp(a, land, x); p.y += Mathf.Sin(x * Mathf.PI) * 0.35f; t.position = p; yield return null; }
            Audio.PitSounds.Hop(land);
            AnimCue.Fire(anim, "Stand", null);
            PlaceOnFloor(hero, above, land);
            if (NyxCompanion.Current != null) NyxCompanion.Current.Land(companions, hero.transform.position - hero.transform.forward * 1.4f);
            // and the rope up after him, hand over hand
            yield return new WaitForSeconds(0.3f);
            AnimCue.Fire(anim, "RopeTug", "Chop");
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.5f, 1.2f, land);
            yield return new WaitForSeconds(0.8f);
            AnimCue.Fire(anim, "Stand", null);
            Unhang(up);
            ShowRope();
            var place = PitItems.Take(World.Data, new DishData { id = PitItems.Rope, portions = 1f, sector = -1 }, PitItems.HandsFirst);
            if (place == null) DropOnFloor(above, land - outward * 0.3f, new DishData { id = PitItems.Rope, portions = 1f, sector = -1 });
            HandsChanged();
            UIMessageEvent.Show("Floor " + above + ". You haul the rope up after you" + (place != null ? "." : " — your hands are full, it lies at your feet."), new Color(0.85f, 0.8f, 0.7f));
            hero.Movement.AcceptInput = hero.IsAlive;
            roping = false;
        }

        // ------------------------------------------------------------------ 2. climb down

        public void ClimbRope()
        {
            var hero = Hero.Current;
            if (!CanRope(hero, out var why)) { if (!string.IsNullOrEmpty(why)) UIMessageEvent.Warn(why); return; }
            cur = RopeFrom(HeroFloor);
            if (cur == null) return;
            StartCoroutine(ClimbRoutine(hero));
        }

        IEnumerator ClimbRoutine(Hero hero)
        {
            roping = true;
            int from = HeroFloor, to = from + 1;
            var edge = RopeEdge; var outward = OutwardOf(edge);
            yield return WalkTo(hero, RopeStand(from));
            Face(hero, outward);   // his back to the drop, as one goes down a rope
            hero.Movement.Agent.enabled = false;
            var anim = Anim(hero);
            AnimCue.Fire(anim, "RopeClimb", "Interact");
            var t = hero.transform;
            Vector3 top = FloorCenter(from) + edge - outward * 0.35f, bottom = FloorCenter(to) + edge - outward * 0.35f + Vector3.up * 0.6f;
            // over the rim onto the rope
            Vector3 a = t.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.6f) { var p = Vector3.Lerp(a, top, x); p.y += Mathf.Sin(x * Mathf.PI) * 0.25f; t.position = p; yield return null; }
            // hand over hand down, the rope creaking
            float nextCreak = 0f;
            for (float x = 0f; x < 1f; x += Time.deltaTime / ClimbSeconds)
            {
                t.position = Vector3.Lerp(top, bottom, Mathf.SmoothStep(0f, 1f, x));
                if (x >= nextCreak) { Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.35f, Random.Range(0.9f, 1.15f), t.position); nextCreak += 0.2f; }
                if (SlabThrough(t.position)) { yield return Fall(hero); yield break; }
                yield return null;
            }
            // and a swing onto the floor below
            World.Data.heroFloor = to;
            Vector3 land = FloorCenter(to) + edge + outward * 0.9f;
            a = t.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.5f) { var p = Vector3.Lerp(a, land, x); p.y += Mathf.Sin(x * Mathf.PI) * 0.4f; t.position = p; yield return null; }
            Audio.PitSounds.Hop(land);
            AnimCue.Fire(anim, "Stand", null);
            PlaceOnFloor(hero, to, land);
            if (NyxCompanion.Current != null) NyxCompanion.Current.Land(companions, hero.transform.position - hero.transform.forward * 1.4f);
            UIMessageEvent.Show("Floor " + to + ". The rope still hangs from above — right-click its end to tug it down.", new Color(0.85f, 0.8f, 0.7f));
            hero.Movement.AcceptInput = hero.IsAlive;
            roping = false;
        }

        // ------------------------------------------------------------------ the slab through the rope (2026-11-07, the user)

        /// <summary>He hangs on a rope in the hole, and the moving slab is where he is: it shears the rope.</summary>
        bool SlabThrough(Vector3 heroAt)
        {
            if (platform == null || !platform.gameObject.activeSelf || run == Run.Idle || run == Run.Stopped) return false;
            float top = platform.transform.position.y;
            return top > heroAt.y - 0.2f && top - PitPlatform.Thick < heroAt.y + 1.8f;
        }

        public const string FellReason = "The slab tore through the rope. You fell — and everything went black.";
        string deathReason;
        /// <summary>What he's told when a death in the Pit takes him back to the last save.</summary>
        public string DeathReason => deathReason ?? Ashvale.World.GameSession.PitDeathReason;

        /// <summary>The rope parts under the slab's edge: he falls down the shaft, and it's a death.</summary>
        IEnumerator Fall(Hero hero)
        {
            var t = hero.transform;
            Unhang(cur);   // the rope's gone with him
            ShowRope();
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 1f, 0.7f, t.position);
            UIMessageEvent.Warn("The slab shears the rope!");
            var anim = Anim(hero);
            AnimCue.Fire(anim, "Hit", null);
            Vector3 a = t.position;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.9f) { t.position = a + Vector3.down * (x * x * 9f); yield return null; }
            deathReason = FellReason;
            roping = false;
            hero.Damageable.Invulnerable = false;
            hero.Damageable.HealthFloor = 0f;
            hero.Damageable.ApplyDamage(new Combat.DamageInfo { amount = hero.Damageable.Health.Max * 10f, type = Combat.DamageType.Physical, critMultiplier = 1f, hitPoint = t.position });
        }

        // ------------------------------------------------------------------ 3. tug it down

        public void UnhookRope()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || World == null || Aboard || hopping || roping || PitHero.Busy) return;
            cur = RopeFrom(HeroFloor - 1);
            if (cur == null) return;
            StartCoroutine(UnhookRoutine(hero));
        }

        IEnumerator UnhookRoutine(Hero hero)
        {
            roping = true;
            int below = HeroFloor, above = RopeFloor;
            var edge = RopeEdge; var outward = OutwardOf(edge);
            yield return WalkTo(hero, RopeStand(below));
            Face(hero, -outward);
            var anim = Anim(hero);
            for (int k = 0; k < 2; k++)
            {
                AnimCue.Fire(anim, "RopeTug", "Chop");
                Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.45f, 1.5f, FloorCenter(above) + edge);
                yield return new WaitForSeconds(0.55f);
            }
            // the hook jumps loose and comes down past the rim with the rope
            var hook = rooms.TryGetValue(above, out var ar) ? ar.transform.Find("Rope Hook") : null;
            var hang = rooms.TryGetValue(above, out ar) ? ar.transform.Find("Rope Hanging") : null;
            Vector3 drop = FloorCenter(below) + edge + outward * 0.5f;
            if (hook != null)
            {
                Vector3 h0 = hook.position;
                for (float x = 0f; x < 1f; x += Time.deltaTime / 0.55f)
                {
                    hook.position = Vector3.Lerp(h0, drop, x * x);
                    if (hang != null) hang.position = hook.position - outward * 0.12f;
                    yield return null;
                }
            }
            AnimCue.Fire(anim, "Stand", null);   // (the pulling clip goes on for a long while)
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.6f, 1.2f, drop);
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.5f, 1.1f, drop);
            World.Data.ropeNotes.Remove(above);   // back with him: nothing to remember
            Unhang(cur);
            ShowRope();
            var place = PitItems.Take(World.Data, new DishData { id = PitItems.Rope, portions = 1f, sector = -1 }, PitItems.HandsFirst);   // into a free hand first (2026-11-07)
            if (place == null) DropOnFloor(below, drop, new DishData { id = PitItems.Rope, portions = 1f, sector = -1 });
            HandsChanged();
            UIMessageEvent.Show(place != null ? "Two tugs, and the hook jumps loose. You coil the rope — into your " + PitItems.PlaceName(place.Value) + "." : "Two tugs, and the hook jumps loose. Your hands are full: it lies at your feet.", new Color(0.85f, 0.8f, 0.7f));
            hero.Movement.AcceptInput = hero.IsAlive;
            roping = false;
        }

        // ------------------------------------------------------------------ the rope as it hangs

        /// <summary>The hook on its floor's rim and the rope down to the next, wherever those floors stand built (and the
        /// two ends to right-click: the hook above, the rope's end below).</summary>
        /// <summary>Where he left his ropes (2026-11-08, the user): shown only while he holds none, so he knows where to look;
        /// they may have been taken since. Null when there's nothing to show.</summary>
        public string RopesLine()
        {
            if (World == null || World.Data.ropeNotes.Count == 0) return null;
            var d = World.Data;
            foreach (var p in PitItems.HandsFirst) { var h = PitItems.At(d, p); if (!PitItems.IsEmpty(h) && h.id == PitItems.Rope) return null; }
            var fl = new List<int>(d.ropeNotes); fl.Sort();
            return (fl.Count == 1 ? "Your rope: floor " : "Your ropes: floors ") + string.Join(", ", fl);
        }

        /// <summary>On (or just under) a floor where he left a rope that isn't there any more: someone took it.</summary>
        void RopeNotesTick()
        {
            if (World == null || roping) return;
            var d = World.Data;
            for (int i = d.ropeNotes.Count - 1; i >= 0; i--)
            {
                int f = d.ropeNotes[i];
                if ((HeroFloor != f && HeroFloor != f + 1) || RopeFrom(f) != null) continue;
                d.ropeNotes.RemoveAt(i);
                UIMessageEvent.Show("Your rope is gone from floor " + f + ". Someone's taken it.", new Color(0.85f, 0.7f, 0.6f));
            }
        }

        void ShowRope()
        {
            HideRope();   // drawn afresh: every one of his ropes that hangs (2026-11-08: more than one can)
            if (World == null) return;
            foreach (var r in World.Data.hung)
            {
                int f = r.floor;
                var edge = new Vector3(r.x, 0f, r.z); var outward = OutwardOf(edge);
                float yaw = Quaternion.LookRotation(-outward).eulerAngles.y;   // the prongs into the hole
                if (rooms.TryGetValue(f, out var top))
                {
                    var hook = PitKit.Put(top.transform, "PK_Grapple", edge, yaw);
                    if (hook == null) { hook = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(hook.GetComponent<Collider>()); hook.transform.SetParent(top.transform, false); hook.transform.localPosition = edge + Vector3.up * 0.1f; hook.transform.localScale = Vector3.one * 0.2f; }
                    hook.name = "Rope Hook";
                    var rope = PitKit.Put(top.transform, "PK_RopeHang", edge - outward * 0.12f + Vector3.up * 0.1f, yaw);
                    if (rope != null) rope.name = "Rope Hanging";
                    PitRopeEnd.Make(top.transform, this, true, edge + outward * 0.35f, interactLayer);
                }
                if (rooms.TryGetValue(f + 1, out var low))
                    PitRopeEnd.Make(low.transform, this, false, edge + outward * 0.35f, interactLayer).name = "Rope End";
            }
        }

        void HideRope()
        {
            foreach (var kv in rooms)
                foreach (Transform c in kv.Value.transform)
                    if (c.name == "Rope Hook" || c.name == "Rope Hanging" || c.name == "Rope Top" || c.name == "Rope End")
                    {
                        c.name = "Rope (gone)";   // (so a redraw this frame doesn't find it)
                        Destroy(c.gameObject);
                    }
        }
    }
}
