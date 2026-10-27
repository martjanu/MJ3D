using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// A duel's crowd (ashvale-chapter5-story.md, "The Arena"): Vellmark's people standing on the arena's tiers, all
    /// round except the gate, torches lit when the lamps are (Kael's night duel; Mira's trial is by day). They cheer their favourite, gasp when he's hurt and jeer
    /// when the hero is — a line on the HUD now and then (never more than one every few seconds) and the Cheer clip on
    /// the people themselves. Made by <see cref="DuelController"/> for a spec with a crowd; gone with the duel.
    /// </summary>
    public class ArenaCrowd : MonoBehaviour
    {
        static readonly string[] Looks = { "commoner_m", "commoner_f", "merchant", "sailor", "noble_m", "noble_f", "fisherman", "warrior_m", "rogue_f", "mage_m", "smith", "beggar" };
        static readonly Color Voice = new Color(0.95f, 0.8f, 0.55f);
        const float Radius = 11f, TierTop = 1.2f, Gap = 30f, HurtStep = 0.06f, LineEvery = 7f;

        DuelSpec spec;
        Damageable hero, opponent;
        float heroLast, oppLast, nextLine, nextChant, nextPoll;
        readonly List<Animator> people = new List<Animator>();
        readonly List<float> nextCheer = new List<float>();

        public static ArenaCrowd Create(Transform parent, DuelSpec spec)
        {
            var c = new GameObject("Arena Crowd").AddComponent<ArenaCrowd>();
            c.transform.SetParent(parent, false);
            c.spec = spec;
            c.Fill();
            return c;
        }

        /// <summary>Who they watch (called when a fight starts).</summary>
        public void Watch(Damageable heroBody, Damageable opponentBody)
        {
            hero = heroBody; opponent = opponentBody;
            heroLast = hero != null ? hero.Health.Ratio : 1f;
            oppLast = opponent != null ? opponent.Health.Ratio : 1f;
            nextChant = Time.time + 6f;
            Line(Pick(spec.crowdCheers));
            CheerAll(0.8f);
        }

        void Fill()
        {
            Vector3 c = Duels.ArenaCenter;
            float y = UnityEngine.AI.NavMesh.SamplePosition(c + Vector3.up * 2f, out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position.y : c.y;
            var rng = new System.Random(5);
            int slots = 22;
            for (int i = 0; i < slots; i++)
            {
                float a = i * 360f / slots + 90f + Gap * 0.5f;
                // the gate faces −z on the sketch: leave the arc round it empty
                if (Mathf.DeltaAngle(a, 270f) > -Gap && Mathf.DeltaAngle(a, 270f) < Gap) continue;
                for (int row = 0; row < 2; row++)
                {
                    float r = Radius * (row == 0 ? 0.82f : 0.9f), aa = (a + row * 360f / slots * 0.5f) * Mathf.Deg2Rad;
                    var p = new Vector3(c.x + Mathf.Cos(aa) * r, y + TierTop, c.z + Mathf.Sin(aa) * r);
                    var look = Resources.Load<GameObject>("Visuals/V5_" + Looks[rng.Next(Looks.Length)]);
                    if (look == null) continue;
                    var g = Instantiate(look, p, Quaternion.LookRotation(new Vector3(c.x - p.x, 0f, c.z - p.z)), transform);
                    foreach (var col in g.GetComponentsInChildren<Collider>()) Destroy(col);
                    var an = g.GetComponentInChildren<Animator>();
                    if (an != null && HasCheer(an)) { people.Add(an); nextCheer.Add(Time.time + (float)rng.NextDouble() * 3f); }
                }
            }
            // torches on the tiers for a night fight
            if (!World.DayNightLighting.LampsOn) return;
            for (int i = 0; i < 4; i++)
            {
                float aa = (i * 90f + 45f) * Mathf.Deg2Rad;
                var l = new GameObject("Crowd Torch").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = new Vector3(c.x + Mathf.Cos(aa) * Radius * 0.8f, y + 4f, c.z + Mathf.Sin(aa) * Radius * 0.8f);
                l.type = LightType.Point; l.range = 16f; l.intensity = 2.2f; l.color = new Color(1f, 0.72f, 0.42f); l.shadows = LightShadows.None;
                Audio.FireSound.Add(l.gameObject, Audio.FireSound.Size.Torch);
            }
        }

        static bool HasCheer(Animator an)
        {
            if (an.runtimeAnimatorController == null) return false;
            foreach (var p in an.parameters) if (p.name == "Cheer") return true;
            return false;
        }

        void Update()
        {
            float now = Time.time;
            for (int i = 0; i < people.Count; i++)
            {
                if (now < nextCheer[i] || people[i] == null) continue;
                people[i].SetTrigger("Cheer");
                nextCheer[i] = now + Random.Range(2.5f, 7f);
            }
            if (hero == null || opponent == null || now < nextPoll) return;
            nextPoll = now + 0.25f;
            float h = hero.Health.Ratio, o = opponent.Health.Ratio;
            if (oppLast - o >= HurtStep) { Line(Pick(spec.crowdGasps)); oppLast = o; }
            else if (o > oppLast) oppLast = o;
            if (heroLast - h >= HurtStep) { Line(Pick(spec.crowdCheers)); CheerAll(0.6f); heroLast = h; }
            else if (h > heroLast) heroLast = h;
            if (now >= nextChant) { nextChant = now + Random.Range(12f, 18f); Line(Pick(spec.crowdCheers)); }
        }

        void CheerAll(float share)
        {
            for (int i = 0; i < people.Count; i++) if (people[i] != null && Random.value < share) { people[i].SetTrigger("Cheer"); nextCheer[i] = Time.time + Random.Range(2f, 5f); }
        }

        void Line(string text)
        {
            if (string.IsNullOrEmpty(text) || Time.time < nextLine) return;
            nextLine = Time.time + LineEvery;
            UIMessageEvent.Show("The crowd: " + text, Voice);
        }

        static string Pick(string[] lines) => lines != null && lines.Length > 0 ? lines[Random.Range(0, lines.Length)] : null;
    }
}
