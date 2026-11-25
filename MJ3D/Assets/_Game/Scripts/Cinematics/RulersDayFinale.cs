using System.Collections;
using Ashvale.Audio;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter V, Act 4 — the fall (ashvale-chapter5-story.md, "Act 4" and "Act 4 details"). Mid-final, with Rennick
    /// down to half his health, the arena's great gate bursts and Ezra Holloway walks in, chains still on his wrists.
    /// Rennick goes for him and is thrown into the wall (he lives). Ezra climbs to the Governor's box; Lady Seraphine
    /// Dorr dies (we see the blow land, not the wound). He turns to the hero in front of the whole arena: "Thank you for
    /// freeing me, friend." A teleport circle opens under him and he is gone. The stands turn on the hero; the guards
    /// come over the barrier: the chase begins (City.RulersDay.ChaseBegins).
    /// </summary>
    public class EzraAttackCutscene : RulersDayScene
    {
        /// <summary>How far back the DeathFlyBack clip itself carries the body (measured on the clip).</summary>
        const float FlyBackReach = 0.5f;

        public static void Play() => Launch<EzraAttackCutscene>("The Fall");
        const string GuardCaptain = "Captain of the Watch";

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 c = City.Duels.ArenaCenter;
            Vector3 gateDir = ArenaGateDir;   // the gap in the north wall: the great gate
            Vector3 side = Vector3.Cross(Vector3.up, gateDir);
            Vector3 heroAt = Ground(c - side * 3f), renAt = Ground(c + side * 3f), gate = Ground(c + gateDir * 8.5f);
            Vector3 boxAt = ArenaWallTop(-gateDir);   // the Governor's box, on the wall across from the gate
            ClearStage(c, 0f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Siege;

            var hero = HeroActor(heroAt); Face(hero, renAt);
            var ren = Actor("V5_rennick", "Rennick Hale", renAt, Color.white); Face(ren, heroAt);
            var lady = Actor("V5_governor", GovernorSpeechCutscene.Governor, boxAt, Color.white); Face(lady, c);
            var guards = new System.Collections.Generic.List<Transform>();
            foreach (float x in new[] { -1.4f, 1.4f }) { var g = Actor("V5_guard", "City Guard", boxAt + side * x + (boxAt - new Vector3(c.x, boxAt.y, c.z)).normalized * 0.5f, Color.white); Face(g, c); guards.Add(g); }
            var ezra = Ch4End.Stand(Ch4End.EzraDef, actors, gate + gateDir * 1.9f, c);
            float ep = Pitch(Ch4End.EzraId), rp = Pitch("npc_c5_rennick"), lp = Pitch("npc_c5_governor");

            // 1 — Rennick staggers; the great gate booms
            StartCoroutine(cs.Shot(() => Vector3.Lerp(heroAt, renAt, 0.5f) - gateDir * 6f + Vector3.up * 2.4f, () => Vector3.Lerp(heroAt, renAt, 0.5f) - gateDir * 5f + Vector3.up * 2.2f,
                                   () => Head(ren, 1.1f), () => Head(ren, 1.1f), 44f, 40f, 4f, 0.003f));
            yield return cs.Say("Rennick Hale", "Good — good! Again—", rp, 0.4f);
            for (int i = 0; i < 2; i++) { AudioDirector.Play(SfxKind.Thud, 1f, 0.6f, gate); cs.Shake(0.5f); yield return Cutscene.Wait(0.9f); }
            // 2 — it bursts, and he walks in out of the dust
            AudioDirector.Play(SfxKind.Collapse, 1f, 1f, gate);
            cs.Shake(0.9f);
            for (int i = 0; i < 6; i++) VFX.SpellVfx.Burst(gate + side * Random.Range(-2f, 2f) + Vector3.up * Random.Range(0.5f, 2.5f), 2f, new Color(0.75f, 0.68f, 0.55f));
            if (ezra != null)
            {
                StartCoroutine(Walk(ezra, ezra.position, gate - gateDir * 1.5f, 2.6f));
                StartCoroutine(cs.Shot(() => gate - gateDir * 7f + side * 2.5f + Vector3.up * 1.6f, () => gate - gateDir * 6f + side * 2f + Vector3.up * 1.5f,
                                       () => Head(ezra, 1.2f), () => Head(ezra, 1.2f), 44f, 38f, 4f, 0.004f));
            }
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say("A voice in the stands", "That's — that's the Sword! The Sword of the Three!", 1.1f, 0.5f);
            // 3 — Rennick goes for him and is thrown into the wall
            if (ezra != null)
            {
                Vector3 meet = Vector3.Lerp(renAt, ezra.position, 0.7f);
                StartCoroutine(cs.Shot(() => meet - side * 6f + Vector3.up * 2f, () => meet - side * 5f + Vector3.up * 2f, () => meet + Vector3.up, () => meet + Vector3.up, 46f, 44f, 3f, 0.003f));
                yield return cs.Say("Rennick Hale", "Not in my arena!", rp, 0.2f);
                yield return Walk(ren, renAt, meet, 0.6f);
                AudioDirector.Play(SfxKind.HitCrit, 1f, 0.8f, meet);
                Vector3 wall = Ground(c + side * 7.5f);   // the foot of the arena wall (its inner face is 8 m out)
                // thrown back off his feet (the cutscene moves: the body flies and lands on its back, the clip carrying
                // its last FlyBackReach metres), or spun through the air on an older body
                bool moves = Player.AnimCue.HasState(ren, Player.CutsceneMoves.DeathFlyBack);
                Vector3 land = moves ? wall + (meet - wall).normalized * FlyBackReach : wall;
                if (moves) { Face(ren, meet + (meet - wall)); Player.AnimCue.Fire(ren, Player.CutsceneMoves.DeathFlyBack); }
                for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.5f;
                    ren.position = Vector3.Lerp(meet, land, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * (moves ? 0.6f : 1.4f);
                    if (!moves) ren.Rotate(0f, 0f, Time.unscaledDeltaTime * 300f, Space.Self);
                    yield return null;
                }
                AudioDirector.Play(SfxKind.Thud, 1f, 0.7f, wall); cs.Shake(0.5f);
                ren.position = land;
                if (!moves) ren.rotation = Quaternion.LookRotation(c - wall) * Quaternion.Euler(-80f, 0f, 0f);   // down against the wall, alive
                yield return Cutscene.Wait(0.8f);
                // 4 — up to the Governor's box
                yield return cs.Say("Lady Seraphine Dorr", "Guards! GUARDS!", lp, 0.3f);
                Vector3 from = ezra.position;
                StartCoroutine(cs.Shot(() => boxAt + (c - boxAt).normalized * 7f + Vector3.up * 1.2f, () => boxAt + (c - boxAt).normalized * 6f + Vector3.up * 1.4f,
                                       () => Head(lady), () => Head(lady), 44f, 40f, 4.5f, 0.003f));
                for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 1.1f;
                    ezra.position = Vector3.Lerp(from, boxAt + (c - boxAt).normalized * 0.9f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 3f;
                    Face(ezra, boxAt);
                    yield return null;
                }
                AudioDirector.Play(SfxKind.Thud, 1f, 0.9f, boxAt);
                foreach (var g in guards) { if (g == null) continue; AudioDirector.Play(SfxKind.HitPhysical, 0.9f, 0.8f, g.position); g.position += (g.position - ezra.position).normalized * 1.2f; if (Player.AnimCue.HasState(g, Player.CutsceneMoves.KnockDown)) Player.AnimCue.Fire(g, Player.CutsceneMoves.KnockDown); else g.rotation *= Quaternion.Euler(-75f, 0f, 0f); }
                yield return Cutscene.Wait(0.5f);
                yield return cs.Say(Ch4End.Ezra, "Seraphine Dorr. You signed the order that sealed me under the sea.", ep, 0.6f);
                yield return cs.Say("Lady Seraphine Dorr", "You — you were never supposed to—", lp, 0.2f);
                // the blow lands; the camera turns away to the stands
                AudioDirector.Play(SfxKind.HitCrit, 1f, 0.6f, boxAt);
                cs.Shake(0.4f);
                StartCoroutine(cs.Shot(() => c + Vector3.up * 3f - gateDir * 2f, () => c + Vector3.up * 3.2f - gateDir * 2.5f,
                                       () => boxAt + side * 6f + Vector3.up * 2f, () => boxAt + side * 7f + Vector3.up * 2.5f, 50f, 46f, 3f, 0.004f));
                AudioDirector.Play(SfxKind.Wail, 0.7f, 1.3f);
                yield return Cutscene.Wait(1.4f);
                if (Player.AnimCue.HasState(lady, Player.CutsceneMoves.DeathBack)) Player.AnimCue.Fire(lady, Player.CutsceneMoves.DeathBack);
                else { lady.rotation = lady.rotation * Quaternion.Euler(-85f, 0f, 0f); lady.position += Vector3.down * 0.2f; }
                // 5 — he turns to the hero, in front of everyone
                StartCoroutine(cs.Shot(() => Head(ezra, 1.2f) + (heroAt - ezra.position).normalized * 3.2f + Vector3.up * 0.2f, () => Head(ezra, 1.2f) + (heroAt - ezra.position).normalized * 2.8f,
                                       () => Head(ezra, 1.1f), () => Head(ezra, 1.1f), 40f, 36f, 6f, 0.002f));
                Face(ezra, heroAt);
                yield return Cutscene.Wait(0.8f);
                yield return cs.Say(Ch4End.Ezra, "Thank you for freeing me, friend.", ep, 1.4f);
                StartCoroutine(cs.Shot(() => Head(hero, 1.3f) + (ezra.position - heroAt).normalized * 2.4f, () => Head(hero, 1.3f) + (ezra.position - heroAt).normalized * 2.0f,
                                       () => Head(hero, 1.1f), () => Head(hero, 1.1f), 38f, 34f, 2.5f, 0.002f));
                yield return cs.Say(heroName, "...No — wait—", HeroPitch, 0.8f);
                // 6 — the circle, and he is gone
                var circle = VioletCircle(actors, ezra.position, 2.6f);
                StartCoroutine(cs.Shot(() => boxAt + (c - boxAt).normalized * 8f + Vector3.up * 2f, () => boxAt + (c - boxAt).normalized * 7f + Vector3.up * 2.2f,
                                       () => ezra.position + Vector3.up, () => ezra.position + Vector3.up * 1.5f, 46f, 42f, 3f, 0.003f));
                AudioDirector.Play(SfxKind.Sting, 0.8f, 1.2f, ezra.position);
                for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime) { circle.transform.Rotate(0f, 0f, Time.unscaledDeltaTime * 240f, Space.Self); yield return null; }
                VFX.SpellVfx.Burst(ezra.position + Vector3.up, 3f, new Color(0.7f, 0.4f, 1f));
                ezra.gameObject.SetActive(false);
                Destroy(circle);
                yield return Cutscene.Wait(1.0f);
            }
            // 7 — the stands turn on the hero
            StartCoroutine(cs.Shot(() => heroAt + gateDir * 5f + Vector3.up * 2.4f, () => heroAt + gateDir * 4f + Vector3.up * 2f,
                                   () => Head(hero, 1.1f), () => Head(hero, 1.1f), 46f, 40f, 4f, 0.004f));
            yield return cs.Say("A voice in the stands", "Freed him? FREED him?!", 1.2f, 0.3f);
            yield return cs.Say(GuardCaptain, N("Seize the champion's opponent! In the name of the Governor — take {him} alive!"), 0.8f, 0.6f);
            yield return Cutscene.Wait(0.4f);
        }

        /// <summary>A point at the top of the stands: straight down onto whatever is there.</summary>
        static Vector3 StandTop(Vector3 p) => Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : Ground(p);

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            RestoreStage();
            if (!CutsceneGallery.Testing) City.RulersDay.EzraAttacked();
        }
    }
    /// <summary>
    /// "Taken" (Chapter V, Act 4 — the end of the chase; rewritten for backlog 56, 2026-11-08): down the last ladder
    /// into the alley behind the roofs, a locked gate at its end — and a key turns on the far side: Captain Brannick
    /// Hask is standing in it. The hero turns back; the Watch fills the open end and one more comes down the ladder.
    /// He tries to break through and is brought down; Hask (an honest soldier: no gloating, just the law) has him
    /// chained wrists and ankles, the gear, the bag and the purse go to the Watch (<see cref="City.RulersDay.Captured"/>).
    /// He's marched to the prisoners' cart in the street and it rolls off to the Pit — Chapter VI opens in that cart.
    /// Next morning the hero's wanted posters are pasted over the festival banners.
    /// </summary>
    public class CaptureCutscene : RulersDayScene
    {
        public const string Hask = "Captain Brannick Hask";
        public static void Play() => Launch<CaptureCutscene>("Taken");
        GameObject wantedShown;

        static string HaskVisual => Resources.Load<GameObject>("Visuals/V5_hask") != null ? "V5_hask" : "V5_guard";

        protected override IEnumerator Run()
        {
            yield return null;
            var route = City.CityChase.Route();
            Vector3 end = route.Count > 0 ? route[route.Count - 1] : (Player.Hero.Current != null ? Player.Hero.Current.transform.position : StatueAt);
            Vector3 from = route.Count > 1 ? route[route.Count - 2] : end - Vector3.forward * 10f;
            Vector3 fwd = end - from; fwd.y = 0f; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            end = Ground(end);
            ClearStage(end, 25f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Siege;

            // the dead end (VellmarkAct4): the alley behind the roofs, a locked gate at its west end. The hero comes
            // down the ladder and runs for the gate; Hask's men come in at the alley's open end and down the ladder.
            Vector3 heroAt = end, gateAt = end + fwd * 1.4f;
            var haskSpot = GameObject.Find("Spot vm_chase_hask");
            Vector3 haskFrom = haskSpot != null ? haskSpot.transform.position : end - fwd * 12f;
            Vector3 ladderFoot = Ground(from);
            var hero = HeroActor(heroAt - fwd * 4f); Face(hero, gateAt);
            // backlog 56: Hask waits on the far side of the gate. When the hero gets there, a key turns and the captain is in it.
            Vector3 beyond = Ground(gateAt + fwd * 2.4f);
            var hask = Actor(HaskVisual, Hask, beyond, Color.white);
            Face(hask, heroAt);
            var guards = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var g = Actor("V5_guard", "City Guard " + i, Ground(haskFrom - fwd * (1.4f + i * 1.2f) + side * ((i - 1f) * 0.9f)), Color.white);
                Face(g, heroAt); guards.Add(g);
            }
            var gateGuard = Actor("V5_guard", "City Guard 4", Ground(beyond + fwd * 1.2f + side * 0.9f), Color.white); Face(gateGuard, heroAt);
            // the one who followed over the roofs, halfway down the ladder (its top is marked on the roofs' link)
            Vector3 ladderTop = ladderFoot + Vector3.up * 5.5f;
            if (City.ChaseRoofs.Current != null && City.ChaseRoofs.Current.links != null)
            {
                float bd = float.MaxValue;
                foreach (Transform l in City.ChaseRoofs.Current.links.transform)
                    if (l.name == "Ladder" && l.Find("Top") is Transform top && Vector3.Distance(top.position, ladderFoot) < bd) { bd = Vector3.Distance(top.position, ladderFoot); ladderTop = top.position; }
            }
            Vector3 toWall = ladderTop - ladderFoot; toWall.y = 0f; toWall = toWall.sqrMagnitude > 0.01f ? toWall.normalized : -fwd;
            Vector3 rungs = ladderFoot + toWall * 0.8f;   // where the ladder stands
            var onLadder = Actor("V5_guard", "City Guard 3", Vector3.Lerp(rungs, ladderTop, 0.55f) - toWall * 0.35f, Color.white);
            onLadder.rotation = Quaternion.LookRotation(toWall);
            float hp = Pitch("npc_c5_hask"), hep = Pitch("npc_c5_herald");

            // 1 — to the gate: locked
            StartCoroutine(cs.Shot(() => heroAt - fwd * 4.5f + side * 0.6f + Vector3.up * 2.3f, () => heroAt - fwd * 3.8f + side * 0.5f + Vector3.up * 2.1f,
                                   () => gateAt + Vector3.up * 1.3f, () => gateAt + Vector3.up * 1.2f, 46f, 42f, 4f, 0.004f));
            yield return Walk(hero, heroAt - fwd * 4f, heroAt, 0.8f);
            for (int i = 0; i < 2; i++) { AudioDirector.Play(SfxKind.Lever, 0.9f, 0.7f + i * 0.08f, gateAt); cs.Shake(0.15f); yield return Cutscene.Wait(0.35f); }   // the bars rattle in the lock
            yield return cs.Say(heroName, "Locked. No — no, no—", HeroPitch, 0.4f);
            // 2 — a key turns on the far side: the gate swings open, and Captain Hask is standing in it
            AudioDirector.Play(SfxKind.Lever, 1f, 0.55f, gateAt);
            yield return Cutscene.Wait(0.3f);
            AudioDirector.Play(SfxKind.Creak, 0.9f, 0.7f, gateAt);
            StartCoroutine(cs.Shot(() => heroAt - fwd * 3.4f + side * 1.3f + Vector3.up * 2.9f, () => heroAt - fwd * 3.0f + side * 1.1f + Vector3.up * 2.7f,
                                   () => Head(hask, 1.0f), () => Head(hask, 1.0f), 40f, 36f, 3f, 0.002f));
            Face(hero, beyond);
            StartCoroutine(Walk(gateGuard, gateGuard.position, Ground(heroAt + fwd * 1.3f + side * 0.9f), 1.2f));
            yield return Walk(hask, beyond, Ground(heroAt + fwd * 1.0f), 1.2f);
            yield return cs.Say(Hask, "That's far enough. You ran well — I'll give you that.", hp, 0.4f);
            // 3 — he turns to run back the way he came: boots at the open end, one more down the ladder. Both ends shut.
            Face(hero, heroAt - fwd * 5f);
            for (int i = 0; i < guards.Count; i++)
            {
                StartCoroutine(Walk(guards[i], guards[i].position, Ground(heroAt - fwd * (1.8f + i * 0.7f) + side * (i % 2 == 0 ? -0.9f : 0.9f)), 2.4f));
                AudioDirector.Play(SfxKind.StepStone, 0.8f, 0.9f + i * 0.05f, guards[i].position);
            }
            StartCoroutine(DownTheLadder(onLadder, rungs - toWall * 0.35f, ladderFoot, heroAt));
            StartCoroutine(cs.Shot(() => heroAt + fwd * 0.6f + side * 0.7f + Vector3.up * 3.8f, () => heroAt + fwd * 0.4f + side * 0.6f + Vector3.up * 3.6f,
                                   () => heroAt - fwd * 3.5f + Vector3.up * 0.8f, () => heroAt - fwd * 2.5f + Vector3.up * 0.8f, 46f, 42f, 2.6f, 0.004f));
            yield return cs.Say("City Guard", N("Got {him}! Hold the end of the alley!"), 0.9f, 0.4f);
            // 4 — he tries to break through them; they bring him down
            yield return Walk(hero, heroAt, Ground(heroAt - fwd * 1.0f), 0.35f);
            Player.AnimCue.Fire(guards[0], "Attack");
            AudioDirector.Play(SfxKind.HitPhysical, 1f, 0.7f, heroAt); cs.Shake(0.3f);
            Player.AnimCue.Fire(hero, "Sit");   // forced down onto the stones (a death fall would throw him out of the shot)
            AudioDirector.Play(SfxKind.ChainRattle, 0.9f, 1.0f, heroAt);
            yield return Cutscene.Wait(0.6f);
            yield return cs.Say("City Guard", N("Hold {him}! Hold {him} there!"), 0.95f, 0.4f);
            Vector3 downAt = hero.position;
            // they stand back in a ring round him (spears down at him), so he can be seen on the stones
            Vector3[] ring = { (side - fwd * 0.4f).normalized, (-side - fwd * 0.4f).normalized, (-side + fwd * 0.7f).normalized };   // to his sides: the open end stays clear for the camera
            for (int i = 0; i < guards.Count; i++) { StartCoroutine(Walk(guards[i], guards[i].position, Ground(downAt + ring[i] * 1.6f), 0.5f)); }
            StartCoroutine(cs.Shot(() => downAt - fwd * 3.0f + side * 0.3f + Vector3.up * 3.2f, () => downAt - fwd * 2.7f + side * 0.3f + Vector3.up * 3.0f,
                                   () => downAt + Vector3.up * 0.5f, () => downAt + Vector3.up * 0.6f, 42f, 38f, 9f, 0.002f));   // from the open end of the alley, over his head; the captain beyond him
            yield return Cutscene.Wait(0.5f);
            foreach (var g in guards) Face(g, downAt);
            yield return Walk(hask, hask.position, Ground(downAt + fwd * 0.6f + side * 1.0f), 0.8f);
            Face(hask, downAt);
            yield return cs.Say(heroName, "I didn't know. He was chained under the sea — I set him free. I didn't know who he was!", HeroPitch, 0.5f);
            yield return cs.Say(Hask, "Maybe so. Then say it to the magistrate. Twenty years I've kept this city's law, and I don't hang anyone in the street.", hp, 0.6f);
            // 5 — irons, properly this time: wrists and ankles
            yield return cs.Say(Hask, N("And this time chain {him} properly. Wrists and ankles."), hp, 0.3f);
            Player.AnimCue.Fire(guards[1], "Interact"); Player.AnimCue.Fire(guards[2], "Interact");
            for (int i = 0; i < 4; i++) { AudioDirector.Play(i % 2 == 0 ? SfxKind.ChainSnap : SfxKind.ChainRattle, 0.75f, 1.4f + i * 0.06f, downAt); yield return Cutscene.Wait(0.35f); }
            yield return cs.Say(Hask, "Take everything. Blade, bag, purse — all of it, for the court.", hp, 0.5f);
            AudioDirector.Play(SfxKind.Coin, 0.6f, 0.8f, downAt);
            yield return Cutscene.Wait(0.3f);
            AudioDirector.Play(SfxKind.Place, 0.7f, 0.9f, downAt);
            Player.AnimCue.Fire(hero, "Stand");   // hauled to his feet
            yield return Cutscene.Wait(1.0f);
            yield return cs.Fade(Color.black, 1f, 1.0f);

            // 6 — that night: marched out of the alley to the prisoners' cart waiting in the street, and away to the Pit
            DayNightLighting.OverrideHour = 22.5f;
            AudioDirector.MusicOverride = MusicKind.VellmarkNight;
            yield return cs.Title("That night", "", 1.4f);
            onLadder.gameObject.SetActive(false); gateGuard.gameObject.SetActive(false);
            Vector3 mouth = Ground(haskFrom - fwd * 3f);
            Vector3 cartAt = Ground(mouth - fwd * 3.5f);
            var w = Resources.Load<GameObject>("Visuals/PrisonCart");
            if (w == null) w = Resources.Load<GameObject>("Visuals/Wagon");
            Transform cart = w != null ? Instantiate(w, cartAt, Quaternion.LookRotation(-fwd)).transform : null;
            if (cart != null) cart.SetParent(actors, true);
            Vector3 heroStart = Ground(mouth + fwd * 3f);
            hero.position = heroStart; Face(hero, cartAt);
            hask.position = Ground(heroStart - fwd * 1.6f - side * 0.9f); Face(hask, cartAt);
            guards[0].position = Ground(heroStart + side * 0.8f); guards[1].position = Ground(heroStart - side * 0.8f);
            guards[2].position = Ground(heroStart + fwd * 1.0f);
            foreach (var g in guards) Face(g, cartAt);
            Lantern(guards[2], 2.0f);   // the night's only light: a guard's lantern, and one hung on the cart
            if (cart != null) Lantern(cart, 2.6f);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.0f));
            // behind them down the alley (it's open: they walk it), toward the cart waiting in the street
            StartCoroutine(cs.Shot(() => heroStart + fwd * 3.2f + side * 0.5f + Vector3.up * 2.8f, () => cartAt + fwd * 5.5f + side * 0.4f + Vector3.up * 2.8f,
                                   () => heroStart + Vector3.up, () => cartAt + Vector3.up * 1.2f, 46f, 44f, 3.2f, 0.002f));
            StartCoroutine(Walk(guards[0], guards[0].position, Ground(cartAt + fwd * 1.6f + side * 0.9f), 3.2f));
            StartCoroutine(Walk(guards[1], guards[1].position, Ground(cartAt + fwd * 1.6f - side * 0.9f), 3.2f));
            StartCoroutine(Walk(guards[2], guards[2].position, Ground(cartAt + fwd * 2.4f), 3.2f));
            StartCoroutine(Walk(hask, hask.position, Ground(cartAt + side * 1.9f), 3.2f));
            StartCoroutine(MarchSteps(heroStart, 3.2f));
            yield return Walk(hero, heroStart, Ground(cartAt + fwd * 1.4f), 3.2f);
            AudioDirector.Play(SfxKind.StepWood, 0.7f, 0.9f, cartAt);   // up into the cart
            if (cart != null) { hero.SetParent(cart, true); hero.localPosition = new Vector3(0f, 0.9f, -1.0f); hero.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            yield return Cutscene.Wait(0.4f);
            AudioDirector.Play(SfxKind.DoorOpen, 0.8f, 0.7f, cartAt);   // the cage door slams, the bolt goes home
            AudioDirector.Play(SfxKind.Lever, 0.8f, 0.9f, cartAt);
            Face(hask, cartAt);
            yield return cs.Say(Hask, "The Pit, then. Pray the magistrate believes you. I find I half do.", hp, 0.6f);
            if (cart != null)
            {
                WagonGait.On(cart.gameObject);
                guards[2].SetParent(cart, true);
                Vector3 cartFrom = cart.position, cartTo = Ground(cartFrom - fwd * 14f);
                StartCoroutine(cs.Shot(() => cartFrom + fwd * 7f + side * 0.6f + Vector3.up * 3.0f, () => cartFrom + fwd * 7f + side * 0.6f + Vector3.up * 3.2f,
                                       () => cart.position + Vector3.up, () => cart.position + Vector3.up, 44f, 40f, 4.5f, 0.002f));   // from the alley's mouth: the cart rolls away down the street
                for (float t = 0f; t < 4.5f; t += Time.unscaledDeltaTime) { cart.position = Ground(Vector3.Lerp(cartFrom, cartTo, t / 4.5f)); yield return null; }
            }
            yield return cs.Fade(Color.black, 1f, 1.2f);
            AudioDirector.MusicOverride = MusicKind.VellmarkNight;
            foreach (var g in guards) if (g != null) g.gameObject.SetActive(false);
            hask.gameObject.SetActive(false);
            hero.gameObject.SetActive(false);
            if (cart != null) cart.gameObject.SetActive(false);

            // 7 — the morning after: the hero's face over the festival banners
            DayNightLighting.OverrideHour = 7.3f;   // early morning, the sun just up
            var dressing = FindFirstObjectByType<City.FestivalDressing>();
            if (dressing != null && dressing.wanted != null && !dressing.wanted.activeSelf) { dressing.wanted.SetActive(true); wantedShown = dressing.wanted; }
            Vector3 poster = PosterSpot(dressing, StatueAt);
            yield return cs.Title("The next morning", "", 1.6f);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.4f));
            Vector3 look = poster + Vector3.up * 1.6f, away = StatueAt - poster; away.y = 0f; away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
            StartCoroutine(cs.Shot(() => look + away * 4.5f + Vector3.up * 0.4f, () => look + away * 2.6f + Vector3.up * 0.1f, () => look, () => look, 44f, 38f, 6f, 0.002f));
            AudioDirector.Play(SfxKind.Bell, 0.8f, 1f, poster);
            yield return Cutscene.Wait(0.6f);
            yield return cs.Say(OpponentIntroCutscene.Herald, N("By order of the Watch! Wanted — {name}, {epithet}, the Champion's Opponent, for conspiracy in the murder of the Lady Governor!"), hep, 0.6f);
            yield return cs.Say(OpponentIntroCutscene.Herald, "The festival is ended! The gates are shut till the Sword of the Three is found!", hep, 0.8f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
            yield return cs.Title("Chapter V", "The Fall", 2.6f);
        }

        /// <summary>A warm lantern light carried by someone (or hung on the cart), for the night shots.</summary>
        static void Lantern(Transform on, float height)
        {
            var l = new GameObject("Lantern").AddComponent<Light>();
            l.transform.SetParent(on, false); l.transform.localPosition = new Vector3(0.3f, height, 0.2f);
            l.type = LightType.Point; l.range = 11f; l.intensity = 3.2f; l.color = new Color(1f, 0.72f, 0.4f); l.shadows = LightShadows.None;
        }

        /// <summary>Marched between the guards: boots, and the chain between his ankles.</summary>
        IEnumerator MarchSteps(Vector3 at, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.45f) { AudioDirector.Play(SfxKind.StepStone, 0.5f, Random.Range(0.85f, 1.0f), at); AudioDirector.Play(SfxKind.ChainRattle, 0.35f, 1.3f, at); yield return Cutscene.Wait(0.45f); }
        }

        /// <summary>Hand over hand down the rungs (each one creaks), a step off, then up the alley toward the hero.</summary>
        IEnumerator DownTheLadder(Transform g, Vector3 bottom, Vector3 off, Vector3 look)
        {
            Vector3 from = g.position;
            float len = Vector3.Distance(from, bottom), went = 0f, nextRung = 0f;
            while (went < len)
            {
                went = Mathf.Min(len, went + 1.8f * Time.unscaledDeltaTime);
                g.position = Vector3.Lerp(from, bottom, went / len);
                if (went >= nextRung) { nextRung += 0.32f; AudioDirector.Play(SfxKind.StepWood, 0.55f, Random.Range(0.9f, 1.1f), g.position); }
                yield return null;
            }
            AudioDirector.Play(SfxKind.StepStone, 0.7f, 0.9f, off);
            yield return Walk(g, bottom, off, 0.4f);
            Face(g, look);
        }

        /// <summary>The hero's poster nearest the statue (the dressing's wanted group), or a point near the statue.</summary>
        static Vector3 PosterSpot(City.FestivalDressing d, Vector3 fallback)
        {
            if (d == null || d.wanted == null || d.wanted.transform.childCount == 0) return fallback + new Vector3(0f, 0f, -14f);
            Transform best = null; float bd = float.MaxValue;
            foreach (Transform c in d.wanted.transform) { float dd = Vector3.Distance(c.position, fallback); if (dd < bd) { bd = dd; best = c; } }
            return best.position;
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            DayNightLighting.OverrideHour = -1f;
            RestoreStage();
            if (CutsceneGallery.Testing) { if (wantedShown != null) wantedShown.SetActive(false); return; }
            City.RulersDay.Captured();
        }
    }
}
