using System.Linq;
using MazeGame.Audio;
using MazeGame.Data;
using MazeGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MazeGame.EditorTools
{
    /// <summary>
    /// Menu: MazeGame > Menu > Build Thanks For Playing Scene
    ///
    /// Creates Assets/ThanksForPlaying.unity in the main menu's style (Esther's background,
    /// buttons and fonts, Shi Chee's menu music and click sound), adds it to the build list,
    /// and sets Level3Data "Next Scene Name" so winning Level 3 -> Next opens it.
    /// Safe to run again: it rebuilds the scene from scratch.
    /// </summary>
    public static class ThanksSceneBuilder
    {
        private const string ScenePath = "Assets/ThanksForPlaying.unity";
        private const string SceneName = "ThanksForPlaying";
        private const string Level3DataPath = "Assets/_Project/ScriptableObjects/Levels/Level3Data.asset";

        private const string BackgroundArt = "Assets/Esther/1000093658.png";
        private const string YellowButton = "Assets/Esther/Home Page/play high.png";
        private const string WhiteButton = "Assets/Esther/Home Page/white high.png";
        private const string JuaFont = "Assets/Esther/Font/Jua/Jua-Regular SDF.asset";
        private const string BalooFont = "Assets/Esther/Font/Baloo_Bhaina_2/static/BalooBhaina2-Bold SDF.asset";
        private const string MenuMusic = "Assets/Music 1/GameMenu.mp3";
        private const string ClickSound = "Assets/Music 1/click.mp3";

        private static readonly Color Brown = new Color32(0x5A, 0x44, 0x36, 0xFF);
        private static readonly Color Sky = new Color32(0xB9, 0xD9, 0xE6, 0xFF);

        [MenuItem("MazeGame/Menu/Build Thanks For Playing Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (needed for the audio listener and a background colour).
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Sky;
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            // UI input (the project uses the new Input System).
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            // Canvas, same scaling as the main menu.
            var canvasGo = new GameObject("Canvas");
            canvasGo.layer = 5;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Esther's menu art (Puddle and the mushroom house: he made it home).
            var bg = NewUI("Background", canvasGo.transform);
            var bgRt = (RectTransform)bg.transform;
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = LoadSprite(BackgroundArt);
            bgImg.color = bgImg.sprite != null ? Color.white : Sky;
            bgImg.raycastTarget = false;

            var jua = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JuaFont);
            var baloo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BalooFont) ?? jua;

            // Left column, laid out like the main menu (title, text, then buttons).
            Text("Title", canvasGo.transform, 330f, 230f, 760f, 140f, "Thanks for\nPlaying!", 96f, jua, TextAlignmentOptions.Left);
            Text("Ending", canvasGo.transform, 330f, 395f, 760f, 60f, "Puddle made it home!", 46f, jua, TextAlignmentOptions.Left);
            Text("Credit", canvasGo.transform, 330f, 480f, 760f, 90f,
                "Made by Five Keys Studio\nKevin · Nicole · Esther · Grace · Shi Chee", 28f, baloo, TextAlignmentOptions.Left);

            // Buttons use MainMenuController (Play = Level 1, Load "MainMenu").
            var controllerGo = new GameObject("ThanksMenu");
            var controller = controllerGo.AddComponent<MainMenuController>();

            var playAgain = MakeButton("PlayAgainButton", canvasGo.transform, 309f, 620f, LoadSprite(YellowButton), "Play Again", jua);
            UnityEventTools.AddVoidPersistentListener(playAgain.onClick, new UnityAction(controller.OnPlayButton));

            var menu = MakeButton("MainMenuButton", canvasGo.transform, 309f, 730f, LoadSprite(WhiteButton), "Main Menu", jua);
            UnityEventTools.AddStringPersistentListener(menu.onClick, new UnityAction<string>(controller.OnLoadLevelButton), "MainMenu");

            // Music and click sound (Shi Chee's files).
            var music = AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMusic);
            if (music != null)
            {
                var src = new GameObject("Music").AddComponent<AudioSource>();
                src.clip = music;
                src.loop = true;
                src.playOnAwake = true;
                src.spatialBlend = 0f;
                src.volume = 0.5f;
            }
            var click = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSound);
            if (click != null)
            {
                var ui = controllerGo.AddComponent<UIClickSound>();
                var so = new SerializedObject(ui);
                so.FindProperty("clickClip").objectReferenceValue = click;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Add to the build list (after the levels).
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            // Winning Level 3 -> Next opens this scene.
            var level3 = AssetDatabase.LoadAssetAtPath<LevelData>(Level3DataPath);
            if (level3 != null)
            {
                level3.nextSceneName = SceneName;
                EditorUtility.SetDirty(level3);
                AssetDatabase.SaveAssets();
            }
            else
            {
                Debug.LogWarning($"[Thanks] {Level3DataPath} not found. Set Level 3's Next Scene Name to \"{SceneName}\" by hand.");
            }

            Debug.Log("[Thanks] ThanksForPlaying scene built, added to the build list, and linked after Level 3.");
        }

        // ---- helpers -------------------------------------------------------

        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Place by 1920x1080 pixels: (cx, cy) = centre, measured from the top-left.</summary>
        private static void Place(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static TMP_Text Text(string name, Transform parent, float cx, float cy, float w, float h,
            string text, float size, TMP_FontAsset font, TextAlignmentOptions align)
        {
            var go = NewUI(name, parent);
            Place((RectTransform)go.transform, cx, cy, w, h);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = Brown;
            t.alignment = align;
            t.lineSpacing = -10f;
            t.raycastTarget = false;
            return t;
        }

        private static Button MakeButton(string name, Transform parent, float cx, float cy, Sprite sprite, string label, TMP_FontAsset font)
        {
            var go = NewUI(name, parent);
            Place((RectTransform)go.transform, cx, cy, 418f, 84f);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            var button = go.AddComponent<Button>();
            button.targetGraphic = img;

            var text = Text("Text (TMP)", go.transform, 0f, 0f, 418f, 84f, label, 46f, font, TextAlignmentOptions.Center);
            var rt = (RectTransform)text.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = new Vector2(0f, -4f);
            return button;
        }

        private static Sprite LoadSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning($"[Thanks] Missing image: {path}"); return null; }
            // Only convert plain textures. NEVER change an image that is already a Sprite
            // (e.g. Single -> Multiple): other scenes point at its sprites and would lose them.
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            return sprites.Length > 0 ? sprites[0] : null;
        }
    }
}
