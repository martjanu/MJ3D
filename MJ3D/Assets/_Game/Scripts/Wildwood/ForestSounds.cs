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
    /// <item>owls by night, somewhere in the trees around him (not in the rain);</item>
    /// <item>wolves howling at night, from where the region's wolves really are;</item>
    /// <item>a farm dog far off by the great road at 0–1 stars; with the hunt on, the hounds bay (<see cref="HunterSenses"/>);</item>
    /// <item>the hunters' horn when the search climbs to a new star from two up, from the nearest hunter;</item>
    /// <item>in the hamlet under the hill, low voices from its people (its torches crackle on their own).</item>
    /// </list>
    /// Footsteps, twigs and wading are <see cref="Footsteps"/>; the river is a <see cref="WaterSound"/>.
    /// </summary>
    public class ForestSounds : MonoBehaviour
    {
        float nextOwl, nextHowl, nextDog, nextMurmur, hornReady;
        int lastStars;

        void Start()
        {
            nextOwl = Time.time + Random.Range(8f, 20f);
            nextHowl = Time.time + Random.Range(30f, 60f);
            nextDog = Time.time + Random.Range(20f, 45f);
            nextMurmur = Time.time + 3f;
        }

        void Update()
        {
            var wm = WildwoodManager.Current;
            var hero = Hero.Current;
            if (wm == null || hero == null || Cinematics.Cutscene.Active) return;
            Vector3 h = hero.transform.position;
            if (!WildwoodStory.Ch9 && wm.Region >= WildwoodStory.Village) { Murmur(h); return; }
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool night = Stealth.Daylight(hour) < 0.6f, wet = wm.Rain > 0.2f;

            if (Time.time >= nextOwl)
            {
                nextOwl = Time.time + Random.Range(25f, 60f);
                if (night && !wet) AudioDirector.Play(SfxKind.Owl, Random.Range(0.35f, 0.55f), Random.Range(0.92f, 1.06f), Around(h, 18f, 32f));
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
                if (x == null || x.IsBody || x.peaceful || x.GetComponent<WildAnimal>() != null || x.Kind == HunterKind.Hound) continue;
                float d = (x.transform.position - h).sqrMagnitude;
                if (d < bd) { bd = d; best = x; }
            }
            return best;
        }
    }
}
