using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace JadedCustomLevels
{
    // Enemies, objects and tiles only exist inside the real levels. This loads those levels next to the
    // current one, copies what is needed before anything in them starts running, and unloads them.
    public static class Library
    {
        public static bool Borrowing { get; private set; }
        public static GameObject Water { get; private set; }

        private static readonly Dictionary<char, GameObject> pieces = new Dictionary<char, GameObject>();
        private static readonly Dictionary<char, Sprite> pictures = new Dictionary<char, Sprite>();
        private static readonly Dictionary<string, TileBase> tiles = new Dictionary<string, TileBase>();
        private static readonly HashSet<string> visited = new HashSet<string>();

        public static GameObject Get(Piece piece) => pieces.TryGetValue(piece.Symbol, out GameObject found) ? found : null;

        public static TileBase Tile(string name) => name != null && tiles.TryGetValue(name, out TileBase tile) ? tile : null;

        public static IEnumerable<string> ScenesFor(LevelFile level)
        {
            foreach (Piece piece in level.PiecesUsed())
            {
                if (piece.Scene != null) yield return piece.Scene;
                if (piece.Symbol == '=') yield return Theme.PlatformScenes[level.Theme.Platform];
                if (piece.Symbol == 'w') yield return Theme.WaterScene;
            }
        }

        public static IEnumerable<string> AllScenes()
        {
            return Piece.All.Where(p => p.Scene != null).Select(p => p.Scene)
                .Concat(Theme.PlatformScenes.Values)
                .Append(Theme.WaterScene);
        }

        public static IEnumerator Load(IEnumerable<string> scenes)
        {
            foreach (string name in scenes.Distinct().Where(s => !visited.Contains(s)).ToArray())
                yield return Visit(name);
        }

        private static IEnumerator Visit(string name)
        {
            Scene visiting = default;
            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.name != name || mode != LoadSceneMode.Additive) return;
                visiting = scene;
                foreach (GameObject root in scene.GetRootGameObjects()) root.SetActive(false);
                try
                {
                    TakeFrom(scene);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("Couldn't copy from " + name + ": " + e);
                }
            }

            Borrowing = true;
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.LoadScene(name, LoadSceneMode.Additive);
            yield return null;
            yield return null;
            SceneManager.sceneLoaded -= OnLoaded;
            Borrowing = false;

            if (!visiting.IsValid())
            {
                Plugin.Log.LogError("Couldn't load " + name + ".");
                yield break;
            }
            visited.Add(name);
            yield return SceneManager.UnloadSceneAsync(visiting);
        }

        private static void TakeFrom(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Tilemap[] maps = roots.SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).ToArray();
            foreach (Tilemap map in maps) TakeTiles(map);

            foreach (Piece piece in Piece.All.Where(p => p.Scene == scene.name))
            {
                Component original = FindOriginal(piece, roots);
                if (original == null)
                {
                    Plugin.Log.LogWarning(scene.name + " has no " + piece.Name + ".");
                    continue;
                }
                // A warp bubble is one half of a pair, and the pair is the parent.
                Transform whole = piece.Component == "BubbleCW" ? original.transform.parent : original.transform;
                pieces[piece.Symbol] = Keep(whole.gameObject, piece.Name);
            }

            if (scene.name == Theme.WaterScene)
            {
                Water = Keep(maps.First(m => m.name == "WaterBlock").gameObject, "WaterBlock");
                Water.GetComponent<Tilemap>().ClearAllTiles();
            }
        }

        private static Component FindOriginal(Piece piece, GameObject[] roots)
        {
            Type script = AccessTools.TypeByName(piece.Component);
            // Prefer ordinary ones: not the level's first checkpoint, and not stretched to fit a spot.
            return roots.SelectMany(r => r.GetComponentsInChildren(script, true))
                .Where(c => piece.ObjectName == null || c.name.StartsWith(piece.ObjectName))
                .OrderBy(c => c.CompareTag("CheckpointFirst"))
                .ThenBy(c => c.transform.localScale != Vector3.one)
                .FirstOrDefault();
        }

        private static GameObject Keep(GameObject original, string name)
        {
            GameObject copy = Object.Instantiate(original);
            copy.SetActive(false);
            copy.name = name;
            Object.DontDestroyOnLoad(copy);
            return copy;
        }

        public static void TakeTiles(Tilemap map)
        {
            var used = new TileBase[map.GetUsedTilesCount()];
            map.GetUsedTilesNonAlloc(used);
            foreach (TileBase tile in used)
                if (tile != null) tiles[tile.name] = tile;
        }

        public static Sprite Picture(Piece piece)
        {
            if (pictures.TryGetValue(piece.Symbol, out Sprite known)) return known;
            GameObject source = piece.Prefab != null ? Resources.Load<GameObject>("Prefabs/" + piece.Prefab) : Get(piece);
            if (source == null) return null;

            // The sprite saved on a prefab is often a leftover from another enemy, so look at the animation first.
            Sprite picture = FirstFrame(piece, source);
            if (picture == null)
                picture = source.GetComponentsInChildren<SpriteRenderer>(true).Select(r => r.sprite).FirstOrDefault(s => s != null);
            if (picture != null && piece.Aim != Vector2Int.zero) picture = Turn(picture, piece.Aim);
            pictures[piece.Symbol] = picture;
            return picture;
        }

        // A copy of a picture that faces right, facing another way.
        private static Sprite Turn(Sprite sprite, Vector2Int aim)
        {
            Rect part = sprite.textureRect;
            int width = (int)part.width, height = (int)part.height;

            // The game's textures can't be read directly, so draw this one somewhere that can be.
            RenderTexture screen = RenderTexture.active;
            RenderTexture drawn = RenderTexture.GetTemporary(sprite.texture.width, sprite.texture.height);
            Graphics.Blit(sprite.texture, drawn);
            RenderTexture.active = drawn;
            var facingRight = new Texture2D(width, height);
            float top = SystemInfo.graphicsUVStartsAtTop ? sprite.texture.height - part.yMax : part.y;
            facingRight.ReadPixels(new Rect(part.x, top, width, height), 0, 0);
            RenderTexture.active = screen;
            RenderTexture.ReleaseTemporary(drawn);

            bool upright = aim.y != 0;
            var turned = new Texture2D(upright ? height : width, upright ? width : height) { filterMode = FilterMode.Point };
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Color color = facingRight.GetPixel(x, y);
                    if (aim.y > 0) turned.SetPixel(height - 1 - y, x, color);
                    else if (aim.y < 0) turned.SetPixel(y, width - 1 - x, color);
                    else turned.SetPixel(aim.x > 0 ? x : width - 1 - x, y, color);
                }
            }
            turned.Apply();
            Object.Destroy(facingRight);

            // Keep the middle of the object where it was.
            Vector2 middle = sprite.pivot - sprite.textureRectOffset;
            if (aim.y > 0) middle = new Vector2(height - middle.y, middle.x);
            else if (aim.y < 0) middle = new Vector2(middle.y, width - middle.x);
            else if (aim.x < 0) middle.x = width - middle.x;
            var size = new Vector2(turned.width, turned.height);
            return Sprite.Create(turned, new Rect(Vector2.zero, size), middle / size, sprite.pixelsPerUnit);
        }

        private static Sprite FirstFrame(Piece piece, GameObject source)
        {
            RuntimeAnimatorController controller;
            if (piece.Animator != null) controller = Resources.Load<RuntimeAnimatorController>("Animator/" + piece.Animator);
            else controller = source.GetComponentInChildren<Animator>(true)?.runtimeAnimatorController;
            if (controller == null) return null;

            var dummy = new GameObject("Picture");
            var renderer = dummy.AddComponent<SpriteRenderer>();
            var animator = dummy.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Update(0f);
            if (piece.Symbol == 'u')
            {
                // The glider is invisible until it has unfolded.
                animator.SetBool("On", true);
                for (int i = 0; i < 60; i++) animator.Update(0.02f);
            }
            Sprite sprite = renderer.sprite;
            dummy.SetActive(false);
            Object.Destroy(dummy);
            return sprite;
        }
    }
}
