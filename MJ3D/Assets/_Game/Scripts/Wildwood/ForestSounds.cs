using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The forest's life between the beds of birds and crickets (design, "Sound and music"; the rule: whatever would
    /// sound, sounds):
    /// <list type="bullet">
    /// <item>by day, birds calling in the trees around him, thick and fast in the dawn chorus (not in the rain);</item>
    /// <item>owls only in the true dark (<see cref="DeepNight"/>), somewhere in the trees (not in the rain);</item>
    /// <item>frogs from dusk to dawn at the nearest water (anywhere in the fen), gnats whining in the fen at dusk;</item>
    /// <item>wolves howling at night, from where the region's wolves really are;</item>
    /// <item>a farm dog far off by the great road at 0–1 stars; with the hunt on, the hounds bay (<see cref="HunterSenses"/>);</item>
    /// <item>the hunters' horn when the search climbs to a new star from two up, from the nearest hunter;</item>
    /// <item>in the hamlet under the hill, low voices from its people (its torches crackle on their own).</item>
    /// </list>
    /// Footsteps, twigs and wading are <see cref="Footsteps"/>; the river is a <see cref="WaterSound"/>.
    /// </summary>
    public class ForestSounds : MonoBehaviour
    {
        float nextOwl, nextHowl, nextDog, nextMurmur, hornReady, nextBird, nextFrog, nextGnat;

        /// <summary>The true dark, when the owls are out (plain rule, for the tests): the user heard hooting by day,
        /// 2026-11-10. The beds change at dusk; an owl waits for night.</summary>
        public static bool DeepNight(float hour) { hour = Mathf.Repeat(hour, 24f); return hour >= 20.5f || hour < 4.5f; }
        /// <summary>Full day, when the day's birds call; the dawn chorus is its first two hours.</summary>
        public static bool BirdDay(float hour) { hour = Mathf.Repeat(hour, 24f); return hour >= 5.5f && hour < 19f; }
        public static bool DawnChorus(float hour) { hour = Mathf.Repeat(hour, 24f); return hour >= 5.5f && hour < 7.5f; }
        /// <summary>Dusk to dawn: the frogs.</summary>
        public static bool FrogHours(float hour) { hour = Mathf.Repeat(hour, 24f); return hour >= 18.5f || hour < 5.5f; }

        int lastStars;

        void Start()
        {
            nextOwl = Time.time + Random.Range(8f, 20f);
            nextHowl = Time.time + Random.Range(30f, 60f);
            nextDog = Time.time + Random.Range(20f, 45f);
            nextMurmur = Time.time + 3f;
            nextBird = Time.time + Random.Range(3f, 8f);
            nextFrog = Time.time + Random.Range(5f, 12f);
            nextGnat = Time.time + Random.Range(10f, 25f);
        }

        void Update()
        {
            var wm = WildwoodManager.Current;
            var hero = Hero.Current;
            if (wm == null || hero == null || Cinematics.Cutscene.Active) return;
            Vector3 h = hero.transform.position;
            if (Time.frameCount % 3 == 0) Steps(h);   // (a step lasts a quarter of a second at the least: every third frame will do)
            if (!WildwoodStory.Ch9 && wm.Region >= WildwoodStory.Village) { Murmur(h); return; }
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool night = Stealth.Daylight(hour) < 0.6f, wet = wm.Rain > 0.2f;

            if (Time.time >= nextOwl)
            {
                nextOwl = Time.time + Random.Range(25f, 60f);
                if (DeepNight(hour) && !wet) AudioDirector.Play(SfxKind.Owl, Random.Range(0.35f, 0.55f), Random.Range(0.92f, 1.06f), Around(h, 18f, 32f));
            }
            if (Time.time >= nextBird)
            {
                // the day's birds: a call from one tree, sometimes answered from another; many at dawn
                bool dawn = DawnChorus(hour);
                nextBird = Time.time + (dawn ? Random.Range(2.5f, 6f) : Random.Range(8f, 20f));
                if (BirdDay(hour) && !wet)
                {
                    AudioDirector.Play(SfxKind.Birdcall, Random.Range(0.14f, 0.26f), Random.Range(0.85f, 1.25f), Around(h, 14f, 34f));
                    if (Random.value < (dawn ? 0.6f : 0.3f)) AudioDirector.Play(SfxKind.Birdcall, Random.Range(0.1f, 0.18f), Random.Range(0.9f, 1.35f), Around(h, 24f, 45f));
                }
            }
            bool fen = !WildwoodStory.Ch9 && wm.Region == WildwoodStory.Marsh;
            if (Time.time >= nextFrog)
            {
                nextFrog = Time.time + Random.Range(4f, 11f);
                if (FrogHours(hour))
                {
                    // frogs keep to water: the nearest of it within earshot (the fen is wet everywhere)
                    Vector3 at = Vector3.zero; float bd = 45f * 45f; bool found = false;
                    foreach (var w in WildwoodWater.Everything)
                    {
                        if (w == null || !w.isActiveAndEnabled) continue;
                        Vector3 p = w.Nearest(h); float d = (p - h).sqrMagnitude;
                        if (d < bd) { bd = d; at = p; found = true; }
                    }
                    if (!found && fen) { at = Around(h, 10f, 26f); found = true; }
                    if (found) AudioDirector.Play(SfxKind.Croak, Random.Range(0.2f, 0.34f), Random.Range(0.85f, 1.15f), at + Vector3.up * 0.2f);
                }
            }
            if (Time.time >= nextGnat)
            {
                nextGnat = Time.time + Random.Range(14f, 32f);
                if (fen && !wet && hour >= 17.5f && hour < 21f) AudioDirector.Play(SfxKind.Buzz, 0.1f, Random.Range(1.1f, 1.3f), Around(h, 1.5f, 3f));   // the fen's gnats at dusk
            }
            if (Time.time >= nextHowl)
            {
                nextHowl = Time.time + Random.Range(50f, 110f);
                var wolf = Nearest(HunterKind.Wolf, h, 120f);
                if (night && wolf != null) AudioDirector.Play(SfxKind.Howl, 0.6f, Random.Range(0.7f, 0.8f), wolf.transform.position);
            }
            int stars = wm.Search != null ? wm.Search.Stars : 0;
            if (Time.time >= nextDog)
            {
                nextDog = Time.time + Random.Range(45f, 100f);
                if (stars <= 1 && wm.Region == WildwoodStory.Road) AudioDirector.Play(SfxKind.Bark, 0.25f, Random.Range(0.85f, 1f), Around(h, 40f, 60f));   // a farm by the road
            }
            if (stars > lastStars && stars >= 2 && Time.time >= hornReady && !wm.BossFight)
            {
                hornReady = Time.time + 30f;
                var who = NearestHunter(h);
                AudioDirector.Play(SfxKind.Horn, 0.7f, 1f, who != null ? who.transform.position : Around(h, 30f, 45f));
            }
            lastStars = stars;
        }

        /// <summary>People's steps are heard from this near (m): a hunter walking up on him can be heard coming.</summary>
        public const float StepsWithin = 13f;
        readonly System.Collections.Generic.Dictionary<int, float> nextStep = new System.Collections.Generic.Dictionary<int, float>();

        /// <summary>How loud a walker's step is at this distance (plain rule, for the tests): nothing beyond
        /// <see cref="StepsWithin"/>, loudest beside him.</summary>
        public static float StepLoudness(float distance) => distance >= StepsWithin ? 0f : 0.32f * (1f - Mathf.Clamp01(distance / StepsWithin));

        /// <summary>The footsteps of the people near him (not the animals: they go softly): the user, 2026-11-10.</summary>
        void Steps(Vector3 h)
        {
            foreach (var x in HunterSenses.All)
            {
                // (how far first: only the few near him are asked anything else)
                if (x == null) continue;
                float d = Vector3.Distance(x.transform.position, h);
                float loud = StepLoudness(d);
                if (loud <= 0.01f) continue;
                if (x.IsBody || x.Ai == null || x.Ai.IsDead || x.Animal) continue;
                var agent = x.Ai.Agent;
                float speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
                if (speed < 0.5f) continue;
                int id = x.GetInstanceID();
                if (nextStep.TryGetValue(id, out float at) && Time.time < at) continue;
                nextStep[id] = Time.time + Mathf.Clamp(1.7f / speed, 0.26f, 0.62f);   // a walk about two steps a second, a run faster
                AudioDirector.Play(SfxKind.StepGrass, loud, Random.Range(0.82f, 0.95f), x.transform.position);
            }
        }

        /// <summary>The hamlet: now and then a few low words from one of its people near him.</summary>
        void Murmur(Vector3 h)
        {
            if (Time.time < nextMurmur) return;
            nextMurmur = Time.time + Random.Range(4f, 9f);
            Npc.NpcBrain pick = null; int seen = 0;
            foreach (var b in Object.FindObjectsByType<Npc.NpcBrain>(FindObjectsSortMode.None))
                if ((b.transform.position - h).sqrMagnitude < 16f * 16f && Random.Range(0, ++seen) == 0) pick = b;
            if (pick == null) return;
            StartCoroutine(Words(pick.transform.position, Random.Range(3, 7), Random.Range(0.8f, 1.1f)));
        }

        static System.Collections.IEnumerator Words(Vector3 at, int n, float pitch)
        {
            for (int i = 0; i < n; i++)
            {
                AudioDirector.Play(SfxKind.VoiceA + Random.Range(0, 5), 0.18f, pitch * Random.Range(0.94f, 1.06f), at + Vector3.up * 1.5f);
                yield return new WaitForSeconds(Random.Range(0.11f, 0.17f));
            }
        }

        static Vector3 Around(Vector3 h, float min, float max)
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(min, max);
            return h + new Vector3(Mathf.Sin(a) * r, 2f, Mathf.Cos(a) * r);
        }

        static HunterSenses Nearest(HunterKind kind, Vector3 h, float within)
        {
            HunterSenses best = null; float bd = within * within;
            foreach (var x in HunterSenses.All)
            {
                if (x == null || x.Kind != kind || x.IsBody) continue;
                float d = (x.transform.position - h).sqrMagnitude;
                if (d < bd) { bd = d; best = x; }
            }
            return best;
        }

        static HunterSenses NearestHunter(Vector3 h)
        {
            HunterSenses best = null; float bd = 90f * 90f;
            foreach (var x in HunterSenses.All)
            {
                if (x == null || x.IsBody || x.peaceful || x.Animal || x.Kind == HunterKind.Hound) continue;
                float d = (x.transform.position - h).sqrMagnitude;
                if (d < bd) { bd = d; best = x; }
            }
            return best;
        }
    }
}
