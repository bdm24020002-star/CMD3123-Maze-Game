using System.IO;
using MazeGame.TopDown;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MazeGame.EditorTools
{
    /// <summary>
    /// Menu: MazeGame > Menu > Capture Level Thumbnails
    ///
    /// Opens Level1-3 one by one, takes a top-down picture of each maze, saves them to
    /// Assets/_Project/Art/UI/LevelThumbnails/LevelN.png, then reopens MainMenu and rebuilds
    /// the Level Select panel so the cards show the pictures. Run it again whenever a maze changes.
    /// Nothing in the level scenes is changed.
    /// </summary>
    public static class LevelThumbnailCapture
    {
        public const string ThumbDir = "Assets/_Project/Art/UI/LevelThumbnails";
        private static readonly string[] Levels = { "Level1", "Level2", "Level3" };
        private const int Width = 922, Height = 524;   // same shape as Esther's picture boxes (461x262 at 2x)
        private static readonly Color Background = new Color32(0xB9, 0xD2, 0x9A, 0xFF);

        [MenuItem("MazeGame/Menu/Capture Level Thumbnails")]
        public static void Capture()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(ThumbDir);

            int done = 0;
            foreach (string level in Levels)
            {
                string path = $"Assets/{level}.unity";
                if (!File.Exists(path)) { Debug.LogWarning($"[Thumbnails] {path} not found, skipped."); continue; }

                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (CaptureOpenScene($"{ThumbDir}/{level}.png")) done++;
            }

            AssetDatabase.Refresh();
            foreach (string level in Levels) MakeSprite($"{ThumbDir}/{level}.png");

            // Put the pictures into the level cards.
            const string menu = "Assets/MainMenu.unity";
            if (File.Exists(menu))
            {
                var scene = EditorSceneManager.OpenScene(menu, OpenSceneMode.Single);
                LevelSelectBuilder.Build();
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[Thumbnails] Captured {done} level picture(s) and rebuilt the Level Select panel in MainMenu.");
        }

        private static bool CaptureOpenScene(string outPath)
        {
            // Frame the whole maze, using its grid size.
            var maze = Object.FindFirstObjectByType<MazeLayout>();
            Bounds area;
            if (maze != null)
            {
                float w = maze.Width() * maze.cellSize, d = maze.Rows().Length * maze.cellSize;
                area = new Bounds(maze.transform.position, new Vector3(w, 1f, d));
            }
            else
            {
                var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                if (renderers.Length == 0) return false;
                area = renderers[0].bounds;
                foreach (var r in renderers) area.Encapsulate(r.bounds);
            }

            var camGo = new GameObject("ThumbnailCamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.aspect = (float)Width / Height;
            cam.orthographicSize = Mathf.Max(area.size.z * 0.5f, area.size.x * 0.5f / cam.aspect) * 1.06f;
            cam.transform.SetPositionAndRotation(area.center + Vector3.up * 60f, Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;

            File.WriteAllBytes(outPath, tex.EncodeToPNG());

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
            return true;
        }

        private static void MakeSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }
    }
}
