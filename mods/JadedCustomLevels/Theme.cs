using System.Collections.Generic;

namespace JadedCustomLevels
{
    // The look of a level. Each one comes from a real level, which also decides the music, light and background.
    public class Theme
    {
        public readonly string Id, Name, Scene;
        public readonly string Ground, Platform, Wall; // names of the game's tiles

        // Null for wall means: use whichever wall tile the real level has most of.
        private Theme(string id, string name, string scene, string ground, string platform, string wall)
        {
            Id = id;
            Name = name;
            Scene = scene;
            Ground = ground;
            Platform = platform;
            Wall = wall;
        }

        public static readonly List<Theme> All = new List<Theme>
        {
            new Theme("snow", "Snow", "Level1Section1Scene1", "Level1Ground 1", "SemiSolidLevel1", null),
            new Theme("ice", "Ice cave", "Level1Section3Scene2", "Level1Ground 2", "SemiSolidLevel1", null),
            new Theme("forest", "Forest", "Level2Section1Scene1", "Level2Leaves", "SemiSolidLevel1", "Level2LeafSmall"),
            new Theme("jungle", "Jungle", "Level2Section2Scene1", "Level2Ground", "SemiSolidLevel1", null),
            new Theme("lab", "Lab", "Level2Section4Scene1", "LabTile", "SemiSolidLevel2", "LabWall"),
            new Theme("ravine", "Ravine", "Level2Section5Scene1", "RavineTile", "SemiSolidLevel2", null),
            new Theme("sand", "Purple sand", "Level3Section1Scene1", "PurpleSand", "SemiSolidLevel3", null),
            new Theme("abyss", "Abyss", "Level3Section2Scene1", "AbCave", "SemiSolidLevel3", "AbCaveWall"),
            new Theme("ruins", "Sunken ruins", "Level3Section4Scene1", "Level3Brick", "SemiSolidLevel3", null),
            new Theme("palace", "Palace", "Level4Section1Scene1", "Level4Tile", "SemiSolidLevel2", "PalaceWall"),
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
