using Ashvale.Npc;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>
    /// The survivor at the starboard rail with his rod, all day and all night: his line goes down into the fog to a
    /// float on the water, and now and then he flicks it out again. Talking turns him round; then he goes back to it.
    /// When he lands one (<see cref="BuddyLife.Caught"/>) you see it: the float goes under, he strikes, and the fish
    /// leaps out of the fog in an arc into his hands, flapping, before it goes into his basket (2026-10-31).
    /// </summary>
    public class BuddyFisher : MonoBehaviour
    {
        NpcBrain npc;
        Vector3 spot, outboard;
        bool fishing;
        bool holdingRod;   // the fishing loop (CutsceneMoves.Fish) is on
        float nextCast;
        Transform bobber;
        LineRenderer line;
        CharacterAnimator anim;

        void Awake()
        {
            npc = GetComponent<NpcBrain>();
            anim = GetComponent<CharacterAnimator>();
        }

        void OnEnable() => BuddyLife.Caught += OnCaught;

        bool landing;
        float dip;

        void OnCaught(string id)
        {
            if (!fishing || landing || lying || away || fainting || npc == null || npc.Talking || bobber == null || !isActiveAndEnabled) return;
            StartCoroutine(Land(id));
        }

        System.Collections.IEnumerator Land(string id)
        {
            landing = true;
            Vector3 Float() => bobber != null ? bobber.position : transform.position + transform.forward * 6.5f;
            // the float bobs, then goes under
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                dip = t < 0.6f ? Mathf.Abs(Mathf.Sin(t * 16f)) * 0.08f : Mathf.Lerp(0.08f, 0.3f, (t - 0.6f) / 0.3f);
                yield return null;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.45f, 1.5f, Float());   // the bite
            // he strikes: the rod snaps up
            if (anim == null) anim = GetComponent<CharacterAnimator>();
            if (anim != null) anim.Interact();
            holdingRod = false;   // back to the rod after the strike
            yield return new WaitForSeconds(0.15f);
            Vector3 from = Float();
            dip = 0f;
            var fish = Coast.FishingGame.BuildFish(id, transform.parent);
            fish.transform.localScale = Vector3.one * 1.8f;   // readable from the game camera
            VFX.SpellVfx.Burst(from + Vector3.up * 0.1f, 0.9f, new Color(0.8f, 0.92f, 1f));
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.6f, 1.35f, from);   // out of the water
            const float flight = 0.7f;
            for (float t = 0f; t < flight && fish != null; t += Time.deltaTime)
            {
                float k = t / flight;
                Vector3 to = Hands();
                fish.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.6f;
                fish.transform.rotation = Quaternion.LookRotation((to - from).normalized + Vector3.up * 0.0001f) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 35f);
                yield return null;
            }
            // held up, still flapping
            for (float t = 0f; t < 0.8f && fish != null; t += Time.deltaTime)
            {
                fish.transform.position = Hands();
                fish.transform.rotation = Quaternion.LookRotation(transform.right) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 20f * (1f - t / 0.8f));
                yield return null;
            }
            if (fish != null) Destroy(fish);
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.6f, 1.2f, transform.position);   // into the basket at his feet
            nextCast = Time.time + Random.Range(1.5f, 3f);   // and the line goes out again
            landing = false;
        }

        Vector3 Hands() => transform.position + transform.forward * 0.45f + Vector3.up * 1.25f;

        public void Fishing(Vector3 at, Vector3 seaward)
        {
            spot = at; outboard = seaward; outboard.y = 0f; outboard.Normalize();
            fishing = true;
            HeldGear.Dress(gameObject, Coast.SaltStash.RodId, "");
            if (bobber == null)
            {
                var b = World.PropModels.Local("Galleon/GL_Float", null);   // the galleon's float (Blender); a red ball if it's missing
                if (b == null)
                {
                    b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(b.GetComponent<Collider>());
                    b.transform.localScale = Vector3.one * 0.16f;
                    b.GetComponent<Renderer>().sharedMaterial = new Material(Core.ShaderLibrary.Lit) { color = new Color(0.85f, 0.2f, 0.15f) };
                }
                b.name = "Float";
                bobber = b.transform;
                bobber.SetParent(transform.parent, true);
                var lg = new GameObject("Line"); lg.transform.SetParent(transform, false);
                line = lg.AddComponent<LineRenderer>();
                line.positionCount = 2; line.widthMultiplier = 0.012f; line.useWorldSpace = true;
                line.sharedMaterial = new Material(Core.ShaderLibrary.Unlit) { color = new Color(0.8f, 0.8f, 0.75f) };
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            nextCast = Time.time + Random.Range(2f, 5f);
        }

        /// <summary>Collapsed (or dead) at the rail: on his back on the deck, no rod in the water.</summary>
        public bool Lying
        {
            get => lying;
            set
            {
                if (lying == value) return;
                lying = value;
                holdingRod = false;
                var vis = Visual();
                if (vis != null)
                {
                    // the cutscene moves' faint lies him down (2026-11-06); an older body is tipped flat as a whole
                    bool moves = HasFaint();
                    vis.localRotation = value && !moves ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
                    vis.localPosition = value && !moves ? new Vector3(0f, 0.22f, 0f) : Vector3.zero;
                    if (moves) { if (value) KeepDown(); else { var a = GetComponentInChildren<Animator>(); if (a != null) a.Play("Idle", 0, 0f); } }
                }
                if (bobber != null) bobber.gameObject.SetActive(!value);
                if (line != null) line.enabled = !value;
            }
        }
        bool lying;

        /// <summary>He goes down where he stands (the 4,2 cutscene): sways, his knees go, and he falls back onto the
        /// deck with a thump — then he lies as <see cref="Lying"/> leaves him. Real time, so it plays in a cutscene.</summary>
        public System.Collections.IEnumerator Faint()
        {
            if (lying) yield break;
            fainting = true;   // the rod's line and the turning-to-the-sea stop now, not when he's down
            var vis = Visual();
            if (bobber != null) bobber.gameObject.SetActive(false);
            if (line != null) line.enabled = false;
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.9f, 1.15f, transform.position);   // the rod slipping out of his hands onto the boards
            if (vis != null && HasFaint())
            {
                // dizzy, then out cold onto his back (the cutscene moves)
                Player.AnimCue.Fire(transform, Player.CutsceneMoves.Dizzy);
                yield return new WaitForSecondsRealtime(1.1f);
                Player.AnimCue.Fire(transform, Player.CutsceneMoves.Faint);
                yield return new WaitForSecondsRealtime(1.55f);
                Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, 0.8f, transform.position);   // he hits the deck
                yield return new WaitForSecondsRealtime(1.2f);
            }
            else if (vis != null)
            {
                // a slow, drunken sway
                for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.9f;
                    vis.localRotation = Quaternion.Euler(Mathf.Sin(t * 5f) * 6f * k - 4f * k, 0f, Mathf.Sin(t * 3.7f) * 9f * k);
                    yield return null;
                }
                // the knees go: he sinks
                Quaternion q0 = vis.localRotation;
                for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                    vis.localPosition = new Vector3(0f, -0.35f * k, 0f);
                    vis.localRotation = Quaternion.Slerp(q0, Quaternion.Euler(8f, 0f, 4f), k);
                    yield return null;
                }
                // and over backwards, faster and faster, onto the deck
                Quaternion q1 = vis.localRotation, flat = Quaternion.Euler(-90f, 0f, 0f);
                for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.55f; k *= k;
                    vis.localRotation = Quaternion.Slerp(q1, flat, k);
                    vis.localPosition = Vector3.Lerp(new Vector3(0f, -0.35f, 0f), new Vector3(0f, 0.22f, 0f), k);
                    yield return null;
                }
                Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, 0.8f, transform.position);   // he hits the deck
                // a little bounce, then still
                for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
                {
                    vis.localRotation = flat * Quaternion.Euler(Mathf.Sin(t / 0.25f * Mathf.PI) * 5f, 0f, 0f);
                    yield return null;
                }
            }
            Lying = true;
            fainting = false;
        }
        bool fainting;

        bool HasFaint() => Player.AnimCue.HasState(transform, Player.CutsceneMoves.Faint);

        /// <summary>Lying with the cutscene moves: held at the end of the faint (again after the animator restarts, when he
        /// is switched off and on).</summary>
        void KeepDown()
        {
            var a = GetComponentInChildren<Animator>();
            if (a == null || a.IsInTransition(0)) return;
            if (!a.GetCurrentAnimatorStateInfo(0).IsName(Player.CutsceneMoves.Faint)) Player.AnimCue.Pose(transform, Player.CutsceneMoves.Faint);
        }

        Transform Visual()
        {
            var a = GetComponentInChildren<Animator>(true);
            if (a == null) return null;
            var t = a.transform;
            while (t.parent != null && t.parent != transform) t = t.parent;
            return t;
        }

        bool away;
        /// <summary>Off somewhere (cooking, a stroll, to bed, coming to you): not at his rod.</summary>
        public bool Away => away;

        void PackUpLine()
        {
            if (bobber != null) bobber.gameObject.SetActive(false);
            if (line != null) line.enabled = false;
        }

        /// <summary>Walk to a spot on the deck — never while you're talking to him (he stands and waits until you're done).</summary>
        System.Collections.IEnumerator WalkTo(Vector3 dest, float near, float timeout = 30f)
        {
            var a = npc != null ? npc.Agent : null;
            if (a == null || !a.isOnNavMesh) yield break;
            a.isStopped = false; a.SetDestination(dest);
            float t = 0f;
            while (t < timeout && (a.pathPending || a.remainingDistance > near))
            {
                if (npc.Talking) { a.isStopped = true; yield return null; continue; }   // talking: he goes nowhere
                if (a.isStopped) { a.isStopped = false; a.SetDestination(dest); }
                t += Time.deltaTime;
                yield return null;
            }
            if (a.isOnNavMesh) a.ResetPath();
        }

        System.Collections.IEnumerator WhileTalking() { while (npc != null && npc.Talking) yield return null; }

        /// <summary>Bedtime: he reels in, walks over to the tent and crawls in (then <paramref name="inside"/> hides him).</summary>
        public System.Collections.IEnumerator GoToBed(Vector3 tentDoor, System.Action inside)
        {
            while (away) yield return null;
            away = true; holdingRod = false;
            yield return WhileTalking();
            PackUpLine();
            yield return WalkTo(tentDoor, 0.9f);
            yield return WhileTalking();
            if (anim == null) anim = GetComponent<CharacterAnimator>();
            if (anim != null) anim.Interact();
            yield return new WaitForSeconds(0.8f);
            away = false;
            inside?.Invoke();
        }

        /// <summary>Morning: out of the tent and back to his rod on foot.</summary>
        public System.Collections.IEnumerator WakeUp(Vector3 tentDoor, Vector3 rail, Vector3 seaward)
        {
            away = true; holdingRod = false;
            var a = npc != null ? npc.Agent : null;
            if (a != null && a.enabled) a.Warp(tentDoor); else transform.position = tentDoor;
            PackUpLine();
            yield return new WaitForSeconds(0.6f);
            yield return WalkTo(rail, 0.6f);
            away = false;
            Fishing(rail, seaward);
        }

        /// <summary>Tired of fishing: a slow walk round the deck, then back to the rod.</summary>
        public System.Collections.IEnumerator Stroll(Vector3[] points)
        {
            if (away || lying) yield break;
            away = true; holdingRod = false;
            PackUpLine();
            foreach (var p in points)
            {
                yield return WalkTo(p, 1.0f, 25f);
                yield return new WaitForSeconds(Random.Range(1.5f, 4f));   // a look over the rail, a stretch
            }
            yield return WalkTo(spot, 0.6f);
            away = false;
            Fishing(spot, outboard);
        }

        /// <summary>Hungry and nothing in his things: he comes over to you himself and asks for something to eat.</summary>
        public System.Collections.IEnumerator AskForFood(Transform hero, System.Action speak)
        {
            if (away || lying) yield break;
            away = true; holdingRod = false;
            PackUpLine();
            var a = npc.Agent;
            float t = 0f;
            while (t < 45f && hero != null)
            {
                if ((hero.position - transform.position).sqrMagnitude < 2.4f * 2.4f) break;
                if (a != null && a.isOnNavMesh && !npc.Talking) { a.isStopped = false; a.SetDestination(hero.position); }
                t += 0.4f;
                yield return new WaitForSeconds(0.4f);
            }
            if (a != null && a.isOnNavMesh) a.ResetPath();
            if (hero != null && (hero.position - transform.position).sqrMagnitude < 3f * 3f) speak?.Invoke();
            yield return new WaitForSeconds(0.5f);
            yield return WhileTalking();
            yield return WalkTo(spot, 0.6f);
            away = false;
            Fishing(spot, outboard);
        }

        /// <summary>Off to the roaster with a few fish: walk over, cook (a couple of goes at the lid), walk back, fish again.</summary>
        public System.Collections.IEnumerator CookTrip(Vector3 roaster)
        {
            if (away || lying || npc == null || npc.Agent == null || !npc.Agent.isOnNavMesh) yield break;
            away = true; holdingRod = false;
            if (bobber != null) bobber.gameObject.SetActive(false);
            if (line != null) line.enabled = false;
            var a = npc.Agent;
            a.isStopped = false; a.SetDestination(roaster);
            float t = 0f;
            while (t < 20f && (a.pathPending || a.remainingDistance > 1.4f)) { if (npc.Talking) { a.isStopped = true; yield return null; continue; } a.isStopped = false; t += Time.deltaTime; yield return null; }
            a.ResetPath();
            Vector3 face = roaster - transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face);
            if (anim == null) anim = GetComponent<CharacterAnimator>();
            for (int i = 0; i < 3; i++) { if (anim != null) anim.Interact(); yield return new WaitForSeconds(1.6f); }
            yield return WalkTo(spot, 0.6f, 20f);
            away = false;
            Fishing(spot, outboard);
        }

        void Update()
        {
            if (lying && !fainting && HasFaint()) KeepDown();
            if (!fishing || npc == null || lying || away || fainting) return;
            bool talking = npc.Talking;
            // the rod held out in both hands while he fishes (the own move, 2026-11-08); he stands to talk
            if (talking && holdingRod) { AnimCue.Fire(transform, "Stand"); holdingRod = false; }
            if (!talking && !holdingRod && !landing) { AnimCue.Fire(transform, CutsceneMoves.Fish); holdingRod = true; }
            if (!talking)
            {
                if (outboard.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(outboard), Time.deltaTime * 3f);
                if (Time.time >= nextCast && !landing)
                {
                    nextCast = Time.time + Random.Range(8f, 15f);
                    if (anim == null) anim = GetComponent<CharacterAnimator>();
                    if (anim != null) anim.Interact();
                    holdingRod = false;
                }
            }
            if (bobber != null)
            {
                Vector3 b = spot + outboard * 6.5f; b.y = Coast.SaltreachMap.SeaLevel + 0.05f + Mathf.Sin(Time.time * 1.7f) * 0.05f - dip;
                bobber.position = b;
                bobber.gameObject.SetActive(!talking);
                if (line != null)
                {
                    line.enabled = !talking;
                    line.SetPosition(0, transform.position + Vector3.up * 1.5f + transform.forward * 1.4f);
                    line.SetPosition(1, b);
                }
            }
        }

        void OnDisable()
        {
            BuddyLife.Caught -= OnCaught;
            landing = false; dip = 0f;
            if (bobber != null) bobber.gameObject.SetActive(false);
        }
        void OnDestroy() { if (bobber != null) Destroy(bobber.gameObject); }
    }
}
