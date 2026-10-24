using System.Collections;
using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.Stats;
using Ashvale.UI;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Desert
{
    /// <summary>
    /// The fall of Sunwell (end of Chapter II). Sandworms pour out of the storm; Elder Oshane digs her old tent out
    /// of the Great House while the hero keeps her alive for <see cref="Seconds"/> seconds: worms tunnel toward her
    /// as racing mounds of sand. Strike a mound and it turns on you (dodge the circle); strike it hard enough and
    /// it dives away. Three bites and she falls. If she falls or the hero dies, a short scene puts the hero back on
    /// their feet and the stand starts again (always with a short intro). Survive, and the finale plays
    /// (the Elder hands over the tent, the escape, the three-day crossing, the port). Saving is off meanwhile.
    /// </summary>
    public class VillageSiege : MonoBehaviour
    {
        public const float Seconds = 60f;
        public const int ElderHearts = 4;
        public static readonly Vector3 ElderSpot = new Vector3(0f, 0f, 25.5f);
        public static readonly Vector3 HeroSpot = new Vector3(0.5f, 0f, 19.5f);
        public static readonly Vector3 ChestSpot = new Vector3(1.6f, 0f, 26.6f);

        public static VillageSiege Current { get; private set; }
        public static bool Active => Current != null;
        /// <summary>The worms are coming right now (gameplay, not a cutscene).</summary>
        public static bool Fighting => Current != null && Current.fighting;
        public Transform Elder => elder;
        public int Hearts => hearts;

        // spawn schedule: (second, how many at once)
        // the mounds going for the Elder over the minute: (second, how many at once) — it gets worse toward the end
        static readonly Vector2[] Waves =
        {
            new Vector2(0.8f, 1), new Vector2(5f, 1), new Vector2(9f, 2), new Vector2(13.5f, 1), new Vector2(17f, 2), new Vector2(21f, 1),
            new Vector2(24.5f, 2), new Vector2(28.5f, 2), new Vector2(32.5f, 1), new Vector2(35.5f, 2), new Vector2(39.5f, 2), new Vector2(43f, 2),
            new Vector2(46.5f, 3), new Vector2(50.5f, 2), new Vector2(53.5f, 3), new Vector2(56.5f, 2),
        };

        Transform elder, chest;
        Animator elderAnim;
        int hearts;
        bool fighting, failed, firstStand = true;
        float timeLeft;
        readonly List<SandMound> mounds = new List<SandMound>();
        readonly List<GameObject> hiddenNpcs = new List<GameObject>();
        readonly List<GameObject> decor = new List<GameObject>();
        Color elderCloth = new Color(0.86f, 0.82f, 0.74f);
        float zoomBefore = -1f;
        SiegeChaos chaos;

        // HUD
        Canvas canvas;
        Text title, timer, heartsText, hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public static void Begin()
        {
            if (Active || DesertManager.Current == null) return;
            var go = new GameObject("Village Siege");
            Current = go.AddComponent<VillageSiege>();
        }

        void Start()
        {
            // the villagers are the cutscenes' now; the real NPCs step off stage
            foreach (var n in NpcBrain.All.ToArray())
            {
                if (n == null) continue;
                if (n.Definition != null && (n.Definition.id == "npc_oshane" || n.Definition.id == "oshane")) elderCloth = n.Definition.bodyColor;
                if (n.gameObject.activeSelf) { n.gameObject.SetActive(false); hiddenNpcs.Add(n.gameObject); }
            }
            elder = MakeElder(Sandworm.Ground(ElderSpot));
            var chestPrefab = Resources.Load<GameObject>("Props/Chest");
            if (chestPrefab != null) { chest = Instantiate(chestPrefab, Sandworm.Ground(ChestSpot), Quaternion.Euler(0f, 200f, 0f)).transform; chest.name = "Elder's Chest"; }
            BuildHud();
            StartCoroutine(Run());
        }

        Transform MakeElder(Vector3 at)
        {
            var root = new GameObject("Elder Oshane (siege)").transform;
            root.position = at;
            root.rotation = Quaternion.Euler(0f, 20f, 0f);
            var prefab = CharacterVisuals.ForNameOrVillager("Elder Oshane", out bool own);
            if (prefab != null)
            {
                var v = Instantiate(prefab, root);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                if (!own) CharacterVisual.Tint(v, elderCloth);
                var anim = root.gameObject.AddComponent<CharacterAnimator>();
                elderAnim = v.GetComponentInChildren<Animator>();
                anim.Bind(elderAnim);
            }
            return root;
        }

        IEnumerator Run()
        {
            while (true)
            {
                // ---- reset the stand
                fighting = false; failed = false;
                hearts = ElderHearts; timeLeft = Seconds;
                ClearMounds();
                ShowHud(false);
                var hero = Hero.Current;
                if (hero != null)
                {
                    if (!hero.IsAlive) hero.Revive(Sandworm.Ground(HeroSpot));
                    hero.RestoreAll();
                    GameSession.PlaceHero(Sandworm.Ground(HeroSpot), 0f);
                }
                elder.position = Sandworm.Ground(ElderSpot);
                if (elderAnim != null) { elderAnim.ResetTrigger("Die"); elderAnim.Rebind(); }

                // ---- the intro: the first time the worms come out of the storm, later just "again!"
                if (firstStand) Cinematics.SiegeOpening.Play(elder);
                else Cinematics.SiegeAgain.Play(elder);
                firstStand = false;
                yield return null;
                while (Cinematics.Cutscene.Active) yield return null;

                // ---- the stand (zoomed out, so the mounds can be seen coming)
                var rig = CameraSystem.IsoCameraRig.Main;
                if (rig != null) { if (zoomBefore < 0f) zoomBefore = rig.Distance; rig.Distance = 30f; }
                Audio.AudioDirector.MusicOverride = Audio.MusicKind.Siege;
                GameInput.GameplayBlocked = false;
                ShowHud(true);
                if (chaos == null) chaos = SiegeChaos.Create(elder);
                chaos.ResetAll();
                chaos.Begin();
                fighting = true;
                int wave = 0;
                float t = 0f, nextDecor = 1.5f, nextRummage = 0f;
                while (t < Seconds && !failed)
                {
                    t += Time.deltaTime;
                    timeLeft = Mathf.Max(0f, Seconds - t);
                    while (wave < Waves.Length && t >= Waves[wave].x) { for (int k = 0; k < (int)Waves[wave].y; k++) SpawnMound(wave * 3 + k); wave++; }
                    if (t >= nextDecor) { StartCoroutine(DistantWorm()); nextDecor = t + Random.Range(2.5f, 4.5f); }
                    if (t >= nextRummage && elder != null)
                    {
                        nextRummage = t + 2.2f;
                        var ca = elder.GetComponent<CharacterAnimator>(); if (ca != null) ca.Interact();   // digging through the chest
                    }
                    UpdateHud();
                    yield return null;
                }
                fighting = false;
                if (chaos != null) chaos.Stop();   // the ruins stay as they are for the finale (or until the retry resets them)
                if (!failed) break;

                // ---- she fell, or the hero did: a breath, then again
                ShowHud(false);
                ClearMounds();
                yield return new WaitForSeconds(1.4f);
            }

            // ---- they held: the finale
            if (zoomBefore > 0f && CameraSystem.IsoCameraRig.Main != null) { CameraSystem.IsoCameraRig.Main.Distance = zoomBefore; zoomBefore = -1f; }
            ShowHud(false);
            ClearMounds();
            var s = GameSession.Current;
            if (s != null) { s.Flags.Set(Chapter2Story.SiegeDone, true); s.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, Chapter2Story.SiegeDone); }
            Audio.AudioDirector.MusicOverride = null;
            Chapter2Story.BeginFinale(elder);
        }

        void SpawnMound(int seed)
        {
            var hero = Hero.Current;
            float atk = hero != null ? hero.Stats.Get(Stat.AttackDamage) + hero.Stats.Get(Stat.SpellPower) * 6f : 20f;
            float hp = Mathf.Max(45f, atk * 2.4f);
            // from a random side, never twice from the same one in a row
            // from the open side of the plaza (south, east, west): never through the Great House behind her
            float a = (180f + Mathf.Repeat(seed * 97.5f, 200f) - 100f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
            Vector3 from = elder.position + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Random.Range(21f, 26f);
            from.y = elder.position.y;
            var m = SandMound.Spawn(from, elder, Random.Range(3.3f, 4.3f), hp);
            m.BitTarget += OnElderBitten;
            if (chaos != null)
            {
                // it's coming for her — but anyone it passes close to is eaten first
                m.PreyNear = p => chaos.VillagerNear(p, 4.5f);
                m.Devour = chaos.DevourNow;
                m.Release = chaos.ReleaseVillager;
            }
            mounds.Add(m);
        }

        void OnElderBitten(SandMound m)
        {
            if (!fighting) return;
            hearts--;
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.5f);
            if (hearts <= 0)
            {
                failed = true;
                if (elderAnim != null) elderAnim.SetTrigger("Die");
                UIMessageEvent.Warn("Elder Oshane falls!");
            }
            else UIMessageEvent.Warn(hearts == 1 ? "The Elder is badly hurt. One more and she's gone!" : "A worm bites at the Elder!");
            UpdateHud();
        }

        /// <summary>Called by the session when the hero dies: true = handled here (the stand restarts).</summary>
        public static bool HandleDeath()
        {
            if (!Active) return false;
            var hero = Hero.Current;
            if (hero == null) return false;
            hero.Revive(Sandworm.Ground(HeroSpot));
            hero.RestoreAll();
            Current.failed = true;
            return true;
        }

        /// <summary>A worm rears up out of the storm at the village edge: houses burst, sand rains down.</summary>
        IEnumerator DistantWorm()
        {
            var c = DesertClimate.Current;
            Vector3 center = c != null ? c.villageCenter : Vector3.zero;
            float a = Random.Range(0f, Mathf.PI * 2f);
            // out past the wall, on the sand (houses and roofs are all inside it)
            Vector3 at = Chapter2Story.FlatGround(center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Random.Range(52f, 62f));
            var w = Chapter2Story.DecorWorm(at);
            decor.Add(w.gameObject);
            // arcing along the outside of the wall, in and out of the storm
            Vector3 tangent = Vector3.Cross(Vector3.up, at - center).normalized * (Random.value < 0.5f ? 1f : -1f);
            Vector3 to = Chapter2Story.FlatGround(at + tangent * Random.Range(14f, 20f));
            yield return w.Breach(at, to, Random.Range(8f, 11f), Random.Range(13f, 17f), false);
            if (w != null) Destroy(w.gameObject, 0.5f);
        }

        void ClearMounds()
        {
            foreach (var m in mounds) if (m != null) { m.BitTarget -= OnElderBitten; m.Sink(); }
            mounds.Clear();
        }

        // ---------------- HUD ----------------

        void BuildHud()
        {
            canvas = MenuStyle.CreateCanvas("Siege Canvas", 15, transform);
            var root = (RectTransform)canvas.transform;
            var panel = UIFactory.Image("Siege Panel", root, new Color(0.035f, 0.039f, 0.07f, 0.82f));
            var pr = panel.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1f); pr.pivot = new Vector2(0.5f, 1f);
            pr.anchoredPosition = new Vector2(0f, -18f); pr.sizeDelta = new Vector2(560f, 118f);
            MenuStyle.Frame(pr, 0.6f, 4f);
            title = MenuStyle.Label("Title", pr, MenuStyle.Spaced("PROTECT ELDER OSHANE"), MenuStyle.Display, 20, MenuStyle.Gold, TextAnchor.MiddleCenter);
            MenuStyle.At(title, 0f, 8f, 560f, 28f);
            timer = MenuStyle.Label("Timer", pr, "0:30", MenuStyle.Display, 34, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            timer.fontStyle = FontStyle.Bold;
            MenuStyle.At(timer, 190f, 36f, 180f, 42f);
            heartsText = MenuStyle.Label("Hearts", pr, "", MenuStyle.Display, 22, new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleLeft);
            heartsText.supportRichText = true;
            MenuStyle.At(heartsText, 24f, 40f, 160f, 34f);
            hint = MenuStyle.Label("Hint", pr, "Strike the sand mounds before they reach her!", MenuStyle.BodyItalic, 16, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(hint, 0f, 84f, 560f, 24f);
            canvas.gameObject.SetActive(false);
        }

        void ShowHud(bool on) { if (canvas != null) canvas.gameObject.SetActive(on); }

        void UpdateHud()
        {
            if (timer == null) return;
            int sec = Mathf.CeilToInt(timeLeft);
            timer.text = (sec / 60) + ":" + (sec % 60).ToString("00");
            timer.color = sec <= 5 ? new Color(0.6f, 1f, 0.6f) : MenuStyle.TextBright;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < ElderHearts; i++) sb.Append(i < hearts ? "<color=#FF6A5A>◆</color> " : "<color=#4A3A36>◆</color> ");
            heartsText.text = sb.ToString();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            ClearMounds();
            foreach (var g in decor) if (g != null) Destroy(g);
            if (elder != null) Destroy(elder.gameObject);
            if (chest != null) Destroy(chest.gameObject);
            foreach (var g in hiddenNpcs) if (g != null) g.SetActive(true);
            if (Audio.AudioDirector.MusicOverride == Audio.MusicKind.Siege) Audio.AudioDirector.MusicOverride = null;
            if (zoomBefore > 0f && CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.Distance = zoomBefore;
            if (chaos != null) Destroy(chaos.gameObject);
        }
    }
}
