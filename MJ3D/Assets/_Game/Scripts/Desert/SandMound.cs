using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// The siege of Sunwell: a sandworm tunnelling just under the sand toward the Elder, seen as a racing mound
    /// with a trail of dust. Strike it (sword or spell) and it turns on you instead; strike it hard enough and it
    /// dives away for good. If it reaches the Elder, a warning circle opens under her and the worm bursts up.
    /// Bursting at the hero: a warning circle too, so it can be dodged.
    /// </summary>
    [RequireComponent(typeof(Damageable), typeof(StatusEffects))]
    public class SandMound : MonoBehaviour
    {
        static readonly Color Sand = new Color(0.82f, 0.66f, 0.42f), SandDark = new Color(0.55f, 0.4f, 0.24f);
        public const float BiteRange = 2.4f;

        public Damageable Damageable { get; private set; }
        public bool Turned { get; private set; }
        public bool Done { get; private set; }
        /// <summary>
        /// Villagers on the way: asked every few frames for anyone close to the mound (null = nobody). A mound going for
        /// the Elder snaps them up in passing — they die at once — then goes on for her.
        /// </summary>
        public System.Func<Vector3, Transform> PreyNear;
        /// <summary>Swallow this villager now (the siege's chaos plays the worm and removes them).</summary>
        public System.Action<Transform> Devour;
        /// <summary>The prey it was after got away (the mound was killed or sank).</summary>
        public System.Action<Transform> Release;

        void LetGo() { if (prey != null && Release != null) Release(prey); prey = null; }
        Transform prey;
        float nextPreyCheck;

        /// <summary>Raised when it reaches its first target (the Elder) and bites.</summary>
        public event System.Action<SandMound> BitTarget;

        Transform target;
        float speed;
        Transform mound;
        float nextPuff;
        bool striking;

        public static SandMound Spawn(Vector3 at, Transform target, float speed, float hp)
        {
            var go = new GameObject("Sand Mound");
            go.transform.position = at;   // the caller gives the plaza height: it stays on it (never climbs onto a roof)
            go.layer = Layers.Enemy;
            var m = go.AddComponent<SandMound>();
            m.target = target; m.speed = speed;
            m.Damageable.Configure(hp, 0f, 0f, null, CreatureTag.Beast);
            return m;
        }

        void Awake()
        {
            Damageable = GetComponent<Damageable>();
            Damageable.Configure(60f, 0f, 0f, null, CreatureTag.Beast);
            Damageable.Damaged += OnHit;
            Damageable.Died += OnDied;
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.6f, 0f); col.height = 2.2f; col.radius = 1.4f;
            mound = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            Destroy(mound.GetComponent<Collider>());
            mound.SetParent(transform, false);
            mound.localPosition = new Vector3(0f, -0.15f, 0f);
            mound.localScale = new Vector3(2.4f, 1.1f, 2.8f);
            var mat = new Material(Core.ShaderLibrary.Lit);
            mat.SetColor("_BaseColor", new Color(0.6f, 0.43f, 0.25f)); mat.SetFloat("_Smoothness", 0.05f);   // churned, darker sand: easy to spot
            mound.GetComponent<Renderer>().sharedMaterial = mat;
            Damageable.CacheRenderers();
            // the game-wide bar over every monster (2026-11-25), above the racing mound
            UI.EnemyHealthBars.Track(Damageable, "Sandworm", () => transform.position + Vector3.up * 2.4f, () => !Done);
        }

        void OnHit(DamageResult r, DamageInfo info)
        {
            if (Done) return;
            if (!Turned && info.source != null && info.source.GetComponentInParent<Hero>() != null)
            {
                Turned = true;
                target = Hero.Current != null ? Hero.Current.transform : target;
                speed *= 1.25f;
                SpellVfx.Burst(transform.position + Vector3.up * 0.5f, 1.6f, new Color(1f, 0.45f, 0.2f));
                Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.45f, 1.5f, transform.position);
                if (striking) { StopAllCoroutines(); striking = false; }   // pulled off the Elder at the last second
            }
        }

        void OnDied()
        {
            LetGo();
            if (Done) return;
            Done = true;
            StopAllCoroutines();
            SpellVfx.Burst(transform.position + Vector3.up * 0.4f, 2.6f, Sand);
            SpellVfx.Burst(transform.position + Vector3.up * 1.2f, 1.8f, SandDark);
            Audio.AudioDirector.Play(Audio.SfxKind.EnemyDie, 0.7f, 0.6f, transform.position);
            Destroy(gameObject, 0.05f);
        }

        /// <summary>Goes straight for the hero (a worm hunting in the ruins), not for the Elder.</summary>
        public void HuntHero()
        {
            Turned = true;
            target = Hero.Current != null ? Hero.Current.transform : target;
        }

        /// <summary>The siege is over: sink away without a fight.</summary>
        public void Sink()
        {
            LetGo();
            if (Done) return;
            Done = true;
            StopAllCoroutines();
            Damageable.Invulnerable = true;
            SpellVfx.Burst(transform.position + Vector3.up * 0.3f, 2f, Sand);
            Destroy(gameObject, 0.05f);
        }

        void Update()
        {
            if (Done || striking || target == null) return;
            // a wobbling mound
            float k = Time.time * 7f + GetInstanceID();
            mound.localScale = new Vector3(2.4f + Mathf.Sin(k) * 0.15f, 1.1f + Mathf.Sin(k * 1.3f) * 0.12f, 2.8f + Mathf.Cos(k) * 0.15f);
            if (Time.time >= nextPuff) { SpellVfx.Burst(transform.position + Vector3.up * 0.4f, 2f, Sand); nextPuff = Time.time + 0.12f; }
            // someone in its path? they go first
            if (!Turned && PreyNear != null && prey == null && Time.time >= nextPreyCheck)
            {
                nextPreyCheck = Time.time + 0.2f;
                prey = PreyNear(transform.position);
            }
            if (prey != null && !Turned)
            {
                Vector3 pd = prey.position - transform.position; pd.y = 0f;
                if (pd.magnitude <= 1.8f)
                {
                    var v = prey; prey = null;
                    if (Devour != null) Devour(v);
                    nextPreyCheck = Time.time + 1.2f;   // a moment to swallow before the next one
                    return;
                }
                transform.position += pd.normalized * speed * 1.4f * Time.deltaTime;   // a lunge for the easy meal
                transform.rotation = Quaternion.LookRotation(pd.normalized);
                return;
            }
            Vector3 d = target.position - transform.position; d.y = 0f;
            float range = Turned ? 2.6f : BiteRange;
            if (d.magnitude <= range) { StartCoroutine(Strike()); return; }
            Vector3 step = d.normalized * speed * Time.deltaTime;
            transform.position += step;
            transform.rotation = Quaternion.LookRotation(d.normalized);
        }

        IEnumerator Strike()
        {
            striking = true;
            Vector3 at = target != null ? target.position : transform.position;
            at.y = transform.position.y;   // the bite comes up out of the same ground
            float warn = Turned ? 0.75f : 1.1f;
            BossTelegraphs.Circle(at, 2.2f, warn, Turned ? new Color(1f, 0.45f, 0.2f) : new Color(1f, 0.2f, 0.15f));
            for (float t = 0f; t < warn; t += 0.12f)
            {
                SpellVfx.Burst(at + Random.insideUnitSphere * 1.6f + Vector3.up * 0.1f, 0.9f, Sand);
                yield return new WaitForSeconds(0.12f);
            }
            // the worm bursts up through the sand
            transform.position = at;
            SpellVfx.Burst(at + Vector3.up * 0.5f, 3.2f, Sand);
            SpellVfx.Burst(at + Vector3.up * 2f, 2.2f, SandDark);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.8f, 0.8f, at);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.35f);
            StartCoroutine(Jaws(at));
            if (Turned)
            {
                var hero = Hero.Current;
                if (hero != null && hero.IsAlive)
                {
                    Vector3 hd = hero.transform.position - at; hd.y = 0f;
                    if (hd.magnitude <= 2.4f)
                    {
                        var info = DamageInfo.Simple(Mathf.Max(18f, hero.Damageable.Health.Max * 0.16f), DamageType.Physical, gameObject);
                        info.knockback = 3f; info.hitPoint = hero.transform.position + Vector3.up;
                        hero.Damageable.ApplyDamage(info);
                    }
                }
            }
            else if (BitTarget != null) BitTarget(this);
            yield return new WaitForSeconds(1.15f);   // the jaws sink first
            Done = true;
            Destroy(gameObject);
        }

        /// <summary>A quick worm head out of the sand: a ring of teeth that snaps and sinks.</summary>
        IEnumerator Jaws(Vector3 at)
        {
            var head = new GameObject("Worm Head").transform;
            head.position = at;
            var mat = new Material(Core.ShaderLibrary.Lit); mat.SetColor("_BaseColor", SandDark);
            var mouth = new Material(Core.ShaderLibrary.Lit); mouth.SetColor("_BaseColor", new Color(0.35f, 0.08f, 0.07f));
            Transform top = null;
            for (int i = 0; i < 4; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(head, false); s.transform.localPosition = new Vector3(0f, i * 1.1f, 0f);
                s.transform.localScale = new Vector3(1.9f - i * 0.12f, 1.5f, 1.9f - i * 0.12f);
                s.GetComponent<Renderer>().sharedMaterial = mat;
                top = s.transform;
            }
            Sandworm.AddMaw(top);   // a real head: lips, throat and teeth, like the great worms
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { head.position = at + Vector3.up * Mathf.Lerp(-4.5f, 0f, t / 0.35f); yield return null; }
            yield return new WaitForSeconds(0.25f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { if (head == null) yield break; head.position = at + Vector3.up * Mathf.Lerp(0f, -5f, t / 0.4f); yield return null; }
            if (head != null) Destroy(head.gameObject);
            Destroy(mat); Destroy(mouth);
        }

        void OnDestroy()
        {
            if (Damageable != null) { Damageable.Damaged -= OnHit; Damageable.Died -= OnDied; }
        }
    }
}
