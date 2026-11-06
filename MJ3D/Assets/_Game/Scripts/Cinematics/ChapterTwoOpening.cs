using System.Collections;
using Ashvale.Desert;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter II begins: the hero lies unconscious in the sand, squints awake (the screen blinks open), gets
    /// up and stares at endless dunes — no Ashvale, no {love}. The ground starts to shake, and a giant sandworm
    /// bursts out of a dune and roars. Title card, and the fight starts the moment the scene ends.
    /// Skip = same end state (hero standing, worm under the sand, fight on).
    /// </summary>
    public class ChapterTwoOpening : StoryScene
    {
        Vector3 spot;
        float yaw;
        Sandworm worm;
        Transform hero;

        public static void Play(Vector3 heroSpot, float heroYaw, Sandworm sandworm)
        {
            var s = Launch<ChapterTwoOpening>("Chapter II Opening");
            s.spot = heroSpot; s.yaw = heroYaw; s.worm = sandworm;
            if (Cutscene.Current != null) Cutscene.Current.SetVeil(Color.black, 1f);
        }

        protected override IEnumerator Run()
        {
            yield return null;   // fields are set right after Launch
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            hero = HeroActor(spot);
            // flat on his back: lying hurt (the cutscene moves), or tipped flat on an older body
            bool moves = Player.AnimCue.HasState(hero, Player.CutsceneMoves.LieHurt);
            if (moves) { hero.rotation = Quaternion.Euler(0f, yaw, 0f); hero.position = spot; Player.AnimCue.Pose(hero, Player.CutsceneMoves.LieHurt); }
            else { hero.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-80f, 0f, 0f); hero.position = spot + Vector3.up * 0.25f; }

            // 1 — eyes open: a blurry blink or two, the sky over his face. The camera hangs over the head itself (found on
            // the rig, whatever body he wears), from the feet side so it looks into the face, not at the crown
            Transform headBone = null; foreach (var t in hero.GetComponentsInChildren<Transform>()) if (t.name == "head") { headBone = t; break; }
            System.Func<Vector3> headAt = () => headBone != null ? headBone.position + Vector3.up * 0.2f : spot + Vector3.up * 0.4f - fwd * 1.0f;
            StartCoroutine(cs.Shot(() => headAt() + Vector3.up * 3.6f + fwd * 1.6f, () => headAt() + Vector3.up * 2.7f + fwd * 1.1f,
                                   headAt, headAt, 48f, 42f, 6.5f, 0.05f));
            yield return cs.Fade(Color.black, 0.55f, 0.9f);
            yield return cs.Fade(Color.black, 1f, 0.35f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Fade(Color.black, 0.25f, 0.8f);
            yield return cs.Fade(Color.black, 0.85f, 0.3f);
            yield return cs.Fade(Color.black, 0f, 1.1f);
            yield return cs.Say(heroName, "...ugh. My head...", HeroPitch, 1.2f);

            // 2 — he sits up, then stands; the camera backs off to in front of him at face height (not the crown of
            // his head as it rises), then pulls out over the dunes
            StartCoroutine(cs.Shot(() => spot + fwd * 2.6f + Vector3.up * 2.2f, () => spot + fwd * 3.4f + Vector3.up * 1.7f,
                                   headAt, headAt, 44f, 42f, 1.6f, 0.05f));
            if (moves)
            {
                Player.AnimCue.Fire(hero, Player.CutsceneMoves.GetUpBack);
                Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.35f, 0.7f, spot);   // hands pushing into the sand
                yield return Cutscene.Wait(1.2f);
                Audio.AudioDirector.Play(Audio.SfxKind.StepSand, 0.45f, 0.9f, spot);
                yield return Cutscene.Wait(1.0f);
            }
            else for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.4f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                hero.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(Mathf.Lerp(-80f, 0f, k), 0f, 0f);
                hero.position = spot + Vector3.up * Mathf.Lerp(0.25f, 0f, k);
                yield return null;
            }
            hero.position = spot; hero.rotation = Quaternion.Euler(0f, yaw, 0f);
            StartCoroutine(Spin(hero, 60f, 3f));
            yield return cs.Orbit(() => spot, yaw + 160f, yaw + 300f, 5.5f, 12f, 2.2f, 5.5f, Vector3.up * 1.3f, 46f, 52f, 4.5f);
            yield return cs.Say(heroName, "Sand...? Where is this? Where is Ashvale?", HeroPitch, 1.4f);
            yield return cs.Say(heroName, N("{love}...!?"), HeroPitch, 1.1f);

            // 3 — the ground trembles
            Vector3 wormAt = spot + Quaternion.Euler(0f, 25f, 0f) * fwd * 16f;
            Face(hero, wormAt);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.5f, 0.35f);
            cs.Shake(0.5f);
            StartCoroutine(SandPuffs(wormAt, 2f));
            yield return cs.Say(heroName, "What... what is that rumbling?", HeroPitch, 1f);

            // 4 — the worm bursts out of the dune, seen past his shoulder
            Vector3 behind = spot - (wormAt - spot).normalized * 3.2f + Vector3.up * 1.4f;
            StartCoroutine(cs.Shot(() => behind, () => behind + Vector3.up * 0.4f - (wormAt - spot).normalized * 1.5f,
                                   () => wormAt + Vector3.up * 2f, () => wormAt + Vector3.up * 6.5f, 48f, 56f, 4.2f, 0.06f));
            if (worm != null) StartCoroutine(worm.Emerge(wormAt, spot, 6f));
            cs.Shake(0.9f);
            yield return Cutscene.Wait(1.8f);
            cs.Shake(0.6f);
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, "...Oh no.", HeroPitch, 0.9f);
            yield return cs.Title("CHAPTER II", "The Sunscar", 1.8f);
        }

        IEnumerator SandPuffs(Vector3 at, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.12f)
            {
                VFX.SpellVfx.Burst(at + Random.insideUnitSphere * 3f + Vector3.up * 0.2f, 1.3f, new Color(0.82f, 0.66f, 0.42f));
                yield return Cutscene.Wait(0.12f);
            }
        }

        protected override void Finish()
        {
            GameSession.PlaceHero(spot, yaw);
            SandwormFight.Begin(worm, spot);
        }
    }
}
