using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// New-game opening (~60 s, Esc skips): Old Fennick tells how Ashvale lives off the Hollow, how Corwin Hale kept
    /// it safe until a Spider Queen hatched and he never came back, how the village fears she will climb out with
    /// no fighters left, and how a newcomer arrives on the morning cart and volunteers. Shots are staged in the real
    /// town plus a small dark "memory" cave set built far below the world. Skip and natural end share one
    /// completion path: actors removed, hero placed in the square facing the guild, intro flag set.
    /// </summary>
    public class OpeningCutscene : MonoBehaviour
    {
        public const string OldHero = "Corwin Hale";
        const string FennickId = "npc_fennick";

        // town staging (Town.unity layout)
        static readonly Vector3 Well = new Vector3(0f, 0f, 0f);
        static readonly Vector3 CaveMouth = new Vector3(30f, 0f, 33.75f);
        static readonly Vector3 CaveOutside = new Vector3(26.4f, 0f, 29.2f);
        static readonly Vector3 GateOutside = new Vector3(24f, 0f, -60f);
        static readonly Vector3 GateInside = new Vector3(24f, 0f, -33f);
        static readonly Vector3 HeroStop = new Vector3(4.2f, 0f, -5.4f);
        static readonly Vector3 SetOrigin = new Vector3(0f, -400f, 0f);

        Cutscene cs;
        string heroName;
        Transform actors;
        Transform hero, fennick, corwin, cart, queen;
        readonly List<Transform> crowd = new List<Transform>();
        readonly List<(Transform who, Vector3 seat, Vector3 facing)> seated = new List<(Transform, Vector3, Vector3)>();
        // the meeting table: two tables end to end, east–west, south-west of the well, a bench along each side
        static readonly Vector3 TableMid = new Vector3(-1.0f, 0f, -3.4f), TableEnd = new Vector3(-2.6f, 0f, -3.4f);
        const float BenchOff = 0.78f;

        void Furniture()
        {
            var ca = CinematicAssets.Get();
            if (ca == null || ca.table == null || ca.bench == null) return;
            for (int k = 0; k < 2; k++)
            {
                Vector3 x = Vector3.right * (k == 0 ? -0.8f : 0.8f);
                Instantiate(ca.table, TableMid + x, Quaternion.identity, actors).name = "Meeting Table";
                Instantiate(ca.bench, TableMid + x + Vector3.forward * BenchOff, Quaternion.identity, actors).name = "Meeting Bench";
                Instantiate(ca.bench, TableMid + x + Vector3.back * BenchOff, Quaternion.identity, actors).name = "Meeting Bench";
            }
        }
        readonly List<Transform> gatherers = new List<Transform>();
        readonly List<Transform> lings = new List<Transform>();
        readonly List<GameObject> hiddenNpcs = new List<GameObject>();
        Transform gateL, gateR;   // the south gate's doors, hung for this scene (the gate stands open in play)
        Renderer townGate;         // the town's own solid gate slab, hidden while the leaves do the work
        bool finished;

        public static void Play(string heroName)
        {
            OpeningCutscene oc = null;
            var c = Cutscene.Begin("Opening", () => { if (oc != null) oc.Finish(); });
            oc = c.gameObject.AddComponent<OpeningCutscene>();
            oc.cs = c;
            c.SetVeil(Color.black, 1f);   // not a single gameplay frame before the first shot
            oc.heroName = string.IsNullOrEmpty(heroName) ? "Adventurer" : heroName;
            Cutscene.HeroActorName = oc.heroName;
            oc.StartCoroutine(oc.Run());
        }

        float FennickPitch => Cutscene.VoicePitch(FennickId);
        float HeroPitch => Cutscene.VoicePitch("hero_" + heroName);

        // ================================================================= the scene

        IEnumerator Run()
        {
            // the townsfolk on their rounds would wander into the shots: off until the scene ends
            foreach (var n in NpcBrain.All.ToArray()) if (n != null && n.gameObject.activeSelf) { n.gameObject.SetActive(false); hiddenNpcs.Add(n.gameObject); }
            BuildActors();
            DayNightLighting.OverrideHour = 7.0f;                       // early morning
            AudioDirector.MusicOverride = MusicKind.Title;
            AudioDirector.AmbienceOverride = AmbienceKind.Village;
            cs.Letterbox(true);

            // 1 — establishing: the village at dawn, crane down over the wall to the square
            StartCoroutine(cs.Fade(Color.black, 0f, 2.5f));
            StartCoroutine(SayAfter(1.0f, "Old Fennick", "Ashvale has always lived off the Hollow beneath our feet. Herbs for the healers, ore for the forge.", FennickPitch, 1.4f));
            yield return cs.Shot(() => new Vector3(58f, 34f, -78f), () => new Vector3(22f, 13f, -24f),
                                 () => new Vector3(6f, 2f, 6f), () => new Vector3(0f, 1.2f, 2f), 52f, 44f, 9.5f);

            // 2 — morning gatherers walk to the cave mouth with baskets
            DayNightLighting.OverrideHour = 7.4f;
            for (int i = 0; i < gatherers.Count; i++)
                StartCoroutine(Walk(gatherers[i], gatherers[i].position, CaveOutside + new Vector3(-1.2f * i, 0f, -1.4f * i), 8.5f));
            StartCoroutine(SayAfter(0.6f, "Old Fennick", "For thirty years one man kept those tunnels safe for us. " + OldHero + ".", FennickPitch, 1.6f));
            yield return cs.Shot(() => gatherers[0].position + new Vector3(-5.5f, 3.2f, -6.5f), () => CaveOutside + new Vector3(-7f, 2.6f, -7.5f),
                                 () => gatherers[0].position + Vector3.up * 1.2f, () => CaveMouth + Vector3.up * 1.6f, 48f, 42f, 8.5f);
            foreach (var g in gatherers) g.gameObject.SetActive(false);

            // 3 — memory: Corwin's last descent at dusk (sepia)
            yield return cs.Fade(Color.black, 1f, 0.6f);
            DayNightLighting.OverrideHour = 19.3f;
            if (PostFx.Instance != null) PostFx.Instance.SetCinematic(1f, 0.25f);
            corwin.gameObject.SetActive(true);
            corwin.position = CaveOutside + new Vector3(-3f, 0f, -3.6f);
            Face(corwin, CaveMouth);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.0f));
            StartCoroutine(Walk(corwin, corwin.position, CaveMouth + new Vector3(0.6f, 0f, 0.8f), 7.5f));
            StartCoroutine(SayAfter(0.8f, "Old Fennick", "Then, this spring, something hatched down in the deep.", FennickPitch, 1.8f));
            yield return cs.Shot(() => corwin.position + new Vector3(-2.6f, 2.2f, -3.4f), () => CaveOutside + new Vector3(-1.5f, 1.9f, -1.8f),
                                 () => corwin.position + Vector3.up * 1.3f, () => CaveMouth + Vector3.up * 1.2f, 42f, 36f, 7.5f, 0.05f);
            yield return cs.Fade(Color.black, 1f, 1.0f);
            corwin.gameObject.SetActive(false);

            // 4 — the nest: push through the webs toward the Queen's silhouette
            cs.DarkSet(true);
            if (PostFx.Instance != null) PostFx.Instance.SetCinematic(0.35f, 0.4f);
            AudioDirector.MusicOverride = MusicKind.CaveDeep;
            AudioDirector.AmbienceOverride = AmbienceKind.Cave;
            queen.parent.gameObject.SetActive(true);
            StartCoroutine(Crawl());
            StartCoroutine(cs.Fade(Color.black, 0f, 1.4f));
            StartCoroutine(SayAfter(1.2f, "Old Fennick", "A Spider Queen. Corwin went down alone to stop her...", FennickPitch, 2.2f));
            yield return cs.Shot(() => SetOrigin + new Vector3(0.6f, 1.5f, -15f), () => SetOrigin + new Vector3(-0.4f, 1.9f, -1.5f),
                                 () => SetOrigin + new Vector3(0f, 1.2f, 9f), () => queen.position + Vector3.up * 2.4f, 44f, 34f, 9f, 0.04f);
            // she rears up and screams
            StartCoroutine(RearUp());
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.8f);
            cs.Shake(0.7f);
            yield return cs.Shot(() => SetOrigin + new Vector3(-0.4f, 1.9f, -1.5f), () => SetOrigin + new Vector3(-0.2f, 1.2f, 0.5f),
                                 () => queen.position + Vector3.up * 2.4f, () => queen.position + Vector3.up * 3.2f, 34f, 30f, 1.8f, 0.04f);
            yield return cs.Fade(Color.black, 1f, 0.25f);
            queen.parent.gameObject.SetActive(false);
            cs.DarkSet(false);
            yield return cs.Say("Old Fennick", "...and he never came back.", FennickPitch, 1.4f);

            // 5 — today: the frightened village around the well
            if (PostFx.Instance != null) PostFx.Instance.SetCinematic(0f, 0f);
            DayNightLighting.OverrideHour = 8.2f;
            AudioDirector.MusicOverride = MusicKind.Title;
            AudioDirector.AmbienceOverride = AmbienceKind.Village;
            foreach (var c in crowd) c.gameObject.SetActive(true);
            foreach (var st in seated) SitPose.Sit(st.who, st.seat, st.facing);   // on the benches, leaning in over the table
            StartCoroutine(cs.Fade(Color.black, 0f, 1.4f));
            StartCoroutine(SayAfter(0.8f, "Old Fennick", "If she climbs out of the Hollow, Ashvale falls. And there is no one left here who can hold a sword.", FennickPitch, 1.6f));
            yield return cs.Orbit(() => TableMid + new Vector3(1.0f, 0f, 0.4f), 150f, 205f, 11f, 8.5f, 5.5f, 3.6f, new Vector3(0f, 1.0f, 0f), 46f, 42f, 9f);   // round the table, Fennick at its head

            // 6 — a cart comes up the south road
            cart.gameObject.SetActive(true); hero.gameObject.SetActive(true);
            StartCoroutine(SwingGate(true, 1.2f, 2.6f));
            StartCoroutine(Walk(cart, GateOutside, GateInside, 8f, false));
            StartCoroutine(Walk(hero, GateOutside + new Vector3(1.5f, 0f, -1.6f), GateInside + new Vector3(1.6f, 0f, -1.4f), 8f));
            StartCoroutine(SayAfter(0.6f, "Old Fennick", "Then, one morning, a cart came up the south road.", FennickPitch, 1.6f));
            // (over the road itself: further west the camera starts inside the corner house)
            yield return cs.Shot(() => GateInside + new Vector3(-3f, 2.8f, 11f), () => GateInside + new Vector3(-2.2f, 2.3f, 7f),
                                 () => (cart.position + hero.position) * 0.5f + Vector3.up * 1.2f, () => hero.position + Vector3.up * 1.4f, 44f, 38f, 8f);

            // 7 — the newcomer walks up to the crowd; heads turn (the gate swings shut behind him)
            StartCoroutine(SwingGate(false, 0.2f, 2.4f));
            hero.position = new Vector3(12f, 0f, -14f);
            StartCoroutine(Walk(hero, hero.position, HeroStop, 4.2f));
            foreach (var c in crowd) { bool sits = false; foreach (var st in seated) if (st.who == c) sits = true; if (!sits) StartCoroutine(TurnTo(c, () => hero.position, 1.4f, Random.Range(0.4f, 1.6f))); }   // the seated stay at the table
            StartCoroutine(cs.Shot(() => fennick.position + new Vector3(-1.1f, 2.0f, -1.6f) + (fennick.position - HeroStop).normalized * 1.4f,
                                   () => fennick.position + new Vector3(-0.9f, 1.9f, -1.1f) + (fennick.position - HeroStop).normalized * 1.2f,
                                   () => hero.position + Vector3.up * 1.3f, () => HeroStop + Vector3.up * 1.4f, 40f, 34f, 10f));
            yield return Cutscene.Wait(2.6f);
            yield return cs.Say(heroName, "I heard you need someone to go down there.", HeroPitch, 1.0f);
            yield return cs.Say("Old Fennick", "You? ...Well. Gods know nobody else will.", FennickPitch, 1.0f);

            // 8 — low-angle push-in: the decision
            Face(hero, fennick.position);
            // (Fennick stands two metres off: the camera goes beside him, not through him)
            Vector3 toF = (fennick.position - HeroStop).normalized, sideF = Vector3.Cross(Vector3.up, toF);
            StartCoroutine(cs.Shot(() => HeroStop + toF * 2.9f + sideF * 1.5f + new Vector3(0f, 0.6f, 0f),
                                   () => HeroStop + toF * 2.5f + sideF * 1.1f + new Vector3(0f, 0.8f, 0f),
                                   () => HeroStop + Vector3.up * 1.5f, () => HeroStop + Vector3.up * 1.55f, 42f, 34f, 7.5f, 0.02f));
            yield return Cutscene.Wait(0.5f);
            yield return cs.Say(heroName, "I'll do it.", HeroPitch, 1.2f);
            yield return cs.Say("Old Fennick", "Then go up to the Adventurers' Guild, " + heroName + ". Lira keeps the ledger. Make your name there.", FennickPitch, 1.4f);

            // 9 — title over a rising shot of the square
            AudioDirector.Play(SfxKind.QuestDone, 0.7f, 0.8f);
            StartCoroutine(cs.Shot(() => HeroStop + new Vector3(-6f, 3f, -8f), () => HeroStop + new Vector3(-12f, 14f, -18f),
                                   () => HeroStop + Vector3.up * 1.5f, () => new Vector3(0f, 2f, 18f), 44f, 50f, 7f));
            yield return cs.Title("ASHVALE", "Chapter I  ·  The Mossfang Hollow", 2.6f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
            Finish();
            cs.Letterbox(false);
            cs.End();
        }

        IEnumerator SayAfter(float delay, string who, string text, float pitch, float hold)
        {
            yield return Cutscene.Wait(delay);
            yield return cs.Say(who, text, pitch, hold);
        }

        /// <summary>The single completion path (natural end AND skip): same final state either way.</summary>
        void Finish()
        {
            if (finished) return;
            finished = true;
            var s = GameSession.Current;
            if (s != null) s.Flags.Set(StoryFlags.Intro, true);
            if (actors != null) Destroy(actors.gameObject);
            foreach (var g in hiddenNpcs) if (g != null) g.SetActive(true);
            hiddenNpcs.Clear();
            if (townGate != null) townGate.enabled = true;
            // the hero stands where the newcomer stopped, facing the guild steps
            Vector3 toGuild = new Vector3(0f, 0f, 22f) - HeroStop;
            GameSession.PlaceHero(HeroStop, Mathf.Atan2(toGuild.x, toGuild.z) * Mathf.Rad2Deg);
            Core.UIMessageEvent.Show("Go to the Adventurers' Guild and speak with Lira.", new Color(0.95f, 0.85f, 0.55f));
        }

        // ================================================================= actors

        void BuildActors()
        {
            actors = new GameObject("Opening Actors").transform;
            actors.SetParent(transform, false);

            var villagerPrefab = CharacterVisuals.Villager;
            var heroPrefab = CharacterVisuals.Hero;

            // the crowd around the well
            Color[] cloth = { new Color(0.55f, 0.36f, 0.3f), new Color(0.35f, 0.45f, 0.6f), new Color(0.5f, 0.55f, 0.35f), new Color(0.65f, 0.55f, 0.4f),
                              new Color(0.45f, 0.35f, 0.55f), new Color(0.6f, 0.5f, 0.45f), new Color(0.4f, 0.5f, 0.5f) };
            // the people of Ashvale themselves, the ones you'll meet in the square — round a long table set out beside
            // the well (2026-10-28: a meeting at a table, not stood round the well), six on the benches, one at the far end
            string[] faces = { "Marta", "Tobin", "Odo", "Garrick", "Pip", "Sister Elowen", "Selwyn" };
            Furniture();
            for (int i = 0; i < 7; i++)
            {
                Vector3 p = TableEnd + Vector3.left * 0.9f;   // the seventh stands at the far end
                Vector3 face = TableMid;
                if (i < 6)
                {
                    bool north = i % 2 == 0;
                    p = TableMid + new Vector3(-1.1f + (i / 2) * 1.1f, 0f, north ? BenchOff : -BenchOff);
                    face = p + (north ? Vector3.back : Vector3.forward);
                }
                var own = CharacterVisuals.ForName(faces[i]);
                var v = Actor(own ?? villagerPrefab, faces[i], p, own != null ? Color.white : cloth[i]);
                Face(v, face);
                v.gameObject.SetActive(false);
                crowd.Add(v);
                if (i < 6) seated.Add((v, p, face - p));
            }
            fennick = Actor(CharacterVisuals.ForName("Old Fennick") ?? villagerPrefab, "Old Fennick", Well + new Vector3(2.2f, 0f, -2.0f), CharacterVisuals.ForName("Old Fennick") != null ? Color.white : new Color(0.55f, 0.5f, 0.45f));
            fennick.localScale = Vector3.one * 0.94f;
            Face(fennick, Well);
            fennick.gameObject.SetActive(false);
            crowd.Add(fennick);

            // morning gatherers with baskets
            string[] pickers = { "Elin", "Hobb", "Ahrin" };
            for (int i = 0; i < 3; i++)
            {
                var own = CharacterVisuals.ForName(pickers[i]);
                var g = Actor(own ?? villagerPrefab, pickers[i], new Vector3(9f - i * 1.3f, 0f, 13f - i * 1.6f), own != null ? Color.white : cloth[(i + 2) % cloth.Length]);
                if (own == null)
                {
                    var basket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(basket.GetComponent<Collider>());
                    basket.transform.SetParent(g, false);
                    basket.transform.localPosition = new Vector3(0.35f, 0.75f, 0.15f);
                    basket.transform.localScale = new Vector3(0.38f, 0.16f, 0.38f);
                    basket.GetComponent<Renderer>().material.color = new Color(0.55f, 0.4f, 0.22f);
                }
                gatherers.Add(g);
            }

            // Corwin Hale: the old adventurer, darker steel, a torch in hand
            corwin = Actor(heroPrefab, OldHero, CaveOutside, Color.white);   // the old hero, the same body (a tint would paint over his texture)
            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.transform.SetParent(corwin, false);
            torch.transform.localPosition = new Vector3(0.45f, 1.5f, 0.35f);
            torch.type = LightType.Point; torch.range = 7f; torch.intensity = 2.6f; torch.color = new Color(1f, 0.62f, 0.3f); torch.shadows = LightShadows.None;
            Player.HeldGear.Dress(corwin.gameObject, "item_worn_shortsword", "item_torch");
            corwin.gameObject.SetActive(false);

            // the newcomer and the cart
            hero = Actor(heroPrefab, heroName, GateOutside, Color.white);
            HeroLooks.Apply(hero.gameObject, HeroLooks.Current);   // the hero the player chose (Corwin keeps the old look)
            Player.HeldGear.Dress(hero.gameObject, "item_worn_shortsword", null);
            hero.gameObject.SetActive(false);
            var wagon = Resources.Load<GameObject>("Visuals/Wagon");
            GameObject cartGo = wagon != null ? Instantiate(wagon, GateOutside, Quaternion.identity) : Dungeon.KitProps.Spawn("Cart", actors, GateOutside, 0f, 1.15f);
            cart = cartGo != null ? cartGo.transform : new GameObject("Cart").transform;
            cart.name = "Cart";
            cart.SetParent(actors, true);
            if (wagon != null) WagonGait.On(cart.gameObject);   // the horse walks, the wheels turn
            cart.gameObject.SetActive(false);

            BuildGate();
            BuildNest();
        }

        Transform Actor(GameObject prefab, string name, Vector3 pos, Color tint)
        {
            var root = new GameObject(name).transform;
            root.SetParent(actors, false);
            root.position = pos;
            if (prefab != null)
            {
                var v = Instantiate(prefab, root);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                KayKitRig.Ensure(v);
                TalkingMouth.Attach(v);
                if (tint != Color.white && !KayKitRig.IsKayKit(v)) CharacterVisual.Tint(v, tint);
                var anim = root.gameObject.AddComponent<CharacterAnimator>();
                anim.Bind(v.GetComponentInChildren<Animator>());
            }
            return root;
        }

        // ---------------- the south gate's doors ----------------

        const float GateX0 = 20.5f, GateX1 = 27.5f, GateZ = -42f, GateH = 4.5f;

        /// <summary>Two oak leaves hung in the gatehouse opening, closed: the town is shut for the night when the scene starts.</summary>
        void BuildGate()
        {
            var wood = Lit(new Color(0.55f, 0.4f, 0.24f)); var iron = Lit(new Color(0.25f, 0.25f, 0.27f));
            // the Town scene has a solid "Gate" slab in the opening (the doorway out): out of sight for the scene, so the
            // open gate shows the road and the sky beyond, and the leaves borrow its material
            var sg = GameObject.Find("South Gate");
            var slab = sg != null ? sg.transform.Find("Gate") : null;
            if (slab != null) { townGate = slab.GetComponent<Renderer>(); if (townGate != null) { if (townGate.sharedMaterial != null) wood = townGate.sharedMaterial; townGate.enabled = false; } }
            Transform Leaf(string name, float hingeX, float dir)
            {
                var hinge = new GameObject(name).transform; hinge.SetParent(actors, false); hinge.position = new Vector3(hingeX, 0f, GateZ);
                float w = (GateX1 - GateX0) / 2f - 0.05f;
                var leaf = Prim(PrimitiveType.Cube, "Leaf", hinge, new Vector3(dir * w / 2f, GateH / 2f, 0f), new Vector3(w, GateH, 0.22f), wood);
                for (int k = 0; k < 2; k++) Prim(PrimitiveType.Cube, "Band", hinge, new Vector3(dir * w / 2f, 1.0f + k * 2.4f, 0f), new Vector3(w + 0.02f, 0.16f, 0.28f), iron);
                for (int k = 0; k < 4; k++) Prim(PrimitiveType.Cube, "Plank seam", hinge, new Vector3(dir * (0.4f + k * (w - 0.8f) / 3f), GateH / 2f, -0.12f), new Vector3(0.04f, GateH - 0.1f, 0.02f), iron);
                return hinge;
            }
            gateL = Leaf("Gate Leaf L", GateX0, 1f); gateR = Leaf("Gate Leaf R", GateX1, -1f);
        }

        /// <summary>Swings both leaves inward (open) or back (shut) over <paramref name="seconds"/>, after <paramref name="delay"/>.</summary>
        IEnumerator SwingGate(bool open, float delay, float seconds)
        {
            if (gateL == null || gateR == null) yield break;
            yield return Cutscene.Wait(delay);
            AudioDirector.Play(open ? SfxKind.Creak : SfxKind.DoorOpen, 0.8f, open ? 0.8f : 0.7f);
            float from = open ? 0f : 1f, to = open ? 1f : 0f;
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (gateL == null) yield break;
                float k = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, e / seconds));
                gateL.rotation = Quaternion.Euler(0f, 100f * k, 0f);    // the leaves swing outward (-z), so from inside the opening stands clear
                gateR.rotation = Quaternion.Euler(0f, -100f * k, 0f);
                yield return null;
            }
            if (!open) AudioDirector.Play(SfxKind.Thud, 0.6f, 0.7f);
        }

        // ---------------- the memory nest, far below the world ----------------

        void BuildNest()
        {
            var nest = new GameObject("Nest Set").transform;
            nest.SetParent(actors, false);
            nest.position = SetOrigin;
            var assets = CinematicAssets.Get();
            Material ground = assets != null && assets.caveGround != null ? assets.caveGround : Lit(new Color(0.18f, 0.16f, 0.14f));
            Material rock = assets != null && assets.caveWall != null ? assets.caveWall : Lit(new Color(0.22f, 0.2f, 0.18f));
            Material silk = Lit(new Color(0.82f, 0.82f, 0.76f));

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(nest, false); floor.transform.localScale = new Vector3(6f, 1f, 6f);
            floor.GetComponent<Renderer>().sharedMaterial = ground;

            // a ring of boulders makes the chamber; a big back wall behind the Queen
            var rng = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                float r = 15f + (float)rng.NextDouble() * 3f;
                float s = 6f + (float)rng.NextDouble() * 4f;
                var b = Prim(PrimitiveType.Sphere, "Rock", nest, new Vector3(Mathf.Sin(a) * r, s * 0.25f, Mathf.Cos(a) * r), new Vector3(s, s * 1.4f, s), rock);
                b.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
            Prim(PrimitiveType.Sphere, "Back Wall", nest, new Vector3(0f, 2f, 19f), new Vector3(30f, 16f, 6f), rock);

            // webs: big sheets between the rocks and a few the camera slides past
            Material webMat = VfxAssets.Mat("vfx_web", VfxBlend.Alpha, 0.62f);
            Material strandMat = VfxAssets.Mat("vfx_strand", VfxBlend.Alpha, 0.7f);
            Web(nest, webMat, new Vector3(-3.4f, 2.2f, -9f), 5.5f, 18f, -12f);
            Web(nest, webMat, new Vector3(3.6f, 2.6f, -5f), 6.5f, -24f, 8f);
            Web(nest, webMat, new Vector3(-4.2f, 3.4f, 1f), 7f, 30f, -6f);
            Web(nest, webMat, new Vector3(4.6f, 3.8f, 4f), 7.5f, -35f, 10f);
            Web(nest, webMat, new Vector3(0f, 6.5f, 14f), 14f, 0f, 0f);
            Web(nest, webMat, new Vector3(-8f, 5f, 10f), 9f, 50f, -8f);
            Web(nest, webMat, new Vector3(8f, 5f, 10f), 9f, -50f, 8f);
            for (int i = 0; i < 18; i++)
            {
                var q = Prim(PrimitiveType.Quad, "Strand", nest, new Vector3(((float)rng.NextDouble() - 0.5f) * 16f, 6f, -12f + (float)rng.NextDouble() * 26f),
                             new Vector3(0.12f, 3f + (float)rng.NextDouble() * 4f, 1f), strandMat);
                q.transform.localPosition += Vector3.down * q.transform.localScale.y * 0.5f;
                q.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f);
            }
            // cocoons (some hold the unlucky)
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 1.6f + 0.9f;
                var c = Prim(PrimitiveType.Sphere, "Cocoon", nest, new Vector3(Mathf.Sin(a) * 7.5f, 0.5f + (i % 2) * 2.2f, 7f + Mathf.Cos(a) * 4f),
                             new Vector3(0.8f, 1.6f, 0.8f), silk);
                c.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 40f - 20f, 0f, (float)rng.NextDouble() * 50f - 25f);
            }

            // the Queen and her brood
            var qroot = new GameObject("Queen").transform;
            qroot.SetParent(nest, false); qroot.localPosition = new Vector3(0f, 0f, 9.5f); qroot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            CreatureVisual.Build(CreatureKind.Queen, qroot, new Color(0.62f, 0.66f, 0.55f), 2.6f);
            queen = qroot;
            for (int i = 0; i < 5; i++)
            {
                var l = new GameObject("Spiderling " + i).transform;
                l.SetParent(nest, false);
                l.localPosition = new Vector3(-5f + i * 2.5f, 0f, 4f + (i % 2) * 2f);
                CreatureVisual.Build(CreatureKind.Spider, l, new Color(0.5f, 0.55f, 0.45f), 0.55f);
                lings.Add(l);
            }

            // light: cold moonless blue fill, sickly green rim behind her, red glints at her eyes
            AddLight(nest, new Vector3(0f, 9f, -4f), new Color(0.45f, 0.55f, 0.85f), 30f, 0.9f);
            AddLight(nest, new Vector3(0f, 4.5f, 14f), new Color(0.45f, 1f, 0.35f), 16f, 3.2f);
            AddLight(nest, new Vector3(0f, 1.2f, 6.5f), new Color(1f, 0.25f, 0.18f), 5f, 2.2f);
            AddLight(nest, new Vector3(0.4f, 1.8f, -13f), new Color(1f, 0.6f, 0.3f), 9f, 1.4f);  // light behind the camera

            // dust motes drifting in the dark
            var motes = new GameObject("Motes").AddComponent<ParticleSystem>();
            motes.transform.SetParent(nest, false); motes.transform.localPosition = new Vector3(0f, 2f, 0f);
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = motes.main; m.startLifetime = 6f; m.startSpeed = 0.08f; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            m.startColor = new Color(0.8f, 0.85f, 0.75f, 0.6f); m.maxParticles = 300; m.prewarm = true; m.loop = true;
            var em = motes.emission; em.rateOverTime = 40f;
            var sh = motes.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(16f, 6f, 28f);
            var no = motes.noise; no.enabled = true; no.strength = 0.15f; no.frequency = 0.3f;
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = VfxAssets.Mat(VfxAssets.Glow, VfxBlend.Additive, 1.2f);
            motes.Play();

            nest.gameObject.SetActive(false);
        }

        static Material Lit(Color c) => Core.RuntimeMaterials.Lit(c, 0.15f);

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = type == PrimitiveType.Quad ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            return g;
        }

        static void Web(Transform parent, Material mat, Vector3 pos, float size, float yaw, float roll)
        {
            var q = Prim(PrimitiveType.Quad, "Web", parent, pos, new Vector3(size, size, 1f), mat);
            q.transform.localRotation = Quaternion.Euler(0f, yaw, roll);
        }

        static void AddLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = pos;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        // ================================================================= motion helpers

        IEnumerator Walk(Transform t, Vector3 from, Vector3 to, float seconds, bool face = true)
        {
            t.position = from;
            // turn into the walk over a moment rather than in one frame
            Vector3 d = to - from; d.y = 0f;
            Quaternion q0 = t.rotation, q1 = d.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(d) : t.rotation;
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                t.rotation = Quaternion.Slerp(q0, q1, Mathf.SmoothStep(0f, 1f, e / Mathf.Min(0.3f, seconds * 0.5f)));
                float k = e / seconds;
                k = k < 0.12f ? k * k / 0.24f : (k > 0.88f ? 1f - (1f - k) * (1f - k) / 0.24f : k);   // gentle start/stop
                t.position = Vector3.Lerp(from, to, Mathf.Clamp01(k));
                yield return null;
            }
            if (t != null) { t.position = to; t.rotation = q1; }
        }

        static void Face(Transform t, Vector3 target)
        {
            Vector3 d = target - t.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d);
        }

        IEnumerator TurnTo(Transform t, System.Func<Vector3> target, float seconds, float delay)
        {
            yield return Cutscene.Wait(delay);
            Quaternion from = t.rotation;
            for (float e = 0f; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (t == null) yield break;
                Vector3 d = target() - t.position; d.y = 0f;
                if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.Slerp(from, Quaternion.LookRotation(d), Mathf.SmoothStep(0f, 1f, e / seconds));
                yield return null;
            }
        }

        IEnumerator Crawl()
        {
            float t0 = Time.unscaledTime;
            var basePos = new List<Vector3>();
            foreach (var l in lings) basePos.Add(l.localPosition);
            while (queen != null && queen.parent != null && queen.parent.gameObject.activeInHierarchy)
            {
                float t = Time.unscaledTime - t0;
                for (int i = 0; i < lings.Count; i++)
                {
                    float a = t * (0.35f + i * 0.07f) + i;
                    Vector3 p = basePos[i] + new Vector3(Mathf.Sin(a) * 1.6f, 0f, Mathf.Cos(a * 0.8f) * 1.2f);
                    Vector3 d = p - lings[i].localPosition;
                    if (d.sqrMagnitude > 0.0001f) lings[i].localRotation = Quaternion.LookRotation(d);
                    lings[i].localPosition = p;
                }
                // the Queen breathes and sways
                queen.localPosition = new Vector3(Mathf.Sin(t * 0.6f) * 0.15f, Mathf.Sin(t * 1.3f) * 0.05f, 9.5f);
                yield return null;
            }
        }

        IEnumerator RearUp()
        {
            Quaternion from = queen.localRotation;
            Quaternion to = from * Quaternion.Euler(-24f, 0f, 0f);
            for (float e = 0f; e < 0.5f; e += Time.unscaledDeltaTime)
            {
                if (queen == null) yield break;
                queen.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, e / 0.5f));
                queen.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(e / 0.5f * Mathf.PI));
                yield return null;
            }
        }
    }
}
