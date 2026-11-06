using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Chapter VI's title backdrop: the Pit's shaft built from the kit, the floors of a fixed Pit (their dressing, their
    /// numbers, their prisoners standing about, lamps on some), the platform resting at the Bottom on its chains, and
    /// black haze swallowing the depths. The camera goes down the hole to the Bottom and back up (<see cref="TitlePitDescent"/>,
    /// which builds the floors as it passes). Built here rather than by loading the Pit scene: that scene starts a game
    /// of its own.
    /// </summary>
    public static class TitlePitBackdrop
    {
        public const int Seed = 6;

        /// <returns>The top of the shaft (the camera's own path is <see cref="TitlePitDescent"/>'s).</returns>
        public static Vector3 Build(Camera cam)
        {
            var root = new GameObject("Title Pit").transform;
            var world = new Pit.PitWorld(Pit.PitWorld.NewPit(Seed));
            Material M(string n, Color c, Color? glow = null)
            {
                var m = new Material(Core.ShaderLibrary.Lit) { name = n };
                m.SetColor("_BaseColor", c);
                if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); }
                return m;
            }
            var look = new Pit.PitRoom.Look
            {
                stone = M("Title Pit Stone", new Color(0.33f, 0.32f, 0.31f)), rim = M("Title Pit Rim", new Color(0.13f, 0.12f, 0.12f)),
                scratch = M("Title Pit Scratch", new Color(0.66f, 0.63f, 0.58f)), lamp = M("Title Pit Lamp", new Color(1f, 0.75f, 0.45f), new Color(1.6f, 1.1f, 0.6f)),
                figure = M("Title Pit Figure", Color.white), groundLayer = 0, wallLayer = 0, interactLayer = 0, manager = null,
            };
            // the platform at the Bottom, where the camera finds it before the climb, with the day's food on it
            var platform = Pit.PitPlatform.Build(root, null, look.stone, M("Title Pit Chain", new Color(0.22f, 0.2f, 0.19f)), look.figure, 0);
            platform.transform.localPosition = new Vector3(0f, Pit.PitManager.FloorY(world.Bottom) + Pit.PitPlatform.Thick / 2f, 0f);
            world.LoadPlatform();
            platform.ShowDishes(world.Data.platform);
            // the depths fade to black
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.fogStartDistance = 12f; RenderSettings.fogEndDistance = 46f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;   // the sky's ambient would light the Bottom
            RenderSettings.ambientLight = new Color(0.08f, 0.08f, 0.1f);
            TitlePitDescent.Run(cam, root, world, look);
            return new Vector3(0f, Pit.PitManager.FloorY(1), 0f);
        }
    }
}
