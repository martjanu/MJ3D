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
    /// Fishing: cast, wait for the bobber to dip, strike (click / Space) before the fish lets go, then pull it out —
    /// click fast: a set number of clicks within one second (5 for the common fish) before the fish tires you out.
    /// Landed, it flies out of the water into the hero's hands and into the bag. Right-click or Esc stops fishing.
    /// Raw fish must be cooked at a fire.
    /// </summary>
    public class FishingGame : MonoBehaviour
    {
        public static bool Running => current != null;
        static FishingGame current;

        /// <summary>A catch: what bites at this spot, how hard it fights (0 easy .. 1 wild).</summary>
        struct Catch { public string id; public float weight, fight; public bool nightOnly, junk, fishman; public int taps; }

        /// <summary>Once the fishmen are about: one bite in five is one of them, and it comes up the line.</summary>
        const float FishmanChance = 0.2f;
        static readonly Catch FishmanCatch = new Catch { id = "fishman", fight = 0.9f, taps = 6, fishman = true };

        // ---- a fished-out spot: every catch near the same place makes the next bite slower; it recovers with time
        struct Pressure { public float load, at; }
        static readonly System.Collections.Generic.Dictionary<Vector2Int, Pressure> pressure = new System.Collections.Generic.Dictionary<Vector2Int, Pressure>();
        const float CellSize = 10f, RecoverPerSecond = 1f / 45f;
        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));
        static float Load(Vector3 p)
        {
            if (!pressure.TryGetValue(Cell(p), out var q)) return 0f;
            return Mathf.Max(0f, q.load - (Time.time - q.at) * RecoverPerSecond);
        }
        static void AddLoad(Vector3 p) { pressure[Cell(p)] = new Pressure { load = Load(p) + 1f, at = Time.time }; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPressure() { pressure.Clear(); }

        /// <summary>Clicks within one second to pull it out (0 = the default 5 for the common fish).</summary>
        const int DefaultTaps = 5;
        const float TapWindow = 1f, PullTime = 4f;

        static readonly Catch[] PierCatch =
        {
            new Catch { id = "item_fish_herring_raw", weight = 50f, fight = 0.15f },
            new Catch { id = "item_fish_mackerel_raw", weight = 32f, fight = 0.4f },
            new Catch { id = "item_fish_eel_raw", weight = 22f, fight = 0.75f, nightOnly = true },
            new Catch { id = "item_pearl", weight = 2.5f, fight = 0.5f },
            // the harbour is full of rubbish: boots, bottles, old nets...
            new Catch { id = "item_junk_boot", weight = 7f, fight = 0.1f, taps = 3, junk = true },
            new Catch { id = "item_junk_bottle", weight = 6f, fight = 0.1f, taps = 3, junk = true },
            new Catch { id = "item_junk_tin", weight = 5f, fight = 0.1f, taps = 3, junk = true },
            new Catch { id = "item_junk_net", weight = 4f, fight = 0.2f, taps = 4, junk = true },
            new Catch { id = "item_junk_driftwood", weight = 4f, fight = 0.1f, taps = 3, junk = true },
        };
        /// <summary>Chapter 0's pond in the forest: trout, and now and then somebody's old boot.</summary>
        static readonly Catch[] PondCatch =
        {
            new Catch { id = "item_fish_trout_raw", weight = 85f, fight = 0.2f },
            new Catch { id = "item_junk_boot", weight = 8f, fight = 0.1f, taps = 3, junk = true },
        };

        static readonly Catch[] DeepCatch =
        {
            new Catch { id = "item_fish_mackerel_raw", weight = 30f, fight = 0.4f },
            new Catch { id = "item_fish_cod_raw", weight = 40f, fight = 0.6f },
            new Catch { id = "item_fish_eel_raw", weight = 18f, fight = 0.75f, nightOnly = true },
            new Catch { id = "item_pearl", weight = 5f, fight = 0.5f },
            new Catch { id = "item_junk_boot", weight = 5f, fight = 0.1f, taps = 3, junk = true },
            new Catch { id = "item_junk_bottle", weight = 5f, fight = 0.1f, taps = 3, junk = true },
            new Catch { id = "item_junk_net", weight = 5f, fight = 0.2f, taps = 4, junk = true },
            new Catch { id = "item_junk_driftwood", weight = 4f, fight = 0.1f, taps = 3, junk = true },
        };

        Hero hero;
        FishingSpot spot;
        readonly System.Collections.Generic.List<GameObject> hiddenGrip = new System.Collections.Generic.List<GameObject>();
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
            // the rod in the hero's hand is replaced by the fishing rig while fishing (one rod, not two)
            foreach (var a in hero.GetComponentsInChildren<GripAligner>(true)) if (a.right && a.gameObject.activeSelf) { a.gameObject.SetActive(false); hiddenGrip.Add(a.gameObject); }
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
                if (OnGalleon && GalleonCaughtToday() >= GalleonQuota() && !CrewmateStarving)
                {
                    UIMessageEvent.Show("Nothing's biting any more today. The fog sits flat on the water. Try again tomorrow.", new Color(0.7f, 0.85f, 0.95f));
                    break;
                }
                yield return Cast();
                if (Interrupted()) break;
                var c = Roll();
                // waiting: small nibbles now and then; striking early scares the fish off. Fished out here? Longer.
                float load = Load(spot.BobberPoint);
                float wait = CrewmateStarving ? Random.Range(1.2f, 3f) : Random.Range(2.5f, 8f) * (1f + 0.7f * load), t = 0f, nextNibble = Random.Range(0.8f, 2.2f);
                if (load >= 3f && !toldWary && !CrewmateStarving) { toldWary = true; UIMessageEvent.Show("The fish here are getting wary. Try another spot — or come back later.", new Color(0.7f, 0.85f, 0.95f)); }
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
                Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.35f, 1.7f, spot.BobberPoint);   // pulled under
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
                if (c.fishman) Prompt("Something heavy! Something HUGE —");
                yield return Reel(c, r => caught = r);
                if (Interrupted()) break;
                if (caught && c.fishman) { HookedFishman(); break; }
                if (!caught && c.fishman) { UIMessageEvent.Show("The line snaps. Something big slid back down into the dark.", new Color(0.75f, 0.85f, 0.95f)); yield return Wait(1f); continue; }
                if (caught) { AddLoad(spot.BobberPoint); yield return FlyToHands(c); }
                yield return Wait(0.8f);
            }
            Close();
        }

        bool toldWary;

        /// <summary>It wasn't a fish: a fishman comes up the line onto the pier and goes for you.</summary>
        void HookedFishman()
        {
            Vector3 water = spot.BobberPoint + Vector3.down * 1.4f;
            Vector3 land = hero.transform.position + (spot.BobberPoint - hero.transform.position).normalized * 1.6f;
            if (UnityEngine.AI.NavMesh.SamplePosition(land, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) land = hit.position;
            else land = hero.transform.position;
            UIMessageEvent.Warn("That's no fish — it's climbing up your line!");
            if (FishmanTide.Current != null) FishmanTide.Current.SpawnHooked(water, land);
        }

        // ---- Chapter IV, the galleon: what you can pull up in a day (10–20, more than your crewmate's 0–5 at the rail)
        static bool OnGalleon => Ghost.GhostShipManager.Current != null;
        /// <summary>Your crewmate (or Ezra) is lying unfed: the fish bite quickly, wherever you cast and however many you've
        /// had today (the user, 2026-10-31 — there was time for one fish before he died).</summary>
        static bool CrewmateStarving
        {
            get
            {
                var m = Ghost.GhostShipManager.Current;
                return m != null && ((m.Life != null && m.Life.Down && !m.Life.Fed && !m.Life.Dead) || (Ghost.Escape.EzraOnDeck && Ghost.EzraLife.Down && !Ghost.EzraLife.Dead));   // Ezra too
            }
        }
        const string GalleonDayKey = "c4_hero_fish_day", GalleonCountKey = "c4_hero_fish_n";
        public const int GalleonMinPerDay = 10, GalleonMaxPerDay = 20;

        static int Today => World.GameSession.Current != null && World.GameSession.Current.Clock != null ? World.GameSession.Current.Clock.Day : 0;

        /// <summary>The day's limit (fixed per game day): somewhere between 10 and 20 fish.</summary>
        static int GalleonQuota() => GalleonMinPerDay + new System.Random(Today * 104729 + 17).Next(GalleonMaxPerDay - GalleonMinPerDay + 1);

        static int GalleonCaughtToday()
        {
            var s = World.GameSession.Current;
            if (s == null) return 0;
            return s.Flags.Number(GalleonDayKey, -1) == Today ? s.Flags.Number(GalleonCountKey, 0) : 0;
        }

        static void CountGalleonFish()
        {
            var s = World.GameSession.Current;
            if (s == null) return;
            int n = GalleonCaughtToday() + 1;
            s.Flags.SetNumber(GalleonDayKey, Today);
            s.Flags.SetNumber(GalleonCountKey, n);
        }

        Catch Roll()
        {
            if (FishmanTide.Unlocked(World.GameSession.Current) && FishmanTide.Current != null && Random.value < FishmanChance) return FishmanCatch;
            var table = spot.water == FishingSpot.Water.Deep ? DeepCatch : spot.water == FishingSpot.Water.Pond ? PondCatch : PierCatch;
            var s = World.GameSession.Current;
            bool night = s != null && s.Clock != null && s.Clock.IsNight;
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;
            float total = 0f;
            bool galleon = OnGalleon;   // out here nothing comes up but fish
            foreach (var c in table) if ((!c.nightOnly || night || rain) && !(galleon && (c.junk || c.id == "item_pearl"))) total += c.weight;
            float r = Random.value * total;
            foreach (var c in table)
            {
                if (c.nightOnly && !night && !rain) continue;
                if (galleon && (c.junk || c.id == "item_pearl")) continue;
                r -= c.weight;
                if (r <= 0f) return c;
            }
            return table[0];
        }

        IEnumerator Cast()
        {
            Prompt("Casting...");
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.6f, 1.3f);   // the rod whipping the line out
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
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.3f, 1.9f, to);   // the bobber's plop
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

        /// <summary>The pull: <see cref="Catch.taps"/> clicks inside any one second before the fish wins (a few seconds).</summary>
        IEnumerator Reel(Catch c, System.Action<bool> done)
        {
            int need = c.taps > 0 ? c.taps : DefaultTaps;
            panel.gameObject.SetActive(true);
            fishMark.gameObject.SetActive(false);
            var presses = new System.Collections.Generic.List<float>();
            float t = 0f;
            Prompt("Pull!  Click fast — " + need + " times in a second!");
            yield return null;   // the strike click doesn't count as a pull
            while (true)
            {
                if (Interrupted()) { done(false); yield break; }
                t += Time.deltaTime;
                if (StrikePressed)
                {
                    presses.Add(t);
                    Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.35f, 1f + presses.Count * 0.04f);
                    StartCoroutine(Tug());
                }
                presses.RemoveAll(x => t - x > TapWindow);
                int n = presses.Count;
                Place(zone, 0f, Mathf.Clamp01(n / (float)need));                          // the pull: clicks in the last second
                progressFill.anchorMax = new Vector2(Mathf.Clamp01(1f - t / PullTime), 1f); // the fish's strength running out your time
                Prompt("Pull!  " + n + " / " + need);
                Bob(0.12f, 11f);
                if (n >= need) { done(true); break; }
                if (t >= PullTime) { Prompt("Too slow — it shakes the hook loose."); Audio.AudioDirector.Play(Audio.SfxKind.UiClose, 0.5f, 0.7f); done(false); break; }
                yield return null;
            }
            fishMark.gameObject.SetActive(true);
            panel.gameObject.SetActive(false);
        }

        /// <summary>Each click yanks the rod tip up a little.</summary>
        IEnumerator Tug()
        {
            if (rod == null) yield break;
            var baseRot = Quaternion.Euler(55f, 0f, 0f);
            for (float k = 0f; k < 0.12f; k += Time.deltaTime)
            {
                if (rod == null) yield break;
                rod.transform.localRotation = baseRot * Quaternion.Euler(-14f * Mathf.Sin(k / 0.12f * Mathf.PI), 0f, 0f);
                yield return null;
            }
            if (rod != null) rod.transform.localRotation = baseRot;
        }

        /// <summary>The catch leaps out of the water in an arc into the hero's hands, is held up a moment, then bagged.</summary>
        IEnumerator FlyToHands(Catch c)
        {
            var fishGo = BuildFish(c.id, transform);
            fishGo.transform.localScale = Vector3.one * 1.8f;   // readable from the game camera
            Prompt(c.id == "item_pearl" ? "Something in the shell..." : c.junk ? "...Oh. That's not a fish." : "Got it!");
            Vector3 from = spot.BobberPoint;
            VFX.SpellVfx.Burst(from + Vector3.up * 0.1f, 0.9f, new Color(0.8f, 0.92f, 1f));
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.6f, 1.35f, from);   // the catch out of the water
            bobber.SetActive(false);
            const float flight = 0.65f;
            for (float t = 0f; t < flight; t += Time.deltaTime)
            {
                if (hero == null) break;
                float k = t / flight;
                Vector3 to = Hands();
                fishGo.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.6f;
                fishGo.transform.rotation = Quaternion.LookRotation((to - from).normalized + Vector3.up * 0.0001f) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 35f);
                yield return null;
            }
            // held up in both hands, still flapping
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                if (hero == null) break;
                fishGo.transform.position = Hands();
                fishGo.transform.rotation = Quaternion.LookRotation(hero.transform.right) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 20f * (1f - t / 0.7f));
                yield return null;
            }
            Destroy(fishGo);
            Land(c);
        }

        Vector3 Hands() => hero.transform.position + hero.transform.forward * 0.45f + Vector3.up * 1.25f;

        /// <summary>A caught fish (or the junk) to throw about: also your crewmate's catch at the galleon's rail.</summary>
        public static GameObject BuildFish(string id, Transform parent)
        {
            var root = new GameObject("Caught " + id);
            root.transform.SetParent(parent, false);
            if (id.StartsWith("item_junk_"))
            {
                var j = GameObject.CreatePrimitive(id.Contains("bottle") ? PrimitiveType.Capsule : id.Contains("driftwood") ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                Destroy(j.GetComponent<Collider>());
                j.transform.SetParent(root.transform, false);
                j.transform.localScale = id.Contains("bottle") ? new Vector3(0.08f, 0.14f, 0.08f) : id.Contains("driftwood") ? new Vector3(0.08f, 0.25f, 0.08f)
                                        : id.Contains("boot") ? new Vector3(0.12f, 0.2f, 0.26f) : new Vector3(0.18f, 0.12f, 0.18f);
                Color jc = id.Contains("bottle") ? new Color(0.25f, 0.5f, 0.3f) : id.Contains("boot") ? new Color(0.25f, 0.17f, 0.1f)
                         : id.Contains("tin") ? new Color(0.5f, 0.35f, 0.25f) : id.Contains("net") ? new Color(0.45f, 0.42f, 0.32f) : new Color(0.55f, 0.48f, 0.38f);
                j.GetComponent<Renderer>().sharedMaterial = Mat(jc, 0f);
                return root;
            }
            if (id == "item_pearl")
            {
                var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(shell.GetComponent<Collider>());
                shell.transform.SetParent(root.transform, false);
                shell.transform.localScale = new Vector3(0.22f, 0.09f, 0.18f);
                shell.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.45f, 0.42f, 0.38f), 0f);
                return root;
            }
            Color body = id.Contains("mackerel") ? new Color(0.35f, 0.55f, 0.6f) : id.Contains("eel") ? new Color(0.22f, 0.24f, 0.2f)
                       : id.Contains("cod") ? new Color(0.6f, 0.55f, 0.42f) : new Color(0.72f, 0.78f, 0.82f);
            float len = id.Contains("eel") ? 0.7f : id.Contains("cod") ? 0.5f : 0.36f;
            var b = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root.transform, false);
            b.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            b.transform.localScale = new Vector3(id.Contains("eel") ? 0.06f : 0.1f, len / 2f, id.Contains("eel") ? 0.06f : 0.14f);
            b.GetComponent<Renderer>().sharedMaterial = Mat(body, 0f);
            var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tail.GetComponent<Collider>());
            tail.transform.SetParent(root.transform, false);
            tail.transform.localPosition = new Vector3(0f, 0f, -len / 2f - 0.04f);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.transform.localScale = new Vector3(0.02f, 0.11f, 0.11f);
            tail.GetComponent<Renderer>().sharedMaterial = Mat(body * 0.8f, 0f);
            return root;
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
            else UIMessageEvent.Show(c.id == "item_pearl" ? "Not a fish — an oyster, and a pearl inside!" : c.junk ? "You reel in... " + def.displayName.ToLower() + ". Lovely." : "You land a " + def.displayName.Replace("Raw ", "").ToLower() + "!", new Color(0.7f, 0.9f, 1f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.8f, 1.1f);
            if (!c.junk) World.GameSession.Mark("ch3_caught");
            if (!c.junk && OnGalleon) CountGalleonFish();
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

        static Material Mat(Color c, float glow) => Core.RuntimeMaterials.Lit(c, 0.5f, 0f, glow);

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

        void ShowGrip() { foreach (var g in hiddenGrip) if (g != null) g.SetActive(true); hiddenGrip.Clear(); }

        void Close()
        {
            ShowGrip();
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
            ShowGrip();
            if (rod != null) Destroy(rod);
            if (hero != null) hero.Movement.AcceptInput = true;
            GameInput.GameplayBlocked = false;
        }
    }
}
