using System.Collections;
using Ashvale.Audio;
using Ashvale.Coast;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The keeper takes the hero to the south window of the lamp room: "Look. Down there, by the quay." Out of the
    /// black water one shape hauls itself up onto the stones — then three more. Saltreach's own people, come back
    /// for the night. He sets the hero a job: kill some at dusk, and some in the dead of night, then come back.
    /// Skip = the same end (the quest starts).
    /// </summary>
    public class KeeperWindowCutscene : StoryScene
    {
        public const string SeenFlag = "keeper_window_seen";
        const float Top = Coast.SaltreachMap.LighthouseTop;
        static readonly Color FishSkin = new Color(0.45f, 0.68f, 0.62f);

        public static void Play() => Launch<KeeperWindowCutscene>("The Tide");

        static Vector3 P(float r, float deg, float y)
        {
            var c = SaltreachMap.Lighthouse;
            return c + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
        }

        static Vector3 Quay(float x, float y = 0f) => new Vector3(x, y, SaltreachMap.QuayZ - 1.6f);
        static Vector3 Water(float x) => new Vector3(x, SaltreachMap.SeaLevel - 1.6f, SaltreachMap.QuayZ + 2.5f);

        protected override IEnumerator Run()
        {
            yield return null;
            ShowNpcs(false);
            DayNightLighting.OverrideHour = 18.7f;   // dusk: dark, but you can still see them
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.SeaNight;
            cs.Letterbox(true);

            var keeper = Villager("Tobias Wren", P(4.2f, 196f, Top), new Color(0.25f, 0.3f, 0.4f), 0.95f);
            var hero = HeroActor(P(4.0f, 178f, Top));
            Vector3 quay = Quay(124f);
            Face(keeper, quay); Face(hero, quay);

            // 1 — in the lamp room, at the south window
            StartCoroutine(cs.Fade(Color.black, 0f, 1f));
            // a cold moonlight through the glass, so their faces read against the dark room
            fill = new GameObject("Window moonlight").AddComponent<Light>();
            fill.type = LightType.Point; fill.range = 7f; fill.intensity = 2.2f; fill.color = new Color(0.62f, 0.72f, 0.95f); fill.shadows = LightShadows.None;
            fill.transform.position = P(5.6f, 187f, Top + 2.6f);
            Vector3 pair = (keeper.position + hero.position) * 0.5f + Vector3.up * 1.45f;
            // from the window, looking back in at the two of them
            yield return cs.Shot(() => P(8.0f, 194f, Top + 2.0f), () => P(7.6f, 186f, Top + 1.9f), () => pair, () => pair, 38f, 34f, 3.5f, 0.01f);
            yield return cs.Say("Tobias Wren", "Come here. To the glass. Look — down there, by the quay.", Pitch("npc_keeper"), 1.4f);

            // 2 — out of the window, down onto the quay: one comes up out of the water... then three more
            var fish = new Transform[4];
            float[] xs = { 124f, 117f, 130f, 121f };
            for (int i = 0; i < fish.Length; i++)
            {
                fish[i] = Actor("AnglerVisual", "Fishman", Water(xs[i]), Color.white, 0.95f);   // the fishman model, in its marsh-dark everyday skin
                Coast.FishmanLook.Dim(fish[i]);
                Face(fish[i], Quay(xs[i]) + Vector3.back * 10f);
                fish[i].gameObject.SetActive(false);
            }
            Vector3 eye = P(LhWall(), 186f, Top + 2.2f);
            yield return cs.Shot(() => eye, () => eye + Vector3.down * 0.4f, () => quay + new Vector3(0f, 0.5f, 6f), () => quay + new Vector3(0f, 0.5f, 3f), 30f, 26f, 2.2f, 0.004f);
            Vector3 close = quay + new Vector3(7f, 4.5f, 12f);
            StartCoroutine(cs.Shot(() => close, () => close + new Vector3(-1.5f, -0.8f, -2.5f), () => quay + new Vector3(0f, 0.2f, 2.5f), () => quay + new Vector3(0f, 0.8f, -0.5f), 40f, 36f, 10f, 0.005f));
            yield return Cutscene.Wait(0.8f);
            StartCoroutine(Emerge(fish[0], xs[0]));
            yield return Cutscene.Wait(2.6f);
            for (int i = 1; i < fish.Length; i++) { StartCoroutine(Emerge(fish[i], xs[i])); yield return Cutscene.Wait(0.45f); }
            yield return Cutscene.Wait(2.4f);
            for (int i = 0; i < fish.Length; i++) StartCoroutine(Walk(fish[i], Quay(xs[i]), Quay(xs[i]) + new Vector3(Random.Range(-2f, 2f), 0f, -9f), 5f));
            yield return Cutscene.Wait(1.5f);

            // 3 — back inside
            StartCoroutine(cs.Shot(() => P(7.9f, 190f, Top + 2.0f), () => P(7.7f, 184f, Top + 1.9f), () => pair, () => pair, 36f, 32f, 14f, 0.01f));
            yield return cs.Say(heroName, "What... are they?", HeroPitch, 1.1f);
            yield return cs.Say("Tobias Wren", "The town. What the sea gave back of it. Every night, as soon as the light goes, they crawl up and go looking.", Pitch("npc_keeper"), 1.6f);
            yield return cs.Say("Tobias Wren", "At dusk they're slow and stupid. In the black hours they're something else — stronger, and they have tricks.", Pitch("npc_keeper"), 1.6f);
            yield return cs.Say("Tobias Wren", "Kill five of them for me. Then three more in the dead of night, when it's black as tar. Then come back and tell me I'm not mad.", Pitch("npc_keeper"), 1.8f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        Light fill;

        static float LhWall() => 6.1f;

        IEnumerator Emerge(Transform f, float x)
        {
            f.gameObject.SetActive(true);
            Vector3 from = Water(x), edge = new Vector3(x, -0.4f, SaltreachMap.QuayZ + 0.2f), to = Quay(x);
            VFX.SpellVfx.Burst(new Vector3(x, SaltreachMap.SeaLevel + 0.05f, from.z), 0.9f, new Color(0.7f, 0.85f, 0.9f));
            AudioDirector.Play(SfxKind.Splash, 0.85f, Random.Range(0.9f, 1.15f), from);   // breaking the surface
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { f.position = Vector3.Lerp(from, edge, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            AudioDirector.Play(SfxKind.Place, 1f, Random.Range(0.7f, 0.85f), edge);         // a wet hand slapping onto the quay stones
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { f.position = Vector3.Lerp(edge, to, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        }

        static void ShowNpcs(bool on)
        {
            foreach (var n in Npc.NpcBrain.All.ToArray()) if (n != null) n.gameObject.SetActive(on);
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;   // (the cutscene clears the music overrides itself)
            if (fill != null) Destroy(fill.gameObject);
            // the NPCs were hidden (the keeper is played by an actor): bring them back
            foreach (var n in Object.FindObjectsByType<Npc.NpcBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)) n.gameObject.SetActive(true);
            var s = GameSession.Current;
            if (s == null) return;
            s.Flags.Set(SeenFlag, true);
            if (s.Quests.StateOf(CoastManager.TideQuest) == Quests.QuestState.Unavailable) s.StartQuest(CoastManager.TideQuest);
        }
    }
}
