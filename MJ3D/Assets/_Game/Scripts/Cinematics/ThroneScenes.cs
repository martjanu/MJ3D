using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Throne;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The base of Chapter XII's scenes in the Keep: the live Ezra, Nyx and crewmate step aside while their actors play
    /// (and come back after), and the Keep's places by name. Each scene hands on through its callback (never in the
    /// gallery).
    /// </summary>
    public abstract class KeepScene : WildScene
    {
        readonly List<GameObject> hidden = new List<GameObject>();
        protected System.Action then;

        void Awake()
        {
            foreach (var a in new List<KeepAlly>(KeepAlly.All)) if (a != null && a.gameObject.activeSelf) { a.gameObject.SetActive(false); hidden.Add(a.gameObject); }
            foreach (var c in FindObjectsByType<KeepCrewmate>(FindObjectsSortMode.None)) if (c != null && c.gameObject.activeSelf) { c.gameObject.SetActive(false); hidden.Add(c.gameObject); }
        }

        void OnDisable() { foreach (var g in hidden) if (g != null) g.SetActive(true); hidden.Clear(); }

        protected static KeepManager K => KeepManager.Current;
        protected static Vector3 At(Transform t, Vector3 fallback) => t != null ? t.position : fallback;
        protected static Vector3 Arrive(int level) => K != null && K.arrive != null && level < K.arrive.Length && K.arrive[level] != null ? K.arrive[level].position : new Vector3(level * 220f, 0f, 0f);
        protected static Vector3 Fwd(Transform t) => t != null ? t.forward : Vector3.forward;

        protected Transform Ezra(Vector3 at) => Actor(ThroneLooks.Ezra, "Ezra", at, Color.white);
        protected Transform Nyx(Vector3 at, bool scarred = false) => Actor(scarred ? ThroneLooks.NyxScarred : ThroneLooks.Nyx, "Nyx", at, Color.white);
        protected float EzraPitch => Pitch(Ch4End.EzraId);

        /// <summary>The crewmate as an actor (his own look; the clerk's coat when it exists).</summary>
        protected Transform Mate(Vector3 at, Vector3 face)
        {
            var look = KeepCrewmate.ClerkLook;
            if (look != null) { var t = Actor(look.name, KeepCrewmate.Name, at, Color.white); Face(t, face); return t; }
            var a = Ch4End.Stand(KeepCrewmate.Def, actors, at, face);
            if (a != null) a.name = KeepCrewmate.Name;
            return a;
        }

        /// <summary>A shadow boss as an actor: its own model in the shadow form (the scenes before the fight).</summary>
        protected Transform ShadowActor(AI.EnemyDefinition def, Vector3 at, Vector3 face)
        {
            var root = new GameObject(def != null ? def.displayName : "Shadow").transform;
            root.SetParent(actors, false); root.position = at; root.localScale = Vector3.one * (def != null ? def.scale : 1f);
            if (def != null)
            {
                if (def.visualPrefab != null) { var v = Instantiate(def.visualPrefab, root); v.transform.localPosition = Vector3.zero; Player.KayKitRig.Ensure(v); }
                else if (def.creature != AI.CreatureKind.None) AI.CreatureVisual.Build(def.creature, root, def.color, 1f, def.creatureModel);
                else
                {
                    var head = Resources.Load<GameObject>("Creatures/SandwormHead");
                    if (head != null) { var h = Instantiate(head, root); h.transform.localPosition = Vector3.up * 2.4f; h.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f); }
                }
            }
            ShadowForm.Apply(root.gameObject, 1.6f * root.localScale.x);
            Face(root, face);
            return root;
        }

        protected override void Finish()
        {
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    // ===================================================================== the gardens

    /// <summary>Chapter XII's opening (design: through the Golden Gate as dawn breaks; the Royal Guard holds the avenue,
    /// crossbows on the balconies, a captain at the Great Doors).</summary>
    public class DawnInTheGardensScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<DawnInTheGardensScene>("Dawn in the Gardens"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 start = Arrive(ThroneStory.Gardens), doors = At(K != null ? K.greatDoors : null, start + Vector3.forward * 95f);
            Vector3 fwd = (doors - start); fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(start);
            var ezra = Ezra(start - right * 1.6f - fwd * 0.8f);
            var nyx = Nyx(start + right * 1.6f - fwd * 0.8f);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, doors);
            var guards = new List<Transform>();
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = start + fwd * (38f + (i / 4) * 2.4f) + right * (-6f + (i % 4) * 4f);
                var g = Actor(ThroneLooks.RoyalGuard, "Royal Guard", p, Color.white); Face(g, start); guards.Add(g);
            }
            var captain = Actor(ThroneLooks.GuardCaptain, "The Captain", doors - fwd * 6f, Color.white, 1.15f);
            Face(captain, start);
            yield return null;
            // wide: the gardens in the first grey light, the Keep over them
            StartCoroutine(cs.Shot(() => start - fwd * 6f + Up(9f) - right * 8f, () => start - fwd * 3f + Up(7f) - right * 5f, () => doors + Up(14f), () => doors + Up(10f), 46f, 42f, 7f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 2.2f);
            AudioDirector.Play(SfxKind.Birdcall, 0.4f, 1.2f, start + fwd * 20f);
            yield return Cutscene.Wait(2.6f);
            StartCoroutine(cs.Shot(() => start + fwd * 4f + Up(1.8f) + right * 1.2f, () => start + fwd * 3.2f + Up(1.7f) + right * 0.8f, () => start + Up(1.5f), () => start + Up(1.5f), 36f, 32f, 9f, 0.002f));
            yield return cs.Say("Nyx", "The rain's stopped.", NyxPitch, 0.4f);
            yield return cs.Say("Ezra", "Dawn. They'll see us coming from every window in the place.", EzraPitch, 0.5f);
            yield return cs.Say(heroName, "Let them. We're done hiding.", HeroPitch, 0.8f);
            // the guard forms up on the avenue
            StartCoroutine(cs.Shot(() => start + fwd * 26f + Up(2.6f) - right * 6f, () => start + fwd * 28f + Up(2.4f) - right * 5f, () => start + fwd * 40f + Up(1.4f), () => start + fwd * 40f + Up(1.4f), 40f, 36f, 6f, 0.002f));
            foreach (var g in guards) { var a = Anim(g); if (a != null) a.SetTrigger("Attack"); }
            AudioDirector.Play(SfxKind.Swing, 0.7f, 0.7f, start + fwd * 38f);
            AudioDirector.Play(SfxKind.Thud, 0.6f, 0.8f, start + fwd * 38f);
            yield return cs.Say("The Captain", "Royal Guard! Form on the avenue! Nobody reaches the doors!", 0.8f, 0.6f);
            StartCoroutine(cs.Shot(() => doors - fwd * 14f + Up(3f) + right * 5f, () => doors - fwd * 12f + Up(4f) + right * 4f, () => doors + Up(7f), () => doors + Up(8f), 42f, 38f, 5f, 0.002f));
            yield return cs.Say("Nyx", "Crossbows on the balconies. Keep moving and they'll miss.", NyxPitch, 0.5f);
            yield return cs.Say("Ezra", "And the shiny one at the doors?", EzraPitch, 0.3f);
            yield return cs.Say(heroName, "Ours. Let's go.", HeroPitch, 0.8f);
            yield return cs.Fade(Color.black, 1f, 1.0f);
        }
    }

    /// <summary>The captain down: Ezra smashes the Great Doors in (the design: loud; the plan is gone anyway).</summary>
    public class TheGreatDoorsScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheGreatDoorsScene>("The Great Doors"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 doors = At(K != null ? K.greatDoors : null, Arrive(0) + Vector3.forward * 95f);
            Vector3 fwd = Fwd(K != null ? K.greatDoors : null), right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(doors - fwd * 7f + right * 2f);
            var ezra = Ezra(doors - fwd * 7f - right * 1f);
            var nyx = Nyx(doors - fwd * 8f + right * 4f);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, doors);
            if (K != null && K.doorsWhole != null) K.doorsWhole.SetActive(true);
            if (K != null && K.doorsBroken != null) K.doorsBroken.SetActive(false);
            yield return null;
            StartCoroutine(cs.Shot(() => doors - fwd * 13f + Up(3f) + right * 6f, () => doors - fwd * 11f + Up(2.6f) + right * 5f, () => doors + Up(3f), () => doors + Up(3f), 42f, 38f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.0f);
            yield return cs.Say("Ezra", "Knock knock.", EzraPitch, 0.3f);
            yield return Walk(ezra, ezra.position, doors - fwd * 2.2f, 1.2f);
            for (int i = 0; i < 2; i++)
            {
                var a = Anim(ezra); if (a != null) a.SetTrigger("Attack");
                yield return Cutscene.Wait(0.45f);
                AudioDirector.Play(SfxKind.WoodSnap, 1f, 0.6f, doors);
                AudioDirector.Play(SfxKind.Thud, 1f, 0.5f, doors);
                cs.Shake(0.35f);
                VFX.SpellVfx.Burst(doors + Up(2f), 1.6f, new Color(0.5f, 0.38f, 0.25f));
                yield return Cutscene.Wait(0.8f);
            }
            if (K != null && K.doorsWhole != null) K.doorsWhole.SetActive(false);
            if (K != null && K.doorsBroken != null) K.doorsBroken.SetActive(true);
            AudioDirector.Play(SfxKind.Collapse, 1f, 0.7f, doors);
            AudioDirector.Play(SfxKind.TreeFall, 0.7f, 1.1f, doors);
            cs.Shake(0.6f);
            VFX.SpellVfx.Burst(doors + Up(1.5f), 3.2f, new Color(0.45f, 0.36f, 0.26f));
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, "So much for the quiet way in.", HeroPitch, 0.4f);
            yield return cs.Say("Nyx", "The quiet way died with the plan. In.", NyxPitch, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }
    }

    // ===================================================================== Level 1, War

    /// <summary>The War floor: Stroud at his council table; Ser Caddoc in the Hall of Banners. Ezra takes Caddoc; Nyx holds
    /// the landing; the hero takes the Marshal.</summary>
    public class TheWarCouncilScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheWarCouncilScene>("The Marshal"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 table = At(K != null ? K.stroudAt : null, Arrive(ThroneStory.War) + Vector3.forward * 14f);
            Vector3 entry = Arrive(ThroneStory.War);
            Vector3 fwd = table - entry; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 heroAt = table - fwd * 7f;
            var hero = HeroActor(heroAt);
            var ezra = Ezra(heroAt - right * 1.8f - fwd * 0.6f);
            var nyx = Nyx(heroAt + right * 1.8f - fwd * 0.6f);
            var stroud = Actor(ThroneLooks.Stroud, "Marshal Stroud", table + fwd * 1.5f, Color.white, 1.1f);
            var caddoc = Actor(ThroneLooks.Caddoc, "Ser Caddoc", table - right * 9f - fwd * 2f, Color.white, 1.12f);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, stroud.position);
            Face(stroud, heroAt); Face(caddoc, ezra.position);
            yield return null;
            StartCoroutine(cs.Shot(() => heroAt - fwd * 4f + Up(3f) + right * 2f, () => heroAt - fwd * 3f + Up(2.6f) + right * 1.5f, () => table + Up(1.4f), () => table + Up(1.4f), 42f, 38f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.0f);
            AudioDirector.Play(SfxKind.Thud, 0.8f, 0.7f, table);   // his fist on the table
            StartCoroutine(cs.Shot(() => table + fwd * 5f + Up(2f) - right * 2f, () => table + fwd * 4.4f + Up(1.9f) - right * 1.6f, () => stroud.position + Up(1.6f), () => stroud.position + Up(1.6f), 34f, 30f, 6f, 0.002f));
            yield return cs.Say("Marshal Stroud", "So the rats came up the stairs. I've buried better men than you before breakfast.", 0.72f, 0.6f);
            StartCoroutine(cs.Shot(() => caddoc.position + right * 3f + fwd * 2f + Up(2f), () => caddoc.position + right * 2.6f + fwd * 1.6f + Up(1.9f), () => caddoc.position + Up(1.5f), () => caddoc.position + Up(1.5f), 36f, 32f, 5f, 0.002f));
            yield return cs.Say("Ser Caddoc", "Marshal. The big one is mine.", 0.78f, 0.5f);
            yield return cs.Say("Ezra", "Ser Caddoc the Unbroken. I've heard of you.", EzraPitch, 0.4f);
            yield return cs.Say("Ser Caddoc", "Then you know how this ends.", 0.78f, 0.4f);
            yield return cs.Say("Ezra", "Everybody tells me that.", EzraPitch, 0.5f);
            StartCoroutine(cs.Shot(() => heroAt - fwd * 3f + Up(2f) - right * 3f, () => heroAt - fwd * 2.5f + Up(1.9f) - right * 2.4f, () => heroAt + Up(1.4f), () => heroAt + Up(1.4f), 38f, 34f, 6f, 0.002f));
            yield return cs.Say("Ezra", "Go on. Take the old man. I'll be a minute.", EzraPitch, 0.4f);
            yield return cs.Say("Nyx", "I'll hold the landing. Nobody comes up behind you.", NyxPitch, 0.5f);
            StartCoroutine(Walk(ezra, ezra.position, caddoc.position + right * 2.5f, 2.2f));
            StartCoroutine(Walk(nyx, nyx.position, entry, 2.2f));
            StartCoroutine(cs.Shot(() => table + fwd * 5f + Up(2.4f) + right * 2f, () => table + fwd * 4f + Up(2.2f) + right * 1.5f, () => stroud.position + Up(1.6f), () => stroud.position + Up(1.6f), 36f, 32f, 4f, 0.002f));
            var sa = Anim(stroud); if (sa != null) sa.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.Swing, 0.8f, 0.6f, stroud.position);
            yield return cs.Say("Marshal Stroud", "Come on, then!", 0.7f, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }
    }

    /// <summary>Ezra and Ser Caddoc in the Hall of Banners (20–40 s, shown after the Marshal falls; design part 4).</summary>
    public class EzraAndCaddocScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<EzraAndCaddocScene>("Ezra and Caddoc"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 table = At(K != null ? K.stroudAt : null, Arrive(ThroneStory.War) + Vector3.forward * 14f);
            Vector3 fwd = table - Arrive(ThroneStory.War); fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 hall = table - right * 9f - fwd * 2f;
            var ezra = Ezra(hall + right * 2f);
            var caddoc = Actor(ThroneLooks.Caddoc, "Ser Caddoc", hall - right * 1.5f, Color.white, 1.12f);
            Face(ezra, caddoc.position); Face(caddoc, ezra.position);
            yield return null;
            Vector3 mid = (ezra.position + caddoc.position) / 2f;
            StartCoroutine(cs.Shot(() => mid + fwd * 5f + Up(2.2f), () => mid + fwd * 4.2f + Up(2f), () => mid + Up(1.3f), () => mid + Up(1.3f), 40f, 36f, 12f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            // steel on steel
            for (int i = 0; i < 4; i++)
            {
                var who = i % 2 == 0 ? caddoc : ezra; var other = who == caddoc ? ezra : caddoc;
                var a = Anim(who); if (a != null) a.SetTrigger("Attack");
                yield return Cutscene.Wait(0.4f);
                AudioDirector.Play(SfxKind.HitCrit, 0.8f, 0.7f + i * 0.05f, mid);
                VFX.SpellVfx.Burst(mid + Up(1.4f), 0.5f, new Color(1f, 0.85f, 0.5f));
                cs.Shake(0.12f);
                yield return Walk(other, other.position, other.position + (other.position - who.position).normalized * 0.5f, 0.25f);
            }
            yield return cs.Say("Ser Caddoc", "You're slow, old ghost.", 0.78f, 0.3f);
            yield return cs.Say("Ezra", "I'm heavy. It's different.", EzraPitch, 0.2f);
            // the shoulder, the greatsword
            yield return Walk(ezra, ezra.position, caddoc.position + (ezra.position - caddoc.position).normalized * 0.9f, 0.25f);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.6f, caddoc.position);
            cs.Shake(0.3f);
            var ea = Anim(ezra); if (ea != null) ea.SetTrigger("Attack");
            yield return Cutscene.Wait(0.4f);
            AudioDirector.Play(SfxKind.HitCrit, 1f, 0.55f, caddoc.position);
            Player.AnimCue.Fire(caddoc, Player.CutsceneMoves.DeathKnees, "Die");
            yield return Cutscene.Wait(0.8f);
            StartCoroutine(cs.Shot(() => caddoc.position - right * 2.4f + fwd * 1.8f + Up(1.6f), () => caddoc.position - right * 2f + fwd * 1.5f + Up(1.4f), () => caddoc.position + Up(0.5f), () => caddoc.position + Up(0.5f), 38f, 34f, 6f, 0.002f));
            yield return cs.Say("Ser Caddoc", "Never... lost...", 0.74f, 0.5f);
            yield return cs.Say("Ezra", "You have now.", EzraPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }
    }

    // ===================================================================== Level 2, Law

    /// <summary>The crewmate at his desk in the archives (design: he tells them who she is, how, and where; only he can
    /// open her door).</summary>
    public class TheArchivesScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheArchivesScene>("The Archives"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 desk = At(K != null ? K.crewmateDesk : null, Arrive(ThroneStory.Law) + new Vector3(-12f, 0f, 6f));
            Vector3 heroP = Player.Hero.Current != null ? Player.Hero.Current.transform.position : desk + Vector3.right * 4f;
            Vector3 fwd = desk - heroP; fwd.y = 0f; if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.forward; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 stand = desk - fwd * 2.6f;
            var hero = HeroActor(stand);
            var ezra = Ezra(stand - fwd * 1.6f - right * 1.4f);
            var nyx = Nyx(stand - fwd * 1.4f + right * 1.5f);
            var mate = Mate(desk, desk + fwd);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, desk);
            string mn = KeepCrewmate.Name; float mp = KeepCrewmate.Pitch;
            yield return null;
            StartCoroutine(cs.Shot(() => desk + fwd * 2.6f + Up(1.9f) + right * 1.4f, () => desk + fwd * 2.2f + Up(1.8f) + right * 1.1f, () => desk + Up(1.2f), () => desk + Up(1.3f), 38f, 34f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.0f);
            for (int i = 0; i < 3; i++) { AudioDirector.Play(SfxKind.Place, 0.5f, 1.4f, desk); yield return Cutscene.Wait(0.45f); }   // the stamp
            yield return cs.Say(mn, "Stamp, blot, file. Stamp, blot—", mp, 0.2f);
            if (mate != null) Face(mate, stand);
            yield return cs.Say(mn, N("{name}?! Keep your voice down! Do you have any idea where you are?"), mp, 0.5f);
            StartCoroutine(cs.Shot(() => stand - fwd * 3f + Up(2f) - right * 2.4f, () => stand - fwd * 2.4f + Up(1.9f) - right * 2f, () => desk + Up(1.4f), () => desk + Up(1.4f), 40f, 36f, 30f, 0.002f));
            yield return cs.Say(heroName, N("A desk. You actually did it."), HeroPitch, 0.4f);
            yield return cs.Say(mn, "Dry feet, ink, a roof. I told you. And every bit of it paid for by her.", mp, 0.4f);
            yield return cs.Say("Nyx", "Her who?", NyxPitch, 0.3f);
            yield return cs.Say(mn, "You don't know. Of course you don't, nobody does. Vane's the face on the coins. But every paper in this building goes up one stair and through one door. Behind the throne.", mp, 0.5f);
            yield return cs.Say(mn, "To the Lady Morwen Aldane.", mp * 0.95f, 0.8f);
            yield return cs.Say(heroName, "Aldane. Like the old kingdom in the jungle. The carvings.", HeroPitch, 0.4f);
            yield return cs.Say(mn, "The last of it. Her house. She's been taking the land back a piece at a time, with Vane smiling out front.", mp, 0.6f);
            yield return cs.Say(mn, "Her door has no handle. Three of us carry the reports up with a clerk's key. I'm one.", mp, 0.4f);
            yield return cs.Say("Ezra", "You hate fighting.", EzraPitch, 0.3f);
            yield return cs.Say(mn, "I'm not going to fight. I'm going to knock.", mp, 0.6f);
            yield return cs.Say(mn, "And that wall of ledgers by the court? It isn't a wall. The Crown's purse is behind it.", mp, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }
    }

    /// <summary>The Vault (optional; the sheet's secret door): the crewmate pulls a ledger and the wall swings in.</summary>
    public class TheVaultScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheVaultScene>("The Vault"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 door = K != null && K.vaultDoor != null ? K.vaultDoor.transform.position : Arrive(ThroneStory.Law) + new Vector3(12f, 0f, 6f);
            Vector3 heroP = Player.Hero.Current != null ? Player.Hero.Current.transform.position : door - Vector3.right * 3f;
            Vector3 fwd = door - heroP; fwd.y = 0f; if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.right; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(door - fwd * 3f + right * 1f);
            var mate = Mate(door - fwd * 1.2f - right * 0.6f, door);
            Face(hero, door);
            string mn = KeepCrewmate.Name; float mp = KeepCrewmate.Pitch;
            yield return null;
            StartCoroutine(cs.Shot(() => door - fwd * 5f + Up(2.2f) - right * 2.5f, () => door - fwd * 4.4f + Up(2f) - right * 2f, () => door + Up(1.6f), () => door + Up(1.4f), 40f, 36f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return cs.Say(mn, "Third shelf. The ledger nobody reads: 'Fountain Repairs, Year Nine'.", mp, 0.3f);
            AudioDirector.Play(SfxKind.Lever, 0.8f, 0.8f, door);
            yield return Cutscene.Wait(0.4f);
            AudioDirector.Play(SfxKind.Creak, 1f, 0.5f, door);
            AudioDirector.Play(SfxKind.Rumble, 0.6f, 1.2f, door);
            if (K != null && K.vaultDoor != null) K.vaultDoor.SetActive(false);
            cs.Shake(0.15f);
            yield return Cutscene.Wait(1.0f);
            yield return cs.Say(mn, "The Crown's purse. And the shipments: every crate of violet crystal out of the mountains, signed for.", mp, 0.4f);
            yield return cs.Say(mn, "In her hand. 'M. A.' On every one.", mp * 0.95f, 0.9f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }
    }

    /// <summary>The courtroom: Graive judges the hero from the bench; Nyx sees Mother Severine through the arch to the
    /// Interrogation rooms and goes for her.</summary>
    public class TheCourtScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheCourtScene>("The Court"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 bench = At(K != null ? K.graiveAt : null, Arrive(ThroneStory.Law) + Vector3.forward * 16f);
            Vector3 heroP = Player.Hero.Current != null ? Player.Hero.Current.transform.position : bench - Vector3.forward * 9f;
            Vector3 fwd = bench - heroP; fwd.y = 0f; if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.forward; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 stand = bench - fwd * 8f;
            var hero = HeroActor(stand);
            var ezra = Ezra(stand - fwd * 1.4f - right * 1.6f);
            var nyx = Nyx(stand - fwd * 1.2f + right * 1.6f);
            var graive = Actor(ThroneLooks.Graive, "Lord Chancellor Graive", bench, Color.white, 1.05f);
            var sev = Actor(ThroneLooks.Severine, "Mother Severine", stand + right * 11f - fwd * 6f, Color.white);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, bench);
            Face(graive, stand); Face(sev, nyx.position);
            yield return null;
            StartCoroutine(cs.Shot(() => stand - fwd * 4f + Up(2.6f), () => stand - fwd * 3f + Up(2.4f), () => bench + Up(2f), () => bench + Up(2f), 42f, 36f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.0f);
            AudioDirector.Play(SfxKind.Thud, 0.9f, 1.3f, bench);   // the gavel
            yield return Cutscene.Wait(0.4f);
            AudioDirector.Play(SfxKind.Thud, 0.9f, 1.3f, bench);
            StartCoroutine(cs.Shot(() => bench - fwd * 3.5f + Up(2.4f) + right * 1.5f, () => bench - fwd * 3f + Up(2.3f) + right * 1.2f, () => graive.position + Up(1.6f), () => graive.position + Up(1.6f), 34f, 30f, 8f, 0.002f));
            yield return cs.Say("Lord Chancellor Graive", "This court is in session. The accused: four. I beg your pardon. Three.", 0.86f, 0.5f);
            yield return cs.Say("Lord Chancellor Graive", "Charged with treason, murder, and the destruction of a great deal of public property. How do you plead?", 0.86f, 0.4f);
            yield return cs.Say(heroName, "Come down here and find out.", HeroPitch, 0.4f);
            yield return cs.Say("Lord Chancellor Graive", "Noted. Guilty.", 0.86f, 0.6f);
            StartCoroutine(cs.Shot(() => nyx.position + right * 2f - fwd * 2f + Up(1.8f), () => nyx.position + right * 1.6f - fwd * 1.6f + Up(1.7f), () => sev.position + Up(1.5f), () => sev.position + Up(1.5f), 38f, 34f, 5f, 0.002f));
            AudioDirector.Play(SfxKind.ChainRattle, 0.6f, 0.9f, sev.position);
            yield return cs.Say("Nyx", "Mother Severine. She has a brand with my name on it.", NyxPitch, 0.3f);
            yield return cs.Say("Nyx", "I'd like to give it back.", NyxPitch, 0.5f);
            StartCoroutine(Walk(nyx, nyx.position, sev.position - right * 1.5f, 1.6f));
            yield return Cutscene.Wait(1.0f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }
    }

    /// <summary>Nyx and Mother Severine in the Interrogation rooms (20–40 s, shown after Graive falls).</summary>
    public class NyxAndSeverineScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<NyxAndSeverineScene>("Nyx and Severine"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 room = Arrive(ThroneStory.Law) + new Vector3(-12f, 0f, 2f);
            if (K != null && K.jurorPosts != null && K.jurorPosts.Length > 0 && K.graiveAt != null) room = K.graiveAt.position + new Vector3(-13f, 0f, -12f);
            var nyx = Nyx(room + Vector3.right * 2f);
            var sev = Actor(ThroneLooks.Severine, "Mother Severine", room - Vector3.right * 1.6f, Color.white);
            Face(nyx, sev.position); Face(sev, nyx.position);
            yield return null;
            Vector3 mid = (nyx.position + sev.position) / 2f;
            StartCoroutine(cs.Shot(() => mid + Vector3.forward * 4.6f + Up(2f), () => mid + Vector3.forward * 4f + Up(1.9f), () => mid + Up(1.3f), () => mid + Up(1.3f), 40f, 36f, 12f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return cs.Say("Mother Severine", "Little thief. The Pit should have kept you.", 0.92f, 0.3f);
            yield return cs.Say("Nyx", "It tried.", NyxPitch, 0.2f);
            // the chain whips; she's gone in smoke
            var sa = Anim(sev); if (sa != null) sa.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.ChainRattle, 1f, 1.1f, mid);
            yield return Cutscene.Wait(0.3f);
            VFX.SpellVfx.Burst(nyx.position + Up(1f), 1.2f, new Color(0.08f, 0.08f, 0.1f));
            AudioDirector.Play(SfxKind.Whisper, 0.6f, 1.4f, nyx.position);
            nyx.position = sev.position - sev.forward * 1.1f;
            Face(nyx, sev.position);
            yield return Cutscene.Wait(0.3f);
            var na = Anim(nyx); if (na != null) na.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.HitCrit, 0.9f, 1.3f, sev.position);
            VFX.SpellVfx.Impact(sev.position + Up(1.2f), Combat.DamageType.Necrotic, 0.8f, new Color(0.4f, 0.9f, 0.4f));
            yield return Cutscene.Wait(0.5f);
            Player.AnimCue.Fire(sev, Player.CutsceneMoves.DeathBack, "Die");
            AudioDirector.Play(SfxKind.Thud, 0.7f, 0.9f, sev.position);
            yield return Cutscene.Wait(0.8f);
            StartCoroutine(cs.Shot(() => nyx.position + Vector3.forward * 2.2f + Up(1.6f), () => nyx.position + Vector3.forward * 1.9f + Up(1.6f), () => nyx.position + Up(1.4f), () => nyx.position + Up(1.4f), 34f, 30f, 5f, 0.002f));
            AudioDirector.Play(SfxKind.Place, 0.6f, 0.9f, sev.position);   // the brand set down
            yield return cs.Say("Nyx", "Returned.", NyxPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }
    }

    // ===================================================================== Level 3, Magic

    /// <summary>Battle-mages come up from below: Ezra and Nyx hold the stairs, and the hero goes on alone (the user: Kestrel
    /// is the hero's own fight, then Mire).</summary>
    public class TheStairsScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheStairsScene>("The Stairs"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 top = Arrive(ThroneStory.Magic);
            Vector3 fwd = K != null && K.kestrelAt != null ? (K.kestrelAt.position - top) : Vector3.back; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(top + fwd * 2f);
            var ezra = Ezra(top - right * 1.2f);
            var nyx = Nyx(top + right * 1.2f);
            Face(hero, top + fwd * 10f); Face(ezra, top - fwd * 6f); Face(nyx, top - fwd * 6f);
            yield return null;
            StartCoroutine(cs.Shot(() => top + fwd * 5f + Up(2.4f) + right * 2f, () => top + fwd * 4.4f + Up(2.2f) + right * 1.6f, () => top + Up(1.4f), () => top + Up(1.4f), 40f, 36f, 9f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            AudioDirector.Play(SfxKind.StepStone, 0.8f, 0.9f, top - fwd * 6f);
            AudioDirector.Play(SfxKind.HitMagic, 0.6f, 0.8f, top - fwd * 6f);
            yield return cs.Say("Nyx", "Boots on the stairs. Robes, too. Battle-mages.", NyxPitch, 0.3f);
            yield return cs.Say("Ezra", "We've got the stairs. Go on — the girl with the lightning is up there, and the Archmagister behind her.", EzraPitch, 0.4f);
            yield return cs.Say(heroName, "Both of you. Don't do anything stupid.", HeroPitch, 0.3f);
            yield return cs.Say("Nyx", "Says the one going in alone. Don't die. I'd have to tell people.", NyxPitch, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }
    }

    /// <summary>Mire under the Observatory's dome, the stars turning (design part 4: violet crystal spells).</summary>
    public class TheObservatoryScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheObservatoryScene>("The Observatory"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 c = At(K != null ? K.mireAt : null, Arrive(ThroneStory.Magic) + Vector3.back * 16f);
            Vector3 heroP = Player.Hero.Current != null ? Player.Hero.Current.transform.position : c + Vector3.forward * 8f;
            Vector3 fwd = c - heroP; fwd.y = 0f; if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.back; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(c - fwd * 7f);
            var mire = Actor(ThroneLooks.Mire, "Archmagister Mire", c, Color.white);
            Face(hero, c); Face(mire, hero.position);
            yield return null;
            StartCoroutine(cs.Shot(() => c - fwd * 11f + Up(5f), () => c - fwd * 9f + Up(7f), () => c + Up(6f), () => c + Up(9f), 48f, 44f, 6f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 1.0f);
            yield return Cutscene.Wait(1.6f);
            StartCoroutine(cs.Shot(() => c - fwd * 3.6f + Up(1.8f) + right * 1.4f, () => c - fwd * 3.2f + Up(1.7f) + right * 1.1f, () => mire.position + Up(1.6f), () => mire.position + Up(1.6f), 34f, 30f, 10f, 0.002f));
            yield return cs.Say("Archmagister Mire", "Ah. The guest who walks in through walls. Saltreach's violet night, you remember it? That was mine.", 0.94f, 0.4f);
            yield return cs.Say("Archmagister Mire", "People are frightened of the crystals. They're only light, being patient.", 0.94f, 0.4f);
            VFX.SpellVfx.CastCharge(mire, Combat.DamageType.Spirit, 1.4f);
            AudioDirector.Play(SfxKind.Rumble, 0.6f, 1.5f, c);
            yield return cs.Say("Archmagister Mire", "Let me show you how patient.", 0.92f, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }
    }

    // ===================================================================== Level 4, the Throne

    /// <summary>Vane falls and begs: he was only the face. Nyx ties him to the throne's foot; the door behind it opens only
    /// for her clerks.</summary>
    public class TheFaceScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheFaceScene>("The Face"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 throne = At(K != null ? K.vaneAt : null, Arrive(ThroneStory.Throne) + Vector3.forward * 40f);
            Vector3 door = At(K != null ? K.sanctumDoor : null, throne + Vector3.forward * 5f);
            Vector3 fwd = door - throne; fwd.y = 0f; if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.forward; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var vane = Actor(ThroneLooks.Vane, "Aurelian Vane", throne, Color.white);
            var hero = HeroActor(throne - fwd * 3.2f);
            var ezra = Ezra(throne - fwd * 4f - right * 2f);
            var nyx = Nyx(throne - fwd * 3.6f + right * 2.2f);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, throne);
            Face(vane, hero.position);
            Player.AnimCue.Pose(vane, Player.CutsceneMoves.DeathBack, "Die");
            yield return null;
            StartCoroutine(cs.Shot(() => throne - fwd * 6f + Up(2.6f) + right * 3f, () => throne - fwd * 5f + Up(2.2f) + right * 2.4f, () => throne + Up(0.8f), () => throne + Up(0.8f), 40f, 36f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return cs.Say("Aurelian Vane", "Wait — wait! Don't! I'm not — I never decided anything!", 1.0f, 0.2f);
            yield return cs.Say("Aurelian Vane", "I read what they gave me. I signed what they put in front of me. I was the face! Only the face!", 1.02f, 0.4f);
            yield return cs.Say(heroName, "Then whose hand?", HeroPitch, 0.4f);
            StartCoroutine(cs.Shot(() => throne + right * 6f + Up(4f) - fwd * 4f, () => throne + right * 5f + Up(3.6f) - fwd * 3f, () => door + Up(1.6f), () => throne + Up(1f), 42f, 38f, 6f, 0.002f));
            yield return cs.Say("Aurelian Vane", "...Hers. She'll hear you. She hears everything in this hall.", 0.98f, 0.6f);
            AudioDirector.Play(SfxKind.ChainRattle, 0.5f, 1.3f, throne);
            yield return cs.Say("Nyx", "Sit. Stay.", NyxPitch, 0.4f);
            yield return cs.Say("Ezra", "And the door?", EzraPitch, 0.3f);
            yield return cs.Say("Aurelian Vane", "It opens for her clerks. Only her clerks.", 1.0f, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }
    }

    /// <summary>
    /// "The Clerk" (design: the crewmate and the way into her room). He opens the door behind the throne and goes in alone;
    /// the others hide by it. He reports, formally; she lets him talk, sees he is making it up, and burns him with the
    /// black flames — only ashes. They burst in. She walks out into the Throne Hall with the Sceptre of Shades: the pillars
    /// rise along the columns, her shield forms, and the shadows of ten old enemies come up out of the floor.
    /// </summary>
    public class TheClerkScene : KeepScene
    {
        public static void Play(System.Action next = null) { var s = Launch<TheClerkScene>("The Clerk"); s.then = next; }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            var host = K != null ? K.host : null;
            Vector3 door = At(K != null ? K.sanctumDoor : null, Arrive(ThroneStory.Throne) + Vector3.forward * 44f);
            Vector3 throne = At(K != null ? K.vaneAt : null, door - Vector3.forward * 5f);
            Vector3 fwd = door - throne; fwd.y = 0f; if (fwd.sqrMagnitude < 0.5f) fwd = Vector3.forward; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 desk = door + fwd * 5f;             // her room, past the door
            Vector3 hall = host != null ? host.MorwenPosition : throne - fwd * 6f;
            var hero = HeroActor(door - fwd * 1.2f + right * 2.2f);
            var ezra = Ezra(door - fwd * 1.6f - right * 2.2f);
            var nyx = Nyx(door - fwd * 2.2f + right * 3.2f);
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, door);
            var mate = Mate(door - fwd * 0.8f, door);
            var her = Actor(ThroneLooks.Morwen, "Morwen Aldane", desk + fwd * 1.2f, Color.white, 1.04f);
            Face(her, door);
            string mn = KeepCrewmate.Name; float mp = KeepCrewmate.Pitch; float hp = 0.9f;
            yield return null;
            // 1 — he unlocks it and goes in alone; they wait either side
            StartCoroutine(cs.Shot(() => door - fwd * 3.5f + Up(3.6f) + right * 5f, () => door - fwd * 3f + Up(3.2f) + right * 4.2f, () => door + Up(1.4f), () => door + Up(1.4f), 42f, 38f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            yield return cs.Say(mn, "Stay out of sight. If she asks, I'm alone. I'm always alone. I'm a clerk.", mp, 0.3f);
            AudioDirector.Play(SfxKind.Lever, 0.7f, 1.4f, door);
            yield return Cutscene.Wait(0.3f);
            AudioDirector.Play(SfxKind.DoorOpen, 0.9f, 0.7f, door);
            if (mate != null) yield return Walk(mate, mate.position, desk - fwd * 1.2f, 1.6f);
            // 2 — the report
            StartCoroutine(cs.Shot(() => desk - fwd * 3.6f + Up(1.8f) - right * 2f, () => desk - fwd * 3.2f + Up(1.7f) - right * 1.7f, () => desk + Up(1.4f), () => desk + Up(1.4f), 36f, 32f, 20f, 0.002f));
            yield return cs.Say(mn, "My lady. Clerk of the Archives, the second desk. A report on the... present situation.", mp, 0.4f);
            yield return cs.Say("Morwen Aldane", "Go on.", hp, 0.6f);
            yield return cs.Say(mn, "The Golden Gate has... held, my lady. The rebels are dispersed. The High Sovereign is in... good spirits.", mp, 0.5f);
            StartCoroutine(cs.Shot(() => her.position - fwd * 3.4f + Up(1.9f) + right * 1.8f, () => her.position - fwd * 3f + Up(1.85f) + right * 1.5f, () => her.position + Up(1.55f), () => her.position + Up(1.55f), 34f, 30f, 12f, 0.001f));
            yield return cs.Say("Morwen Aldane", "The High Sovereign is tied to the foot of his own throne. The Golden Gate is open.", hp, 0.4f);
            yield return cs.Say("Morwen Aldane", "And you smell of salt. Sailors never quite lose it.", hp, 0.5f);
            yield return cs.Say(mn, "My lady, I—", mp, 0.1f);
            yield return cs.Say("Morwen Aldane", "You're babbling.", hp * 0.97f, 0.2f);
            // 4 — the black flames
            VFX.SpellVfx.CastCharge(her, Combat.DamageType.Fire, 0.5f);
            yield return Cutscene.Wait(0.4f);
            if (mate != null)
            {
                Vector3 mp0 = mate.position;
                var fire = new GameObject("Black Fire").transform; fire.SetParent(actors, false); fire.position = mp0;
                ShadowForm.BlackFlames(fire, Vector3.zero, 0.5f, 1.6f, 90f);
                AudioDirector.Play(SfxKind.FireRoar, 1f, 0.9f, mp0);
                AudioDirector.Play(SfxKind.HurtHero, 0.8f, 0.7f, mp0);
                cs.Shake(0.3f);
                yield return Cutscene.Wait(1.2f);
                mate.gameObject.SetActive(false);
                ShadowForm.Burst(mp0 + Up(0.8f), 1.4f);
                VFX.SpellVfx.Burst(mp0 + Up(0.4f), 1.2f, new Color(0.25f, 0.24f, 0.22f));   // the ash
                AudioDirector.Play(SfxKind.Place, 0.4f, 0.6f, mp0);
                foreach (var ps in fire.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            // 5 — they burst in
            StartCoroutine(cs.Shot(() => door - fwd * 2f + Up(2.4f) - right * 3f, () => door + Up(2.6f) - right * 2.6f, () => desk + Up(1.2f), () => desk + Up(1.2f), 42f, 38f, 5f, 0.002f));
            StartCoroutine(Walk(hero, hero.position, door + fwd * 2f + right * 1.2f, 0.7f));
            StartCoroutine(Walk(ezra, ezra.position, door + fwd * 2f - right * 1.2f, 0.7f));
            StartCoroutine(Walk(nyx, nyx.position, door + fwd * 1.4f + right * 2.6f, 0.8f));
            yield return cs.Say("Ezra", "NO—", EzraPitch, 0.2f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Say("Morwen Aldane", "Ah. The ones who opened my gates.", hp, 0.5f);
            yield return cs.Say("Morwen Aldane", "You came all this way to stand in my hall. Then stand in it.", hp, 0.4f);
            // 6 — out into the Throne Hall; the sceptre, the pillars, the shield
            yield return cs.Fade(Color.black, 1f, 0.5f);
            her.position = hall; Face(her, hall - fwd * 10f);
            hero.position = hall - fwd * 14f; ezra.position = hall - fwd * 14.5f - right * 2f; nyx.position = hall - fwd * 14.2f + right * 2f;
            foreach (var a in new[] { hero, ezra, nyx }) Face(a, hall);
            ThroneProps.Hold(her, ThroneProps.Sceptre);
            StartCoroutine(cs.Shot(() => hall - fwd * 22f + Up(9f), () => hall - fwd * 20f + Up(11f), () => hall + Up(3f), () => hall + Up(5f), 52f, 48f, 9f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 0.6f);
            var ha = Anim(her); if (ha != null) ha.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.Whisper, 1f, 0.6f, hall);
            if (host != null) yield return host.RisePillars(1.6f); else yield return Cutscene.Wait(2.5f);
            var shield = ThroneProps.Shield(her, 1.8f);
            AudioDirector.Play(SfxKind.HitMagic, 0.9f, 0.5f, hall);
            yield return Cutscene.Wait(0.8f);
            // 7 — out of the shadows
            if (host != null)
                for (int i = 0; i < ShadowHostLogic.Count; i++)
                {
                    var def = host.shadows[i];
                    if (i == (int)ShadowKind.Apprentice && Romance.IsLira && host.apprenticeLira != null) def = host.apprenticeLira;
                    Vector3 p = host.spawnAt[i] != null ? host.spawnAt[i].position : host.PillarPosition(i);
                    ShadowForm.Burst(p + Up(0.4f), 2f);
                    ShadowActor(def, p, hero.position);
                    AudioDirector.Play(SfxKind.BossRoar, 0.3f, 0.6f + i * 0.04f, p);
                    yield return Cutscene.Wait(0.22f);
                }
            StartCoroutine(cs.Shot(() => hero.position - fwd * 5f + Up(6f) + right * 5f, () => hero.position - fwd * 4f + Up(5f) + right * 4f, () => hall + Up(1.5f), () => hall + Up(1.5f), 46f, 42f, 8f, 0.002f));
            yield return cs.Say("Nyx", "...Those are dead. I watched half of them die.", NyxPitch, 0.4f);
            yield return cs.Say("Morwen Aldane", "Nothing I keep stays dead.", hp, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.5f);
            if (shield != null) Destroy(shield);
        }
    }
}
