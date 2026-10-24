using System.Collections;
using Ashvale.Audio;
using Ashvale.Dungeon;
using Ashvale.Ghost;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter IV: a relic pressed to a seal. The runes on the pillar blaze, the seal cracks, and the chain snaps off
    /// the pillar — the drop runs along it to Ezra's wrist — and he lifts his head. A few seconds; skippable.
    /// </summary>
    public class SealBreakCutscene : StoryScene
    {
        static int seal;
        static bool record;
        const string Ezra = "Ezra Holloway";

        /// <param name="keep">False in the cutscene gallery: nothing is saved.</param>
        public static void Play(int index, bool keep)
        {
            seal = Mathf.Clamp(index, 0, Seals.All.Length - 1);
            record = keep;
            Launch<SealBreakCutscene>("A Seal Breaks");
        }

        protected override IEnumerator Run()
        {
            yield return null;
            var st = ChainedHallStage.Current;
            var dm = DungeonManager.Current;
            if (st == null || dm == null || dm.Layout == null) yield break;
            var L = dm.Layout;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.5f));   // (a cutscene opens on black)
            Vector3 pc = ChainedHall.PillarCentre(L, seal), ezra = st.EzraPos;
            Vector3 dir = pc - ezra; dir.y = 0f; dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float pitch = Pitch("npc_c4_ezra");

            // 1 — the seal: its runes blaze up
            st.Flare(seal);
            Vector3 c1 = pc - dir * 7.5f + side * 3.2f + Vector3.up * 2.6f;
            yield return cs.Shot(() => c1, () => c1 + dir * 1.5f + Vector3.up * 0.3f, () => pc + Vector3.up * 3.0f, () => pc + Vector3.up * 3.2f, 44f, 38f, 1.5f, 0.002f);

            // 2 — it cracks, and the chain snaps off the pillar and falls the length of the hall floor
            st.Break(seal, record, true);
            cs.Shake(0.55f);
            StartCoroutine(Flash(pc + Vector3.up * 3.2f, Seals.All[seal].glow));
            StartCoroutine(Sweep(pc, ezra, Seals.All[seal].glow));
            // from beside him, looking back up the chain to the pillar: the drop runs toward the camera
            Vector3 mid = Vector3.Lerp(pc, ezra, 0.45f);
            Vector3 c2 = ezra + dir * 1.8f + side * 3.4f + Vector3.up * 2.4f;
            yield return cs.Shot(() => c2, () => c2 - side * 0.6f + Vector3.up * 0.5f, () => pc + Vector3.up * 3.0f, () => mid + Vector3.up * 0.3f, 50f, 54f, 2.0f, 0.004f);

            // 3 — he lifts his head
            int n = record ? Seals.Broken() : Mathf.Clamp(Seals.Broken() + 1, 1, 4);
            Vector3 c3 = ezra - dir * 4.4f + side * 1.6f + Vector3.up * 1.9f;
            StartCoroutine(cs.Shot(() => c3, () => c3 + (ezra - c3).normalized * 0.8f, () => ezra + Vector3.up * 1.35f, () => ezra + Vector3.up * 1.5f, 38f, 32f, 3.5f, 0.001f));
            AudioDirector.Play(SfxKind.Creak, 0.5f, 0.7f, ezra);
            yield return cs.Say(Ezra, ChainedHallStage.EzraLine(n), pitch, 1.0f);
            yield return cs.Fade(Color.black, 0.6f, 0.35f);
        }

        static IEnumerator Freed()
        {
            yield return new WaitForSeconds(0.6f);
            EzraFreedCutscene.Play(true);
        }

        /// <summary>The seal's light bursts out as it cracks and lights the falling chain, then dies.</summary>
        IEnumerator Flash(Vector3 at, Color c)
        {
            var l = new GameObject("Seal Flash").AddComponent<Light>();
            l.transform.SetParent(actors, false); l.transform.position = at;
            l.type = LightType.Point; l.color = c; l.range = 14f; l.shadows = LightShadows.None;
            for (float t = 0f; t < 1.8f && l != null; t += Time.unscaledDeltaTime) { l.intensity = Mathf.Lerp(6f, 0f, t / 1.8f); yield return null; }
            if (l != null) Destroy(l.gameObject);
        }

        /// <summary>A glow that runs along the chain as it drops (the dark iron would be lost in the gloom otherwise).</summary>
        IEnumerator Sweep(Vector3 from, Vector3 to, Color c)
        {
            var l = new GameObject("Chain Glow").AddComponent<Light>();
            l.transform.SetParent(actors, false);
            l.type = LightType.Point; l.color = Color.Lerp(c, Color.white, 0.4f); l.range = 7f; l.shadows = LightShadows.None;
            for (float t = 0f; t < 1.2f && l != null; t += Time.unscaledDeltaTime)
            {
                float k = t / 1.2f;
                l.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Lerp(2.6f, 0.9f, k);
                l.intensity = 4f * (1f - k * 0.6f);
                yield return null;
            }
            for (float t = 0f; t < 0.8f && l != null; t += Time.unscaledDeltaTime) { l.intensity = Mathf.Lerp(1.6f, 0f, t / 0.8f); yield return null; }
            if (l != null) Destroy(l.gameObject);
        }

        protected override void Finish()
        {
            var st = ChainedHallStage.Current;
            if (st == null) return;
            if (!st.IsBroken(seal)) st.Break(seal, record, true);   // skipped before the snap
            if (record) st.FogNews(Seals.Broken(), 1.5f);
            // the last chain: he's free (a scene of his own, straight after)
            if (record && Seals.Broken() >= Seals.All.Length && GameSession.Current != null && !GameSession.Current.Flags.Has(Escape.FreeFlag)) st.StartCoroutine(Freed());
        }
    }
}
