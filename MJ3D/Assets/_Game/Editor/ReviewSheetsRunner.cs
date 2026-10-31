using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.UI;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Editor-only: does the capturing for <see cref="ReviewSheets"/> inside the running game. People and creatures
    /// are built far above the scene with the game's own spawn code (prefab or creature model, tint, scale) and shot
    /// by a private camera on a neutral background; the UI is opened window by window and screen-captured.
    /// A plain class: its <see cref="Run"/> coroutine runs on a <see cref="Core.CoroutineHost"/>.
    /// </summary>
    public class ReviewSheetsRunner
    {
        public bool stopAfter = true;
        /// <summary>Only re-shoot the hero in each wearable piece (fitting gear).</summary>
        public bool heroOnly;

        class Card { public string group, title, sub; public List<string> images = new List<string>(); }
        readonly List<Card> characters = new List<Card>(), enemies = new List<Card>(), ui = new List<Card>(), models = new List<Card>();
        readonly List<string> problems = new List<string>();

        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Ashvale", "Sheets"));
        const int ShotW = 300, ShotH = 380;
        static readonly Vector3 Booth = new Vector3(0f, 3000f, 0f);
        static readonly Color Backdrop = new Color(0.34f, 0.36f, 0.4f);

        Camera cam;
        RenderTexture rt;
        Transform stage;

        public IEnumerator Run()
        {
            for (int i = 0; i < 600 && (GameSession.Current == null || Hero.Current == null); i++) yield return null;
            if (GameSession.Current == null || Hero.Current == null) { Fail("no game rig"); yield break; }
            yield return new WaitForSecondsRealtime(1.5f);
            for (int i = 0; i < 20 && Cinematics.Cutscene.Active; i++) { Cinematics.Cutscene.Current.Skip(); yield return new WaitForSecondsRealtime(0.5f); }
            Noon();
            if (heroOnly)
            {
                // quick check while fitting gear: only the hero shots are taken again (same files; the pages stay)
                Directory.CreateDirectory(Path.Combine(Root, "characters"));
                MakeBooth();
                yield return HeroShots();
                Object.Destroy(stage.gameObject); Object.Destroy(cam.gameObject); rt.Release();
                ReviewSheets.Status = "done (hero only): " + characters.Count + " shots" + (problems.Count > 0 ? "; problems: " + string.Join(" | ", problems) : "");
                if (stopAfter) EditorApplication.isPlaying = false;
                yield break;
            }
            var folders = new[] { "characters", "enemies", "ui", "models" };
            if (Directory.Exists(Root)) foreach (var d in folders) { var p = Path.Combine(Root, d); if (Directory.Exists(p)) Directory.Delete(p, true); }
            foreach (var d in folders) Directory.CreateDirectory(Path.Combine(Root, d));

            MakeBooth();
            yield return Characters();
            yield return Enemies();
            yield return Models();
            Object.Destroy(stage.gameObject); Object.Destroy(cam.gameObject); rt.Release();
            yield return Ui();

            WritePage("characters", "Characters", characters, "Every person in the game (from the front and at 3/4), then the hero in each piece of wearable gear.");
            WritePage("enemies", "Enemies", enemies, "Every enemy and boss, at its in-game size relative to its own frame.");
            WritePage("models", "Models", models, "Every model file in Art/ (the Blender kits and the free kits), from the front and at 3/4, grouped by chapter and kit.");
            WritePage("ui", "User interface", ui, "Every screen and window, filled with sample content as a player sees it mid-game. (Captured from a small editor view scaled up: small or bold text can look softer than in the game.)");
            WriteIndex();
            ReviewSheets.Status = "done: " + characters.Count + " characters, " + enemies.Count + " enemies, " + models.Count + " models, " + ui.Count + " UI shots" + (problems.Count > 0 ? "; problems: " + string.Join(" | ", problems) : "");
            Debug.Log("[Sheets] " + ReviewSheets.Status + " → " + Root);
            if (stopAfter) EditorApplication.isPlaying = false;
        }

        void Fail(string why) { ReviewSheets.Status = "failed: " + why; Debug.LogError("[Sheets] " + why); }

        static void Noon()
        {
            var s = GameSession.Current;
            if (s != null && s.Clock != null) s.Clock.SetTotalMinutes(System.Math.Floor(s.Clock.TotalMinutes / 1440.0) * 1440.0 + 12 * 60);
        }

        // ================================================================ the photo booth

        void MakeBooth()
        {
            stage = new GameObject("Sheet Booth").transform;
            stage.position = Booth;
            cam = new GameObject("Sheet Camera").AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.fieldOfView = 28f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
            rt = new RenderTexture(ShotW, ShotH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            // key and fill light of its own (the scene's sun lights the booth too)
            var key = new GameObject("Sheet Key").AddComponent<Light>();
            key.type = LightType.Spot; key.range = 60f; key.spotAngle = 70f; key.intensity = 30f; key.shadows = LightShadows.Soft;
            key.transform.SetParent(stage, false); key.transform.localPosition = new Vector3(-4f, 7f, 7f); key.transform.LookAt(stage.position + Vector3.up);
            var fill = new GameObject("Sheet Fill").AddComponent<Light>();
            fill.type = LightType.Point; fill.range = 30f; fill.intensity = 6f; fill.color = new Color(0.8f, 0.85f, 1f);
            fill.transform.SetParent(stage, false); fill.transform.localPosition = new Vector3(5f, 3f, -2f);
        }

        GameObject Subject(string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(stage, false);
            return root;
        }

        /// <summary>Front (0°) and 3/4 (35°) shots of the subject, framed on its renderers.</summary>
        IEnumerator Shoot(GameObject subject, string folder, string file, Card card, bool still = false)
        {
            if (still) yield return null;   // a model file has nothing to settle: one frame for its renderers
            else yield return new WaitForSecondsRealtime(0.35f);   // animators settle into idle
            var rs = subject.GetComponentsInChildren<Renderer>();
            bool any = false; var b = new Bounds(subject.transform.position, Vector3.zero);
            foreach (var r in rs) { if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) { problems.Add(card.title + ": no visible model"); yield break; }
            foreach (float yaw in new[] { 0f, 35f })
            {
                float h = Mathf.Max(b.size.y, Mathf.Max(b.size.x, b.size.z) * 0.8f);
                float dist = h * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + Mathf.Max(b.extents.x, b.extents.z);
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                cam.transform.position = b.center + dir * dist + Vector3.up * h * 0.08f;
                cam.transform.LookAt(b.center);
                bool fog = RenderSettings.fog; RenderSettings.fog = false;
                cam.Render();
                RenderSettings.fog = fog;
                string name = file + (yaw == 0f ? "_front" : "_34") + (still ? ".jpg" : ".png");
                Save(rt, Path.Combine(Root, folder, name), still);
                card.images.Add(folder + "/" + name);
            }
        }

        static void Save(RenderTexture src, string path, bool jpg = false)
        {
            var prev = RenderTexture.active; RenderTexture.active = src;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, jpg ? tex.EncodeToJPG(85) : tex.EncodeToPNG());   // ~800 models: JPG keeps the sheets small
            Object.Destroy(tex);
        }

        static string Where(Object asset)
        {
            string p = AssetDatabase.GetAssetPath(asset);
            int i = p.IndexOf("/Data/");
            if (i < 0) return "";
            p = p.Substring(i + 6);
            int j = p.LastIndexOf('/');
            return j > 0 ? p.Substring(0, j) : "";
        }

        static List<T> All<T>() where T : Object
        {
            var list = new List<T>();
            foreach (var g in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Game" }))
            {
                var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
                if (a != null) list.Add(a);
            }
            return list;
        }

        // ================================================================ characters

        IEnumerator Characters()
        {
            ReviewSheets.Status = "characters";
            var npcs = All<NpcDefinition>();
            npcs.Sort((a, b) => string.CompareOrdinal(Where(a) + a.id, Where(b) + b.id));
            foreach (var def in npcs)
            {
                var card = new Card { group = GroupFor(def.id, Where(def)), title = def.displayName, sub = def.id + (string.IsNullOrEmpty(def.title) ? "" : " · " + def.title) };
                var root = Subject(def.id);
                var prefab = def.visualPrefab != null ? def.visualPrefab : CharacterVisuals.Villager;
                if (prefab != null)
                {
                    var vis = Object.Instantiate(prefab, root.transform);
                    vis.transform.localScale = Vector3.one * def.height;
                    if (def.visualPrefab == null) CharacterVisual.Tint(vis, def.bodyColor);
                    if (def.visualPrefab == null) card.sub += " · generic villager, tinted";
                }
                yield return Shoot(root, "characters", Safe(def.id), card);
                Object.Destroy(root);
                characters.Add(card);
            }
            yield return HeroShots();
        }

        /// <summary>The hero, bare and in each wearable piece.</summary>
        IEnumerator HeroShots()
        {
            Services.TryGet(out GameDatabase db);
            var heroPrefab = CharacterVisuals.Hero;
            if (heroPrefab == null || db == null) { problems.Add("no hero visual"); yield break; }
            yield return HeroShot(heroPrefab, null, "The hero", "no gear");
            var slots = new[] { EquipSlot.Helmet, EquipSlot.Face, EquipSlot.Chest, EquipSlot.Gloves, EquipSlot.Boots, EquipSlot.Amulet };
            foreach (var slot in slots)
                foreach (var it in db.items)
                    if (it != null && it.slot == slot) yield return HeroShot(heroPrefab, it, it.displayName, slot + " · " + it.id);
        }

        IEnumerator HeroShot(GameObject heroPrefab, ItemDefinition item, string title, string sub)
        {
            var card = new Card { group = item == null ? "The hero" : "The hero · " + item.slot, title = title, sub = sub };
            var root = Subject(item != null ? item.id : "hero");
            var vis = Object.Instantiate(heroPrefab, root.transform);
            vis.transform.localPosition = Vector3.zero;
            if (item != null)
            {
                WornGearVisuals.Dress(vis,
                    item.slot == EquipSlot.Helmet ? item : null, item.slot == EquipSlot.Face ? item : null, item.slot == EquipSlot.Chest ? item : null,
                    item.slot == EquipSlot.Gloves ? item : null, item.slot == EquipSlot.Boots ? item : null, item.slot == EquipSlot.Amulet ? item : null);
            }
            yield return Shoot(root, "characters", "hero_" + Safe(item != null ? item.id : "bare"), card);
            Object.Destroy(root);
            characters.Add(card);
        }

        static string GroupFor(string id, string folder)
        {
            if (id.Contains("_c11_") || id.StartsWith("c11_") || folder.Contains("Jungle") || folder.Contains("Capital")) return "Chapter XI · the assault";
            if (id.Contains("_c10_") || id.StartsWith("c10_") || folder.Contains("Canopy")) return "Chapter X · the camp in the canopy";
            if (id.Contains("_c9_") || id.StartsWith("c9_") || folder.Contains("Homecoming") || folder.Contains("Hollow9") || folder.Contains("Westlands")) return "Chapter IX · Ashvale again";
            if (id.Contains("_c8_") || id.StartsWith("c8_") || folder.Contains("Greyspine")) return "Chapter VIII · the Greyspine";
            if (id.StartsWith("npc_hamlet") || id.Contains("_c7_") || folder.Contains("Wildwood")) return "Chapter VII · the Wildwood";
            if (id.Contains("_c6_") || folder.Contains("Pit")) return "Chapter VI · the Pit";
            if (id.StartsWith("vm_") || id.Contains("_c5_") || folder.Contains("Chapter5") || folder.Contains("Vellmark")) return "Chapter V · Vellmark";
            if (id.StartsWith("c4_") || id.Contains("_c4_") || folder.Contains("Chapter4") || folder.Contains("Ghost")) return "Chapter IV · the galleon";
            if (id.StartsWith("npc_voy") || id.StartsWith("npc_crew") || id.StartsWith("c3_") || id.Contains("_c3_") || folder.Contains("Coast") || folder.Contains("Voyage")) return "Chapter III · Saltreach & the voyage";
            if (id.StartsWith("c2_") || id.Contains("_c2_") || folder.Contains("Desert")) return "Chapter II · Sunwell";
            if (id.StartsWith("c0_") || id.Contains("_c0_") || folder.Contains("Homestead")) return "Chapter 0 · the homestead";
            return "Chapter I · Ashvale" + (folder.Length > 0 && folder != "Npcs" ? " (" + folder + ")" : "");
        }

        // ================================================================ enemies

        IEnumerator Enemies()
        {
            ReviewSheets.Status = "enemies";
            var defs = All<EnemyDefinition>();
            defs.Sort((a, b) => string.CompareOrdinal(Where(a) + a.id, Where(b) + b.id));
            foreach (var def in defs)
            {
                var card = new Card { group = string.IsNullOrEmpty(Where(def)) ? "Enemies" : Where(def), title = def.displayName, sub = def.id + " · scale " + def.scale.ToString("0.##") };
                var root = Subject(def.id);
                root.transform.localScale = Vector3.one * def.scale;
                if (def.visualPrefab != null)
                {
                    var vis = Object.Instantiate(def.visualPrefab, root.transform);
                    vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; vis.transform.localScale = Vector3.one;
                    if (def.visualTint != Color.white) CharacterVisual.Tint(vis, def.visualTint);
                }
                else if (def.creature != CreatureKind.None)
                {
                    try { CreatureVisual.Build(def.creature, root.transform, def.color, 1f, def.creatureModel); }
                    catch (System.Exception ex) { problems.Add(def.id + ": " + ex.Message); }
                }
                else card.sub += " · NO MODEL (graybox capsule in game)";
                yield return Shoot(root, "enemies", Safe(def.id), card);
                Object.Destroy(root);
                enemies.Add(card);
            }
        }

        // ================================================================ models (2026-10-29: the user wants every model in one place)

        IEnumerator Models()
        {
            ReviewSheets.Status = "models";
            var paths = new List<string>();
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game/Art" })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            paths.Sort((a, b) => { int c = ModelOrder(Dir(a)).CompareTo(ModelOrder(Dir(b))); if (c == 0) c = string.CompareOrdinal(ModelGroup(Dir(a)), ModelGroup(Dir(b))); return c != 0 ? c : string.CompareOrdinal(a, b); });
            foreach (var path in paths)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (src == null) continue;
                string dir = Dir(path);
                var card = new Card { group = ModelGroup(dir), title = Path.GetFileNameWithoutExtension(path), sub = dir };
                var root = Subject(card.title);
                var vis = Object.Instantiate(src, root.transform);
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity;
                foreach (var a in vis.GetComponentsInChildren<Animator>()) a.enabled = false;
                yield return Shoot(root, "models", Safe(dir.Replace('/', '_') + "_" + card.title), card, true);
                Object.Destroy(root);
                models.Add(card);
            }
        }

        /// <summary>A model's folder under Art/ ("ForestKit", "Props/Ashvale/Kit").</summary>
        static string Dir(string path) => Path.GetDirectoryName(path).Replace(Path.DirectorySeparatorChar, '/').Replace("Assets/_Game/Art/", "");

        /// <summary>The chapter a model folder belongs to, for the models page's sections.</summary>
        static string ModelGroup(string dir)
        {
            string d = dir.ToLowerInvariant();
            if (d.Contains("homestead")) return "Chapter 0 · the homestead (" + dir + ")";
            if (d.StartsWith("props/ashvale") || d.Contains("hollow") || d.Contains("chapelstatues") || d.Contains("stairways")) return "Chapter I · Ashvale (" + dir + ")";
            if (d.Contains("sunwell") || d.Contains("kenney/desert")) return "Chapter II · the Sunscar (" + dir + ")";
            if (d.Contains("saltreach")) return "Chapter III · Saltreach (" + dir + ")";
            if (d.Contains("chapter4")) return "Chapter IV · the galleon (" + dir + ")";
            if (d.Contains("chapter5") || d.Contains("vellmark")) return "Chapter V · Vellmark (" + dir + ")";
            if (d.Contains("pitkit")) return "Chapter VI · the Pit (" + dir + ")";
            if (d.Contains("forestkit")) return "Chapter VII · the Wildwood (" + dir + ")";
            if (d.Contains("greyspinekit")) return "Chapter VIII · the Greyspine (" + dir + ")";
            if (d.Contains("ruins") || d.Contains("homebase")) return "Chapter IX · Ashvale again (" + dir + ")";
            if (d == "canopy" || d.Contains("resources/canopy") || d.Contains("resources/keep")) return "Chapter X · the canopy and the Keep (" + dir + ")";
            if (d.Contains("remesh")) return "Shared · remeshed props (" + dir + ")";
            return "Shared · " + dir;
        }

        static int ModelOrder(string dir)
        {
            string g = ModelGroup(dir);
            string[] order = { "Chapter 0", "Chapter I ", "Chapter II ", "Chapter III", "Chapter IV", "Chapter V ", "Chapter VI ", "Chapter VII ", "Chapter VIII", "Chapter IX", "Chapter X ", "Chapter XI", "Shared" };
            for (int i = 0; i < order.Length; i++) if (g.StartsWith(order[i])) return i;
            return order.Length;
        }

        // ================================================================ the UI

        IEnumerator Ui()
        {
            ReviewSheets.Status = "ui";
            var s = GameSession.Current; var hero = Hero.Current;
            Services.TryGet(out GameDatabase db);
            FillSample(s, hero, db);
            Noon();
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("HUD", "In town, nothing open", "hud_town");

            foreach (var w in Object.FindObjectsByType<GameWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool ok = true;
                try { w.Open(); } catch (System.Exception ex) { ok = false; problems.Add(w.GetType().Name + " Open: " + ex.Message); }
                if (!ok) continue;
                yield return new WaitForSecondsRealtime(0.4f);
                if (w.IsOpen) yield return Capture("Windows", Nice(w.GetType().Name), "win_" + w.GetType().Name);
                try { w.Close(); } catch { }
            }

            // the services in town (shop, smith, inn, storage...) open their own windows
            int n = 0;
            foreach (var sp in Object.FindObjectsByType<ServicePoint>(FindObjectsSortMode.None))
            {
                try { GameSession.PlaceHero(sp.transform.position + sp.transform.forward * 1.5f, 0f); sp.Interact(hero); }
                catch (System.Exception ex) { problems.Add("service " + sp.name + ": " + ex.Message); continue; }
                yield return new WaitForSecondsRealtime(0.5f);
                if (GameWindow.AnythingOpen) yield return Capture("Services", sp.name, "svc_" + (n++) + "_" + Safe(sp.name));
                CloseAll();
                yield return null;
            }

            var quests = Object.FindAnyObjectByType<QuestWindow>();
            if (quests != null) { quests.Open(); yield return new WaitForSecondsRealtime(0.4f); yield return Capture("Panels", "Quest log", "quests"); quests.Close(); }
            var map = Object.FindAnyObjectByType<MapWindow>();
            if (map != null) { map.Open(); yield return new WaitForSecondsRealtime(0.4f); yield return Capture("Panels", "Map", "map"); map.Close(); }
            var npc = NpcSpawner.Find("npc_lira");
            if (npc == null) npc = NpcSpawner.Find("npc_marta");
            if (npc != null)
            {
                GameSession.PlaceHero(npc.transform.position + npc.transform.forward * 2f, npc.transform.eulerAngles.y + 180f);
                EventBus.Publish(new TalkRequestedEvent { npc = npc });
                yield return new WaitForSecondsRealtime(4f);   // the line types itself out
                if (DialogueWindow.IsOpen) yield return Capture("Panels", "Dialogue", "dialogue");
                CloseAll();
            }
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            if (pause != null) { pause.Open(); yield return new WaitForSecondsRealtime(0.5f); yield return Capture("Menus", "Pause menu", "pause"); pause.Close(); }
            var story = Object.FindAnyObjectByType<StoryScreen>();
            if (story != null) { story.ShowEnding(); yield return new WaitForSecondsRealtime(1.5f); yield return Capture("Story screens", "Chapter I ending", "ending1"); story.Close(); }
            yield return new WaitForSecondsRealtime(0.5f);
            // the later chapters' cards (2026-10-30)
            if (story != null)
            {
                System.Action[] cards = { StoryScreen.ShowChapterSevenEnding, StoryScreen.ShowChapterEightEnding, StoryScreen.ShowChapterNineEnding, StoryScreen.ShowChapterTenEnding, StoryScreen.ShowChapterElevenEnding };
                string[] names = { "VII", "VIII", "IX", "X", "XI" };
                for (int i = 0; i < cards.Length; i++)
                {
                    cards[i]();
                    yield return new WaitForSecondsRealtime(1.5f);
                    if (StoryScreen.IsOpen) yield return Capture("Story screens", "Chapter " + names[i] + " ending", "ending" + (7 + i));
                    story.Close();
                    yield return new WaitForSecondsRealtime(0.4f);
                }
            }
            // Chapter IX's talk round the table: the topics, then a line being said
            var talk = TableTalkWindow.Show(Homecoming.TableTalk.Topics, null, Homecoming.TableTalk.Colours, null, null);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Panels", "Table talk (Chapter IX): the topics", "table_talk");
            typeof(TableTalkWindow).GetMethod("Take", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(talk, new object[] { Homecoming.TableTalk.Topics[2] });
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("Panels", "Table talk (Chapter IX): a line", "table_talk_line");
            if (talk != null) Object.Destroy(talk.gameObject);
            yield return new WaitForSecondsRealtime(0.4f);

            // last: the title screen
            s.QuitToTitle();
            for (int i = 0; i < 600 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameSession.TitleScene; i++) yield return null;
            yield return new WaitForSecondsRealtime(3f);
            yield return Capture("Menus", "Title screen", "title");
        }

        static void FillSample(GameSession s, Hero hero, GameDatabase db)
        {
            var inv = hero.GetComponent<HeroInventory>();
            if (inv != null && db != null)
            {
                int added = 0;
                foreach (var it in db.items)
                {
                    if (it == null || it.IsBag || added >= 14) continue;
                    if (it.slot == EquipSlot.None && !it.IsConsumable) continue;
                    inv.Add(new ItemInstance(it, 1)); added++;
                }
                inv.Bag.AddGold(240, false);
            }
            foreach (var q in new[] { "q_intro_trust", "q_main_first_descent", "q_side_rats", "q_side_silk" })
                if (s.Quests.StateOf(q) == Quests.QuestState.Unavailable) s.StartQuest(q);
        }

        static void CloseAll()
        {
            foreach (var w in Object.FindObjectsByType<GameWindow>(FindObjectsSortMode.None)) if (w.IsOpen) w.Close();
            var d = Object.FindAnyObjectByType<DialogueWindow>(); if (d != null && DialogueWindow.IsOpen) d.Close();
        }

        IEnumerator Capture(string group, string title, string file)
        {
            yield return new WaitForEndOfFrame();
            // a small Game view still gives a ~1600 px wide picture (UI drawn at the higher resolution, readable)
            var tex = ScreenCapture.CaptureScreenshotAsTexture(Mathf.Clamp(Mathf.CeilToInt(1600f / Mathf.Max(1, Screen.width)), 1, 4));
            string name = Safe(file) + ".jpg";   // full-screen shots: JPG keeps the committed sheets small (PNG was ~3 MB each)
            File.WriteAllBytes(Path.Combine(Root, "ui", name), tex.EncodeToJPG(90));
            var card = new Card { group = group, title = title, sub = tex.width + "×" + tex.height };
            card.images.Add("ui/" + name);
            ui.Add(card);
            Object.Destroy(tex);
        }

        static string Nice(string type) => System.Text.RegularExpressions.Regex.Replace(type.Replace("Window", ""), "(?<!^)([A-Z])", " $1");

        static string Safe(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.ToString();
        }

        // ================================================================ the pages

        static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s ?? "");

        const string Css = @"
:root{--bg:#f4f2ee;--card:#fff;--ink:#22201c;--muted:#6d675e;--line:#ddd7cd;--accent:#8a6a2a}
@media (prefers-color-scheme:dark){:root{--bg:#16171a;--card:#202227;--ink:#ece8df;--muted:#9a958c;--line:#33363d;--accent:#d2ad62}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:14px/1.4 system-ui,Segoe UI,sans-serif}
header{position:sticky;top:0;background:var(--bg);border-bottom:1px solid var(--line);padding:10px 16px;z-index:2;display:flex;gap:16px;align-items:baseline;flex-wrap:wrap}
header h1{font-size:18px;margin:0}header nav a{color:var(--accent);margin-right:12px;text-decoration:none}header p{margin:0;color:var(--muted);flex-basis:100%}
input{padding:5px 8px;border:1px solid var(--line);border-radius:6px;background:var(--card);color:var(--ink);min-width:200px}
main{padding:8px 16px 40px}h2{font-size:15px;margin:18px 0 8px;color:var(--accent)}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(var(--w,170px),1fr));gap:8px}
.card{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:6px;cursor:zoom-in}
.imgs{display:flex;gap:3px}.imgs img{width:100%;min-width:0;flex:1;border-radius:4px;display:block}
.t{font-weight:600;margin-top:4px;font-size:13px}.s{color:var(--muted);font-size:11px;word-break:break-all}
#box{display:none;position:fixed;inset:0;background:rgba(0,0,0,.85);z-index:9;align-items:center;justify-content:center;gap:10px;padding:20px;cursor:zoom-out}
#box.on{display:flex}#box img{max-height:92vh;max-width:48vw;border-radius:6px}#box.one img{max-width:96vw}
";
        const string Js = @"
const box=document.getElementById('box');
document.querySelectorAll('.card').forEach(c=>c.onclick=()=>{box.innerHTML='';const ims=c.querySelectorAll('img');box.className='on'+(ims.length==1?' one':'');ims.forEach(i=>{const n=document.createElement('img');n.src=i.src;box.appendChild(n)});});
box.onclick=()=>box.className='';document.onkeydown=e=>{if(e.key=='Escape')box.className=''};
const f=document.getElementById('f');f.oninput=()=>{const q=f.value.toLowerCase();document.querySelectorAll('.card').forEach(c=>c.style.display=c.textContent.toLowerCase().includes(q)?'':'none')};
";

        void WritePage(string file, string title, List<Card> cards, string note)
        {
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            sb.Append("<title>Ashvale · ").Append(Esc(title)).Append("</title><style>").Append(Css);
            if (file == "ui") sb.Append(".grid{--w:320px}");
            if (file == "models") sb.Append(".grid{--w:200px}");
            sb.Append("</style></head><body><header><h1>Ashvale · ").Append(Esc(title)).Append("</h1><nav><a href=\"index.html\">Index</a><a href=\"ui.html\">UI</a><a href=\"characters.html\">Characters</a><a href=\"enemies.html\">Enemies</a><a href=\"models.html\">Models</a></nav>");
            sb.Append("<input id=\"f\" placeholder=\"Filter…\"><p>").Append(Esc(note)).Append(" ").Append(cards.Count).Append(" entries · built ").Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm")).Append(". Click a card to enlarge.</p></header><main>");
            string group = null;
            foreach (var c in cards)
            {
                if (c.group != group) { if (group != null) sb.Append("</div>"); group = c.group; sb.Append("<h2>").Append(Esc(group)).Append("</h2><div class=\"grid\">"); }
                sb.Append("<div class=\"card\"><div class=\"imgs\">");
                foreach (var im in c.images) sb.Append("<img loading=\"lazy\" src=\"").Append(Esc(im)).Append("\" alt=\"").Append(Esc(c.title)).Append("\">");
                sb.Append("</div><div class=\"t\">").Append(Esc(c.title)).Append("</div><div class=\"s\">").Append(Esc(c.sub)).Append("</div></div>");
            }
            if (group != null) sb.Append("</div>");
            if (problems.Count > 0 && file != "ui") { sb.Append("<h2>Not captured</h2><ul>"); foreach (var p in problems) sb.Append("<li>").Append(Esc(p)).Append("</li>"); sb.Append("</ul>"); }
            sb.Append("</main><div id=\"box\"></div><script>").Append(Js).Append("</script></body></html>");
            File.WriteAllText(Path.Combine(Root, file + ".html"), sb.ToString(), new UTF8Encoding(false));
        }

        void WriteIndex()
        {
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Ashvale · Review sheets</title><style>").Append(Css);
            sb.Append(".big{display:grid;grid-template-columns:repeat(auto-fill,minmax(240px,1fr));gap:12px}.big a{display:block;background:var(--card);border:1px solid var(--line);border-radius:8px;padding:14px;color:var(--ink);text-decoration:none}.big b{color:var(--accent);font-size:16px}</style></head><body>");
            sb.Append("<header><h1>Ashvale · Review sheets</h1><p>Built ").Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm")).Append(" by Unity › Ashvale › Build Review Sheets.</p></header><main><div class=\"big\">");
            sb.Append("<a href=\"ui.html\"><b>User interface</b><br>").Append(ui.Count).Append(" screens and windows</a>");
            sb.Append("<a href=\"characters.html\"><b>Characters</b><br>").Append(characters.Count).Append(" people and hero outfits</a>");
            sb.Append("<a href=\"enemies.html\"><b>Enemies</b><br>").Append(enemies.Count).Append(" enemies and bosses</a>");
            sb.Append("<a href=\"models.html\"><b>Models</b><br>").Append(models.Count).Append(" model files, by chapter and kit</a></div>");
            if (problems.Count > 0) { sb.Append("<h2>Problems while capturing</h2><ul>"); foreach (var p in problems) sb.Append("<li>").Append(Esc(p)).Append("</li>"); sb.Append("</ul>"); }
            sb.Append("</main></body></html>");
            File.WriteAllText(Path.Combine(Root, "index.html"), sb.ToString(), new UTF8Encoding(false));
        }
    }
}
