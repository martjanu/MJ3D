using System.Collections;
using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Chapter V, Act 4 — the chase (ashvale-chapter5-story.md, "Act 4 details"): after Ezra's attack the whole city
    /// is after the hero. Run only: no skills, no items. The route is the editor's chase spots (VellmarkAct4:
    /// <c>vm_chase_1</c> … <c>vm_chase_end</c>, the roof route among them), an arrow pointing at each in turn (UI.QuestCompass.Leading). City guards come
    /// out of side streets and give chase a little slower than you run; if one reaches you, they nearly have you, and
    /// you're back at the last spot you reached. Striking a guard only brings more of them. At the last spot Captain
    /// Hask is waiting: the capture (<see cref="Cinematics.CaptureCutscene"/>). It can't be won, only finished. Nothing
    /// is saved while it runs, and nothing of it is saved: a load during the chapter's end starts it again.
    /// </summary>
    public class CityChase : MonoBehaviour
    {
        public const string GuardId = "enemy_c5_chase_guard";
        /// <summary>No more than this many after you at once (the streets fill up as you go, and when you strike one).</summary>
        const int MaxGuards = 8;
        public static CityChase Current { get; private set; }
        public static bool Active => Current != null;

        readonly List<Vector3> route = new List<Vector3>();
        readonly List<AI.EnemyAI> guards = new List<AI.EnemyAI>();
        int next;              // the spot to reach next
        Vector3 lastSafe;
        double safeMinutes = -1d;   // the clock when lastSafe was reached: a catch sets it back
        bool resetting, done;
        float nextSpawn;
        int angered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public static void Begin()
        {
            if (Active || Hero.Current == null) return;
            var go = new GameObject("City Chase");
            Current = go.AddComponent<CityChase>();
        }

        /// <summary>The chase's spots, in order: vm_chase_1, vm_chase_2 … and vm_chase_end last.</summary>
        public static List<Vector3> Route()
        {
            var list = new List<Vector3>();
            for (int i = 1; i < 64; i++) { var s = GameObject.Find("Spot vm_chase_" + i); if (s == null) break; list.Add(s.transform.position); }
            var end = GameObject.Find("Spot vm_chase_end"); if (end != null) list.Add(end.transform.position);
            return list;
        }

        void Start()
        {
            route.AddRange(Route());
            var hero = Hero.Current;
            if (route.Count == 0 || hero == null) { Debug.LogError("[Chase] no chase route in the scene (VellmarkAct4)"); Finish(false); return; }
            HeroInventory.ItemsLocked = true;
            Skills.SkillCaster.LockedReason = "Your hands are in irons — run!";   // the guards got them on in the arena (ArenaIronsCutscene)
            Survival.HeroSurvival.FatigueHeld = true;   // no collapsing mid-run (the user, 2026-11-05)
            // and they stand at half for the whole run, whatever they were (the user, 2026-11-06: "let it stay at 50", and
            // the food too)
            if (hero.TryGetComponent(out Survival.HeroSurvival tired)) { tired.Needs.SetFatigue(0.5f); tired.Needs.SetSatiety(0.5f); }
            Interaction.PlayerInteraction.Refuse = _ => "No time — run!";   // no talk, no job board, no doors (the user, 2026-11-06)
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Siege;
            lastSafe = StartPlace(hero);
            if (GameSession.Current != null) safeMinutes = GameSession.Current.Clock.TotalMinutes;
            // a story save here, in the arena with the chase about to start: a load (or a death) starts the chase again
            // instead of the final (the user, 2026-11-06). Every other save stays off while it runs.
            if (GameSession.Current != null && GameSession.Current.SaveCheckpoint()) UIMessageEvent.Show("Game saved", new Color(0.7f, 0.82f, 0.9f));
            next = 0;
            if (ChaseRoofs.Current != null) ChaseRoofs.Current.Open();   // the roofs get their NavMesh, the ladders and jumps work
            FindLadders();
            if (hero.Movement != null && hero.Movement.Agent != null) { heroAgent = hero.Movement.Agent; heroAgent.autoTraverseOffMeshLink = false; }
            ShowMarker();
            UIMessageEvent.Show("RUN. Your hands are in irons — no spells, no bag. Follow the arrow, lose them in the streets.", new Color(1f, 0.6f, 0.45f));
            nextSpawn = Time.time + 1.5f;
        }

        /// <summary>Where the chase starts: in the arena, where Ezra's attack left the hero (the cutscene stands him beside
        /// the ring's middle). A hero found anywhere else — still at the duel's spot off the city's NavMesh, or loaded from
        /// a save taken between the attack and the chase (2026-11-05: the user's chase began ~600 m from its first light,
        /// unplayable) — is put there first; one already in the ring stays where he is.</summary>
        static Vector3 StartPlace(Hero hero)
        {
            Vector3 c = Duels.ArenaCenter, p = hero.transform.position;
            bool inRing = new Vector2(p.x - c.x, p.z - c.z).magnitude < 14f
                          && UnityEngine.AI.NavMesh.SamplePosition(p, out _, 1.5f, UnityEngine.AI.NavMesh.AllAreas);
            if (inRing) return p;
            Vector3 at = c + Vector3.left * 3f;   // the hero's side in the attack's staging (heroAt = c - side * 3)
            if (UnityEngine.AI.NavMesh.SamplePosition(at + Vector3.up * 2f, out var hit, 8f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            GameSession.PlaceHero(at, 0f);
            return at;
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || done || resetting || climbing || Cinematics.Cutscene.Active) return;   // (no catching anyone halfway up a ladder)
            // over a ladder, a gap or the plank: each its own way (the agents never cross links on their own here)
            if (heroAgent != null) CrossIfOnLink(heroAgent);
            foreach (var g in guards) if (g != null && g.Agent != null) CrossIfOnLink(g.Agent);
            // the guards keep just under the hero's own pace: run well and you get away
            float pace = hero.Movement != null && hero.Movement.Agent != null ? hero.Movement.Agent.speed * 0.88f : 4f;
            for (int i = guards.Count - 1; i >= 0; i--)
            {
                var g = guards[i];
                if (g == null) { guards.RemoveAt(i); continue; }
                if (g.Agent != null) g.Agent.speed = Mathf.Max(3f, pace);
                Vector3 d = g.transform.position - hero.transform.position; d.y = 0f;
                if (d.magnitude < 1.25f && Mathf.Abs(g.transform.position.y - hero.transform.position.y) < 1.6f) { StartCoroutine(Caught()); return; }
            }
            // more of them as you go: from ahead and from the side streets
            if (Time.time >= nextSpawn && guards.Count < Mathf.Min(MaxGuards, 4 + next / 3 + angered))
            {
                nextSpawn = Time.time + Mathf.Max(3f, 7f - next * 0.4f);
                SpawnGuard(hero);
            }
            Lead(hero);
            ClimbIfAtLadder(hero);
            // the next spot
            Vector3 to = route[next] - hero.transform.position;
            if (new Vector2(to.x, to.z).magnitude < 2.2f && Mathf.Abs(to.y) < 2.5f)
            {
                lastSafe = route[next];
                if (GameSession.Current != null) safeMinutes = GameSession.Current.Clock.TotalMinutes;
                next++;
                Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.6f, 1.2f);
                if (next >= route.Count) { StartCoroutine(TheEnd()); return; }
                ShowMarker();
            }
        }

        void SpawnGuard(Hero hero)
        {
            var vm = VellmarkManager.Current; if (vm == null || vm.enemyPrefab == null) return;
            var def = vm.JobEnemy(GuardId); if (def == null) return;
            // behind the hero, or ahead at a side street: somewhere on the NavMesh, out of arm's reach
            Vector3 dir = Random.value < 0.6f ? -hero.transform.forward : (route[Mathf.Min(next, route.Count - 1)] - hero.transform.position).normalized;
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            Vector3 at = hero.transform.position + Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * dir.normalized * Random.Range(12f, 18f);
            if (!UnityEngine.AI.NavMesh.SamplePosition(at + Vector3.up * 2f, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) return;
            if (Vector3.Distance(hit.position, hero.transform.position) < 8f) return;
            var d = Object.Instantiate(def); d.xp = 0; d.lootTable = null; d.relentless = true; d.aggroRange = 60f; d.leashRange = 200f; d.attackDamage = 0f;
            var g = Dungeon.EnemyFactory.Spawn(vm.enemyPrefab, d, hit.position, Quaternion.LookRotation(hero.transform.position - hit.position).eulerAngles.y, transform, transform);
            g.Damageable.Invulnerable = true;
            if (g.Agent != null) g.Agent.autoTraverseOffMeshLink = false;
            g.Damageable.Damaged += (r, i) => Angered();
            g.Notice(false);
            guards.Add(g);
            if (guards.Count == 1 || Random.value < 0.3f) UIMessageEvent.Show(Random.value < 0.5f ? "\"There! Stop {him}!\"" : "\"This way — {he}'s here!\"", new Color(1f, 0.75f, 0.6f));
        }

        /// <summary>Hit a guard and the street fills up.</summary>
        void Angered()
        {
            angered = Mathf.Min(angered + 1, 4);
            nextSpawn = Time.time;
            UIMessageEvent.Show("\"{He} struck a guardsman! More men — MORE MEN!\"", new Color(1f, 0.6f, 0.45f));
        }

        IEnumerator Caught()
        {
            resetting = true;
            UIMessageEvent.Show("A hand on your collar — you twist free, and run back the way you came.", new Color(1f, 0.6f, 0.45f));
            Audio.AudioDirector.Play(Audio.SfxKind.HurtHero, 0.8f);
            yield return Fade(1f, 0.35f);
            StopCrossings();
            foreach (var g in guards) if (g != null) Destroy(g.gameObject);
            guards.Clear();
            GameSession.PlaceHero(lastSafe, Hero.Current != null ? Hero.Current.transform.eulerAngles.y : 0f);
            // and the clock goes back to when you got there (the user, 2026-11-06)
            if (GameSession.Current != null && safeMinutes >= 0d) GameSession.Current.Clock.SetTotalMinutes(safeMinutes);
            nextSpawn = Time.time + 2.5f;
            yield return Fade(0f, 0.35f);
            resetting = false;
        }

        IEnumerator TheEnd()
        {
            done = true;
            StopCrossings();
            StopLeading();
            // the guards stand down (gone: they used to keep swinging while you chose what to hide; the user, 2026-11-06)
            foreach (var g in guards) if (g != null) Destroy(g.gameObject);
            guards.Clear();
            // what to hide from the search comes here, before the capture plays (the user: "the choice before the final
            // cutscene"); RulersDay.Captured then takes the rest
            var hero = Hero.Current;
            if (hero != null && !Cinematics.CutsceneGallery.Testing && hero.TryGetComponent(out HeroInventory inv))
            {
                if (hero.Movement != null) hero.Movement.Stop();
                bool chosen = false;
                UI.KeepFiveWindow.Show(new List<Items.ItemInstance>(inv.AllItems()), kept => { RulersDay.KeepForThePit(kept); chosen = true; });
                while (!chosen) yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            Cinematics.CaptureCutscene.Play();
            Finish(true);
        }

        // ---------------------------------------------------------------- the links: ladders, jumps, the plank

        UnityEngine.AI.NavMeshAgent heroAgent;
        readonly Dictionary<UnityEngine.AI.NavMeshAgent, Coroutine> crossing = new Dictionary<UnityEngine.AI.NavMeshAgent, Coroutine>();

        void CrossIfOnLink(UnityEngine.AI.NavMeshAgent a)
        {
            if (!a.isOnOffMeshLink || crossing.ContainsKey(a)) return;
            crossing[a] = StartCoroutine(Cross(a));
        }

        void StopCrossings()
        {
            foreach (var kv in crossing) if (kv.Value != null) StopCoroutine(kv.Value);
            crossing.Clear();
        }

        /// <summary>One link, crossed by its kind (ChaseRoofs names them): up or down a ladder hand over hand, over a
        /// gap in one leap, along the plank at a careful walk. Each makes the sound it would.</summary>
        IEnumerator Cross(UnityEngine.AI.NavMeshAgent a)
        {
            var data = a.currentOffMeshLinkData;
            var link = data.owner as Component;
            string kind = link != null ? link.name : "Jump";
            Vector3 s = a.transform.position, e = data.endPos + Vector3.up * a.baseOffset;
            var t = a.transform;
            Transform topMark = link != null ? link.transform.Find("Top") : null;
            Transform pa = link != null ? link.transform.Find("A") : null, pb = link != null ? link.transform.Find("B") : null;
            if (kind == "Ladder" && topMark != null)
            {
                Vector3 top = topMark.position;
                bool up = e.y > s.y;
                Vector3 low = up ? s : e;                                          // the street end
                Vector3 toWall = Flat(top - low).normalized;
                Vector3 foot = low + toWall * 0.8f; foot.y = low.y;
                Vector3 over = top + Vector3.up * 0.3f;                            // up over the coping
                var path = up ? new[] { s, foot, top, over, e } : new[] { s, over, top, foot, e };
                var pace = up ? new[] { 4f, 1.6f, 2f, 3f } : new[] { 3f, 2f, 2.2f, 4f };
                for (int k = 0; k + 1 < path.Length; k++)
                {
                    bool onRungs = (up && k == 1) || (!up && k == 2);
                    yield return Move(t, path[k], path[k + 1], pace[k], onRungs ? toWall : Flat(path[k + 1] - path[k]),
                                      onRungs ? Audio.SfxKind.StepWood : Audio.SfxKind.StepStone, onRungs ? 0.32f : 0.7f);
                }
            }
            else if (kind == "Plank" && pa != null && pb != null)
            {
                bool aNear = Vector3.Distance(pa.position, s) < Vector3.Distance(pb.position, s);
                Vector3 near = aNear ? pa.position : pb.position, far = aNear ? pb.position : pa.position;
                Vector3 along = Flat(far - near).normalized;
                yield return Move(t, s, near, 2.5f, along, Audio.SfxKind.StepStone, 0.7f);
                Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.5f, 1.4f, near);   // the boards take the weight
                yield return Move(t, near, far, 3.2f, along, Audio.SfxKind.StepWood, 0.6f);
                yield return Move(t, far, e, 2.5f, along, Audio.SfxKind.StepStone, 0.7f);
            }
            else
            {
                // a leap: over the parapets, across the gap, down onto the next roof
                float dist = Flat(e - s).magnitude, dur = 0.45f + dist * 0.07f, apex = Mathf.Max(s.y, e.y) + 1.0f;
                Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.5f, 0.8f, s);
                Vector3 dir = Flat(e - s);
                for (float u = 0f; u < dur; u += Time.deltaTime)
                {
                    float k = u / dur;
                    Vector3 p = Vector3.Lerp(s, e, k);
                    float baseY = Mathf.Lerp(s.y, e.y, k);
                    p.y = baseY + (apex - baseY) * 4f * k * (1f - k);
                    t.position = p;
                    if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir);
                    yield return null;
                }
                t.position = e;
                Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.45f, 1.3f, e);       // boots landing on the tar
                Audio.AudioDirector.Play(Audio.SfxKind.StepStone, 0.7f, 0.9f, e);
            }
            if (a != null && a.isOnOffMeshLink) a.CompleteOffMeshLink();
            crossing.Remove(a);
        }

        /// <summary>From one point to the next at a pace, facing <paramref name="face"/>, a sound every <paramref name="every"/> metres.</summary>
        IEnumerator Move(Transform t, Vector3 from, Vector3 to, float speed, Vector3 face, Audio.SfxKind step, float every)
        {
            float len = Vector3.Distance(from, to), went = 0f, nextStep = 0f;
            if (face.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(face);
            while (went < len)
            {
                went = Mathf.Min(len, went + speed * Time.deltaTime);
                t.position = Vector3.Lerp(from, to, len > 0f ? went / len : 1f);
                if (went >= nextStep) { nextStep += every; Audio.AudioDirector.Play(step, 0.5f, Random.Range(0.9f, 1.1f), t.position); }
                yield return null;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>The way on: the quest arrow's look, pointing at the next spot (the user, 2026-11-05: "take away the
        /// quest arrow and make it so you follow an arrow, not a point"); the tracked quests' arrows step aside while it
        /// runs. Nothing glows on the ground any more.</summary>
        void ShowMarker()
        {
            UI.QuestCompass.Leading = true;
            UI.QuestCompass.LeadAt = route[next];
            nextAim = 0f;   // aim again at once (a ladder, if the new spot is on another level)
            UI.QuestCompass.LeadTitle = next >= route.Count - 1 ? "Run — the last stretch" : "Run";
        }

        // ---------------------------------------------------------------- the arrow's aim

        readonly List<(Vector3 low, Vector3 high, Transform top)> ladders = new List<(Vector3, Vector3, Transform)>();
        bool climbing;
        float nextAim;
        UnityEngine.AI.NavMeshPath aimPath;

        /// <summary>
        /// Off the level of the next spot (fallen to the street with the spot up on the roofs, or up there with it down
        /// below), the arrow points at the ladder you can reach soonest on your own level, "Climb" or "Down"; back on the
        /// spot's level, at the spot (the user, 2026-11-05: a roof spot looked unreachable from the street).
        /// </summary>
        void Lead(Hero hero)
        {
            if (Time.time < nextAim) return;
            nextAim = Time.time + 0.4f;
            Vector3 spot = route[next], p = hero.transform.position;
            float dy = spot.y - p.y;
            if (Mathf.Abs(dy) < 2.5f || ladders.Count == 0) { UI.QuestCompass.LeadAt = spot; UI.QuestCompass.LeadTitle = next >= route.Count - 1 ? "Run — the last stretch" : "Run"; return; }
            bool up = dy > 0f;
            aimPath ??= new UnityEngine.AI.NavMeshPath();
            float best = float.MaxValue; Vector3 aim = spot;
            foreach (var l in ladders)
            {
                Vector3 end = up ? l.low : l.high;
                if (!UnityEngine.AI.NavMesh.CalculatePath(p, end, UnityEngine.AI.NavMesh.AllAreas, aimPath) || aimPath.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                float len = 0f; var c = aimPath.corners;
                bool viaLink = false;
                for (int i = 1; i < c.Length; i++) { len += Vector3.Distance(c[i - 1], c[i]); if (Mathf.Abs(c[i].y - c[i - 1].y) > 2f) viaLink = true; }
                if (viaLink) continue;   // a ladder reached only by going up and down again is not the way
                if (len < best) { best = len; aim = end; }
            }
            UI.QuestCompass.LeadAt = aim;
            UI.QuestCompass.LeadTitle = best == float.MaxValue ? "Run" : up ? "Climb" : "Down";
        }

        /// <summary>
        /// At a ladder's foot with the next spot up on the roofs (or at its top with the spot down in the street), the hero
        /// climbs it by himself (the user, 2026-11-06: "I can't climb up" — a click on a roof doesn't reach it): following
        /// the arrow to the ladder is enough.
        /// </summary>
        void ClimbIfAtLadder(Hero hero)
        {
            if (climbing || hero.Movement == null || hero.Movement.Agent == null || (heroAgent != null && crossing.ContainsKey(heroAgent))) return;
            Vector3 p = hero.transform.position; float dy = route[next].y - p.y;
            if (Mathf.Abs(dy) < 2.5f) return;
            foreach (var l in ladders)
            {
                Vector3 from = dy > 0f ? l.low : l.high, to = dy > 0f ? l.high : l.low;
                if (Flat(from - p).magnitude > 1.5f || Mathf.Abs(from.y - p.y) > 1.2f) continue;
                StartCoroutine(Climb(hero, from, to, l.top));
                return;
            }
        }

        IEnumerator Climb(Hero hero, Vector3 from, Vector3 to, Transform topMark)
        {
            climbing = true;
            var a = hero.Movement.Agent; var t = hero.transform;
            if (a.isOnNavMesh) a.ResetPath();
            a.updatePosition = false;
            Core.GameInput.GameplayBlocked = true;
            Vector3 s = t.position, e = to + Vector3.up * a.baseOffset;
            bool up = e.y > s.y;
            Vector3 top = topMark != null ? topMark.position : (up ? e : s) + Vector3.up * 0.3f;
            Vector3 low = up ? s : e;
            Vector3 toWall = Flat(top - low).normalized;
            Vector3 foot = low + toWall * 0.8f; foot.y = low.y;
            Vector3 over = top + Vector3.up * 0.3f;
            var path = up ? new[] { s, foot, top, over, e } : new[] { s, over, top, foot, e };
            var pace = up ? new[] { 4f, 1.6f, 2f, 3f } : new[] { 3f, 2f, 2.2f, 4f };
            for (int k = 0; k + 1 < path.Length; k++)
            {
                bool rungs = (up && k == 1) || (!up && k == 2);
                yield return Move(t, path[k], path[k + 1], pace[k], rungs ? toWall : Flat(path[k + 1] - path[k]),
                                  rungs ? Audio.SfxKind.StepWood : Audio.SfxKind.StepStone, rungs ? 0.32f : 0.7f);
            }
            a.Warp(to);
            a.updatePosition = true;
            Core.GameInput.GameplayBlocked = false;
            climbing = false;
            nextAim = 0f;
        }

        void FindLadders()
        {
            ladders.Clear();
            foreach (var l in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshLink>(FindObjectsSortMode.None))
            {
                if (l.name != "Ladder") continue;
                Vector3 a = l.transform.TransformPoint(l.startPoint), b = l.transform.TransformPoint(l.endPoint);
                var top = l.transform.Find("Top");
                ladders.Add(a.y < b.y ? (a, b, top) : (b, a, top));
            }
        }

        void StopLeading()
        {
            UI.QuestCompass.Leading = false;
            Survival.HeroSurvival.FatigueHeld = false;
            Interaction.PlayerInteraction.Refuse = null;
        }

        // a full-screen black for the catch (the HUD's own canvas stays)
        Canvas fadeCanvas; UnityEngine.UI.Image fadeImage;
        IEnumerator Fade(float to, float seconds)
        {
            if (fadeCanvas == null)
            {
                fadeCanvas = UI.UIFactory.CreateCanvas("Chase Fade", 500, transform);
                fadeImage = UI.UIFactory.Image("Black", fadeCanvas.transform, new Color(0f, 0f, 0f, 0f));
                UI.UIFactory.Fill(fadeImage.rectTransform);
            }
            float from = fadeImage.color.a;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { fadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds)); yield return null; }
            fadeImage.color = new Color(0f, 0f, 0f, to);
        }

        void Finish(bool reached)
        {
            StopLeading();
            StopCrossings();
            if (heroAgent != null) heroAgent.autoTraverseOffMeshLink = true;
            if (ChaseRoofs.Current != null) ChaseRoofs.Current.Close();
            HeroInventory.ItemsLocked = false;
            Skills.SkillCaster.LockedReason = null;
            if (!reached) Audio.AudioDirector.MusicOverride = null;
            if (Current == this) Current = null;
            Destroy(gameObject, reached ? 1f : 0f);
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null; HeroInventory.ItemsLocked = false; Skills.SkillCaster.LockedReason = null; StopLeading();
                if (heroAgent != null) heroAgent.autoTraverseOffMeshLink = true;
                if (ChaseRoofs.Current != null) ChaseRoofs.Current.Close();
            }
        }
    }
}
