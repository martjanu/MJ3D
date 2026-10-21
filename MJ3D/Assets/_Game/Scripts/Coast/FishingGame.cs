using System.Collections;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashvale.Coast
{
    /// <summary>
    /// Fishing: cast, wait for the bobber to dip, strike (click / Space) before the fish lets go, then reel — hold
    /// the button to push the green zone right, let go and it drifts left; keep the fish inside it until the catch
    /// bar fills. Lose it and it's off the hook. Right-click or Esc stops fishing. Raw fish must be cooked at a fire.
    /// </summary>
    public class FishingGame : MonoBehaviour
    {
        public static bool Running => current != null;
        static FishingGame current;

        /// <summary>A catch: what bites at this spot, how hard it fights (0 easy .. 1 wild).</summary>
        struct Catch { public string id; public float weight, fight; public bool nightOnly; }

        static readonly Catch[] PierCatch =
        {
            new Catch { id = "item_fish_herring_raw", weight = 50f, fight = 0.15f },
            new Catch { id = "item_fish_mackerel_raw", weight = 32f, fight = 0.4f },
            new Catch { id = "item_fish_eel_raw", weight = 22f, fight = 0.75f, nightOnly = true },
            new Catch { id = "item_pearl", weight = 2.5f, fight = 0.5f },
        };
        static readonly Catch[] DeepCatch =
        {
            new Catch { id = "item_fish_mackerel_raw", weight = 30f, fight = 0.4f },
            new Catch { id = "item_fish_cod_raw", weight = 40f, fight = 0.6f },
            new Catch { id = "item_fish_eel_raw", weight = 18f, fight = 0.75f, nightOnly = true },
            new Catch { id = "item_pearl", weight = 5f, fight = 0.5f },
        };

        Hero hero;
        FishingSpot spot;
        GameObject rod, bobber;
        LineRenderer line;
        Canvas canvas;
        RectTransform panel, zone, fishMark, progressFill;
        Text prompt;
        bool cancelled;
        float startHealth;

        public static void Begin(Hero hero, FishingSpot spot)
        {
            if (current != null) return;
            var go = new GameObject("Fishing");
            current = go.AddComponent<FishingGame>();
            current.hero = hero; current.spot = spot;
            current.StartCoroutine(current.Run());
        }

        static bool StrikeHeld => (Mouse.current != null && Mouse.current.leftButton.isPressed) || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);
        static bool StrikePressed => (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);
        static bool StopPressed => (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);

        bool Interrupted()
        {
            if (cancelled || hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return true;
            if (hero.Damageable.Health.Current < startHealth - 0.5f) { UIMessageEvent.Warn("Something hits you — you drop the line!"); return true; }
            if (StopPressed) { cancelled = true; return true; }
            return false;
        }

        IEnumerator Run()
        {
            startHealth = hero.Damageable.Health.Current;
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            GameInput.GameplayBlocked = true;
            Vector3 face = spot.BobberPoint - hero.transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(face);
            BuildRod();
            BuildUi();
            yield return null;   // the click that opened fishing doesn't count as a strike

            bool first = true;
            while (!Interrupted())
            {
                if (!first)
                {
                    Prompt("Click to cast again — right-click to stop.");
                    while (!StrikePressed && !Interrupted()) { Bob(0.04f, 2f); yield return null; }
                    if (Interrupted()) break;
                    yield return null;
                }
                first = false;
                yield return Cast();
                if (Interrupted()) break;
                var c = Roll();
                // waiting: small nibbles now and then; striking early scares the fish off
                float wait = Random.Range(2.5f, 8f), t = 0f, nextNibble = Random.Range(0.8f, 2.2f);
                bool early = false;
                Prompt("Wait for a bite...   (right-click: stop)");
                while (t < wait)
                {
                    if (Interrupted()) break;
                    t += Time.deltaTime;
                    Bob(0.04f, 2f);
                    if (t >= nextNibble && t < wait - 0.6f) { nextNibble = t + Random.Range(0.9f, 2.4f); StartCoroutine(Nibble()); }
                    if (StrikePressed) { early = true; break; }
                    yield return null;
                }
                if (Interrupted()) break;
                if (early) { Prompt("Too soon — the fish is gone."); Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.4f, 0.6f); yield return Wait(1f); continue; }

                // the bite: the bobber goes under — strike now
                Prompt("BITE!  Click!");
                Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.6f, 1.4f);
                VFX.SpellVfx.Burst(spot.BobberPoint + Vector3.up * 0.1f, 0.6f, new Color(0.75f, 0.88f, 1f));
                float window = Mathf.Lerp(1.0f, 0.6f, c.fight), bt = 0f;
                bool struck = false;
                while (bt < window)
                {
                    if (Interrupted()) break;
                    bt += Time.deltaTime;
                    SetBobberDepth(-0.35f);
                    if (StrikePressed) { struck = true; break; }
                    yield return null;
                }
                if (Interrupted()) break;
                if (!struck) { Prompt("It got away with the bait."); yield return Wait(1.2f); continue; }

                bool caught = false;
                yield return Reel(c, r => caught = r);
                if (Interrupted()) break;
                if (caught) Land(c);
                yield return Wait(0.8f);
            }
            Close();
        }

        Catch Roll()
        {
            var table = spot.water == FishingSpot.Water.Deep ? DeepCatch : PierCatch;
            var s = World.GameSession.Current;
            bool night = s != null && s.Clock != null && s.Clock.IsNight;
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;
            float total = 0f;
            foreach (var c in table) if (!c.nightOnly || night || rain) total += c.weight;
            float r = Random.value * total;
            foreach (var c in table)
            {
                if (c.nightOnly && !night && !rain) continue;
                r -= c.weight;
                if (r <= 0f) return c;
            }
            return table[0];
        }

        IEnumerator Cast()
        {
            Prompt("Casting...");
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.4f, 1.6f);
            Vector3 from = RodTip(), to = spot.BobberPoint;
            bobber.SetActive(true);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = t / 0.7f;
                bobber.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.2f;
                UpdateLine();
                yield return null;
            }
            bobber.transform.position = to;
            VFX.SpellVfx.Burst(to + Vector3.up * 0.05f, 0.4f, new Color(0.8f, 0.9f, 1f));
            panel.gameObject.SetActive(false);
        }

        float bobPhase;
        void Bob(float amp, float speed)
        {
            bobPhase += Time.deltaTime * speed;
            SetBobberDepth(Mathf.Sin(bobPhase) * amp);
        }

        void SetBobberDepth(float y)
        {
            var p = spot.BobberPoint; p.y += y;
            bobber.transform.position = Vector3.Lerp(bobber.transform.position, p, Time.deltaTime * 14f);
            UpdateLine();
        }

        IEnumerator Nibble()
        {
            for (float t = 0f; t < 0.18f; t += Time.deltaTime) { SetBobberDepth(-0.12f); yield return null; }
        }

        IEnumerator Reel(Catch c, System.Action<bool> done)
        {
            panel.gameObject.SetActive(true);
            Prompt("Hold to reel — keep the fish in the green!");
            float zoneW = Mathf.Lerp(0.34f, 0.2f, c.fight);   // 0..1 of the bar
            float zonePos = 0.5f - zoneW / 2f, zoneVel = 0f;
            float fish = 0.5f, fishTarget = 0.5f, nextTurn = 0f;
            float progress = 0.3f;
            float speed = Mathf.Lerp(0.35f, 1.1f, c.fight);
            while (true)
            {
                if (Interrupted()) { done(false); yield break; }
                float dt = Time.deltaTime;
                // the fish darts about: new target every so often, wilder fish turn faster and further
                nextTurn -= dt;
                if (nextTurn <= 0f) { fishTarget = Mathf.Clamp01(fish + Random.Range(-0.55f, 0.55f) * (0.5f + c.fight)); nextTurn = Random.Range(0.35f, 1.3f) * (1.2f - c.fight * 0.7f); }
                fish = Mathf.MoveTowards(fish, fishTarget, dt * speed);
                // the player's zone: holding pushes right, letting go it falls back left
                zoneVel += (StrikeHeld ? 2.6f : -2.2f) * dt;
                zoneVel = Mathf.Clamp(zoneVel, -1.1f, 1.1f);
                zonePos += zoneVel * dt;
                if (zonePos < 0f) { zonePos = 0f; zoneVel = Mathf.Max(0f, zoneVel) * 0.3f; }
                if (zonePos > 1f - zoneW) { zonePos = 1f - zoneW; zoneVel = Mathf.Min(0f, zoneVel) * 0.3f; }
                bool inside = fish >= zonePos && fish <= zonePos + zoneW;
                progress += (inside ? 0.28f : -0.22f - c.fight * 0.08f) * dt;
                Place(zone, zonePos, zoneW);
                Place(fishMark, fish - 0.012f, 0.024f);
                progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
                Bob(0.1f, 9f);
                if (progress >= 1f) { done(true); break; }
                if (progress <= 0f) { Prompt("The line goes slack. It's gone."); Audio.AudioDirector.Play(Audio.SfxKind.UiClose, 0.5f, 0.7f); done(false); break; }
                yield return null;
            }
            panel.gameObject.SetActive(false);
        }

        void Land(Catch c)
        {
            if (!Services.TryGet(out GameDatabase db)) return;
            var def = db.FindItem(c.id);
            if (def == null) return;
            var inv = hero.GetComponent<HeroInventory>();
            var it = new ItemInstance(def, 1);
            if (inv == null || inv.Bag.Add(it) == 0)
            {
                Interaction.DroppedPile.DropMany(hero.transform.position, def.displayName, new System.Collections.Generic.List<ItemInstance> { it });
                UIMessageEvent.Warn("Your bag is full: the " + def.displayName + " flops onto the planks.");
            }
            else UIMessageEvent.Show(c.id == "item_pearl" ? "Not a fish — an oyster, and a pearl inside!" : "You land a " + def.displayName.Replace("Raw ", "").ToLower() + "!", new Color(0.7f, 0.9f, 1f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 1.1f);
            VFX.SpellVfx.Burst(spot.BobberPoint + Vector3.up * 0.2f, 0.9f, new Color(0.8f, 0.92f, 1f));
            World.GameSession.Mark("ch3_caught");
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (Interrupted()) yield break;
                Bob(0.04f, 2f);
                yield return null;
            }
        }

        // ---------------- the rod, the line, the bobber ----------------

        void BuildRod()
        {
            rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(rod.GetComponent<Collider>());
            rod.name = "Fishing Rod (held)";
            rod.transform.SetParent(hero.transform, false);
            rod.transform.localPosition = new Vector3(0.32f, 1.25f, 0.9f);
            rod.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
            rod.transform.localScale = new Vector3(0.035f, 1.1f, 0.035f);
            rod.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.35f, 0.24f, 0.14f), 0f);

            bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(bobber.GetComponent<Collider>());
            bobber.name = "Bobber";
            bobber.transform.localScale = Vector3.one * 0.16f;
            bobber.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.9f, 0.2f, 0.15f), 0.6f);
            bobber.transform.SetParent(transform, false);
            bobber.SetActive(false);

            line = gameObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = line.endWidth = 0.012f;
            line.sharedMaterial = Mat(new Color(0.85f, 0.85f, 0.8f), 0f);
            line.useWorldSpace = true;
        }

        static Material Mat(Color c, float glow)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
            if (glow > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * glow); }
            return m;
        }

        Vector3 RodTip() => rod != null ? rod.transform.position + rod.transform.up * 1.1f : hero.transform.position + Vector3.up * 2f;

        void UpdateLine()
        {
            if (line == null) return;
            line.SetPosition(0, RodTip());
            line.SetPosition(1, bobber != null && bobber.activeSelf ? bobber.transform.position : RodTip());
        }

        void LateUpdate() => UpdateLine();

        // ---------------- the reel bar ----------------

        void BuildUi()
        {
            canvas = MenuStyle.CreateCanvas("Fishing UI", 40, transform);
            var root = (RectTransform)canvas.transform;
            prompt = MenuStyle.Label("Prompt", root, "", MenuStyle.Body, 24, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            var pr = prompt.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f); pr.pivot = new Vector2(0.5f, 0f);
            pr.anchoredPosition = new Vector2(0f, 205f); pr.sizeDelta = new Vector2(700f, 36f);
            prompt.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            panel = Box("Reel Bar", root, new Color(0.03f, 0.05f, 0.08f, 0.85f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f); panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = new Vector2(0f, 160f); panel.sizeDelta = new Vector2(460f, 30f);
            var water = Box("Water", panel, new Color(0.1f, 0.25f, 0.33f, 1f)); Stretch(water, 3f);
            zone = Box("Zone", water, new Color(0.35f, 0.85f, 0.45f, 0.75f));
            fishMark = Box("Fish", water, new Color(1f, 0.85f, 0.4f, 1f));
            var prog = Box("Catch", panel, new Color(0.06f, 0.08f, 0.1f, 1f));
            prog.anchorMin = new Vector2(0f, 0f); prog.anchorMax = new Vector2(1f, 0f); prog.pivot = new Vector2(0.5f, 1f);
            prog.anchoredPosition = new Vector2(0f, -4f); prog.sizeDelta = new Vector2(0f, 8f);
            progressFill = Box("Fill", prog, MenuStyle.Gold);
            progressFill.anchorMin = Vector2.zero; progressFill.anchorMax = new Vector2(0.3f, 1f); progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
            panel.gameObject.SetActive(false);
        }

        static RectTransform Box(string name, Transform parent, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = c;
            go.GetComponent<Image>().raycastTarget = false;
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r, float inset) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset); }

        static void Place(RectTransform r, float from, float width)
        {
            r.anchorMin = new Vector2(Mathf.Clamp01(from), 0f);
            r.anchorMax = new Vector2(Mathf.Clamp01(from + width), 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        void Prompt(string text) { if (prompt != null) prompt.text = text; }

        void Close()
        {
            if (hero != null) hero.Movement.AcceptInput = true;
            GameInput.GameplayBlocked = false;
            if (rod != null) Destroy(rod);
            if (current == this) current = null;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (current != this) return;
            current = null;
            if (rod != null) Destroy(rod);
            if (hero != null) hero.Movement.AcceptInput = true;
            GameInput.GameplayBlocked = false;
        }
    }
}
