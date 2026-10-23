using System.Collections;
using Ashvale.Audio;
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
            hero.SetParent(ship, true);
            Face(hero, rail + ship.TransformDirection(Vector3.left) * 5f);
            Vector3 from = m.OnDeck(new Vector2(-1.0f, 12.0f));
            var buddy = Villager(name, from, cloth);
            buddy.SetParent(ship, true);
            // what he carries across his shoulders: a canvas bundle with an iron box and a barrel lashed in
            var bundle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bundle.GetComponent<Collider>());
            bundle.transform.SetParent(buddy, false); bundle.transform.localPosition = new Vector3(0f, 1.25f, -0.35f); bundle.transform.localScale = new Vector3(0.9f, 0.7f, 0.5f);
            bundle.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.55f, 0.42f) };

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
            Destroy(bundle);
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
            Vector3 stand = at + (buddy.position - at).normalized * 1.3f; stand.y = at.y;
            float dist = Vector3.Distance(buddy.position, stand);
            StartCoroutine(Walk(buddy, buddy.position, stand, Mathf.Max(0.8f, dist / 2.4f)));
            // from the side of his approach (not over his shoulder): him and the thing going up, both in frame
            Vector3 app = at - stand; app.y = 0f; app = app.sqrMagnitude > 0.01f ? app.normalized : ship.forward;
            Vector3 side = Vector3.Cross(Vector3.up, app);
            Vector3 toMiddle = ship.position - at; toMiddle.y = 0f;
            if (Vector3.Dot(side, toMiddle) < 0f) side = -side;   // the camera stands toward the middle of the deck, looking out at them
            System.Func<Vector3> eye = () => at + side * 4.6f + app * 0.6f + Vector3.up * 2.6f;
            System.Func<Vector3> look = () => at + Vector3.up * 0.8f;
            yield return cs.Shot(eye, eye, look, look, 40f, 38f, Mathf.Max(0.8f, dist / 2.4f), 0f);
            Face(buddy, at);
            for (int i = 0; i < 2; i++) { var a = buddy.GetComponent<Player.CharacterAnimator>(); if (a != null) a.Interact(); yield return Cutscene.Wait(0.45f); }
            if (thing != null) StartCoroutine(Grow(thing, 0.7f));
            yield return cs.Say(name, line, pitch, 1.1f);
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
}
