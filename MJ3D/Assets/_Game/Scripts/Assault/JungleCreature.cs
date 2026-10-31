using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// What makes a jungle creature itself (design §3, §5, and the user's answers): on top of the ordinary enemy brain.
    /// <list type="bullet">
    /// <item>Crocodile: lies under the water with only its eyes and a ripple showing; a splash just before it lunges.</item>
    /// <item>Mosquito: its bites build the fever (<see cref="HeroFever"/>); a whine as it comes.</item>
    /// <item>Leech: clings on (<see cref="LeechDrain"/>), draining while he stands in the water.</item>
    /// <item>Constrictor: a hit holds him in place for a moment.</item>
    /// <item>Jaguar: stalks unseen; a growl and the leaves rustling just before the pounce — dodge it and it misses.</item>
    /// <item>Beetle: an armoured shell (its own definition: armour, and fire hurts it most).</item>
    /// <item>Crawler (the sewer): blind; it hears, so walking slowly (or under the rain) passes it.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class JungleCreature : MonoBehaviour
    {
        public enum Kind { Plain, Crocodile, Mosquito, Leech, Constrictor, Jaguar, Beetle, Crawler }

        public Kind kind;

        EnemyAI ai;
        Transform look;
        float lookY, nextBuzz;
        bool hooked;

        void Start()
        {
            ai = GetComponent<EnemyAI>();
            look = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (look != null) lookY = look.localPosition.y;
            ai.WindUpStarted += OnWindUp;
            ai.Struck += OnStruck;
            if (kind == Kind.Crawler) ai.Passive = true;   // it doesn't see him: it hears him (Update)
        }

        void OnDestroy()
        {
            if (ai != null) { ai.WindUpStarted -= OnWindUp; ai.Struck -= OnStruck; }
        }

        void Update()
        {
            var hero = Hero.Current;
            if (ai == null || ai.IsDead || hero == null) return;
            float d = (hero.transform.position - transform.position).magnitude;
            switch (kind)
            {
                case Kind.Crocodile:
                    // under the water until it comes for him: only the eyes and a ripple
                    if (look != null)
                    {
                        float want = ai.IsAggro ? lookY : lookY - 0.55f;
                        var p = look.localPosition; p.y = Mathf.MoveTowards(p.y, want, Time.deltaTime * 2f); look.localPosition = p;
                    }
                    break;
                case Kind.Mosquito:
                    if (ai.IsAggro && Time.time >= nextBuzz) { nextBuzz = Time.time + Random.Range(1.2f, 2.2f); AudioDirector.Play(SfxKind.Buzz, 0.35f, Random.Range(0.9f, 1.15f), transform.position); }
                    break;
                case Kind.Jaguar:
                    // unseen while it stalks (low in the undergrowth); it shows itself as it comes
                    if (look != null) look.gameObject.SetActive(ai.IsAggro || d < 7f);
                    break;
                case Kind.Crawler:
                    // blind: it hears running, fighting, or anyone walking right up to it; slow steps pass it (the rain covers more)
                    if (!ai.IsAggro)
                    {
                        float ear = hero.IsRunning ? 14f : (hero.Movement.Agent.velocity.sqrMagnitude > 4f ? 6f : 2.2f);
                        if (AssaultRain.Amount > 0.2f) ear *= 0.6f;
                        if (d < ear) ai.Notice(true);
                    }
                    break;
            }
        }

        void OnWindUp()
        {
            var at = transform.position;
            switch (kind)
            {
                case Kind.Crocodile: AudioDirector.Play(SfxKind.Splash, 0.9f, 0.75f, at); break;
                case Kind.Jaguar:
                    AudioDirector.Play(SfxKind.Growl, 0.9f, 1f, at);
                    AudioDirector.Play(SfxKind.Gather, 0.4f, 0.7f, at);   // the leaves rustling as it gathers itself
                    break;
                case Kind.Constrictor: AudioDirector.Play(SfxKind.Whisper, 0.6f, 0.6f, at); break;
            }
        }

        /// <summary>Its blow landed (or was about to): what it does beyond the damage.</summary>
        void OnStruck()
        {
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            float d = (hero.transform.position - transform.position).magnitude;
            if (d > ai.Definition.attackRange + 2f) return;   // a miss (dodged)
            switch (kind)
            {
                case Kind.Mosquito: HeroFever.On(hero).Bite(); break;
                case Kind.Constrictor:
                    hero.Status.ApplyRoot(1.8f);
                    Core.UIMessageEvent.Show("The coils close round you!", new Color(1f, 0.7f, 0.5f));
                    break;
                case Kind.Leech:
                    if (!hooked) { hooked = true; LeechDrain.Attach(hero); }
                    break;
            }
        }
    }

    /// <summary>
    /// Leeches on the hero (design: they drain while he's in the water; out of it, fire burns them off fast — Ember or a
    /// torch — or they drop off by themselves after a while).
    /// </summary>
    public class LeechDrain : MonoBehaviour
    {
        public const float DrainShare = 0.012f, DropAfter = 12f;
        Hero hero;
        int count;
        float onLandFor, drained;

        public static void Attach(Hero h)
        {
            var l = h.GetComponent<LeechDrain>() ?? h.gameObject.AddComponent<LeechDrain>();
            l.hero = h;
            l.count++;
            l.onLandFor = 0f;
            Core.UIMessageEvent.Show(l.count == 1 ? "A leech fastens on your leg." : "Another leech.", new Color(0.9f, 0.6f, 0.55f));
        }

        void Update()
        {
            if (hero == null || !hero.IsAlive) { Destroy(this); return; }
            bool wet = Wildwood.WildwoodWater.HeroIn;
            if (wet)
            {
                onLandFor = 0f;
                drained += hero.Damageable.Health.Max * DrainShare * count * Time.deltaTime;
                if (drained >= hero.Damageable.Health.Max * 0.01f)   // a bite of it at a time, not a hurt every frame
                {
                    hero.Damageable.ApplyDamage(new DamageInfo { amount = drained, type = DamageType.Physical, source = null });
                    drained = 0f;
                }
                return;
            }
            onLandFor += Time.deltaTime;
            var light = hero.GetComponent<HeroLight>();
            bool fire = light != null && light.LitRange > 0.1f;
            if (fire || onLandFor >= DropAfter)
            {
                Core.UIMessageEvent.Show(fire ? "You hold the flame to them. They curl up and drop off." : "The leeches let go and drop off.", new Color(0.8f, 0.9f, 0.75f));
                Destroy(this);
            }
        }
    }
}
