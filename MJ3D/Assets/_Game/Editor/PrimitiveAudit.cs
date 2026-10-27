using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Audit Primitive Objects": where the game still draws Unity's built-in shapes (cube, sphere, cylinder,
    /// capsule, plane, quad) instead of real models — the art rule says finished content has none. Opens every game scene
    /// and counts the visible renderers using a built-in mesh, grouped by where they sit in the hierarchy (invisible ones
    /// kept only as colliders are skipped); then lists every script that builds shapes at runtime (dungeon floors,
    /// cutscene actors, gear, effects), with how many calls. Writes Docs/Ashvale/Sheets/primitives.html.
    /// </summary>
    public static class PrimitiveAudit
    {
        static readonly string[] Builtin = { "Cube", "Sphere", "Cylinder", "Capsule", "Plane", "Quad" };

        [MenuItem("Ashvale/Audit Primitive Objects")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string back = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var scenes = new List<(string scene, int total, List<(string group, int n, string example)> groups)>();
            foreach (var g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Game/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.Contains("/Tests/")) continue;
                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var groups = new Dictionary<string, (int n, string example)>();
                int total = 0;
                foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    var m = mf.sharedMesh;
                    if (m == null || !IsBuiltin(m)) continue;
                    var r = mf.GetComponent<Renderer>();
                    if (r == null || !r.enabled) continue;
                    string key = Group(mf.transform);
                    groups.TryGetValue(key, out var e);
                    groups[key] = (e.n + 1, e.example ?? (mf.name + " (" + m.name + ")"));
                    total++;
                }
                scenes.Add((Path.GetFileNameWithoutExtension(path), total, groups.OrderByDescending(k => k.Value.n).Select(k => (k.Key, k.Value.n, k.Value.example)).ToList()));
            }
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);

            // shapes built from code at runtime
            var code = new List<(string file, int n)>();
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "_Game", "Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                int n = Regex.Matches(File.ReadAllText(f), @"CreatePrimitive\(|PrimitiveType\.").Count;
                if (n > 0) code.Add((f.Substring(f.IndexOf("Scripts") + 8).Replace('\\', '/'), n));
            }
            code.Sort((a, b) => b.n.CompareTo(a.n));
            Write(scenes, code);
        }

        static bool IsBuiltin(Mesh m) => AssetDatabase.GetAssetPath(m) == "Library/unity default resources" && System.Array.IndexOf(Builtin, m.name) >= 0;

        /// <summary>The object's place: its top two ancestors (e.g. "Town / Market"), so a building's parts count together.</summary>
        static string Group(Transform t)
        {
            var chain = new List<string>();
            for (var p = t; p != null; p = p.parent) chain.Insert(0, p.name);
            return chain.Count <= 2 ? string.Join(" / ", chain) : chain[0] + " / " + chain[1] + (chain.Count > 3 ? " / " + chain[2] : "");
        }

        static string Esc(string s) => System.Net.WebUtility.HtmlEncode(s ?? "");

        static void Write(List<(string scene, int total, List<(string group, int n, string example)> groups)> scenes, List<(string file, int n)> code)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Ashvale", "Sheets"));
            Directory.CreateDirectory(root);
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Ashvale · Primitive audit</title><style>");
            sb.Append(":root{--bg:#f4f2ee;--card:#fff;--ink:#22201c;--muted:#6d675e;--line:#ddd7cd;--accent:#8a6a2a;--bad:#a33}@media (prefers-color-scheme:dark){:root{--bg:#16171a;--card:#202227;--ink:#ece8df;--muted:#9a958c;--line:#33363d;--accent:#d2ad62;--bad:#e07a7a}}");
            sb.Append("body{margin:0;background:var(--bg);color:var(--ink);font:14px/1.45 system-ui,Segoe UI,sans-serif}main{max-width:1100px;margin:0 auto;padding:16px}h1{font-size:20px}h2{font-size:16px;color:var(--accent);margin-top:26px}");
            sb.Append("table{width:100%;border-collapse:collapse;background:var(--card);border:1px solid var(--line);border-radius:8px;overflow:hidden}td,th{padding:5px 9px;border-bottom:1px solid var(--line);text-align:left;vertical-align:top}th{color:var(--muted);font-weight:600}td.n{text-align:right;font-variant-numeric:tabular-nums;width:70px}.muted{color:var(--muted)}.bad{color:var(--bad);font-weight:600}details{margin:6px 0}summary{cursor:pointer}</style></head><body><main>");
            sb.Append("<h1>Ashvale · Primitive audit</h1><p class=\"muted\">Built ").Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm")).Append(" by Unity › Ashvale › Audit Primitive Objects. Counts visible renderers that use Unity's built-in cube/sphere/cylinder/capsule/plane/quad (invisible collider boxes are not counted). Dungeon floors, cutscene actors and gear are built at runtime: see the code list at the end.</p>");
            sb.Append("<h2>Scenes</h2><table><tr><th>Scene</th><th class=\"n\">Shapes</th><th>Biggest groups (count · example)</th></tr>");
            foreach (var s in scenes.OrderByDescending(x => x.total))
            {
                sb.Append("<tr><td>").Append(Esc(s.scene)).Append("</td><td class=\"n ").Append(s.total > 0 ? "bad" : "").Append("\">").Append(s.total).Append("</td><td>");
                if (s.total == 0) sb.Append("<span class=\"muted\">none</span>");
                else
                {
                    sb.Append("<details><summary>");
                    foreach (var g in s.groups.Take(3)) sb.Append(Esc(g.group)).Append(" · ").Append(g.n).Append("; ");
                    sb.Append("</summary><table>");
                    foreach (var g in s.groups) sb.Append("<tr><td>").Append(Esc(g.group)).Append("</td><td class=\"n\">").Append(g.n).Append("</td><td class=\"muted\">").Append(Esc(g.example)).Append("</td></tr>");
                    sb.Append("</table></details>");
                }
                sb.Append("</td></tr>");
            }
            sb.Append("</table><h2>Built from code at runtime</h2><table><tr><th>Script</th><th class=\"n\">Calls</th></tr>");
            foreach (var c in code) sb.Append("<tr><td>").Append(Esc(c.file)).Append("</td><td class=\"n\">").Append(c.n).Append("</td></tr>");
            sb.Append("</table></main></body></html>");
            File.WriteAllText(Path.Combine(root, "primitives.html"), sb.ToString(), new UTF8Encoding(false));
            var summary = new StringBuilder();
            foreach (var s in scenes.OrderByDescending(x => x.total)) summary.Append(s.scene).Append('=').Append(s.total).Append(' ');
            Debug.Log("[Audit] primitives: " + summary + "| code files " + code.Count);
        }
    }
}
