using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JadedPlatformMod
{
    [BepInPlugin("jadedmodding.platforms", "Jaded Platform Mod", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<KeyCode> PlaceKey;
        internal static ConfigEntry<KeyCode> UndoKey;
        internal static ConfigEntry<float> Width;
        internal static ConfigEntry<float> Height;
        internal static ConfigEntry<float> Snap;

        private void Awake()
        {
            Log = Logger;
            PlaceKey = Config.Bind("Keys", "Place", KeyCode.F6, "Places a platform at the mouse cursor.");
            UndoKey = Config.Bind("Keys", "Undo", KeyCode.F5, "Removes the last platform you placed.");
            Width = Config.Bind("Platform", "Width", 3f, "Width in game units. The player is about 0.5 wide.");
            Height = Config.Bind("Platform", "Height", 0.5f, "Height in game units. The player is about 0.9 tall.");
            Snap = Config.Bind("Platform", "Snap", 0.5f, "Platforms line up to this grid size. 0 turns it off.");
            new Harmony("jadedmodding.platforms").PatchAll();
        }
    }

    public static class Platforms
    {
        // PlayerControllerCW.Setup treats anything on layer 8 as solid ground.
        public const int GroundLayer = 8;
        private const int PixelsPerUnit = 32; // same as the game's camera

        private static readonly List<GameObject> placed = new List<GameObject>();

        public static GameObject Create(Vector2 position, Vector2 size)
        {
            var platform = new GameObject("ModPlatform");
            platform.layer = GroundLayer;
            platform.transform.position = position;
            platform.AddComponent<BoxCollider2D>().size = size;

            var renderer = platform.AddComponent<SpriteRenderer>();
            renderer.sprite = MakeSprite(size);
            renderer.sortingLayerName = "Tilemap";
            renderer.sortingOrder = 50;
            var unlit = Resources.Load<Material>("Materials/Sprite-Unlit-Default");
            if (unlit != null) renderer.sharedMaterial = unlit;

            placed.Add(platform);
            return platform;
        }

        public static bool RemoveLast()
        {
            // Changing level destroys platforms, so skip the ones that are already gone.
            placed.RemoveAll(p => p == null);
            if (placed.Count == 0) return false;
            Object.Destroy(placed[placed.Count - 1]);
            placed.RemoveAt(placed.Count - 1);
            return true;
        }

        private static Sprite MakeSprite(Vector2 size)
        {
            int w = Mathf.Max(4, Mathf.RoundToInt(size.x * PixelsPerUnit));
            int h = Mathf.Max(4, Mathf.RoundToInt(size.y * PixelsPerUnit));
            var edge = new Color(0.10f, 0.12f, 0.20f);
            var top = new Color(0.45f, 0.95f, 0.80f);
            var fill = new Color(0.22f, 0.32f, 0.48f);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    texture.SetPixel(x, y, x == 0 || y == 0 || x == w - 1 || y == h - 1 ? edge : y >= h - 4 ? top : fill);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }
    }

    [HarmonyPatch(typeof(PlayerControllerCW), "Update")]
    internal static class PlatformKeys
    {
        private static void Postfix(PlayerControllerCW __instance)
        {
            if (Input.GetKeyDown(Plugin.PlaceKey.Value)) Place(__instance);
            if (Input.GetKeyDown(Plugin.UndoKey.Value) && Platforms.RemoveLast()) Plugin.Log.LogInfo("Removed a platform.");
        }

        private static void Place(PlayerControllerCW player)
        {
            if (Camera.main == null) return;
            Vector2 position = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            float snap = Plugin.Snap.Value;
            var size = new Vector2(Mathf.Max(0.25f, Plugin.Width.Value), Mathf.Max(0.25f, Plugin.Height.Value));
            if (snap > 0f)
            {
                // Line up the platform's bottom-left corner, so its edges match the game's 0.5-unit tiles.
                Vector2 corner = position - size / 2f;
                corner = new Vector2(Mathf.Round(corner.x / snap) * snap, Mathf.Round(corner.y / snap) * snap);
                position = corner + size / 2f;
            }

            // Don't trap the player inside a solid block.
            Bounds body = player.GetComponent<BoxCollider2D>().bounds;
            if (Mathf.Abs(body.center.x - position.x) < body.extents.x + size.x / 2f &&
                Mathf.Abs(body.center.y - position.y) < body.extents.y + size.y / 2f)
            {
                Plugin.Log.LogInfo("Not placed: the player is in the way.");
                return;
            }
            Platforms.Create(position, size);
            Plugin.Log.LogInfo("Placed a platform at " + position);
        }
    }
}

