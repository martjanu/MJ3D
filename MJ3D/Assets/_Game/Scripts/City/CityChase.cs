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
    /// <c>vm_chase_1</c> … <c>vm_chase_end</c>, the roof route among them), each one glowing in turn. City guards come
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
        GameObject marker;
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
            Skills.SkillCaster.LockedReason = "No time — run!";
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Siege;
            lastSafe = hero.transform.position;
            next = 0;
            if (ChaseRoofs.Current != null) ChaseRoofs.Current.Open();   // the roofs get their NavMesh, the ladders and jumps work
            if (hero.Movement != null && hero.Movement.Agent != null) { heroAgent = hero.Movement.Agent; heroAgent.autoTraverseOffMeshLink = false; }
            ShowMarker();
            UIMessageEvent.Show("RUN. Out of the arena — follow the light, lose them in the streets.", new Color(1f, 0.6f, 0.45f));
            nextSpawn = Time.time + 1.5f;
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || done || resetting || Cinematics.Cutscene.Active) return;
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
            // the next spot
            Vector3 to = route[next] - hero.transform.position;
            if (new Vector2(to.x, to.z).magnitude < 2.2f && Mathf.Abs(to.y) < 2.5f)
            {
                lastSafe = route[next];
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
            if (guards.Count == 1 || Random.value < 0.3f) UIMessageEvent.Show(Random.value < 0.5f ? "\"There! Stop him!\"" : "\"This way — he's here!\"", new Color(1f, 0.75f, 0.6f));
        }

        /// <summary>Hit a guard and the street fills up.</summary>
        void Angered()
        {
            angered = Mathf.Min(angered + 1, 4);
            nextSpawn = Time.time;
            UIMessageEvent.Show("\"He struck a guardsman! More men — MORE MEN!\"", new Color(1f, 0.6f, 0.45f));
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
            nextSpawn = Time.time + 2.5f;
            yield return Fade(0f, 0.35f);
            resetting = false;
        }

        IEnumerator TheEnd()
        {
            done = true;
            StopCrossings();
            if (marker != null) Destroy(marker);
            foreach (var g in guards) if (g != null) g.enabled = false;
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
                    bool climbing = (up && k == 1) || (!up && k == 2);
                    yield return Move(t, path[k], path[k + 1], pace[k], climbing ? toWall : Flat(path[k + 1] - path[k]),
                                      climbing ? Audio.SfxKind.StepWood : Audio.SfxKind.StepStone, climbing ? 0.32f : 0.7f);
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

        void ShowMarker()
        {
            if (marker != null) Destroy(marker);
            marker = new GameObject("Chase Mark");
            marker.transform.position = route[next];
            AI.BossTelegraphs.Patch(route[next], 1.6f, new Color(1f, 0.75f, 0.3f), 9999f).transform.SetParent(marker.transform, true);
            var l = marker.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.75f, 0.35f); l.range = 7f; l.intensity = 2.5f;
            marker.transform.position = route[next] + Vector3.up * 1.5f;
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
                Current = null; HeroInventory.ItemsLocked = false; Skills.SkillCaster.LockedReason = null;
                if (heroAgent != null) heroAgent.autoTraverseOffMeshLink = true;
                if (ChaseRoofs.Current != null) ChaseRoofs.Current.Close();
            }
        }
    }
}
