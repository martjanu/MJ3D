using System.Collections;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Ghost;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter IV opens: the morning after. The galleon sails on through a fog so thick there's nothing past her rails,
    /// under a sky that never gets brighter than dusk. The last sailor of the Kittiwake drags his bundle up the deck and
    /// makes camp — the tent, the galley's mana roaster, the water filter: he grabbed them the moment the fishmen's
    /// champion came over the rail. Then he goes to the rail to fish.
    /// </summary>
    public class GhostIntroCutscene : StoryScene
    {
        public static void Play() => Launch<GhostIntroCutscene>("Adrift");

        static GhostShipManager M => GhostShipManager.Current;
        Player.Hero hiddenHero;
        GameObject hiddenBuddy;

        protected override IEnumerator Run()
        {
            yield return null;
            var m = M;
            if (m == null || m.Ship == null) yield break;
            var ship = m.Ship.transform;
            // the live hero and the live sailor step aside; their actors play
            hiddenHero = Player.Hero.Current;
            if (hiddenHero != null) hiddenHero.gameObject.SetActive(false);
            if (m.Buddy != null) { hiddenBuddy = m.Buddy.gameObject; hiddenBuddy.SetActive(false); }
            m.ShowCamp(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.GhostShip;
            StartCoroutine(cs.Fade(Color.black, 0f, 2.2f));

            string name = m.BuddyDef != null ? m.BuddyDef.displayName : "Jory";
            Color cloth = m.BuddyDef != null ? m.BuddyDef.bodyColor : new Color(0.55f, 0.16f, 0.12f);
            float pitch = Pitch(m.BuddyDef != null ? m.BuddyDef.id : "npc_c4_jory");
            Vector3 rail = m.OnDeck(GhostShipManager.HeroRail);
            var hero = HeroActor(rail);
            Carry(hero, ship);
            Face(hero, rail + ship.TransformDirection(Vector3.left) * 5f);
            Vector3 from = m.OnDeck(new Vector2(-1.0f, 12.0f));
            var buddy = Villager(name, from, cloth);
            Carry(buddy, ship);
            // what he carries across his shoulders: a canvas bundle with an iron box and a barrel lashed in
            var bundle = CutsceneProps.Bundle(buddy);
            if (bundle == null)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cube.GetComponent<Collider>());
                cube.transform.SetParent(buddy, false); cube.transform.localScale = new Vector3(0.9f, 0.7f, 0.5f);
                cube.GetComponent<Renderer>().sharedMaterial = new Material(Core.ShaderLibrary.Lit) { color = new Color(0.62f, 0.55f, 0.42f) };
                bundle = cube.transform;
            }
            bundle.localPosition = new Vector3(0f, 1.25f, -0.35f);

            // 1 — the galleon in the fog: nothing past her rails, and she sails on
            Vector3 wideFrom = ship.TransformPoint(new Vector3(-26f, 9f, -38f)), wideTo = ship.TransformPoint(new Vector3(-22f, 8f, -22f));
            Vector3 mid = ship.TransformPoint(new Vector3(0f, 6f, 0f));
            yield return cs.Shot(() => wideFrom, () => wideTo, () => mid, () => mid + Vector3.up * 1f, 44f, 40f, 6.5f, 0.002f);

            // 2 — you, at her rail, looking into it
            System.Func<Vector3> heroFace = () => Head(hero) + hero.forward * 3.4f + hero.right * 1.1f + Vector3.up * 0.3f;
            Vector3 hh = Head(hero);
            yield return cs.Shot(heroFace, heroFace, () => hh, () => hh, 36f, 33f, 0.6f, 0.003f);
            yield return cs.Say(heroName, "No wind in her rags. Nobody at the wheel. And still she sails.", HeroPitch, 1.2f);
            yield return cs.Say(heroName, "Fog in every direction. You can't even see the water from here.", HeroPitch, 1.0f);

            // 3 — he comes up the deck under his bundle
            Vector3 near = m.OnDeck(new Vector2(-3.0f, -1.6f));
            StartCoroutine(Walk(buddy, from, near, 4.2f));
            System.Func<Vector3> twoEye = () => (Head(hero) + Head(buddy)) * 0.5f + ship.TransformDirection(new Vector3(5.5f, 3.2f, -3.0f));
            System.Func<Vector3> twoLook = () => (Head(hero) + Head(buddy)) * 0.5f;
            StartCoroutine(TurnTo(hero, near, 0.8f, 2.6f));
            yield return cs.Shot(twoEye, twoEye, twoLook, twoLook, 42f, 40f, 4.4f, 0f);
            Face(buddy, hero.position);
            yield return cs.Say(name, N("{name}! Still in one piece? Good. Sit — I've got this."), pitch, 0.9f);
            yield return cs.Say(name, "When that champion of theirs came over the rail, I knew how the night would end. So while you lot fought, I grabbed what I could carry.", pitch, 1.4f);

            // 4 — the camp goes up: tent, roaster, filter
            yield return Make(buddy, m.Tent, GhostShipManager.TentSpot, ship, name, pitch,
                "A tent — salt-stiff, but it keeps the fog off.");
            yield return Make(buddy, m.Roaster, GhostShipManager.RoasterSpot, ship, name, pitch,
                "Old Pim's mana roaster. No fire, no smoke: charge it with a bit of mana and it roasts whatever you put in. I'd not light a fire on this hulk anyway.");
            Destroy(bundle.gameObject);
            yield return Make(buddy, m.Filter, GhostShipManager.FilterSpot, ship, name, pitch,
                "And the galley's water filter. Seawater in the top, something you can drink out of the tap. Slowly.");

            // 5 — and then he'll fish
            Vector3 fish = m.OnDeck(GhostShipManager.FishSpot);
            Face(buddy, hero.position);
            Vector3 bh = Head(buddy);
            yield return cs.Shot(() => bh + buddy.forward * 3.6f + buddy.right * -1.0f + Vector3.up * 0.3f, () => bh + buddy.forward * 3.2f + buddy.right * -0.9f + Vector3.up * 0.3f, () => bh, () => bh, 36f, 34f, 0.5f, 0.003f);
            yield return cs.Say(name, "We'll not starve. I'll fish off the starboard rail — the fog brings them up, if nothing else. Come by once a day and you'll have your share.", pitch, 1.3f);
            yield return cs.Say(heroName, "Thank you.", HeroPitch, 0.8f);
            yield return cs.Say(name, "Thank me if we ever see land.", pitch, 1.0f);
            StartCoroutine(Walk(buddy, buddy.position, fish, 3.2f));
            Vector3 high = ship.TransformPoint(new Vector3(-12f, 16f, -16f));
            yield return cs.Shot(() => high, () => high + Vector3.up * 2f, () => mid, () => mid, 46f, 44f, 3.6f, 0.002f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        /// <summary>He walks to the spot, works at it a moment, and the thing stands there (grows up out of the deck).</summary>
        IEnumerator Make(Transform buddy, GameObject thing, Vector2 spot, Transform ship, string name, float pitch, string line)
        {
            var m = M;
            Vector3 at = m.OnDeck(spot);
            // he stands clear of the thing he's putting up: its own footprint (the tent is wide, the barrel isn't) plus a step
            float reach = 0.6f;
            if (thing != null) foreach (var r in thing.GetComponentsInChildren<Renderer>(true)) reach = Mathf.Max(reach, Mathf.Max(r.bounds.extents.x, r.bounds.extents.z));
            Vector3 stand = at + (buddy.position - at).normalized * (reach + 2.0f); stand.y = at.y;   // a good step back: the thing never hides him
            float dist = Vector3.Distance(buddy.position, stand);
            StartCoroutine(Walk(buddy, buddy.position, stand, Mathf.Max(0.8f, dist / 2.4f)));
            // from the side of his approach (not over his shoulder): him and the thing going up, both in frame
            Vector3 app = at - stand; app.y = 0f; app = app.sqrMagnitude > 0.01f ? app.normalized : ship.forward;
            Vector3 side = Vector3.Cross(Vector3.up, app);
            Vector3 toMiddle = ship.position - at; toMiddle.y = 0f;
            if (Vector3.Dot(side, toMiddle) < 0f) side = -side;   // the camera stands toward the middle of the deck, looking out at them
            // the camera off to the side of the pair, swung 20° toward him: both side by side in frame, the thing never between
            Vector3 pair = (at + stand) * 0.5f;
            Vector3 camDir = (side * 0.94f - app * 0.34f).normalized;
            System.Func<Vector3> eye = () => pair + camDir * (4.4f + reach) + Vector3.up * 2.4f;
            System.Func<Vector3> look = () => pair + Vector3.up * 0.9f;
            yield return cs.Shot(eye, eye, look, look, 40f, 38f, Mathf.Max(0.8f, dist / 2.4f), 0f);
            // he works facing the thing, and keeps facing it while he talks about it
            cs.StopFacing(buddy);
            cs.SpeakersKeepFacing = true;
            Face(buddy, at);
            for (int i = 0; i < 2; i++)
            {
                var a = buddy.GetComponent<Player.CharacterAnimator>(); if (a != null) a.Interact();
                AudioDirector.Play(i == 0 ? SfxKind.Pickup : SfxKind.Place, 0.9f, Random.Range(0.9f, 1.05f), at);   // unlashing it, setting it on the deck
                yield return Cutscene.Wait(0.45f);
            }
            if (thing != null) StartCoroutine(Grow(thing, 0.7f));
            yield return cs.Say(name, line, pitch, 1.1f);
            cs.SpeakersKeepFacing = false;
        }

        IEnumerator Grow(GameObject thing, float seconds)
        {
            foreach (var r in thing.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            var t = thing.transform;
            Vector3 full = t.localScale;
            for (float x = 0f; x < 1f; x += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, x);
                t.localScale = new Vector3(full.x, full.y * Mathf.Max(0.05f, k), full.z);
                yield return null;
            }
            t.localScale = full;
            VFX.SpellVfx.Burst(t.position + Vector3.up * 0.2f, 1.2f, new Color(0.7f, 0.7f, 0.68f));
            AudioDirector.Play(SfxKind.Thud, 0.7f, 1.1f, t.position);   // it stands, its weight on the boards
            AudioDirector.Play(SfxKind.Place, 1f, 0.85f, t.position);
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            if (hiddenHero != null) hiddenHero.gameObject.SetActive(true);
            foreach (var h in FindObjectsByType<Player.Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None)) h.gameObject.SetActive(true);
            if (hiddenBuddy != null) hiddenBuddy.SetActive(true);
            var m = M;
            if (m == null) return;
            foreach (var g in new[] { m.Tent, m.Roaster, m.Filter }) if (g != null) g.transform.localScale = Vector3.one;
            var hero = Player.Hero.Current;
            if (hero != null) { World.GameSession.PlaceHero(m.OnDeck(GhostShipManager.ArrivalSpot), 0f); }
            m.CampMade();
        }
    }

    /// <summary>
    /// Chapter IV: the survivor has had nothing to eat — he sways at the rail, the rod slips out of his hands and he
    /// goes down (or, if it happened while you were below, you find him lying there). Two hours: feed him, or he dies.
    /// </summary>
    public class BuddyFaintCutscene : StoryScene
    {
        bool live; int minutes;

        public static void Play(bool live, int minutesLeft)
        {
            var c = Launch<BuddyFaintCutscene>("He Collapses");
            c.live = live; c.minutes = minutesLeft;
        }

        static GhostShipManager M => GhostShipManager.Current;
        Player.Hero hidden;
        BuddyFisher fisher;

        protected override IEnumerator Run()
        {
            yield return null;
            var m = M;
            if (m == null || m.Buddy == null) yield break;
            var b = m.Buddy.transform;
            fisher = b.GetComponent<BuddyFisher>();
            hidden = Player.Hero.Current;
            if (hidden != null) hidden.gameObject.SetActive(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.GhostShip;
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            string name = m.BuddyName;
            float pitch = Pitch(m.BuddyDef != null ? m.BuddyDef.id : "npc_c4_jory");
            Vector3 head = Head(b);
            Vector3 side = b.right * 3.6f + b.forward * 1.4f + Vector3.up * 0.9f;   // off his shoulder, out over the rail
            if (live)
            {
                if (fisher != null) fisher.Lying = false;
                yield return cs.Shot(() => head + side, () => head + side * 0.85f, () => head, () => head, 38f, 34f, 1.4f, 0.003f);
                yield return cs.Say(name, "Ugh... the deck's tilting. Is the deck tilting? I'm all right. I just need to sit a—", pitch, 1.0f);
                // he goes down in front of us: sways, the knees go, back onto the deck (the camera pulls back to see all of him)
                Vector3 body = b.position + Vector3.up * 0.8f;
                StartCoroutine(cs.Shot(() => head + side, () => body + side * 1.25f + Vector3.up * 0.6f, () => head, () => body, 34f, 40f, 1.9f, 0.003f));
                if (fisher != null) yield return fisher.Faint();
                else AudioDirector.Play(SfxKind.Thud, 0.8f, 0.8f, b.position);
                Vector3 low = b.position + Vector3.up * 0.3f;
                yield return cs.Shot(() => low + side * 0.9f + Vector3.up * 1.6f, () => low + side * 0.7f + Vector3.up * 1.2f, () => low, () => low, 40f, 36f, 2.2f, 0.004f);
            }
            else
            {
                if (fisher != null) fisher.Lying = true;
                Vector3 low = b.position + Vector3.up * 0.3f;
                yield return cs.Shot(() => low + side + Vector3.up * 2.4f, () => low + side * 0.8f + Vector3.up * 1.6f, () => low, () => low, 42f, 36f, 2.6f, 0.003f);
            }
            int h = Mathf.Max(1, Mathf.CeilToInt(minutes / 60f));
            yield return cs.Say(heroName, live ? name + "! ...He's out cold. Grey as the fog." : name + "? He's lying by the rail, grey-faced, barely breathing.", HeroPitch, 1.0f);
            yield return cs.Say(heroName, "He hasn't eaten. If I don't get food into him in the next " + (h == 1 ? "hour" : h + " hours") + ", he won't wake up at all.", HeroPitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            if (fisher != null) fisher.Lying = true;
            if (hidden != null) hidden.gameObject.SetActive(true);
            UIMessageEvent.Warn((M != null ? M.BuddyName : "He") + " has collapsed by the rail. Feed him — talk to him with food in your bag.");
            // an autosave right here (2026-10-28): if he dies unfed, his death sends you back to the last save — this
            // moment, with the whole two hours to feed him again (the gallery saves nothing)
            if (!CutsceneGallery.Testing && hidden != null) hidden.StartCoroutine(SaveHere());
        }

        static IEnumerator SaveHere()
        {
            yield return null;   // the hero back in play and the scene closed
            var s = World.GameSession.Current;
            if (s == null) yield break;
            if (s.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.8f, 0.85f, 0.9f));
            else Debug.LogWarning("[Ashvale] The autosave after the collapse didn't happen: " + s.SaveBlockedReason());
        }
    }

    /// <summary>
    /// Chapter IV: nobody fed him. A short, quiet scene by his body — and without him there is no getting off this ship:
    /// it counts as your own death (back to the last save, with at least half an hour left to get food into him).
    /// </summary>
    public class BuddyDeathCutscene : StoryScene
    {
        public static void Play() => Launch<BuddyDeathCutscene>("Alone");

        static GhostShipManager M => GhostShipManager.Current;
        Player.Hero hidden;

        protected override IEnumerator Run()
        {
            yield return null;
            var m = M;
            if (m == null || m.Buddy == null) yield break;
            var b = m.Buddy.transform;
            var fisher = b.GetComponent<BuddyFisher>();
            if (fisher != null) fisher.Lying = true;
            hidden = Player.Hero.Current;
            Vector3 from = hidden != null ? hidden.transform.position : b.position + b.right * 3f;
            if (hidden != null) hidden.gameObject.SetActive(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.GhostShip;
            StartCoroutine(cs.Fade(Color.black, 0f, 1.6f));
            string name = m.BuddyName;
            Vector3 body = b.position;
            Vector3 kneel = body + (from - body).normalized * 1.1f; kneel.y = body.y;
            var hero = HeroActor(kneel);
            Carry(hero, m.Ship != null ? m.Ship.transform : null);
            Face(hero, body);
            Vector3 low = body + Vector3.up * 0.4f;
            Vector3 eye = low + Vector3.Cross(Vector3.up, (body - kneel).normalized) * 3.2f + Vector3.up * 1.8f;
            yield return cs.Shot(() => eye, () => eye + Vector3.up * 0.4f, () => low, () => low, 40f, 36f, 2.4f, 0.002f);
            yield return cs.Say(heroName, name + "? ..." + name + "!", HeroPitch, 1.0f);
            yield return cs.Say(heroName, "Cold. He's been gone a while.", HeroPitch, 1.2f);
            Vector3 high = body + Vector3.up * 14f + (from - body).normalized * 6f;
            yield return cs.Shot(() => high, () => high + Vector3.up * 4f, () => low, () => low, 46f, 50f, 3.4f, 0.001f);
            yield return cs.Say(heroName, "Nobody to fish. Nobody who'd been aboard her... I'll never get off this ship alone.", HeroPitch, 1.6f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            if (hidden != null) hidden.gameObject.SetActive(true);
            var hero = Player.Hero.Current;
            if (!CutsceneGallery.Testing) BuddyLife.MercyAfterReload = true;
            UIMessageEvent.Warn("Without him there's no way off this ship. It ends here.");
            if (hero != null && hero.IsAlive && !CutsceneGallery.Testing) hero.Damageable.Kill();
        }
    }
}
