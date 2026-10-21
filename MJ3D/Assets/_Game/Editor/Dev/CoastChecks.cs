using System.Collections.Generic;
using System.Text;
using Ashvale.Coast;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>Dev checks for the Saltreach scene (called from the MCP console): can everything be walked to?</summary>
    public static class CoastChecks
    {
        public static string Reach(int maxList = 40)
        {
            var sb = new StringBuilder();
            NavMesh.SamplePosition(new Vector3(SaltreachMap.DuneCrest.x, 12f, SaltreachMap.DuneCrest.z), out var a, 4f, -1);
            int upOk = 0, upBad = 0, cOk = 0, cBad = 0, sOk = 0, sBad = 0;
            var bad = new List<string>();
            bool ReachPoint(Vector3 wp)
            {
                if (!NavMesh.SamplePosition(wp, out var hh, 1.0f, -1) || Mathf.Abs(hh.position.y - wp.y) > 0.6f) return false;
                var p = new NavMeshPath();
                return NavMesh.CalculatePath(a.position, hh.position, -1, p) && p.status == NavMeshPathStatus.PathComplete;
            }
            foreach (var h in Object.FindObjectsByType<HouseLevels>(FindObjectsSortMode.None))
            {
                var t = h.transform;
                if (h.upperFloorY > 0f)
                {
                    bool ok = false;
                    for (float x = -4f; x <= 4f && !ok; x += 1f) for (float z = -4f; z <= 5f && !ok; z += 1f) ok = ReachPoint(t.TransformPoint(new Vector3(x, h.upperFloorY, z)));
                    if (ok) upOk++; else { upBad++; bad.Add("UP " + t.name); }
                }
                if (h.cellarFloorY < 0f)
                {
                    bool ok = false;
                    foreach (var r in h.cellar) if (!ok && r != null && r.name == "Cellar Floor") { var c = r.bounds.center; c.y = r.bounds.max.y; ok = ReachPoint(c); }
                    if (ok) cOk++; else { cBad++; bad.Add("CELLAR " + t.name); }
                }
            }
            foreach (var s in Object.FindObjectsByType<SaltStash>(FindObjectsSortMode.None))
            {
                var sp = s.transform.position;
                bool ok = NavMesh.SamplePosition(sp, out var hh, 2.2f, -1) && Mathf.Abs(hh.position.y - sp.y) < 1.5f;
                if (ok) { var p = new NavMeshPath(); ok = NavMesh.CalculatePath(a.position, hh.position, -1, p) && p.status == NavMeshPathStatus.PathComplete && Vector3.Distance(hh.position, sp) < 2.4f; }
                if (ok) sOk++; else { sBad++; if (bad.Count < maxList) bad.Add("STASH " + s.id + " @" + sp.ToString("F1")); }
            }
            sb.AppendLine("sea walkable=" + NavMesh.SamplePosition(new Vector3(0f, -4.5f, 70f), out _, 2f, -1) + " pier=" + NavMesh.SamplePosition(new Vector3(-48f, 0.35f, 72f), out _, 0.5f, -1));
            sb.AppendLine("upper ok=" + upOk + " bad=" + upBad + " | cellar ok=" + cOk + " bad=" + cBad + " | stash ok=" + sOk + " bad=" + sBad);
            foreach (var l in bad) sb.AppendLine(l);
            return sb.ToString();
        }

        /// <summary>ASCII map of one floor of a house: '.' walkable, '#' blocked, 'R' reachable from the crest, 'S' a stash.</summary>
        public static string Grid(string house, float y)
        {
            var t = GameObject.Find(house).transform;
            var bi = t.GetComponent<BuildingInterior>();
            NavMesh.SamplePosition(new Vector3(SaltreachMap.DuneCrest.x, 12f, SaltreachMap.DuneCrest.z), out var a, 4f, -1);
            var stashes = new List<Vector3>();
            foreach (var s in t.GetComponentsInChildren<SaltStash>()) stashes.Add(t.InverseTransformPoint(s.transform.position));
            var sb = new StringBuilder();
            sb.AppendLine(house + " size " + bi.interiorSize + " (front = bottom rows)");
            for (float lz = bi.interiorSize.z / 2f + 1f; lz >= -bi.interiorSize.z / 2f - 2f; lz -= 0.5f)
            {
                sb.Append(lz.ToString("00.0").PadLeft(5)).Append(' ');
                for (float lx = -bi.interiorSize.x / 2f - 1f; lx <= bi.interiorSize.x / 2f + 1f; lx += 0.5f)
                {
                    bool st = false; foreach (var sp in stashes) if (Mathf.Abs(sp.x - lx) < 0.25f && Mathf.Abs(sp.z - lz) < 0.25f && Mathf.Abs(sp.y - y) < 1.5f) st = true;
                    var wp = t.TransformPoint(new Vector3(lx, y + 0.05f, lz));
                    char ch = '#';
                    if (NavMesh.SamplePosition(wp, out var hh, 0.35f, -1) && Mathf.Abs(hh.position.y - wp.y) < 0.3f)
                    {
                        var p = new NavMeshPath();
                        ch = NavMesh.CalculatePath(a.position, hh.position, -1, p) && p.status == NavMeshPathStatus.PathComplete ? 'R' : '.';
                    }
                    sb.Append(st ? 'S' : ch);
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public static string Build()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            CoastBuilder.BuildScene();
            return "built in " + sw.ElapsedMilliseconds + " ms\n" + Reach();
        }

        /// <summary>Render a few views of the scene to Temp/Screenshots/&lt;prefix&gt;_N.png (edit mode).</summary>
        public static string Shots(string prefix, Vector3[] from, Vector3[] at, float fov = 50f)
        {
            var dir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Temp", "Screenshots");
            System.IO.Directory.CreateDirectory(dir);
            var go = new GameObject("ShotCam"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = fov; cam.farClipPlane = 1500f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.75f, 0.86f);
            var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt;
            for (int i = 0; i < from.Length; i++)
            {
                go.transform.position = from[i]; go.transform.LookAt(at[i]); cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(960, 540, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, prefix + "_" + i + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
            return dir;
        }
    }
}
