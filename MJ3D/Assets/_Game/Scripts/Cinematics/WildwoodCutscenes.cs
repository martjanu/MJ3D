using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.Wildwood;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter VII's scenes (the design's order; the lines are Claude's, for the user to correct):
    /// <list type="bullet">
    /// <item>The opening, one after another: the council in the shadows → the posters on the road → across the river →
    /// Nyx's map and her farewell. Then the chapter's title, and he's alone.</item>
    /// <item>Each new region: a look at it, and Varek Thorne behind him reading his signs.</item>
    /// <item>Varek catching up before the door; the door rolling open; Maren reading the letter; the farewell.</item>
    /// </list>
    /// <see cref="WildwoodScenes"/> decides when each plays; the gallery plays them on their own.
    /// </summary>
    public abstract class WildScene : StoryScene
    {
        /// <summary>The next scene of the opening runs when this one ends (not in the gallery).</summary>
        public static bool Chain;
        readonly List<AI.EnemyAI> held = new List<AI.EnemyAI>();
        bool heroWasInvulnerable;

        // while a scene plays the forest holds still: the hunters and the animals stop where they are, the hero can't be hurt
        void Start()
        {
            var h = Hero.Current;
            if (h != null) { heroWasInvulnerable = h.Damageable.Invulnerable; h.Damageable.Invulnerable = true; }
            foreach (var e in new List<AI.EnemyAI>(AI.EnemyAI.All))   // (a disabled enemy leaves the list)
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

        // ---- on the hills (the rebuild, 2026-11-10): a scene that plays out on the forest's ground keeps its people on it.
        // Actors are placed by flat offsets from a known spot and walk in straight lines; on a slope that leaves them in the
        // air or in the hill, so every actor of such a scene is put on the terrain and held there while it plays.
        /// <summary>This scene's actors stand on the region's terrain (not a hall's floor, a deck or a flat region).</summary>
        protected virtual bool OnForestGround => false;
        readonly List<Transform> grounded = new List<Transform>();

        Transform Grounded(Transform t)
        {
            if (t == null || !OnForestGround || WildwoodGround.Shape == null) return t;
            t.position = WildwoodGround.Snap(t.position);
            grounded.Add(t);
            return t;
        }

        protected new Transform Actor(string prefabName, string name, Vector3 pos, Color tint, float scale = 1f)
        {
            var t = Grounded(base.Actor(prefabName, name, pos, tint, scale));
            if (t != null && DarkNow && prefabName.StartsWith("V5_")) Torch(t);   // by night everyone out here carries a light
            return t;
        }

        protected new Transform HeroActor(Vector3 pos)
        {
            var t = Grounded(base.HeroActor(pos));
            if (t != null && DarkNow)
            {
                // his own light if he carries one; if not, just enough to make him out
                var hl = Hero.Current != null ? Hero.Current.GetComponent<HeroLight>() : null;
                bool lit = hl != null && hl.LitRange > 0.1f;
                var l = new GameObject("Torch").AddComponent<Light>();
                l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0.35f, 1.6f, 0.2f);
                l.type = LightType.Point; l.shadows = LightShadows.None;
                l.range = lit ? 7f : 4f; l.intensity = lit ? 2f : 0.6f; l.color = lit ? new Color(1f, 0.62f, 0.3f) : new Color(0.6f, 0.65f, 0.8f);
            }
            return t;
        }

        /// <summary>A scene on the forest's ground, played at the game's own hour, in the dark of a Chapter VII night: it
        /// is as dark as the night round it, so its people bring their own light.</summary>
        protected bool DarkNow
        {
            get
            {
                if (!OnForestGround || !StarTiers.On || DayNightLighting.OverrideHour >= 0f) return false;
                var s = GameSession.Current;
                return s != null && s.Clock != null && Stealth.Daylight(s.Clock.Hour) < 0.6f;
            }
        }

        /// <summary>The forest's people, held still while a scene plays, are let go before it ends (the fen fire: they run
        /// from it the moment it catches, not when the scene is over).</summary>
        protected void ReleaseHeld()
        {
            foreach (var e in held)
            {
                if (e == null) continue;
                e.enabled = true;
                var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null && ag.enabled && ag.isOnNavMesh) ag.isStopped = false;
            }
            held.Clear();
        }

        void LateUpdate()
        {
            for (int i = 0; i < grounded.Count; i++)
            {
                var t = grounded[i];
                if (t == null) continue;
                Vector3 p = t.position; float y = WildwoodGround.Y(p);
                if (Mathf.Abs(p.y - y) > 0.004f) { p.y = y; t.position = p; }
            }
        }

        protected static Vector3 Up(float y) => Vector3.up * y;
        protected static Animator Anim(Transform t) => t != null ? t.GetComponentInChildren<Animator>() : null;
        protected static WildwoodRegion Region => WildwoodManager.Current != null ? WildwoodManager.Current.ActiveRegion : null;
        /// <summary>A point of the hero's region, by its local coordinates.</summary>
        protected static Vector3 R(float x, float z) => Region != null ? WildwoodGround.At(Region, x, z) : new Vector3(x, 0f, z);
        protected float NyxPitch => Pitch("npc_nyx");
        protected float VarekPitch => Pitch("npc_varek");
        protected float MarenPitch => Pitch(HamletStory.MarenNpc);

        /// <summary>The hero as an actor where he stands, facing the way he faces.</summary>
        protected Transform HeroHere()
        {
            var h = Hero.Current;
            var t = HeroActor(h != null ? h.transform.position : R(0f, 0f));
            if (h != null) t.rotation = h.transform.rotation;
            return t;
        }

        /// <summary>An animal actor (Resources/Creatures/&lt;model&gt;), tinted as the game tints it.</summary>
        protected Transform Beast(string model, Vector3 at, Color tint, float scale = 1f)
        {
            var root = new GameObject(model).transform;
            root.SetParent(actors, false); root.position = at; root.localScale = Vector3.one * scale;
            AI.CreatureVisual.Build(AI.CreatureKind.Jackal, root, tint, 1f, model);
            root.gameObject.AddComponent<BeastIdle>();   // it breathes, wags, sniffs and looks about: no statues
            return Grounded(root);
        }

        /// <summary>A flickering torch carried by an actor (the hunters at night).</summary>
        protected static void Torch(Transform who)
        {
            if (who == null || who.Find("Torch") != null) return;   // (one each)
            var l = new GameObject("Torch").AddComponent<Light>();
            l.transform.SetParent(who, false); l.transform.localPosition = new Vector3(0.35f, 1.9f, 0.2f);
            l.type = LightType.Point; l.range = 7f; l.intensity = 2.2f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
        }

        protected void Next(System.Action play) { if (Chain && !CutsceneGallery.Active) play(); else Chain = false; }

        /// <summary>Nyx's Shadowstep, as the game draws the hero's (<see cref="Skills.PitSpells.Shadowstep"/>): a puff of
        /// dark where she was, another where she is.</summary>
        protected static void ShadowStep(Transform who, Vector3 to)
        {
            Combat.CombatFx.Burst(who.position + Vector3.up * 0.8f, 1f, new Color(0.15f, 0.1f, 0.2f), 0.35f);
            Vector3 way = to - who.position; way.y = 0f;
            if (way.sqrMagnitude > 0.01f) who.rotation = Quaternion.LookRotation(way);   // she comes out of it facing the way she went
            who.position = WildwoodGround.Shape != null ? WildwoodGround.Snap(to) : to;
            Combat.CombatFx.Burst(who.position + Vector3.up * 0.8f, 1f, new Color(0.25f, 0.15f, 0.35f), 0.35f);
            AudioDirector.Play(SfxKind.Swing, 0.55f, 0.6f, who.position);   // a low rush of air
        }
    }

    // ===================================================================== the opening

    /// <summary>7.1 The council. A stone hall far from anywhere: a long black table, a candelabrum, moonlight through high
    /// windows, four rulers who are only shapes. "The Traveler" is in the Pit, they think; then the messengers: the Sword is
    /// still not found (backlog 57: Chapter VI's council already had his escape); the Shadow is out of the Pit, and {epithet}
    /// with her. No names: only the titles. (One of the four is Aurelian
    /// Vane, and nothing shows which.)</summary>
    public class CouncilScene : WildScene
    {
        public static void Play(bool chain = false) { Chain = chain; Launch<CouncilScene>("The Council"); }
        GameObject hall;
        /// <summary>The rulers are only shapes: no face to know them by.</summary>
        static readonly Color Shadow = new Color(0.13f, 0.12f, 0.14f);
        /// <summary>The colour of a ruler's shape once <see cref="Silhouette"/> has taken his face away.</summary>
        static readonly Color Unseen = new Color(0.02f, 0.019f, 0.024f);

        /// <summary>Design: "only silhouettes, never faces" (the user, 2026-11-09: the head's face showed in his close
        /// shot). Every part of the figure is drawn in one flat unlit near-black, so no light shapes the eyes or nose:
        /// only the outline shows against the candles and the windows.</summary>
        internal static void Silhouette(Transform who)
        {
            var mat = Core.RuntimeAssetOwner.Own(who.gameObject, new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            mat.color = Unseen;
            foreach (var r in who.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
            }
        }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            hall = WildwoodScenes.Set("Council Hall");
            if (hall == null) yield break;
            hall.SetActive(true);
            cs.DarkSet(true);
            yield return null;
            Vector3 c = hall.transform.position;
            // four at the table, in shadow; the one at its head says least
            var rulers = new Transform[4];
            Vector3[] at = { new Vector3(0f, 0f, 3.2f), new Vector3(-1.6f, 0f, 1.2f), new Vector3(1.6f, 0f, 1.2f), new Vector3(-1.6f, 0f, -1.2f) };
            for (int i = 0; i < 4; i++)
            {
                rulers[i] = Actor("V5_council", "Ruler", c + at[i], Shadow, i == 0 ? 1.06f : 1f);
                Silhouette(rulers[i]);
                Face(rulers[i], c + new Vector3(0f, 0f, 0.4f));
            }
            Transform head = rulers[0];
            float deep = 0.72f, cold = 0.86f, dry = 0.95f, sharp = 1.05f;

            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 5.5f, -9f), () => c + new Vector3(0f, 3.4f, -6f), () => c + Up(1f), () => c + Up(1.2f), 40f, 36f, 7f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            yield return cs.Say("A voice in the dark", "The tithe is in. The northern lords grumble, but they pay.", cold, 1.2f);
            yield return cs.Say("Another", "And the Traveler?", sharp, 0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(2.8f, 2.2f, -2.4f), () => c + new Vector3(2.4f, 2.0f, -2.0f), () => rulers[2].position + Up(1.4f), () => rulers[2].position + Up(1.4f), 34f, 32f, 5f, 0.003f));
            yield return cs.Say("A third", "In the Pit, where he belongs. Ten thousand steps down; he'll never see the sun again.", dry, 1.2f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.1f, 2.1f, -1.3f), () => c + new Vector3(0.9f, 2.0f, -0.9f), () => head.position + Up(1.4f), () => head.position + Up(1.4f), 34f, 32f, 4f, 0.003f));
            yield return cs.Say("At the head of the table", "Then that thread is tied. The plan holds.", deep, 1.4f);

            // the first messenger
            var m1 = Actor("V5_messenger", "Messenger", c + new Vector3(0f, 0f, -7f), Color.white);
            AudioDirector.Play(SfxKind.DoorOpen, 0.9f, 0.85f, m1.position);
            StartCoroutine(cs.Shot(() => c + new Vector3(-3.2f, 2.0f, -3.2f), () => c + new Vector3(-2.6f, 1.9f, -2.6f), () => m1.position + Up(1.3f), () => c + new Vector3(-0.5f, 1.3f, -3.5f), 42f, 40f, 3f, 0.004f));
            yield return Walk(m1, m1.position, c + new Vector3(-0.5f, 0f, -3.6f), 2.2f);
            Face(m1, head.position);
            yield return cs.Say("Messenger", "My lords — word from Vellmark. The Sword is still not found. Not a trace of him since Ruler's Day.", 1.0f, 1.0f);
            yield return Cutscene.Wait(0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 6f, -0.5f), () => c + new Vector3(0f, 6.4f, -0.2f), () => c, () => c, 50f, 50f, 4f, 0.002f));
            yield return cs.Say("The fourth", "Then look harder. A man can't walk out of the world.", sharp * 0.95f, 0.6f);
            yield return cs.Say("Another", "He'll surface. His kind always does.", sharp, 0.8f);

            // the second, running
            var m2 = Actor("V5_messenger", "Second Messenger", c + new Vector3(0.8f, 0f, -8f), Color.white);
            AudioDirector.Play(SfxKind.DoorOpen, 1f, 1.1f, m2.position);
            StartCoroutine(cs.Shot(() => c + new Vector3(3.2f, 2.0f, -1.4f), () => c + new Vector3(2.7f, 1.9f, -1.9f), () => m2.position + Up(1.3f), () => c + new Vector3(0.9f, 1.3f, -4.0f), 42f, 40f, 2.2f, 0.006f));
            yield return Walk(m2, m2.position, c + new Vector3(0.9f, 0f, -4.0f), 1.2f);
            Face(m2, head.position);
            yield return cs.Say("Second messenger", N("My lords! The Pit — the Shadow is out. The staff door broken in, the guards dead to a man. And {epithet} went out with her."), 1.08f, 0.8f);
            yield return cs.Say("A third", "Out of the Pit? Nobody comes out of the Pit.", dry, 0.6f);
            yield return cs.Say("The fourth", "How? Who let this happen? The Sword, the Shadow and the Traveler, all three loose at once.", sharp * 0.95f, 1.0f);
            StartCoroutine(cs.Shot(() => c + new Vector3(-1.0f, 2.0f, -1.2f), () => c + new Vector3(-0.8f, 1.95f, -0.7f), () => head.position + Up(1.4f), () => head.position + Up(1.45f), 30f, 26f, 5f, 0.002f));
            yield return cs.Say("At the head of the table", "...Then the plan changes. Find them. All three. Bring them back to me.", deep, 1.6f);
            yield return cs.Fade(Color.black, 1f, 1.5f);
        }

        protected override void Finish()
        {
            if (hall != null) hall.SetActive(false);
            if (cs != null) cs.DarkSet(false);
            Next(() => WantedScene.Play(true));
        }
    }

    /// <summary>7.2 Every road, every post: the wardens at the crossroads by the great road, travellers at the poster
    /// with his face on it.</summary>
    public class WantedScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static void Play(bool chain = false) { Chain = chain; Launch<WantedScene>("Wanted"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var post = WildwoodScenes.Find("FK_Poster");
            Vector3 p = post != null ? post.position : R(WildwoodMap.Crossroads.x + 18f, WildwoodMap.Crossroads.y + 8f);
            // the notice is on the board's front (the kit's +Z)
            Vector3 front = post != null ? post.forward : Vector3.forward;
            Vector3 side = post != null ? post.right : Vector3.right;
            var w1 = Actor("V5_ww_guard", "Road Warden", p + front * 3.2f - side * 2.6f, Color.white);
            var w2 = Actor("V5_ww_guard", "Road Warden", p + front * 8f + side * 6f, Color.white);
            var t1 = Actor("V5_ww_traveller", "Traveller", p + front * 1.4f - side * 0.6f, Color.white);
            var t2 = Actor("V5_ww_volunteer", "Villager", p + front * 1.6f + side * 0.8f, Color.white);
            Face(t1, p); Face(t2, p); Face(w1, p + front * 1.5f);
            StartCoroutine(Walk(w2, w2.position, w2.position - side * 10f, 8f));
            StartCoroutine(cs.Shot(() => p + Up(1.45f) + front * 1.1f, () => p + Up(1.45f) + front * 1.3f, () => p + Up(1.4f), () => p + Up(1.4f), 52f, 56f, 4f, 0.002f));   // between the board and its readers
            yield return cs.Fade(Color.black, 0f, 1.5f);
            yield return cs.Title("Wanted", "Every road. Every post.", 1.2f);
            // from beside the board: the readers' faces, the notice, the warden behind them
            StartCoroutine(cs.Shot(() => p + front * 4.2f + side * 4.6f + Up(2.2f), () => p + front * 3.8f + side * 4.0f + Up(2.0f), () => p + front * 0.8f + Up(1.2f), () => p + front * 1.0f + Up(1.2f), 42f, 40f, 6f, 0.003f));
            yield return cs.Say("Traveller", N("{Epithet}? Five hundred crowns, for one {man}..."), 1.05f, 0.6f);
            yield return cs.Say("Villager", N("They say {he} walked the Governor's killer out of his chains with {his} own hands."), 0.95f, 0.6f);
            yield return cs.Say("Road Warden", N("Move along. And keep your eyes open: {he}'s out here somewhere, and the Shadow with {him}."), 0.85f, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish() => Next(() => FlightScene.Play(true));
    }

    /// <summary>7.3 Across the river: by night, the hero and Nyx come out of Vellmark's outskirts at a run, wade the river
    /// and go in under the trees; hunters' torches far off; then dark, and hidden. A searcher comes along their own bank,
    /// alone: Nyx shows what Shadowstep is for out here (the user, 2026-11-13: "at the start Nyx shows how Shadowstep
    /// works and that it will be useful here"): out of the dark behind him, one blow, no shout. If he never learned it
    /// in the Pit, he learns it now.</summary>
    public class FlightScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static void Play(bool chain = false) { Chain = chain; Launch<FlightScene>("Across the River"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 23.5f;
            yield return null;
            // the stream runs along the region's south edge (WildwoodMap.Stream: local z about −329, 7 m wide)
            Vector3 a = R(-34f, -336f), b = R(-32f, -322f), c = R(-25f, -307f);
            var hero = HeroActor(a);
            var nyx = Actor("V5_nyx", "Nyx", a + new Vector3(1.4f, 0f, -0.3f), Color.white);
            var far1 = Actor("V5_ww_guard", "Torch", R(44f, -322f), Color.white); Torch(far1);
            var far2 = Actor("V5_ww_volunteer", "Torch", R(51f, -324f), Color.white); Torch(far2);
            StartCoroutine(Walk(far1, far1.position, far1.position + new Vector3(-20f, 0f, 0f), 14f));
            StartCoroutine(Walk(far2, far2.position, far2.position + new Vector3(-22f, 0f, 0f), 14f));
            // the river from along its bank: wading through, splashing
            StartCoroutine(cs.Shot(() => R(-18f, -328f) + Up(2.0f), () => R(-21f, -327f) + Up(1.9f), () => hero.position + Up(1f), () => hero.position + Up(1f), 46f, 42f, 4.5f, 0.006f));
            StartCoroutine(Walk(nyx, nyx.position, b + new Vector3(1.4f, 0f, 0f), 3.2f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            AudioDirector.Play(SfxKind.Splash, 0.9f, 0.9f, a);
            yield return Walk(hero, a, b, 3.6f);
            AudioDirector.Play(SfxKind.Splash, 0.7f, 1.1f, b);
            yield return cs.Say("Nyx", "Don't stop. Torches on the bank behind us.", NyxPitch, 0.2f);
            // in under the trees
            StartCoroutine(cs.Shot(() => c + new Vector3(4f, 3.5f, 6f), () => c + new Vector3(3f, 3f, 5f), () => b + Up(1f), () => c + Up(1f), 46f, 42f, 3.5f, 0.004f));
            StartCoroutine(Walk(nyx, nyx.position, c + new Vector3(1.2f, 0f, 0.6f), 2.6f));
            yield return Walk(hero, b, c, 3f);
            // crouched in the dark, hidden, while the torches pass
            Player.AnimCue.Fire(hero, "SitFloor", "Sit");   // (Nyx stays on her feet, close against a trunk)
            Face(nyx, far1.position);
            // from behind them, low among the trunks: the torches passing on the far bank
            Vector3 toward = far1.position - c; toward.y = 0f; toward.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, toward);
            StartCoroutine(cs.Shot(() => c - toward * 3.2f + across * 0.9f + Up(1.5f), () => c - toward * 2.8f + across * 0.8f + Up(1.4f), () => far1.position + Up(1.4f), () => far1.position + Up(1.4f), 40f, 36f, 4.5f, 0.002f));
            yield return Cutscene.Wait(2.0f);
            yield return cs.Say(heroName, "...They didn't see us.", HeroPitch, 0.4f);
            // one of them on this bank, alone, his torch coming along the trees
            Vector3 m0 = R(-2f, -299f), m1 = R(-14f, -303.5f);
            var man = Actor("V5_ww_volunteer", "Searcher", m0, Color.white); Torch(man);
            Face(nyx, m1);
            StartCoroutine(Walk(man, m0, m1, 5.5f));
            StartCoroutine(cs.Shot(() => c + new Vector3(-2.4f, 1.7f, -2.2f), () => c + new Vector3(-2.0f, 1.6f, -1.8f), () => man.position + Up(1.3f), () => man.position + Up(1.3f), 40f, 36f, 5.5f, 0.002f));
            yield return cs.Say("Nyx", "One did. This side of the water, and alone. Stay down, and watch: you'll want this out here.", NyxPitch, 0.6f);
            yield return Cutscene.Wait(1.6f);
            // from in front of him: the dark at his back, and then her in it
            Vector3 along = (m1 - m0); along.y = 0f; along.Normalize();
            Vector3 beside = Vector3.Cross(Vector3.up, along);
            StartCoroutine(cs.Shot(() => m1 + along * 4.2f + beside * 1.6f + Up(1.5f), () => m1 + along * 3.8f + beside * 1.4f + Up(1.5f), () => m1 + Up(1.3f), () => m1 + Up(1.2f), 36f, 34f, 4f, 0.002f));
            yield return Cutscene.Wait(1.5f);
            ShadowStep(nyx, m1 - along * 1.1f);
            Face(nyx, man.position);
            var nanim = Anim(nyx); if (nanim != null) nanim.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.Swing, 0.8f, 1.1f, man.position);
            yield return Cutscene.Wait(0.28f);
            AudioDirector.Play(SfxKind.HitPhysical, 0.9f, 0.8f, man.position);
            Player.AnimCue.Fire(man, Player.CutsceneMoves.DeathKnees, "Die");   // to his knees and over, without a sound
            var torch = man.Find("Torch"); if (torch != null) Destroy(torch.gameObject, 0.7f);   // the torch goes out in the wet grass
            yield return Cutscene.Wait(0.9f);
            AudioDirector.Play(SfxKind.Thud, 0.5f, 0.9f, man.position);
            yield return Cutscene.Wait(0.8f);
            bool knows = Hero.Current != null && Pit.PitHero.Knows(Hero.Current, Pit.PitStory.Shadowstep);
            // from past the man on the ground, back at her: her face, him at her feet
            StartCoroutine(cs.Shot(() => m1 + along * 3.6f + beside * 1.7f + Up(1.25f), () => m1 + along * 3.1f + beside * 1.4f + Up(1.3f), () => nyx.position + Up(1.2f), () => nyx.position + Up(1.25f), 38f, 35f, 8f, 0.002f));
            yield return cs.Say("Nyx", "Shadowstep. Out of the dark, in behind him, one blow. He never drew the breath to shout.", NyxPitch, 0.6f);
            if (knows)
            {
                yield return cs.Say("Nyx", "The step I taught you in the Pit. All it asks for is the dark, and this forest has long nights.", NyxPitch, 0.6f);
                yield return cs.Say("Nyx", "A man alone, from behind: take him, and nobody comes looking.", NyxPitch, 0.8f);
            }
            else
            {
                yield return cs.Say("Nyx", "You should have had it from me in the Pit. Have it now: don't look at the ground between. Look at the dark behind him, and be there.", NyxPitch, 0.6f);
                yield return cs.Say("Nyx", "All it asks for is night, and this forest has long ones. A man alone, from behind: take him, and nobody comes looking.", NyxPitch, 0.8f);
            }
            yield return cs.Say(heroName, "And when there are two of them?", HeroPitch, 0.4f);
            yield return cs.Say("Nyx", "Then you wait until there is one. North. We walk until the trees close over us.", NyxPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            // he never had it from her in the Pit: he has it from her here (not from a replay in the gallery)
            if (!CutsceneGallery.Testing && Hero.Current != null && !Pit.PitHero.Knows(Hero.Current, Pit.PitStory.Shadowstep)
                && Pit.PitHero.Learn(Hero.Current, Pit.PitStory.Shadowstep))
                WildwoodStory.Mark(Pit.PitStory.Taught);
            Next(() => NyxFarewellScene.Play(true));
        }
    }

    /// <summary>7.4 Nyx's map. At first light, deep in the forest, she gives him the map and the sealed letter, tells him where
    /// to go and leaves on her own business: alone, because she has no time and he would be too slow for her (the user,
    /// 2026-11-13), and by the last of the dark under the trees, step after step. The chapter's title. (The items:
    /// <see cref="WildwoodManager"/>.)</summary>
    public class NyxFarewellScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static void Play(bool chain = false) { Chain = chain; Launch<NyxFarewellScene>("Nyx's Map"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 6.4f;   // they walked all night: first light under the trees
            yield return null;
            var hero = HeroHere();
            Vector3 at = hero.position, fwd = hero.forward, right = hero.right;
            var nyx = Actor("V5_nyx", "Nyx", at + fwd * 1.8f, Color.white);
            Face(nyx, at); Face(hero, nyx.position);
            StartCoroutine(cs.Shot(() => at + right * 3.4f + Up(1.8f) - fwd * 0.4f, () => at + right * 3.0f + Up(1.7f), () => nyx.position + Up(1.3f), () => (nyx.position + at) * 0.5f + Up(1.3f), 40f, 38f, 6f, 0.003f));
            yield return cs.Fade(Color.black, 0f, 1.5f);
            yield return cs.Say("Nyx", "This is as far as I go with you.", NyxPitch, 0.5f);
            var nanim = Anim(nyx); if (nanim != null) nanim.SetTrigger("Interact");
            AudioDirector.Play(SfxKind.Pickup, 0.6f, 0.9f, at);
            yield return cs.Say("Nyx", "Here. A map, and a letter. These are my people. Go there; I have business of my own.", NyxPitch, 0.6f);
            StartCoroutine(cs.Shot(() => at - fwd * 2.6f + right * 2.0f + Up(1.9f), () => at - fwd * 2.2f + right * 1.8f + Up(1.85f), () => nyx.position + Up(1.4f), () => nyx.position + Up(1.4f), 36f, 33f, 6f, 0.002f));
            yield return cs.Say("Nyx", "They'll give you shelter, clothes, whatever you need to go on. And there's someone there who'll tell you how to travel safely.", NyxPitch, 0.6f);
            yield return cs.Say("Nyx", "Give the letter to their chief, nobody else. And tell him this, word for word: the cage is empty. He holds the key. Three will knock at the high door.", NyxPitch, 1.0f);
            yield return cs.Say(heroName, "What does it mean?", HeroPitch, 0.4f);
            yield return cs.Say("Nyx", "It means you were useful. Travel by night. Keep off the roads.", NyxPitch, 0.6f);
            yield return cs.Say(heroName, "Come with me. Two are harder to take than one.", HeroPitch, 0.4f);
            yield return cs.Say("Nyx", "Not at my pace. I've no time to lose, and you'd slow me down. Don't die, Traveler — I'd hate to have dragged you out of that hole for nothing.", NyxPitch, 0.8f);
            // gone the way she taught him: from one tree's dark to the next, faster than a man runs
            Vector3 n0 = nyx.position;
            StartCoroutine(cs.Shot(() => at + Up(2.4f) - fwd * 2f, () => at + Up(3f) - fwd * 3f, () => n0 + fwd * 3f + Up(1.2f), () => n0 + fwd * 16f + Up(1f), 44f, 48f, 4f, 0.003f));
            Face(nyx, n0 + fwd * 8f);
            yield return Cutscene.Wait(0.6f);
            Vector3[] steps = { n0 + fwd * 7f + right * 2.5f, n0 + fwd * 15f - right * 1.5f, n0 + fwd * 25f + right * 3f };
            foreach (var step in steps) { ShadowStep(nyx, step); yield return Cutscene.Wait(0.55f); }
            Combat.CombatFx.Burst(nyx.position + Up(0.8f), 1f, new Color(0.15f, 0.1f, 0.2f), 0.35f);
            nyx.gameObject.SetActive(false);
            yield return Cutscene.Wait(1.2f);
            yield return cs.Title("Chapter VII", "The Wildwood", 2.4f);
        }

        protected override void Finish()
        {
            Chain = false;
            DayNightLighting.OverrideHour = -1f;
            if (!CutsceneGallery.Testing) WildwoodStory.Mark(WildwoodScenes.OpeningSeen);
        }
    }

    // ===================================================================== on the way

    /// <summary>7.4b The bridge's post (the user, 2026-11-10: "near it, a scene: he sees the guard post, and the warden at
    /// the bridge's end; he thinks he has to get past that bridge somehow; then the quest"). It plays the first time he
    /// comes near the post with nobody after him. The wardens it shows are the real ones, held where they stand like
    /// everyone else while a scene plays. When it ends the task is his (<see cref="WildTasks.QPost"/>): take a warden's
    /// gear, and cross as one of them.</summary>
    public class BridgePostScene : WildScene
    {
        protected override bool OnForestGround => true;
        public const string SceneName = "The Bridge Post";
        public static void Play() { Chain = false; Launch<BridgePostScene>("The Bridge Post"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector2 post = WildwoodMap.BridgePost, bridge = WildwoodMap.Bridge;
            Vector3 postAt = R(post.x + 1f, post.y + 3f);            // between the two who stand there
            Vector3 lipS = R(39.3f, bridge.y - 7f), lipN = R(40.9f, bridge.y + 7.2f);   // the bridge's two ends (the Cleft lies between)
            Vector3 gate = lipN - Vector3.forward * 1f;
            Vector3 dir = postAt - hero.position; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Face(hero, postAt);
            // over his shoulder: the post up the road
            StartCoroutine(cs.Shot(() => hero.position - dir * 3.4f + side * 1.3f + Up(2.3f), () => hero.position - dir * 2.6f + side * 1.1f + Up(2.1f), () => postAt + Up(1.4f), () => postAt + Up(1.4f), 44f, 38f, 5f, 0.003f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say(heroName, "One bridge over the Cleft. And the watch sitting on it.", HeroPitch, 0.6f);
            // the post itself: its hut, the two wardens who stand there day and night
            StartCoroutine(cs.Shot(() => postAt + new Vector3(-2.5f, 3.4f, -12f), () => postAt + new Vector3(-2f, 3.0f, -10f), () => postAt + Up(1.3f), () => postAt + Up(1.3f), 40f, 36f, 6f, 0.003f));
            yield return Cutscene.Wait(2.6f);
            // along the bridge to its far end: the bar, and the man behind it
            StartCoroutine(cs.Shot(() => lipS + new Vector3(0.9f, 1.9f, 1f), () => lipS + new Vector3(0.6f, 1.75f, 5f), () => gate + Up(1.15f), () => gate + Up(1.15f), 34f, 26f, 6.5f, 0.002f));
            yield return Cutscene.Wait(1.4f);
            yield return cs.Say(heroName, "A bar across the far end, and a man behind it who looks at every face.", HeroPitch, 0.6f);
            yield return cs.Say(heroName, "He lifts it for his own without a second glance. Anyone in their cap and tabard.", HeroPitch, 0.7f);
            // back to him, deciding
            StartCoroutine(cs.Shot(() => hero.position + dir * 2.6f + side * 1.2f + Up(1.6f), () => hero.position + dir * 2.2f + side * 1.0f + Up(1.55f), () => hero.position + Up(1.3f), () => hero.position + Up(1.3f), 36f, 33f, 5f, 0.002f));
            yield return cs.Say(heroName, "So I need a warden's gear. One of them, alone, where the others can't see.", HeroPitch, 0.9f);
        }

        protected override void Finish()
        {
            if (CutsceneGallery.Testing) return;
            WildwoodStory.Mark(WildTasks.PostSeen);
            WildTasks.Reach(WildTasks.QPost, null);
        }
    }

    /// <summary>7.5 A new region (the pines, the fen, the old wood): a look at it, then Varek Thorne, some hours behind,
    /// reading what the hero left there.</summary>
    public class RegionScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static int ForRegion;
        public static void Play(int region) { ForRegion = region; Chain = false; Launch<RegionScene>(WildwoodStory.RegionName(region)); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var region = Region;
            if (region == null || region.start == null) yield break;
            Vector3 s = region.start.position;
            StartCoroutine(cs.Orbit(() => s + Vector3.forward * 30f, 200f, 160f, 34f, 28f, 16f, 12f, Up(0f), 50f, 46f, 6f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            yield return cs.Title(WildwoodStory.RegionName(ForRegion), ForRegion == WildwoodStory.Pines ? "Woodcutters and adventurers" : ForRegion == WildwoodStory.Marsh ? "Water, reeds and fog" : "Where nobody goes", 1.4f);
            // Varek, behind him: at the edge of the region, reading the ground
            var varek = Actor("V5_varek", "Varek Thorne", s + new Vector3(2f, 0f, -3f), Color.white);
            var dog = Beast("Hound", s + new Vector3(0.6f, 0f, -2.4f), new Color(0.52f, 0.53f, 0.55f), 1.15f);   // at his left, nose down
            Face(varek, s + Vector3.forward * 10f); Face(dog, s + new Vector3(-1f, 0f, 2f));
            Player.AnimCue.Fire(varek, "SitFloor", "Sit");
            StartCoroutine(cs.Shot(() => varek.position + new Vector3(2.6f, 1.7f, 4.2f), () => varek.position + new Vector3(2.2f, 1.6f, 3.6f), () => varek.position + Up(1.0f), () => varek.position + Up(1.1f), 38f, 35f, 7f, 0.003f));
            string[] lines = ForRegion == WildwoodStory.Pines
                ? new[] { N("A {man}'s weight, going north. {He} stopped here to listen... and here {he} ran."), N("{He}'s learning, Ash. Good. I like it when they learn.") }
                : ForRegion == WildwoodStory.Marsh
                ? new[] { N("Into the water. Clever. The dog loses {him} in water."), "But you can't walk a fen without bending the reeds. North-east, still." }
                : new[] { "The old wood. Nobody walks into the old wood unless they're going somewhere.", N("Where are you going, {epithet}? ...We'll see.") };
            yield return cs.Say("Varek Thorne", lines[0], VarekPitch, 0.6f);
            AudioDirector.Play(SfxKind.VoiceU, 0.4f, 0.6f, dog.position);   // the dog whines
            yield return cs.Say("Varek Thorne", lines[1], VarekPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish() { }
    }

    /// <summary>7.5b The fen fire (the user's idea, 2026-10-29): by night a hunting party argues at their fire on the way
    /// through the fen; one waves his torch, stumbles, and it falls in the dry reeds. They can't stamp it out; they run,
    /// and the fen goes up (<see cref="FenFire"/>). The hero watches from the dark.</summary>
    public class FenFireScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static void Play() { Chain = false; Launch<FenFireScene>("The Fen Fire"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var fire = FenFire.Current;
            var hero = HeroHere();
            Vector3 c = fire != null ? fire.CampWorld : hero.position + hero.forward * 20f;
            Vector3 toCamp = c - hero.position; toCamp.y = 0f;
            if (toCamp.sqrMagnitude < 1f) toCamp = Vector3.forward;
            toCamp.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toCamp);
            Face(hero, c);
            var guard = Actor("V5_ww_guard", "Road Warden", c - toCamp * 1.6f + side * 1.2f, Color.white);
            var tracker = Actor("V5_ww_tracker", "Tracker", c + toCamp * 1.4f + side * 1.0f, Color.white);
            var volunteer = Actor("V5_ww_volunteer", "Village Volunteer", c - side * 1.7f, Color.white);
            foreach (var a in new[] { tracker, volunteer }) { Face(a, c); Torch(a); }
            Face(guard, c);
            Player.HeldGear.Dress(guard.gameObject, null, "item_torch");   // the warden's torch, in his left hand: the one that falls
            Torch(guard);
            Vector3 drop = fire != null ? fire.IgnitePoint : c + toCamp * 3.5f;
            Face(guard, tracker.position); Face(tracker, guard.position);
            // from behind him, low in the reeds, the party's torches out ahead
            StartCoroutine(cs.Shot(() => hero.position - toCamp * 2.4f + side * 1.2f + Up(1.4f), () => hero.position - toCamp * 1.8f + side * 1.0f + Up(1.3f), () => c + Up(1.2f), () => c + Up(1.2f), 38f, 34f, 6f, 0.003f));
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say("Road Warden", N("I'm telling you, {he} went east. Across the water."), 0.85f, 0.4f);
            StartCoroutine(cs.Shot(() => c + side * 6f + toCamp * -3f + Up(2f), () => c + side * 5f + toCamp * -2.5f + Up(1.8f), () => c + Up(1.3f), () => c + Up(1.3f), 40f, 38f, 8f, 0.002f));
            yield return cs.Say("Tracker", N("East is bog up to your neck. The dog had {him} going north."), 1.0f, 0.4f);
            yield return cs.Say("Village Volunteer", "Can we argue somewhere drier? My boots are full of the fen.", 1.1f, 0.4f);
            var ganim = Anim(guard); if (ganim != null) ganim.SetTrigger("Attack");   // he waves the torch at the north
            yield return cs.Say("Road Warden", "You want north? Then go north, and take your mangy—", 0.85f, 0.1f);
            // he stumbles; the torch flies out of his hand in an arc and lands in the dry reeds, still burning
            Vector3 mid = (guard.position + drop) * 0.5f;
            Vector3 across = Vector3.Cross(Vector3.up, drop - guard.position).normalized;
            // from the reeds north of where it lands, looking back at the party: nobody between, the arc and the landing in frame
            Vector3 north = (drop - c); north.y = 0f; north = north.sqrMagnitude > 0.01f ? north.normalized : toCamp;
            Vector3 northSide = Vector3.Cross(Vector3.up, north);
            StartCoroutine(cs.Shot(() => drop + north * 4.2f + northSide * 1.6f + Up(2.0f), () => drop + north * 3.6f + northSide * 1.4f + Up(1.8f), () => mid + Up(1.0f), () => drop + Up(0.4f), 46f, 40f, 5.5f, 0.004f));
            AudioDirector.Play(SfxKind.Thud, 0.6f, 1.1f, guard.position);
            Transform held = null;
            foreach (var t in guard.GetComponentsInChildren<Transform>(true)) if (t.name == "Grip L") held = t;
            var light = guard.Find("Torch"); if (light != null) light.gameObject.SetActive(false);
            if (held != null)
            {
                var aligner = held.GetComponent<Player.GripAligner>(); if (aligner != null) Destroy(aligner);
                held.SetParent(actors, true);
                var fly = new GameObject("Falling Torch Light").AddComponent<Light>();
                fly.transform.SetParent(held, false); fly.transform.localPosition = Vector3.up * 0.5f;
                fly.type = LightType.Point; fly.range = 6f; fly.intensity = 2f; fly.color = new Color(1f, 0.6f, 0.28f); fly.shadows = LightShadows.None;
                Vector3 from = held.position;
                Quaternion r0 = held.rotation;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f)
                {
                    held.position = Vector3.Lerp(from, drop + Up(0.08f), t) + Up(Mathf.Sin(t * Mathf.PI) * 1.4f);
                    held.rotation = r0 * Quaternion.Euler(t * 340f, t * 40f, 0f);
                    yield return null;
                }
                held.position = drop + Up(0.08f);
                held.rotation = Quaternion.LookRotation(Vector3.up, toCamp) * Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 78f);   // lying in the reeds
            }
            AudioDirector.Play(SfxKind.Gather, 0.8f, 1.4f, drop);
            for (int k = 0; k < 5; k++) { VFX.SpellVfx.Burst(drop + Up(0.2f), 0.3f + k * 0.05f, new Color(1f, 0.55f, 0.18f)); yield return Cutscene.Wait(0.18f); }   // the dry reeds flare round the torch
            // the reeds catch round it
            if (fire != null) fire.Ignite(); else VFX.SpellVfx.Burst(drop, 0.6f, new Color(1f, 0.5f, 0.2f));
            AudioDirector.Play(SfxKind.Gather, 0.9f, 1.6f, drop);
            // everyone runs the moment it catches (the user, 2026-11-14: "when it drops and flares up the NPCs just stand
            // there with the fire on them: they should run at once"): the forest's own people are let go, and the three
            // at the fire are off, shouting as they go, every way but the fire's
            ReleaseHeld();
            yield return Cutscene.Wait(0.5f);
            StartCoroutine(Walk(guard, guard.position, guard.position - toCamp * 30f + side * 12f, 5.5f));
            StartCoroutine(Walk(tracker, tracker.position, tracker.position + side * 14f - toCamp * 30f, 5.6f));
            StartCoroutine(Walk(volunteer, volunteer.position, volunteer.position - side * 16f - toCamp * 30f, 5.2f));
            yield return cs.Say("Tracker", "The reeds are alight — RUN!", 1.05f, 0.1f);
            cs.Shake(0.2f);
            yield return cs.Say("Village Volunteer", "It's dry as tinder! Leave it — RUN!", 1.2f, 0.1f);
            // and the fen goes up
            StartCoroutine(cs.Shot(() => c - toCamp * 12f + side * 6f + Up(9f), () => c - toCamp * 14f + side * 8f + Up(12f), () => c + toCamp * 6f, () => c + toCamp * 14f, 48f, 54f, 7f, 0.004f));
            yield return Cutscene.Wait(5f);
            yield return cs.Say(heroName, "...The whole fen's going up.", HeroPitch, 1.0f);
        }

        protected override void Finish() { }
    }

    /// <summary>7.6 Varek Thorne steps out of the trees before the door in the hill, his dog at his heel. Then the fight
    /// (<see cref="VarekFight"/>).</summary>
    public class VarekArrivalScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static System.Action Then;
        public static void Play(System.Action then) { Then = then; Chain = false; Launch<VarekArrivalScene>("Varek Thorne"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            var f = VarekFight.Current;
            Vector3 from = f != null ? f.transform.TransformPoint(f.entry + new Vector3(4f, 0f, 6f)) : hero.position + hero.forward * 14f;
            Vector3 to = f != null ? f.transform.TransformPoint(f.entry) : hero.position + hero.forward * 9f;
            var varek = Actor("V5_varek", "Varek Thorne", from, Color.white);
            var dog = Beast("Hound", from + new Vector3(1.4f, 0f, 0f), new Color(0.52f, 0.53f, 0.55f), 1.15f);
            Face(hero, to);
            StartCoroutine(Walk(dog, dog.position, to + new Vector3(1.4f, 0f, 0f), 3f));
            StartCoroutine(cs.Shot(() => hero.position - hero.forward * 3f + hero.right * 1.2f + Up(2f), () => hero.position - hero.forward * 2.4f + hero.right * 1f + Up(1.8f), () => varek.position + Up(1.3f), () => to + Up(1.4f), 44f, 38f, 3.4f, 0.003f));
            yield return Walk(varek, from, to, 3.2f);
            Face(varek, hero.position);
            AudioDirector.Play(SfxKind.Bell, 0.0f, 1f, to);
            StartCoroutine(cs.Shot(() => to + (hero.position - to).normalized * 3.8f + Up(1.8f) + Vector3.Cross(Vector3.up, hero.position - to).normalized * 1.2f,
                                   () => to + (hero.position - to).normalized * 3.3f + Up(1.75f) + Vector3.Cross(Vector3.up, hero.position - to).normalized * 1.0f,
                                   () => varek.position + Up(1.4f), () => varek.position + Up(1.4f), 34f, 32f, 6f, 0.002f));
            yield return cs.Say("Varek Thorne", N("There you are. Four regions of forest I've walked behind you, {epithet}. You're good. Not good enough."), VarekPitch, 0.6f);
            yield return cs.Say(heroName, "Who are you?", HeroPitch, 0.3f);
            yield return cs.Say("Varek Thorne", "Varek Thorne. Guild hunter. Your face is worth a thousand crowns, and I've never once come home without what I went for. Let's finish it here.", VarekPitch, 0.8f);
        }

        protected override void Finish() { var t = Then; Then = null; t?.Invoke(); }
    }

    /// <summary>7.7 The door in the hill: the boulder rolls aside (the door moves it; the scene watches), and the dark way in.</summary>
    public class DoorOpenScene : WildScene
    {
        protected override bool OnForestGround => true;
        public static void Play() { Chain = false; Launch<DoorOpenScene>("The Door in the Hill"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var door = Object.FindFirstObjectByType<HiddenDoor>();
            if (door == null || door.boulder == null) yield break;
            Vector3 b = door.boulder.position, front = door.transform.forward;
            StartCoroutine(cs.Shot(() => b + front * 13f + Up(4.6f) + door.transform.right * -4f, () => b + front * 11.5f + Up(4.0f) + door.transform.right * -3f, () => b + Up(1.2f), () => b + Up(1.2f) + door.transform.right * 1.6f, 44f, 40f, 4.5f, 0.004f));
            yield return Cutscene.Wait(1.2f);
            cs.Shake(0.3f);
            yield return Cutscene.Wait(2.6f);
            yield return cs.Say(heroName, "...A way into the hill. And smoke, somewhere down there.", HeroPitch, 0.8f);
        }

        protected override void Finish() { }
    }

    // ===================================================================== the hamlet

    /// <summary>7.8 The letter. By the fire Maren Grau breaks Nyx's black seal, reads it twice, hears the words, and holds
    /// it to the flame until it burns. Then the chests are his (<see cref="UI.HamletGearWindow"/>).</summary>
    public class MarenLetterScene : WildScene
    {
        public static void Play() { Chain = false; Launch<MarenLetterScene>("The Letter"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            var maren = WildwoodScenes.Person(HamletStory.MarenNpc);
            Vector3 m = maren != null ? maren.position : hero.position + hero.forward * 2f;
            var stand = Actor("V5_maren", "Maren Grau", m, Color.white);
            if (maren != null) { stand.rotation = maren.rotation; maren.gameObject.SetActive(false); hidden = maren.gameObject; }
            Face(stand, hero.position);
            StartCoroutine(cs.Shot(() => m + (hero.position - m).normalized * 3.6f + Vector3.Cross(Vector3.up, hero.position - m).normalized * 1.4f + Up(1.8f),
                                   () => m + (hero.position - m).normalized * 3.1f + Vector3.Cross(Vector3.up, hero.position - m).normalized * 1.2f + Up(1.75f),
                                   () => stand.position + Up(1.35f), () => stand.position + Up(1.35f), 34f, 31f, 8f, 0.002f));
            var anim = Anim(stand); if (anim != null) anim.SetTrigger("Interact");
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say("Maren Grau", "...So. It's begun, then.", MarenPitch, 0.8f);
            // into the flame
            Vector3 flame = stand.position + stand.forward * 0.55f + stand.right * 0.45f + Up(0.85f);   // the letter in his hand, over the candle
            AudioDirector.Play(SfxKind.Fire, 0.6f, 1.2f, flame);
            for (int i = 0; i < 6; i++) { VFX.SpellVfx.Burst(flame, 0.12f, new Color(1f, 0.55f, 0.2f)); yield return Cutscene.Wait(0.18f); }
            yield return cs.Say("Maren Grau", "Whatever she's told you — and whatever she hasn't — you're one of us under this hill.", MarenPitch, 0.6f);
            yield return cs.Say("Maren Grau", "The chests by the far wall are open to you. Two books, one weapon, a set of clothes. Food and water's on me.", MarenPitch, 0.8f);
        }

        GameObject hidden;
        protected override void Finish()
        {
            if (hidden != null) hidden.SetActive(true);
            if (!CutsceneGallery.Active) UI.HamletGearWindow.Show();
        }
    }

    /// <summary>7.9 The farewell: Maren gives him the map over the mountains; he goes out by the back way, up into the cold.
    /// Then the chapter's end (<see cref="HamletStory"/>).</summary>
    public class HamletFarewellScene : WildScene
    {
        public static System.Action Then;
        public static void Play(System.Action then) { Then = then; Chain = false; Launch<HamletFarewellScene>("Over the Greyspine"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            var maren = WildwoodScenes.Person(HamletStory.MarenNpc);
            Vector3 m = maren != null ? maren.position : hero.position + hero.forward * 2f;
            var stand = Actor("V5_maren", "Maren Grau", m, Color.white);
            if (maren != null) { stand.rotation = maren.rotation; maren.gameObject.SetActive(false); hidden = maren.gameObject; }
            Face(stand, hero.position); Face(hero, stand.position);
            StartCoroutine(cs.Shot(() => (m + hero.position) * 0.5f + Vector3.Cross(Vector3.up, hero.position - m).normalized * 5.6f + Up(2.0f),
                                   () => (m + hero.position) * 0.5f + Vector3.Cross(Vector3.up, hero.position - m).normalized * 5.0f + Up(1.9f),
                                   () => (m + hero.position) * 0.5f + Up(1.3f), () => (m + hero.position) * 0.5f + Up(1.4f), 40f, 36f, 5f, 0.003f));
            var anim = Anim(stand); if (anim != null) anim.SetTrigger("Interact");
            AudioDirector.Play(SfxKind.Pickup, 0.6f, 0.85f, m);
            yield return cs.Say("Maren Grau", "The back way's past the stores: it comes out high on the hill, above the trees. From there it's mountains all the way.", MarenPitch, 0.6f);
            yield return cs.Say("Maren Grau", "Ashvale, Traveler. Go home, if home will have you. And if it won't... you know where the door is.", MarenPitch, 1.0f);
            // up and out by the back way, into the cold
            Vector3 back = m + (m - hero.position).normalized * 14f;
            StartCoroutine(cs.Shot(() => m + Up(3.5f) - (back - m).normalized * 4f, () => m + Up(4.5f) - (back - m).normalized * 6f, () => hero.position + Up(1f), () => back + Up(1f), 46f, 52f, 5f, 0.003f));
            yield return Walk(hero, hero.position, back, 4.5f);
            yield return cs.Fade(Color.black, 1f, 1.5f);
        }

        GameObject hidden;
        protected override void Finish()
        {
            if (hidden != null) hidden.SetActive(true);
            var t = Then; Then = null; t?.Invoke();
        }
    }

    // ===================================================================== when they play

    /// <summary>Where Chapter VII's scenes come in: the opening the first time the forest loads, a region's scene on
    /// arriving in it, and the story's own moments (Varek, the door, the letter, the farewell).</summary>
    public static class WildwoodScenes
    {
        /// <summary>The opening was seen in this game (a flag: it never plays twice).</summary>
        public const string OpeningSeen = "ch7_opening_seen";

        public static void Opening()
        {
            if (CutsceneGallery.Testing || WildwoodStory.Has(OpeningSeen)) return;
            CouncilScene.Play(true);
        }

        /// <summary>A staged set the builder left switched off (the council's hall).</summary>
        public static GameObject Set(string name)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name && t.parent != null && t.parent.name == "Cutscene Sets") return t.gameObject;
            return null;
        }

        /// <summary>A kit piece of the hero's region by name (the poster at the crossroads).</summary>
        public static Transform Find(string name)
        {
            var r = WildwoodManager.Current != null ? WildwoodManager.Current.ActiveRegion : null;
            if (r == null) return null;
            foreach (var t in r.GetComponentsInChildren<Transform>()) if (t.name == name) return t;
            return null;
        }

        /// <summary>A person of the hamlet by NPC id (to stand an actor in their place).</summary>
        public static Transform Person(string npcId)
        {
            foreach (var b in Object.FindObjectsByType<Npc.NpcBrain>(FindObjectsSortMode.None))
                if (b != null && b.Definition != null && b.Definition.id == npcId) return b.transform;
            return null;
        }
    }
}
