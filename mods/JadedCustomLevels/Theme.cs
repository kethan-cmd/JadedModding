using System.Collections.Generic;
using UnityEngine;

namespace JadedCustomLevels
{
    // The look of a level. Each one comes from a real level, which also decides the music, light and background.
    public class Theme
    {
        public readonly string Id, Name, Scene;
        public readonly string Ground, Platform, Wall; // names of the game's tiles

        public readonly Color32 Sky, Earth; // for small pictures of levels

        // Null for wall means: use whichever wall tile the real level has most of.
        private Theme(string id, string name, string scene, string ground, string platform, string wall, Color32 sky, Color32 earth)
        {
            Id = id;
            Name = name;
            Scene = scene;
            Ground = ground;
            Platform = platform;
            Wall = wall;
            Sky = sky;
            Earth = earth;
        }

        public static readonly List<Theme> All = new List<Theme>
        {
            new Theme("snow", "Snow", "Level1Section1Scene1", "Level1Ground 1", "SemiSolidLevel1", null,
                new Color32(20, 45, 110, 255), new Color32(112, 62, 78, 255)),
            new Theme("ice", "Ice cave", "Level1Section3Scene2", "Level1Ground 2", "SemiSolidLevel1", null,
                new Color32(22, 40, 84, 255), new Color32(120, 170, 210, 255)),
            new Theme("forest", "Forest", "Level2Section1Scene1", "Level2Leaves", "SemiSolidLevel1", "Level2LeafSmall",
                new Color32(28, 60, 58, 255), new Color32(70, 130, 70, 255)),
            new Theme("jungle", "Jungle", "Level2Section2Scene1", "Level2Ground", "SemiSolidLevel1", null,
                new Color32(24, 52, 50, 255), new Color32(104, 84, 52, 255)),
            new Theme("lab", "Lab", "Level2Section4Scene1", "LabTile", "SemiSolidLevel2", "LabWall",
                new Color32(34, 34, 48, 255), new Color32(130, 132, 148, 255)),
            new Theme("ravine", "Ravine", "Level2Section5Scene1", "RavineTile", "SemiSolidLevel2", null,
                new Color32(40, 38, 58, 255), new Color32(120, 92, 80, 255)),
            new Theme("sand", "Purple sand", "Level3Section1Scene1", "PurpleSand", "SemiSolidLevel3", null,
                new Color32(46, 28, 72, 255), new Color32(160, 104, 170, 255)),
            new Theme("abyss", "Abyss", "Level3Section2Scene1", "AbCave", "SemiSolidLevel3", "AbCaveWall",
                new Color32(14, 22, 44, 255), new Color32(74, 84, 130, 255)),
            new Theme("ruins", "Sunken ruins", "Level3Section4Scene1", "Level3Brick", "SemiSolidLevel3", null,
                new Color32(22, 42, 66, 255), new Color32(120, 140, 130, 255)),
            new Theme("palace", "Palace", "Level4Section1Scene1", "Level4Tile", "SemiSolidLevel2", "PalaceWall",
                new Color32(44, 26, 52, 255), new Color32(168, 138, 96, 255)),
        };

        public static Theme Of(string id) => All.Find(t => t.Id == id);

        // Levels that contain the tiles a theme's own level may be missing.
        public const string WaterScene = "Level3Section2Scene1";
        public static readonly Dictionary<string, string> PlatformScenes = new Dictionary<string, string>
        {
            ["SemiSolidLevel1"] = "Level1Section4Scene1",
            ["SemiSolidLevel2"] = "Level2Section5Scene1",
            ["SemiSolidLevel3"] = "Level3Section1Scene1",
        };
    }
}
