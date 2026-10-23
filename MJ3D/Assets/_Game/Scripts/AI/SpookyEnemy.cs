using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Survival;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.AI
{
    /// <summary>
    /// Chapter IV: what haunts the ghost galleon, on top of the normal enemy brain.
    /// Every one of them has a fear aura (<see cref="EnemyDefinition.fearAura"/>): standing near it wears your sanity
    /// down, the closer the faster. And by <see cref="EnemyDefinition.spook"/>:
    ///  • Shade / Phantom — drifts straight at you through bulkheads and hulls, hits, and wails now and then (a fright);
    ///  • Rag Man — the scarecrow: stock-still while it is on screen, lit, and in front of you; when you look away or
    ///    it's in the dark, it comes. Turning round to find it close is a fright, and so is it reaching you;
    ///  • Lurker — sunk under the bilge water, invisible, until you come close: then it bursts up out of it.
    /// The Bone Musketeer's shot gets its crack and smoke here too.
    /// </summary>
    public class SpookyEnemy : MonoBehaviour
    {
        EnemyAI ai;
        EnemyDefinition def;
        Damageable body;
        Transform visual;
        float nextWail, nextHit, windupEnd = -1f, hover;
        bool awake, emerged, watchedLast, jumped;
        Vector3 lastSeenAt;
        float seenAt = -99f;

        public static void Attach(EnemyAI e)
        {
            var d = e != null ? e.Definition : null;
            if (d == null || (d.fearAura <= 0f && d.spook == SpookKind.None)) return;
            if (e.GetComponent<SpookyEnemy>() == null) e.gameObject.AddComponent<SpookyEnemy>();
            SeaDress.Apply(e);
        }

        bool Drifts => def.spook == SpookKind.Shade || def.spook == SpookKind.Phantom;
        static HeroSanity Mind => HeroSanity.Current;

        void Start()
        {
            ai = GetComponent<EnemyAI>();
            def = ai.Definition;
            body = ai.Damageable;
            visual = transform.Find("Visual");
            if (visual == null) { var cv = GetComponentInChildren<CreatureVisual>(); if (cv != null) visual = cv.transform; }
            nextWail = Time.time + Random.Range(4f, 9f);
            if (Drifts)
            {
                ai.SkillBusy = true;
                if (ai.Agent != null) ai.Agent.enabled = false;
                hover = Random.value * 10f;
            }
            if (def.spook == SpookKind.Lurker || def.spook == SpookKind.Riser) Submerge();
            if (def.spook == SpookKind.Plague) body.Died += Burst;
            if (def.spook == SpookKind.Shadow) { ai.NoLoot = true; }
            if (def.id == "enemy_bone_musketeer") ai.WindUpStarted += () => StartCoroutine(Shot());
            if (def.spook == SpookKind.Phantom) { awake = true; ai.NoLoot = true; }
        }

        void Update()
        {
            if (ai == null || ai.IsDead) return;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            Vector3 to = hero.transform.position - transform.position;
            float flat = new Vector2(to.x, to.z).magnitude;

            // the aura: inside its radius your nerve wears down, faster the closer it is
            if (def.fearAura > 0f && flat <= def.fearRadius && Mathf.Abs(to.y) < 3.5f && ((def.spook != SpookKind.Lurker && def.spook != SpookKind.Riser) || emerged) && Mind != null)
                Mind.Drain(def.fearAura * Mathf.Lerp(1f, 0.4f, flat / Mathf.Max(0.1f, def.fearRadius)));

            switch (def.spook)
            {
                case SpookKind.Shade:
                case SpookKind.Phantom: DriftUpdate(hero, to, flat); break;
                case SpookKind.RagMan: RagUpdate(hero, to, flat); break;
                case SpookKind.Lurker: if (!emerged && flat < 4.6f && Mathf.Abs(to.y) < 2.5f) StartCoroutine(Emerge()); break;
                case SpookKind.Riser: if (!emerged && flat < 5.2f && Mathf.Abs(to.y) < 2.5f) StartCoroutine(Emerge()); break;
                case SpookKind.Shadow:
                    // gone the moment your mind clears
                    if (Mind != null && Mind.Value >= Survival.HeroSanity.Narrow + 5f && !ai.IsDead) { ai.NoLoot = true; body.Kill(); }
                    break;
            }
        }

        // ---------------- shades and phantoms ----------------

        void DriftUpdate(Hero hero, Vector3 to, float flat)
        {
            if (!awake)
            {
                if (flat <= def.aggroRange || body.Health.Ratio < 0.999f) { awake = true; AudioDirector.Play(SfxKind.Whisper, 0.5f, 1.1f, transform.position); }
                else { Bob(); return; }
            }
            if (!def.relentless && flat > def.leashRange) { awake = false; return; }
            // inside a bulkhead or the hull it can't be seen or struck: it comes right out before it hits
            bool inWall = Physics.CheckSphere(transform.position + Vector3.up, 0.35f, Layers.WallMask, QueryTriggerInteraction.Ignore);
            float reach = inWall ? 0.5f : def.attackRange + 0.9f;
            Vector3 flatDir = new Vector3(to.x, 0f, to.z);
            if (flatDir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flatDir), 360f * Time.deltaTime);
            if (windupEnd > 0f)
            {
                if (Time.time >= windupEnd)
                {
                    windupEnd = -1f;
                    if (flat <= reach + 1f)
                    {
                        var info = DamageInfo.Simple(def.attackDamage * EnemyAI.GlobalDamageMultiplier, def.attackType, gameObject);
                        info.knockback = def.knockback;
                        hero.Damageable.ApplyDamage(info);
                        if (Mind != null && def.spook == SpookKind.Shade) Mind.Fright(2f, null, false);   // its touch is cold all the way through
                    }
                    nextHit = Time.time + def.attackCooldown;
                }
                Bob();
                return;
            }
            if (flat > reach)
            {
                // straight through whatever is in the way, at the hero's height
                float speed = def.moveSpeed * ai.Status.SpeedMultiplier;
                Vector3 step = flatDir.normalized * Mathf.Min(flat - reach * 0.8f, speed * Time.deltaTime);
                var p = transform.position + step;
                p.y = Mathf.MoveTowards(p.y, hero.transform.position.y, 3f * Time.deltaTime);
                transform.position = p;
            }
            else if (Time.time >= nextHit && !ai.Status.IsStunned) windupEnd = Time.time + def.windup;
            if (def.spook == SpookKind.Shade && Time.time >= nextWail && flat < 13f)
            {
                nextWail = Time.time + Random.Range(9f, 15f);
                AudioDirector.Play(SfxKind.Wail, 0.8f, Random.Range(0.85f, 1.1f), transform.position);
                if (Mind != null) Mind.Fright(6f, "The shade wails. The sound goes right through you.", false);
            }
            Bob();
        }

        void Bob()
        {
            if (visual == null) return;
            hover += Time.deltaTime;
            visual.localPosition = new Vector3(0f, 0.25f + Mathf.Sin(hover * 2.1f) * 0.15f, 0f);
        }

        // ---------------- the Rag Man ----------------

        void RagUpdate(Hero hero, Vector3 to, float flat)
        {
            bool watched = Watched(hero, flat);
            if (watched)
            {
                // stock still: the brain waits, the legs stop
                ai.SkillBusy = true;
                if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) { ai.Agent.isStopped = true; ai.Agent.velocity = Vector3.zero; }
                if (!watchedLast)
                {
                    // you turn round, and it's nearer than it was
                    bool moved = (transform.position - lastSeenAt).sqrMagnitude > 4f && Time.time - seenAt > 1.5f;
                    if (moved && flat < 7f && ai.IsAggro && Mind != null)
                    {
                        Mind.Fright(8f, flat < 3.5f ? "It's right behind you. It wasn't, a moment ago." : "The rag man is closer than it was.");
                    }
                }
                lastSeenAt = transform.position;
                seenAt = Time.time;
            }
            else
            {
                ai.SkillBusy = false;
                if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) ai.Agent.isStopped = false;
                if (!jumped && flat < 2.4f && ai.IsAggro)
                {
                    jumped = true;
                    AudioDirector.Play(SfxKind.Thud, 0.8f, 0.9f, transform.position);
                    if (Mind != null) Mind.Fright(10f, "Rags and rope and a sack for a face — it's on you!");
                }
                if (flat > 6f) jumped = false;
            }
            watchedLast = watched;
        }

        /// <summary>On screen, in some light, and in front of the hero (not behind their back).</summary>
        bool Watched(Hero hero, float flat)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            Vector3 head = transform.position + Vector3.up * 1.4f;
            var vp = cam.WorldToViewportPoint(head);
            if (vp.z <= 0f || vp.x < 0.04f || vp.x > 0.96f || vp.y < 0.04f || vp.y > 0.96f) return false;
            Vector3 fwd = hero.transform.forward; fwd.y = 0f;
            Vector3 dir = transform.position - hero.transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f && Vector3.Angle(fwd, dir) > 80f) return false;
            // lit: the hero's own light reaches it, or a lamp does
            var hl = hero.GetComponent<HeroLight>();
            if (hl != null && hl.HasLight && flat < 8.5f) return true;
            var mind = hero.GetComponent<HeroSanity>();
            return mind != null && LampLit(head);
        }

        static readonly List<Light> lamps = new List<Light>();
        static float lampsAt = -99f;

        static bool LampLit(Vector3 p)
        {
            if (Time.time - lampsAt > 2f) { lampsAt = Time.time; lamps.Clear(); lamps.AddRange(FindObjectsByType<Light>(FindObjectsSortMode.None)); }
            foreach (var l in lamps)
            {
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity < 0.15f) continue;
                if (l.type == LightType.Directional) { if (l.intensity >= 0.25f) return true; continue; }
                if (l.GetComponentInParent<Hero>() != null) continue;
                if ((l.transform.position - p).sqrMagnitude < l.range * l.range * 0.4f) return true;
            }
            return false;
        }

        // ---------------- the Bilge Lurker ----------------

        void Submerge()
        {
            ai.SkillBusy = true;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            var bars = GetComponentsInChildren<Billboard>(true);
            foreach (var b in bars) b.ForceHidden = true;
        }

        IEnumerator Emerge()
        {
            emerged = true;
            bool planks = def.spook == SpookKind.Riser;
            AudioDirector.Play(planks ? SfxKind.Creak : SfxKind.Splash, 1f, planks ? 1.3f : 0.9f, transform.position);
            if (planks) AudioDirector.Play(SfxKind.Thud, 0.7f, 1.1f, transform.position);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 0.2f, 1.6f, planks ? new Color(0.4f, 0.33f, 0.25f) : new Color(0.25f, 0.35f, 0.38f));
            if (Mind != null) Mind.Fright(6f, planks ? "The planks split under your feet — a grey hand, then a face, claws up out of the deck!" : "Something bursts up out of the black water!");
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.name != "Telegraph") r.enabled = true;
            foreach (var b in GetComponentsInChildren<Billboard>(true)) b.ForceHidden = false;
            Vector3 vis0 = visual != null ? visual.localPosition : Vector3.zero;
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                if (visual != null) visual.localPosition = vis0 + Vector3.down * Mathf.Lerp(1.8f, 0f, t / 0.45f);
                yield return null;
            }
            if (visual != null) visual.localPosition = vis0;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            ai.SkillBusy = false;
            ai.Notice(true);
        }

        // ---------------- the Plague Sailor ----------------

        /// <summary>It bursts: a green cloud that eats at the mind of anyone in it for a few seconds.</summary>
        void Burst()
        {
            var at = transform.position;
            AudioDirector.Play(SfxKind.TrapGas, 1f, 0.8f, at);
            VFX.SpellVfx.Burst(at + Vector3.up * 0.8f, 2.8f, new Color(0.45f, 0.7f, 0.3f));
            var cloud = new GameObject("Plague Cloud").AddComponent<PlagueCloud>();
            cloud.transform.position = at;
        }

        // ---------------- the Bone Musketeer ----------------

        IEnumerator Shot()
        {
            AudioDirector.Play(SfxKind.Lever, 0.35f, 1.6f, transform.position);   // the cock of the flintlock
            yield return new WaitForSeconds(def.windup);
            if (ai == null || ai.IsDead) yield break;
            AudioDirector.Play(SfxKind.Musket, 0.9f, Random.Range(0.92f, 1.05f), transform.position);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.3f + transform.forward * 0.8f, 0.7f, new Color(0.55f, 0.55f, 0.52f));
        }
    }

    /// <summary>A plague sailor's last breath: stand in it and your sanity runs out.</summary>
    public class PlagueCloud : MonoBehaviour
    {
        float until; Light glow; Transform ball;
        void Start()
        {
            until = Time.time + 6f;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", new Color(0.4f, 0.65f, 0.3f, 0.35f));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * 0.9f; g.transform.localScale = Vector3.one * 4.5f;
            g.GetComponent<Renderer>().sharedMaterial = m; g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ball = g.transform;
            glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up;
            glow.type = LightType.Point; glow.color = new Color(0.5f, 0.9f, 0.4f); glow.intensity = 1.2f; glow.range = 5f; glow.shadows = LightShadows.None;
        }
        void Update()
        {
            float left = until - Time.time;
            if (left <= 0f) { Destroy(gameObject); return; }
            if (ball != null) ball.localScale = Vector3.one * (4.5f + Mathf.Sin(Time.time * 3f) * 0.3f) * Mathf.Clamp01(left / 1.5f);
            var hero = Hero.Current; var mind = Survival.HeroSanity.Current;
            if (hero != null && mind != null && (hero.transform.position - transform.position).sqrMagnitude < 2.4f * 2.4f) mind.Drain(4f);
        }
    }

    /// <summary>On the Dead Men's decks, when your sanity is low (under 30), shadows of your own fear come: two at a time, worth nothing.</summary>
    public class ShadowSpawner : MonoBehaviour
    {
        float next;
        void Update()
        {
            var hero = Hero.Current; var mind = Survival.HeroSanity.Current;
            if (hero == null || !hero.IsAlive || mind == null || mind.Value >= Survival.HeroSanity.Narrow || Cinematics.Cutscene.Active || Time.time < next) return;
            next = Time.time + Random.Range(7f, 12f);
            int alive = 0;
            foreach (var e in EnemyAI.All) if (e != null && !e.IsDead && e.Definition != null && e.Definition.spook == SpookKind.Shadow) alive++;
            if (alive >= 2) return;
            var c = Chapter4Content.Get();
            if (c == null || c.shadow == null || c.enemyPrefab == null) return;
            var root = transform;
            var st = transform.Find("Staging"); if (st == null) { var g = new GameObject("Staging"); g.SetActive(false); st = g.transform; st.SetParent(transform, false); }
            float ang = Random.Range(0f, 360f);
            Vector3 at = hero.transform.position + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * Random.Range(8f, 12f);
            var e2 = Dungeon.EnemyFactory.Spawn(c.enemyPrefab, c.shadow, at, ang + 180f, root, st);
            if (e2 != null) { e2.NoLoot = true; Audio.AudioDirector.Play(SfxKind.Whisper, 0.6f, 0.7f, at); }
        }
    }

    /// <summary>
    /// A broken mind (sanity 0, until back to 10): phantoms come at the hero through the walls — up to three at a
    /// time, a new one every few seconds. They can be cut down, but give nothing; when the hero pulls themselves
    /// together the ones left just fade.
    /// </summary>
    public class SanityPhantoms : MonoBehaviour
    {
        static SanityPhantoms instance;
        readonly List<EnemyAI> alive = new List<EnemyAI>();
        Transform root, staging;
        float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (instance != null) return;
            var go = new GameObject("Sanity Phantoms");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SanityPhantoms>();
        }

        void Update()
        {
            alive.RemoveAll(e => e == null || e.IsDead);
            var hero = Hero.Current;
            var mind = HeroSanity.Current;
            bool on = hero != null && hero.IsAlive && mind != null && HeroSanity.Active && mind.Broken && !Cinematics.Cutscene.Active;
            if (!on)
            {
                // a clear head: whatever was coming fades away
                foreach (var e in alive) if (e != null) StartCoroutine(Fade(e));
                alive.Clear();
                next = Time.time + 2.5f;
                return;
            }
            if (Time.time < next || alive.Count >= 3) return;
            next = Time.time + Random.Range(4.5f, 8f);
            var content = Chapter4Content.Get();
            if (content == null || content.phantom == null || content.enemyPrefab == null) return;
            if (root == null)
            {
                root = new GameObject("Phantoms").transform;   // in the scene: gone with it
                var st = new GameObject("Phantom Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(root, false);
            }
            float ang = Random.Range(0f, 360f);
            Vector3 at = hero.transform.position + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * Random.Range(9f, 13f);
            at.y = hero.transform.position.y;
            var e2 = Dungeon.EnemyFactory.Spawn(content.enemyPrefab, content.phantom, at, ang + 180f, root, staging);
            if (e2 == null) return;
            e2.transform.position = at;   // not snapped to the NavMesh: it comes out of the wall itself
            e2.NoLoot = true;
            alive.Add(e2);
            Audio.AudioDirector.Play(SfxKind.Whisper, 0.7f, Random.Range(0.8f, 1.2f), at);
        }

        IEnumerator Fade(EnemyAI e)
        {
            var rs = e.GetComponentsInChildren<Renderer>();
            foreach (var c in e.GetComponentsInChildren<Collider>()) c.enabled = false;
            e.enabled = false;
            for (float t = 0f; t < 1.2f && e != null; t += Time.deltaTime)
            {
                e.transform.position += Vector3.up * Time.deltaTime * 0.8f;
                foreach (var r in rs) if (r != null) r.transform.localScale *= 1f - Time.deltaTime * 0.8f;
                yield return null;
            }
            if (e != null) Destroy(e.gameObject);
        }
    }
}
