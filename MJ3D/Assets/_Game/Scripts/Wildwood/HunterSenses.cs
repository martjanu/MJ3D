using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A Chapter VII hunter's eyes and ears (on an <see cref="EnemyAI"/>, which is made <see cref="EnemyAI.Passive"/>: it no
    /// longer goes for the hero just for being near).
    /// <list type="bullet">
    /// <item>Sees in a cone as far as <see cref="Stealth.SightRange"/> allows; cover hides the hero until he's close.
    /// Seeing fills <see cref="Awareness"/>; full = spotted: the hunter shouts, gives chase and calls the others near
    /// (<see cref="EnemyAI.Notice"/>), and the search level jumps (<see cref="WildwoodManager.ReportSeen"/>).</item>
    /// <item>Hears running (and close walking): turns to look, half aware.</item>
    /// <item>Finds bodies, knocked out or dead, of his own kind in his cone: +1 star once per body.</item>
    /// <item>Knocked out by a blow from behind while unaware (<see cref="Damageable.Intercept"/>): down for
    /// <see cref="WildwoodTuning.knockoutSeconds"/>, then up, shouting if the hero is still near. A blow to him while
    /// he's down kills him.</item>
    /// <item>A <see cref="peaceful"/> one (a merchant, a carter) never fights: seeing the hero he runs off shouting
    /// (that's still being seen), and killing him costs +2 stars.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class HunterSenses : MonoBehaviour
    {
        /// <summary>How far he sees in full daylight.</summary>
        public float sightRange = 18f;
        /// <summary>Carries a torch at night.</summary>
        public bool torch = true;
        /// <summary>Not a fighter (a merchant, a carter, a woodcutter): spotting the hero, he runs off shouting.</summary>
        public bool peaceful;
        /// <summary>XP for knocking him out unseen.</summary>
        public int knockoutXp = 30;
        /// <summary>A dog: smells the hero within <see cref="NoseRange"/> (cover or not, unless he's in water).</summary>
        public bool nose;
        /// <summary>A volunteer: spotting the hero, he doesn't fight but runs off shouting for the others.</summary>
        public bool caller;
        public const float NoseRange = 6f;
        /// <summary>A hut's folk: asleep in bed from dusk to dawn (he sees nothing; running close by or a blow wakes him).</summary>
        public bool sleeper;
        /// <summary>Running within this of a sleeper wakes him (walking doesn't).</summary>
        public const float WakeNoise = 5f;
        public bool Asleep { get; private set; }
        bool woken;
        public HunterKind Kind { get; private set; }

        /// <summary>Set up from its kind (the <see cref="SearchDirector"/> does this right after spawning it).</summary>
        public void Configure(HunterSpec spec)
        {
            Kind = spec.kind; sightRange = spec.sight; torch = spec.torch; nose = spec.nose; caller = spec.caller;
            peaceful = spec.peaceful; knockoutXp = spec.knockoutXp;
            Ai.Peaceful = peaceful;
            // the hunters run you down (not the dogs: they're fast already; not the animals: their own pace)
            var wm = WildwoodManager.Current;
            Ai.ChaseSpeedShare = spec.animal || spec.kind == HunterKind.Hound || peaceful || caller ? 1f : wm != null ? wm.Tuning.chaseSpeed : 1.6f;
            hunts = !spec.animal && !peaceful;
        }

        public static readonly List<HunterSenses> All = new List<HunterSenses>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public EnemyAI Ai { get; private set; }
        /// <summary>0..1 how sure he is something's there; 1 = spotted.</summary>
        public float Awareness { get; private set; }
        public bool Spotted { get; private set; }
        public bool KnockedOut { get; private set; }
        /// <summary>Down (out cold or dead): a body for the others to find.</summary>
        public bool IsBody => KnockedOut || (Ai != null && Ai.IsDead);
        /// <summary>His body was found (raised the stars once).</summary>
        public bool BodyFound { get; private set; }
        /// <summary>The range he sees at right now (for the drawn cone).</summary>
        public float CurrentSight { get; private set; }
        /// <summary>He sees the hero this moment (for the drawn cone's colour).</summary>
        public bool SeesHero { get; private set; }

        float nextThink, koUntil, lookTimer, unseenInChase;
        /// <summary>One of the hunt (not an animal, not a peaceful traveller): the stars make him hit harder.</summary>
        bool hunts;
        /// <summary>The hero is in a warden's gear and passing for one (this think).</summary>
        bool disguised;
        bool hitByHero;
        Vector3 lastSeen;
        bool wasAggro;
        /// <summary>A chase ends when the hero has been out of his sight this long.</summary>
        public const float LoseTrackSeconds = 7f;
        bool canSeeNow;
        Vector3 lookAt;
        CharacterAnimator anim;
        const float Think = 0.15f;

        // ---- cheap with a hundred and eighty of them (the user, 2026-11-14: "it lags when I walk": measured, a frame
        // in which they all thought at once cost 65 to 116 ms here alone)
        int animalSince = -1; bool animal;
        /// <summary>It is one of the wood's animals (asked once: asking every frame, of everybody, was the cost).</summary>
        public bool Animal
        {
            get
            {
                if (animalSince < 0 || Time.frameCount < animalSince + 3) { animal = GetComponent<WildAnimal>() != null; if (animalSince < 0) animalSince = Time.frameCount; }
                return animal;
            }
        }

        /// <summary>How often he looks about, by how far off the hero is (plain rule, for the tests): a man 150 m away
        /// can't see him anyway, and need not look seven times a second.</summary>
        public static float ThinkEvery(float distance) => distance > 120f ? Think * 8f : distance > 60f ? Think * 3f : Think;

        static int bodiesFrame = -1;
        static readonly System.Collections.Generic.List<HunterSenses> bodies = new System.Collections.Generic.List<HunterSenses>();
        /// <summary>Who lies about unfound, worked out once a frame (each of them asked each of them: 32 000 looks a round).</summary>
        static System.Collections.Generic.List<HunterSenses> Bodies()
        {
            if (bodiesFrame == Time.frameCount) return bodies;
            bodiesFrame = Time.frameCount; bodies.Clear();
            foreach (var b in All) if (b != null && b.IsBody && !b.BodyFound) bodies.Add(b);
            return bodies;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBodies() { bodiesFrame = -1; bodies.Clear(); }

        void Awake()
        {
            Ai = GetComponent<EnemyAI>();
            anim = GetComponent<CharacterAnimator>();
            nextThink = Random.value * Think;
            SightCone.Attach(this);
            HunterTorch.Attach(this);
        }

        void OnEnable()
        {
            All.Add(this);
            Ai.Passive = true;
            Ai.NoLeash = StarTiers.On && !Animal;   // Chapter VII: a hunter after him stays after him
            Ai.Peaceful = peaceful;
            Ai.Damageable.Intercept = OnBlow;
            Ai.Damageable.Died += OnDied;
        }

        void OnDisable()
        {
            All.Remove(this);
            if (Ai.Damageable.Intercept == (System.Func<DamageInfo, bool>)OnBlow) Ai.Damageable.Intercept = null;
            Ai.Damageable.Died -= OnDied;
        }

        static float Hour => GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.Hour : 12f;
        static bool Fog => WildwoodManager.Current != null && WildwoodManager.Current.ActiveRegion != null && WildwoodManager.Current.ActiveRegion.fog;
        static float Rain => WildwoodManager.Current != null ? WildwoodManager.Current.Rain : 0f;

        void Update()
        {
            var wm = WildwoodManager.Current;
            var hero = Hero.Current;
            if (KnockedOut) { if (Time.time >= koUntil) Wake(hero, wm); return; }
            if (Ai.IsDead || hero == null) { SeesHero = false; return; }
            if (sleeper && SleepTick(hero)) return;
            float dt = Time.deltaTime;
            var fire = FenFire.Current;
            if (fire != null && FenFire.Burning && fire.Threatens(transform.position, FleeFireWithin, out Vector3 flame)) { RunFromFire(hero, wm, flame); return; }

            if (Time.time >= nextThink)
            {
                nextThink = Time.time + ThinkEvery(Vector3.Distance(hero.transform.position, transform.position)) * Random.Range(0.85f, 1.15f);
                if (RefusesTheBog(wm)) return;
                if (CantGetAtHim(hero)) return;
                if (hunts) Ai.DamageShare = StarTiers.On && wm != null && wm.Search != null ? StarTiers.Strength(wm.Search.Stars) : 1f;
                Look(hero);
                FindBodies(wm);
            }

            // nothing on his mind and nothing in sight: there is nothing more to do this frame (most of them, most frames)
            if (!Ai.IsAggro && !canSeeNow && !Spotted && Awareness <= 0f) { SeesHero = false; wasAggro = false; return; }
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 hp = hero.transform.position;
            float dist = Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(hp.x, 0f, hp.z));
            SeesHero = hero.IsAlive && canSeeNow;

            // called in by another's shout (not his own sighting): he searches from where he stands
            if (Ai.IsAggro && !wasAggro && !Spotted) lastSeen = transform.position;
            wasAggro = Ai.IsAggro;
            if (Ai.IsAggro && Ai.AltTarget != null)
            {
                // fighting off an animal: that's all he's doing (no chase of the hero, no giving up)
                Ai.ChasePoint = null; unseenInChase = 0f;
                if (SeesHero && wm != null && Awareness >= 1f) wm.ReportSeen(false);
                return;
            }
            if (Ai.IsAggro)
            {
                // in a chase: every moment he still has the hero in sight keeps the search climbing
                if (SeesHero && wm != null) wm.ReportSeen(false);
                Awareness = 1f;
                Breath(dt, hp);
                // (lying in a hiding place he is found only by those who saw him go in: HidingPlace)
                bool knows = HidingPlace.Inside == null && !EelDoor.HeroInside && !DellRefuge.HeroIn && (SeesHero || dist < Stealth.CoverFoundAt);
                if (Kind == HunterKind.Hound && StarTiers.On) Bay(hero, hp, dist, knows);   // Chapter VII's hound holds him at bay and gives tongue
                else
                {
                    if (Kind == HunterKind.Hound && Time.time >= nextBark) Bark(0.8f);   // and a hound on the trail bays
                    // he chases what he sees; out of sight, he goes to where the hero was last seen
                    if (knows) { lastSeen = hp; Ai.ChasePoint = null; }
                    else Ai.ChasePoint = lastSeen;
                }
                // out of sight long enough (hidden, or simply gone): he loses the trail and walks back
                unseenInChase = SeesHero || dist < Stealth.CoverFoundAt ? 0f : unseenInChase + dt;
                if (unseenInChase >= (StarTiers.On && wm != null && wm.Search != null ? StarTiers.LoseTrack(wm.Search.Stars) : LoseTrackSeconds))
                {
                    unseenInChase = 0f;
                    Ai.Passive = true;   // walking back he looks with his own eyes again (not "anyone in range")
                    Ai.GiveUp();
                    string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
                    UIMessageEvent.Show(who + World.HeroPronouns.Fill(": “Lost {him}... {He} can't have gone far.”"), new Color(0.9f, 0.8f, 0.6f));
                }
                return;
            }
            if (Spotted)
            {
                // the chase is over (lost him, went home): watchful, and back to his eyes only
                Spotted = false; Ai.Passive = true; Awareness = 0.5f; bayTold = false;
                chaseClock = 0f; Ai.SpeedShare = 1f;
            }
            if (SeesHero)
            {
                Awareness = Mathf.Min(1f, Awareness + Stealth.AwarenessRate(dist, CurrentSight, hero.IsRunning) * (disguised ? WildTasks.DisguiseAwareness : 1f) * dt);
                if (inLight) Awareness = 1f;   // in the light of his own torch: no doubt about it
                lookAt = hp; lookTimer = 1.5f;
            }
            else Awareness = Mathf.Max(0f, Awareness - Stealth.Forget * dt);
            if (Awareness >= 1f) Spot(hero, wm);
            else if (lookTimer > 0f) { lookTimer -= dt; TurnTowards(lookAt, dt); }
        }

        /// <summary>A sleeper's night: down in bed while it's dark (and nobody woke him); true while he sleeps.</summary>
        bool SleepTick(Hero hero)
        {
            bool night = Stealth.Daylight(Hour) < 0.6f;
            if (!night) woken = false;   // a new night, a new sleep
            bool want = night && !woken;
            if (want && !Asleep)
            {
                Asleep = true; Awareness = 0f; SeesHero = false;
                Ai.enabled = false;
                if (Ai.Agent != null && Ai.Agent.enabled && Ai.Agent.isOnNavMesh) Ai.Agent.ResetPath();
                if (anim != null) anim.KnockDown();
            }
            else if (!want && Asleep) WakeUp();
            if (!Asleep) return false;
            SeesHero = false;
            if (hero.IsRunning && (hero.transform.position - transform.position).sqrMagnitude < WakeNoise * WakeNoise)
            {
                woken = true; WakeUp(); Awareness = 0.6f; lookAt = hero.transform.position; lookTimer = 2f;
                return false;
            }
            return true;
        }

        float blockedUntil, blockedSaid;
        /// <summary>How long a man who can't reach him stands off before he looks for a way again (s).</summary>
        public const float StandOffSeconds = 9f;

        /// <summary>The hero is somewhere this one's feet can't take him (across the Cleft's bar, the barricade, a gap): a
        /// man with no bow doesn't stand pressed against the fence (the user, 2026-11-10: "it looks stupid, them leaning on
        /// that bar"). He gives the chase up for a few breaths, falls back a few paces and shouts the others on; archers
        /// stay and shoot. Then he looks for a way again.</summary>
        bool CantGetAtHim(Hero hero)
        {
            if (Time.time < blockedUntil) return true;
            if (blockedUntil > 0f) { blockedUntil = 0f; Ai.Passive = true; }   // (his own eyes again from here)
            if (!Ai.IsAggro || hero == null || !hero.IsAlive || Ai.AltTarget != null || Ai.Definition == null || Ai.Definition.isRanged) return false;
            var agent = Ai.Agent;
            if (agent == null || !agent.enabled || !agent.isOnNavMesh || agent.pathPending || !agent.hasPath) return false;
            if (agent.pathStatus == UnityEngine.AI.NavMeshPathStatus.PathComplete) return false;
            if (agent.remainingDistance > 1.6f) return false;   // still on his way to the nearest he can get
            Vector3 to = hero.transform.position - transform.position; to.y = 0f;
            if (to.magnitude < Ai.Definition.attackRange + 1.5f) return false;   // near enough to strike anyway
            blockedUntil = Time.time + StandOffSeconds;
            Ai.Passive = true; Ai.GiveUp();
            if (TryGetComponent(out HunterPatrol pat)) pat.FleeFrom(hero.transform.position, 1.6f);   // a few paces back from the fence
            if (Kind != HunterKind.Hound && !Animal && Time.time >= blockedSaid)
            {
                blockedSaid = Time.time + 25f;
                string who = Ai.Definition.displayName;
                UIMessageEvent.Show(who + World.HeroPronouns.Fill(": “{He}'s on the far side! Round the other way — cut {him} off!”"), new Color(1f, 0.7f, 0.5f));
            }
            return true;
        }

        /// <summary>The fen's bog (region 3): nobody of the hunt, man or dog, follows a man into it. At its edge he gives
        /// the chase up and backs off to firm ground.</summary>
        bool RefusesTheBog(WildwoodManager wm)
        {
            if (wm == null || wm.Region != WildwoodStory.Marsh || WildwoodStory.Ch9 || wm.ActiveRegion == null || wm.ActiveRegion.terrain == null) return false;
            Vector2 p = WildwoodGround.Local(wm.ActiveRegion, transform.position);
            if (!WildwoodMap.InBog(p.x, p.y)) return false;
            if (Ai.IsAggro)
            {
                Ai.Passive = true; Ai.GiveUp(); Spotted = false; Awareness = 0.4f;
                string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
                if (Kind != HunterKind.Hound) UIMessageEvent.Show(who + World.HeroPronouns.Fill(": “Not in there. The bog can have {him}.”"), new Color(0.9f, 0.8f, 0.6f));
            }
            // back toward the nearest firm ground: south of the belt or north of it, whichever is nearer
            float toZ = p.y - WildwoodMap.BogSouth < WildwoodMap.BogNorth - p.y ? WildwoodMap.BogSouth - 8f : WildwoodMap.BogNorth + 8f;
            if (TryGetComponent(out HunterPatrol pat)) pat.FleeFrom(WildwoodGround.At(wm.ActiveRegion, p.x, p.y + (p.y - toZ)), 4f);
            return true;
        }

        void WakeUp()
        {
            Asleep = false;
            Ai.enabled = true; Ai.Passive = true;
            if (anim != null) anim.GetUp();
        }

        /// <summary>The cone, line of sight, cover, and his ears.</summary>
        void Look(Hero hero)
        {
            canSeeNow = false;
            if (!hero.IsAlive || RoadCart.Riding != null || HidingPlace.Inside != null || EelDoor.HeroInside || (DellRefuge.HeroIn && !Animal)) return;   // under a cart's canvas, lying in a hiding place, or behind the eel-catcher's barred door: nothing to see or hear
            var light = hero.GetComponent<HeroLight>();
            bool lit = light != null && light.LitRange > 0.1f;
            // in the fen fire's thick smoke he can hardly be made out, unless he's right there
            var fire = FenFire.Current;
            if (fire != null && fire.SmokeAtHero > 0.5f && (hero.transform.position - transform.position).sqrMagnitude > 16f) return;
            CurrentSight = Stealth.SightRange(sightRange, Hour, Rain, Fog, lit, torch);
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 hp = hero.transform.position;
            Vector3 flat = hp - transform.position; flat.y = 0f;
            float dist = flat.magnitude;
            bool inCone = Stealth.InCone(eye, transform.forward, hp, CurrentSight);
            if (inCone && !Stealth.HiddenByCover(WildwoodCover.HeroHidden, dist) && Mathf.Abs(hp.y - transform.position.y) < 4f)
                canSeeNow = CombatQuery.HasLineOfSight(eye, hp + Vector3.up * 1.2f, Layers.WallMask);
            // in a road warden's gear he's one of the watch to anyone not right beside him (unless he runs, or they're already after him)
            disguised = !nose && !Ai.IsAggro && !hero.IsRunning && WildTasks.DisguisedNow;
            if (disguised && !WildTasks.SeenThrough(dist, StarsNow)) canSeeNow = false;
            // by night, inside the circle of his own torch: seen at once, whichever way he's looking (the user,
            // 2026-11-13: "if I walk into their light they must go for me straight away, and whistle"). Cover still
            // hides, a warden's gear still passes, a wall still stands between
            inLight = false;
            if (StarTiers.On && InTorchLight(torch && !nose, Hour, dist) && !(disguised && !WildTasks.SeenThrough(dist, StarsNow))
                && !Stealth.HiddenByCover(WildwoodCover.HeroHidden, dist) && Mathf.Abs(hp.y - transform.position.y) < 4f
                && CombatQuery.HasLineOfSight(eye, hp + Vector3.up * 1.2f, Layers.WallMask))
            { canSeeNow = true; inLight = true; }
            // a dog's nose: close by, cover or not, unless the water's washed him clean
            if (nose && !canSeeNow && dist <= NoseRange && !WildwoodWater.HeroIn) canSeeNow = true;
            // his ears: a running hero cracks branches; walking is heard close by
            var agent = hero.Movement != null ? hero.Movement.Agent : null;
            bool moving = agent != null && agent.velocity.sqrMagnitude > 0.2f;
            if (!canSeeNow && dist <= Stealth.NoiseRange(hero.IsRunning, moving, Rain) && !Ai.IsAggro)
            {
                if (Awareness < 0.5f) Awareness = 0.5f;
                lookAt = hp; lookTimer = 2.5f;
            }
        }

        /// <summary>The stars up now (0 where there is no search).</summary>
        public static float StarsNow { get { var w = WildwoodManager.Current; return w != null && w.Search != null ? w.Search.Stars : 0f; } }

        bool inLight, bayTold;
        float chaseClock, nextPant;

        /// <summary>How long a hunter can sprint after him, how long he then stands winded, how long he only jogs after
        /// that; his speed in each, as a share of his own (the user, 2026-11-14: "make the ones chasing me a little
        /// slower; they must always chase; but if they sprint they run out of breath and stand in one place, and then I
        /// can get away and hide"; his choice: 10 s, then 5 s standing).</summary>
        public const float SprintSeconds = 10f, WindedSeconds = 5f, JogSeconds = 10f, SprintShare = 0.95f, JogShare = 0.75f;

        /// <summary>His speed's share this long into a chase (plain rule, for the tests): sprint, stand, jog, and round again.</summary>
        public static float BreathShare(float chaseSeconds)
        {
            float t = Mathf.Repeat(Mathf.Max(0f, chaseSeconds), SprintSeconds + WindedSeconds + JogSeconds);
            return t < SprintSeconds ? SprintShare : t < SprintSeconds + WindedSeconds ? 0f : JogShare;
        }

        /// <summary>A man in a chase runs himself out of breath (not a hound, not Chapter IX's soldiers).</summary>
        void Breath(float dt, Vector3 hp)
        {
            if (!StarTiers.On || Kind == HunterKind.Hound || Animal) return;
            float was = BreathShare(chaseClock);
            chaseClock += dt;
            float now = BreathShare(chaseClock);
            Ai.SpeedShare = now;
            if (now <= 0f && was > 0f && Time.time >= nextPant && (hp - transform.position).sqrMagnitude < 40f * 40f)
            {
                nextPant = Time.time + 4f;
                Audio.AudioDirector.Play(Audio.SfxKind.Cough, 0.5f, Random.Range(0.8f, 0.95f), transform.position);
                string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
                UIMessageEvent.Show(who + " is out of breath: he stops, bent double.", new Color(0.8f, 0.9f, 1f));
            }
        }

        /// <summary>How near a man's mates must be to notice him go down (m).</summary>
        public const float MateNotice = 9f;

        /// <summary>A man goes down (knocked out, or killed by the hero): whoever walks with him knows at once and turns on
        /// the hero (the user, 2026-11-14: "if two walk together and I take one, the other turns on me straight away: he
        /// sees his mate's light is gone. Those who walk alone I can take unseen; out of a group, everyone turns").</summary>
        void MatesNotice(Hero hero, WildwoodManager wm)
        {
            if (!StarTiers.On || hero == null) return;
            bool any = false;
            foreach (var h in new System.Collections.Generic.List<HunterSenses>(All))
            {
                if (h == null || h == this || h.IsBody || h.Asleep || h.Ai == null || h.Ai.IsDead || h.Animal) continue;
                if ((h.transform.position - transform.position).sqrMagnitude > MateNotice * MateNotice) continue;
                if (h.Spotted || h.Ai.IsAggro) continue;
                h.Awareness = 1f; h.inLight = false;
                h.Spot(hero, wm);
                any = true;
            }
            if (any) UIMessageEvent.Show("The man beside him turns: he saw him go down.", new Color(1f, 0.7f, 0.5f));
        }
        /// <summary>How far a torch's light reaches round the man who carries it, how far his whistle is heard, how far
        /// off a hound stands to bay and how far its baying carries (m).</summary>
        public const float TorchLight = 7f, WhistleHeard = 55f, HoundStandOff = 5f, BayHeard = 45f;

        /// <summary>Is someone this far from a torch-bearer standing in his light (plain rule, for the tests)? By night only.</summary>
        public static bool InTorchLight(bool carriesTorch, float hour, float distance)
            => carriesTorch && distance <= TorchLight && Stealth.Daylight(hour) < 0.6f;

        /// <summary>He blows his whistle: everyone who hears it comes for where the hero stands.</summary>
        void Whistle(Hero hero)
        {
            Audio.AudioDirector.Play(Audio.SfxKind.Whistle, 1f, Random.Range(0.95f, 1.05f), transform.position);
            string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
            UIMessageEvent.Show(who + " has you in his light, and blows his whistle. Everyone who hears it is coming.", new Color(1f, 0.6f, 0.45f));
            AlertOthers(WhistleHeard, hero.transform.position);
        }

        /// <summary>Chapter VII's hound (the user, 2026-11-13: "a dog that's on me doesn't attack: it keeps some 5 m off
        /// and barks, and the barking tells the people round about where I am: they go to where the dog is. I have to
        /// kill it quickly and move on, or it just keeps barking"). It never bites: it stands off, and every bark calls
        /// in whoever hears it, to the hound.</summary>
        void Bay(Hero hero, Vector3 hp, float dist, bool knows)
        {
            if (!knows) { Ai.ChasePoint = lastSeen; if (Time.time >= nextBark) Bark(0.8f); return; }
            lastSeen = hp;
            // it comes up to its distance and holds there; if he walks at it, it stands its ground and keeps baying
            Vector3 away = transform.position - hp; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -hero.transform.forward;
            Ai.ChasePoint = dist > HoundStandOff + 1.5f ? hp + away.normalized * HoundStandOff : transform.position;
            if (dist <= HoundStandOff + 2f) TurnTowards(hp, Time.deltaTime);
            if (Time.time < nextBark) return;
            nextBark = Time.time + Random.Range(1.1f, 1.9f);
            Audio.AudioDirector.Play(Audio.SfxKind.Bark, 1f, Random.Range(0.85f, 1.0f), transform.position);
            BarkLook();
            AlertAround(transform.position, BayHeard, transform.position, this);
            if (!bayTold)
            {
                bayTold = true;
                UIMessageEvent.Show("A hound has you. It won't bite, and it won't stop baying: everyone in earshot is coming to it. Kill it, or lose it.", new Color(1f, 0.7f, 0.5f));
            }
        }

        void TurnTowards(Vector3 p, float dt)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 220f * dt);
        }

        void Spot(Hero hero, WildwoodManager wm)
        {
            Spotted = true;
            if (wm != null) wm.ReportSeen(true);
            if (inLight && Kind != HunterKind.Hound) Whistle(hero);
            if (caller)
            {
                // a volunteer: he shouts the hunters in and runs for it
                UIMessageEvent.Show(Shout(true), new Color(1f, 0.75f, 0.5f));
                Ai.Passive = true;
                AlertOthers(40f, hero.transform.position);
                if (TryGetComponent(out HunterPatrol pat)) pat.FleeFrom(hero.transform.position, 9f);
                return;
            }
            if (peaceful)
            {
                UIMessageEvent.Show(Shout(true), new Color(1f, 0.75f, 0.5f));
                Ai.Passive = true;   // a merchant doesn't fight: he runs and shouts (the chase is the hunters')
                AlertOthers(25f, hero.transform.position);
                if (TryGetComponent(out HunterPatrol pp)) pp.FleeFrom(hero.transform.position, 12f);
                return;
            }
            if (Kind == HunterKind.Hound) Bark(1f);   // a dog gives tongue; it doesn't shout
            else UIMessageEvent.Show(Shout(false), new Color(1f, 0.6f, 0.45f));
            Ai.Passive = false;
            lastSeen = hero.transform.position; Ai.ChasePoint = null;
            Ai.Notice(true);
        }

        /// <summary>Within this of the flames, everyone runs (the fen fire).</summary>
        public const float FleeFireWithin = 40f;
        float nextFlee; bool shoutedInFire;

        /// <summary>The fen fire: he runs from the flames and fights nobody. Seeing the hero, he still shouts (the stars
        /// rise, at half the rate while it burns); he won't chase.</summary>
        void RunFromFire(Hero hero, WildwoodManager wm, Vector3 flame)
        {
            if (Ai.IsAggro) { Ai.Passive = true; Ai.GiveUp(); }
            Spotted = false; Awareness = 0f; Ai.ChasePoint = null;
            if (Time.time >= nextFlee && TryGetComponent(out HunterPatrol pat)) { nextFlee = Time.time + 2f; pat.FleeFrom(flame, 6f); }
            if (Time.time >= nextThink) { nextThink = Time.time + Think; Look(hero); }
            SeesHero = hero.IsAlive && canSeeNow;
            if (!SeesHero || wm == null) return;
            wm.ReportSeen(!shoutedInFire);
            if (!shoutedInFire)
            {
                shoutedInFire = true;
                string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
                UIMessageEvent.Show(who + World.HeroPronouns.Fill(": “There — the Traveler! ...Forget {him}, the fire's coming! RUN!”"), new Color(1f, 0.7f, 0.45f));
            }
        }

        /// <summary>Caught in the fen fire: dead, and the fire's doing (his body raises no stars; it was no innocent the hero killed).</summary>
        public void BurnedToDeath()
        {
            BodyFound = true; KnockedOut = false;
            Ai.Damageable.Kill();
        }

        AI.CreatureVisual creature;
        /// <summary>The hound is seen to bark as it is heard to.</summary>
        void BarkLook()
        {
            if (creature == null) creature = GetComponentInChildren<AI.CreatureVisual>();
            if (creature != null) creature.Bark();
        }

        float nextBark;
        void Bark(float volume)
        {
            nextBark = Time.time + Random.Range(2.5f, 5f);
            Audio.AudioDirector.Play(Audio.SfxKind.Bark, volume, Random.Range(0.85f, 1.0f), transform.position);
            BarkLook();
        }

        /// <summary>Someone is on the hero's heels (a hunter, not an animal, in a chase within <paramref name="within"/> m):
        /// the way out of a region won't take him (<see cref="RegionExit"/>).</summary>
        public static bool HeroChased(Vector3 hero, float within)
        {
            foreach (var h in All)
            {
                if (h == null || h.IsBody || h.peaceful || h.caller || !h.Ai.IsAggro || h.Ai.AltTarget != null) continue;
                if (h.Animal) continue;
                if ((h.transform.position - hero).sqrMagnitude < within * within) return true;
            }
            return false;
        }

        /// <summary>The hunters around hear the shout and come.</summary>
        void AlertOthers(float radius, Vector3 heroAt) => AlertAround(transform.position, radius, heroAt, this);

        /// <summary>A shout at <paramref name="from"/> (a volunteer, a traveller, a carter): the hunters within
        /// <paramref name="radius"/> come for where the hero was seen.</summary>
        public static void AlertAround(Vector3 from, float radius, Vector3 heroAt, HunterSenses except = null)
        {
            foreach (var h in All)
            {
                if (h == except || h.peaceful || h.caller || h.IsBody || h.Asleep || h.Ai.IsAggro || h.Animal) continue;
                if ((h.transform.position - from).sqrMagnitude > radius * radius) continue;
                h.Awareness = 1f; h.Spotted = true; h.Ai.Passive = false; h.lastSeen = heroAt; h.Ai.ChasePoint = heroAt; h.Ai.Notice(false);
            }
        }

        string Shout(bool fleeing)
        {
            string who = Ai.Definition != null ? Ai.Definition.displayName : "Someone";
            string[] lines = fleeing
                ? new[] { "It's {him} — the one on the posters! Guards! GUARDS!", "Murderer! {He}'s here! Help!", "It's the Traveler! Run!" }
                : new[] { "There! In the trees — that's {him}!", "Over here! I've got {him}!", "Wanted {man}! Take {him}!", "It's " + World.HeroEpithet.Lower + "! Take {him}!" };
            return who + ": “" + World.HeroPronouns.Fill(lines[Random.Range(0, lines.Length)]) + "”";
        }

        /// <summary>A body of his own kind in his cone: found once (the whole wood hears of it).</summary>
        void FindBodies(WildwoodManager wm)
        {
            if (peaceful) return;
            var down = Bodies();
            if (down.Count == 0) return;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            foreach (var b in down)
            {
                if (b == this || !b.IsBody || b.BodyFound) continue;
                Vector3 bp = b.transform.position;
                if (!Stealth.InCone(eye, transform.forward, bp, Mathf.Max(CurrentSight, 6f))) continue;
                if (!CombatQuery.HasLineOfSight(eye, bp + Vector3.up * 0.4f, Layers.WallMask)) continue;
                b.BodyFound = true;
                if (wm != null) wm.ReportBodyFound();
                Awareness = Mathf.Max(Awareness, 0.6f); lookAt = bp; lookTimer = 3f;
                string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
                UIMessageEvent.Show(who + ": “" + (b.KnockedOut ? World.HeroPronouns.Fill("Someone's down — {he}'s close! Search the brush!") : "Gods, he's dead. Find the one who did this!") + "”", new Color(1f, 0.7f, 0.5f));
                return;
            }
        }

        // ------------------------------------------------------------------ knockouts

        /// <summary>A blow before it lands: from behind into someone unaware it knocks him out; into a man already down it kills.</summary>
        bool OnBlow(DamageInfo info)
        {
            var hero = Hero.Current;
            // bitten by an animal: he turns on it (not on the hero)
            if (info.source != null && info.source.TryGetComponent(out WildAnimal beast) && beast.TryGetComponent(out EnemyAI beastAi) && !beastAi.IsDead)
            {
                if (KnockedOut) return false;
                if (!peaceful && !caller) { Ai.AltTarget = beastAi.Damageable; Ai.Notice(false); }
                else if (TryGetComponent(out HunterPatrol run)) run.FleeFrom(beast.transform.position, 8f);
                return false;
            }
            if (hero == null || info.source != hero.gameObject) { hitByHero = false; return false; }
            hitByHero = true;
            if (Asleep) { woken = true; WakeUp(); Awareness = 1f; return false; }   // a blow wakes him (and lands)
            if (KnockedOut)
            {
                // finishing a man who's down: one blow
                KnockedOut = false;
                Ai.enabled = true;
                Ai.Damageable.Kill();
                return true;
            }
            if (peaceful || Ai.IsAggro || Awareness >= 0.99f) return false;
            if (!Stealth.Behind(transform.position, transform.forward, hero.transform.position)) return false;
            KnockOut(hero);
            return true;
        }

        void KnockOut(Hero hero)
        {
            var wm = WildwoodManager.Current;
            KnockedOut = true; BodyFound = false; Awareness = 0f; SeesHero = false;
            koUntil = Time.time + (wm != null ? wm.Tuning.knockoutSeconds : 330f);
            Ai.enabled = false;
            if (Ai.Agent != null && Ai.Agent.enabled && Ai.Agent.isOnNavMesh) Ai.Agent.ResetPath();
            if (anim != null) anim.KnockDown();
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.8f, 0.9f, transform.position);
            UIMessageEvent.Show("Out cold. He'll be up in a few minutes — and shouting. Search him while he's down.", new Color(0.8f, 0.85f, 0.95f));
            Pockets(hero);
            MatesNotice(hero, wm);
            var prog = hero.GetComponent<HeroProgression>();
            if (prog != null && knockoutXp > 0) prog.GiveXp(knockoutXp, transform.position);
        }

        // ---- a man out cold can be searched (the user, 2026-11-10: "knock a warden out and you can take all his things, but
        // he isn't dead"): what he carries is rolled once, the first time he goes down; what the hero leaves is still his
        // when he wakes, and all there is on him if he's killed later. A road warden's are his cap, tabard, gloves and boots.
        readonly System.Collections.Generic.List<Items.ItemInstance> carried = new System.Collections.Generic.List<Items.ItemInstance>();
        int carriedGold;
        bool searchedOnce;
        Interaction.Corpse pockets;

        void Pockets(Hero hero)
        {
            if (Animal) return;
            pockets = GetComponent<Interaction.Corpse>();
            if (pockets == null) pockets = gameObject.AddComponent<Interaction.Corpse>();
            string who = (Ai.Definition != null ? Ai.Definition.displayName : "Hunter") + " (out cold)";
            if (!searchedOnce)
            {
                searchedOnce = true;
                pockets.Fill(Ai.Definition != null ? Ai.Definition.lootTable : null, who);
                if (Kind == HunterKind.Guard) WildTasks.GearInto(pockets, hero);
            }
            else { pockets.Restore(carried, carriedGold); pockets.SetTitle(who); }
            Remember();
            pockets.Changed -= Remember; pockets.Changed += Remember;
        }

        /// <summary>What is on him now (kept through his waking and his death: the game rolls a dead man's loot afresh).</summary>
        void Remember()
        {
            if (pockets == null) return;
            carried.Clear(); carried.AddRange(pockets.Items); carriedGold = pockets.Gold;
        }

        void Wake(Hero hero, WildwoodManager wm)
        {
            if (pockets != null) { Remember(); pockets.Changed -= Remember; Destroy(pockets); pockets = null; if (Ai.Damageable != null) Ai.Damageable.SetTint(Color.white); }
            KnockedOut = false; BodyFound = false;
            Ai.enabled = true;
            Ai.Passive = true;
            if (anim != null) anim.GetUp();
            Awareness = 0.6f;
            if (hero == null || !hero.IsAlive || wm == null) return;
            if (Vector3.Distance(hero.transform.position, transform.position) <= wm.Tuning.wakeShoutRange)
            {
                wm.Search.Add(wm.Tuning.wakeShout);
                wm.Persist();
                string who = Ai.Definition != null ? Ai.Definition.displayName : "A hunter";
                UIMessageEvent.Show(who + World.HeroPronouns.Fill(": “{He} was here! {He}'s still close — after {him}!”"), new Color(1f, 0.6f, 0.45f));
                lookAt = hero.transform.position; lookTimer = 3f;
            }
        }

        /// <summary>A frame after he dies (his body's loot is rolled by then): a man searched while he was out has only what
        /// was left on him; a warden killed outright carries his gear like any other.</summary>
        System.Collections.IEnumerator DeadMansThings(Hero hero)
        {
            yield return null;
            var body = GetComponent<Interaction.Corpse>();
            if (body == null) yield break;
            if (searchedOnce) body.Restore(carried, carriedGold);
            else if (Kind == HunterKind.Guard) WildTasks.GearInto(body, hero);
            pockets = null;
        }

        void OnDied()
        {
            KnockedOut = false;
            var hero = Hero.Current;
            if (pockets != null) { pockets.Changed -= Remember; }
            StartCoroutine(DeadMansThings(hero));
            if (hitByHero && hero != null && hero.IsAlive) MatesNotice(hero, WildwoodManager.Current);
            if (peaceful && hitByHero && WildwoodManager.Current != null && hero != null && hero.IsAlive) WildwoodManager.Current.ReportPeacefulKilled();
        }
    }
}
