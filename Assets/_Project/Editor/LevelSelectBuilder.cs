using MazeGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MazeGame.EditorTools
{
    /// <summary>
    /// Menu: MazeGame > Menu > Build Level Select Panel  (open the MainMenu scene first).
    ///
    /// Builds "LevelPanel" inside the menu Canvas from Esther's art (Assets/Esther/Levels.png,
    /// a 1920x1080 mock-up), adds invisible click areas over her PLAY and back buttons,
    /// shows her "locked" pieces over Level 2 until Level 1 is won, replaces the mock-up's
    /// placeholder numbers with real keys / best time, and makes the menu's "level" button
    /// open the panel. Safe to run again: it replaces the old LevelPanel. Ctrl+Z undoes it.
    /// </summary>
    public static class LevelSelectBuilder
    {
        private const string Background = "Assets/Esther/Levels.png";
        private const string Dir = "Assets/Esther/level/";
        private static readonly Color Brown = new Color32(0x5A, 0x44, 0x36, 0xFF);
        private static readonly Color Letterbox = new Color32(0xD1, 0xE3, 0xB5, 0xFF);
        private static readonly Color CardColor = new Color32(252, 243, 226, 0xFF); // sampled from Levels.png
        private const string JuaFont = "Assets/Esther/Font/Jua/Jua-Regular SDF.asset";
        private const string BalooFont = "Assets/Esther/Font/Baloo_Bhaina_2/static/BalooBhaina2-Bold SDF.asset";
        private const float CardOffset = 627f; // horizontal distance between cards in the mock-up

        [MenuItem("MazeGame/Menu/Build Level Select Panel")]
        public static void Build()
        {
            var controller = Object.FindFirstObjectByType<MainMenuController>();
            if (controller == null)
            {
                EditorUtility.DisplayDialog("Build Level Select Panel",
                    "Open the MainMenu scene first (no MainMenuController found in this scene).", "OK");
                return;
            }

            Canvas canvas = FindMenuCanvas();
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Build Level Select Panel", "No Canvas found in this scene.", "OK");
                return;
            }

            Sprite bg = LoadSprite(Background);
            Sprite pill = LoadSprite(Dir + "Rectangle 21.png");
            Sprite infoBox = LoadSprite(Dir + "Rectangle 22.png");
            Sprite thumb = LoadSprite(Dir + "Rectangle 23.png");
            Sprite circle = LoadSprite(Dir + "Rectangle 24.png");
            Sprite lockIcon = LoadSprite(Dir + "Group 6.png");
            if (bg == null)
            {
                EditorUtility.DisplayDialog("Build Level Select Panel", $"Couldn't find {Background}.", "OK");
                return;
            }

            // Esther's fonts: Jua for big words (PLAY, LOCKED), Baloo Bhaina 2 Bold for small labels.
            TMP_FontAsset sceneFont = null;
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font != null) { sceneFont = t.font; break; }
            TMP_FontAsset bigFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JuaFont) ?? sceneFont;
            TMP_FontAsset smallFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BalooFont) ?? sceneFont;

            // Replace an earlier panel.
            var old = canvas.transform.Find("LevelPanel");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            // Panel: full screen, solid colour behind the art (fills the sides on wider phones).
            var panel = NewUI("LevelPanel", canvas.transform);
            Stretch((RectTransform)panel.transform);
            panel.AddComponent<Image>().color = Letterbox;

            // Frame: exactly 1920x1080 in the centre, holding Esther's mock-up.
            var frame = NewUI("Frame", panel.transform);
            var fr = (RectTransform)frame.transform;
            fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f);
            fr.pivot = new Vector2(0.5f, 0.5f);
            fr.sizeDelta = new Vector2(1920f, 1080f);
            fr.anchoredPosition = Vector2.zero;
            frame.AddComponent<Image>().sprite = bg;

            // Back arrow (top-left circle in the mock-up).
            var back = HitArea("BackButton", frame.transform, 167f, 110f, 150f, 150f);
            UnityEventTools.AddBoolPersistentListener(back.onClick, new UnityAction<bool>(panel.SetActive), false);

            BuildCard(frame.transform, controller, "Level1", "Level 1", 0f, true, null, bigFont, smallFont, pill, infoBox, thumb, circle, lockIcon);
            BuildCard(frame.transform, controller, "Level2", "Level 2", CardOffset, false,
                "UNLOCK AFTER COMPLETE LEVEL 1", bigFont, smallFont, pill, infoBox, thumb, circle, lockIcon);
            // Level 3 is drawn locked in the mock-up and has no scene yet, so it needs no button.
            // Re-write its painted hint in the same font and position as Level 2's, so both cards match.
            const float card3 = 1235f; // Level 3 card's horizontal offset from Level 1 in the mock-up
            var level3 = NewUI("Level3Card", frame.transform);
            Stretch((RectTransform)level3.transform);
            Sprite(level3.transform, "LockedInfo", infoBox, 338f + card3, 759f, 470f, 83f, Letterbox);
            Text("UnlockHint", level3.transform, 326f + card3, 757f, 430f, 40f, "UNLOCK AFTER COMPLETE LEVEL 2", 18f,
                TextAlignmentOptions.MidlineLeft, smallFont);

            // Make the menu's "level" button open the panel.
            var levelButton = FindButton("level");
            if (levelButton != null)
            {
                Undo.RecordObject(levelButton, "Build Level Select Panel");
                while (levelButton.onClick.GetPersistentEventCount() > 0)
                    UnityEventTools.RemovePersistentListener(levelButton.onClick, 0);
                UnityEventTools.AddBoolPersistentListener(levelButton.onClick, new UnityAction<bool>(panel.SetActive), true);
                EditorUtility.SetDirty(levelButton);
            }
            else
            {
                Debug.LogWarning("[LevelSelect] No button named \"level\" found. Wire your Levels button to LevelPanel > SetActive (ticked) by hand.");
            }

            panel.transform.SetAsLastSibling(); // drawn on top of the menu
            panel.SetActive(false);             // hidden until "level" is clicked
            Undo.RegisterCreatedObjectUndo(panel, "Build Level Select Panel");
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = panel;
            Debug.Log("[LevelSelect] LevelPanel built. Press Ctrl+S to save the scene.");
        }

        // ------------------------------------------------------------------

        private static void BuildCard(Transform frame, MainMenuController controller, string scene, string levelName,
            float dx, bool alwaysUnlocked, string unlockHint, TMP_FontAsset bigFont, TMP_FontAsset smallFont,
            Sprite pill, Sprite infoBox, Sprite thumb, Sprite circle, Sprite lockIcon)
        {
            var card = NewUI(levelName.Replace(" ", "") + "Card", frame);
            Stretch((RectTransform)card.transform);

            // Cover the mock-up's placeholder numbers with white, then write the real values.
            Box("KeysCover", card.transform, 157f + dx, 777f, 85f, 30f, Color.white);
            Box("BestTimeCover", card.transform, 524f + dx, 777f, 90f, 30f, Color.white);
            var keys = Text("KeysText", card.transform, 171f + dx, 777f, 98f, 30f, "0/3", 18f, TextAlignmentOptions.MidlineLeft, smallFont);
            var best = Text("BestTimeText", card.transform, 512f + dx, 777f, 105f, 30f, "--:--", 18f, TextAlignmentOptions.MidlineRight, smallFont);

            // Invisible click area over Esther's PLAY button.
            var play = HitArea("PlayButton", card.transform, 338f + dx, 911f, 470f, 92f);
            UnityEventTools.AddStringPersistentListener(play.onClick,
                new UnityAction<string>(controller.OnLoadLevelButton), scene);

            GameObject locked = null;
            if (!alwaysUnlocked)
            {
                locked = NewUI("Locked", card.transform);
                Stretch((RectTransform)locked.transform);
                Sprite(locked.transform, "LockedPicture", thumb, 334.5f + dx, 427f, 461f, 262f, Letterbox);
                Sprite(locked.transform, "LockCircle", circle, 334.5f + dx, 427f, 140f, 140f, Color.white);
                Sprite(locked.transform, "LockIcon", lockIcon, 334.5f + dx, 427f, 55f, 62f, Brown);
                Sprite(locked.transform, "LockedInfo", infoBox, 338f + dx, 759f, 470f, 83f, Letterbox);
                // Same position and font as Level 3's painted hint (8 px from the box's left edge).
                Text("UnlockHint", locked.transform, 326f + dx, 757f, 430f, 40f, unlockHint ?? "LOCKED", 18f, TextAlignmentOptions.MidlineLeft, smallFont);
                // Hide Esther's yellow PLAY pill with card colour, then draw the grey pill at Level 3's exact size.
                Box("PlayCover", locked.transform, 338f + dx, 911f, 490f, 104f, CardColor);
                Sprite(locked.transform, "LockedPill", pill, 338f + dx, 913.5f, 470f, 84f, Letterbox);
                Text("LockedText", locked.transform, 338f + dx, 913.5f, 470f, 84f, "LOCKED", 46f, TextAlignmentOptions.Center, bigFont);
            }

            var lc = card.AddComponent<LevelCard>();
            var so = new SerializedObject(lc);
            so.FindProperty("sceneName").stringValue = scene;
            so.FindProperty("levelName").stringValue = levelName;
            so.FindProperty("keysRequired").intValue = 3;
            so.FindProperty("alwaysUnlocked").boolValue = alwaysUnlocked;
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("lockedOverlay").objectReferenceValue = locked;
            so.FindProperty("keysText").objectReferenceValue = keys;
            so.FindProperty("bestTimeText").objectReferenceValue = best;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- helpers -------------------------------------------------------

        private static Canvas FindMenuCanvas()
        {
            Canvas first = null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                if (c.name == "Canvas") return c;
                if (first == null) first = c;
            }
            return first;
        }

        private static Button FindButton(string objectName)
        {
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (string.Equals(b.name, objectName, System.StringComparison.OrdinalIgnoreCase)) return b;
            return null;
        }

        private static Sprite LoadSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning($"[LevelSelect] Missing image: {path}"); return null; }
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Position by mock-up pixels: (cx, cy) = centre, measured from the top-left of the 1920x1080 art.</summary>
        private static void Place(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Button HitArea(string name, Transform parent, float cx, float cy, float w, float h)
        {
            var go = NewUI(name, parent);
            Place((RectTransform)go.transform, cx, cy, w, h);
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f); // invisible, but still catches clicks
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            return button;
        }

        private static void Box(string name, Transform parent, float cx, float cy, float w, float h, Color color)
        {
            var go = NewUI(name, parent);
            Place((RectTransform)go.transform, cx, cy, w, h);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static void Sprite(Transform parent, string name, Sprite sprite, float cx, float cy, float w, float h, Color fallback)
        {
            var go = NewUI(name, parent);
            Place((RectTransform)go.transform, cx, cy, w, h);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = sprite != null ? Color.white : fallback;
            img.raycastTarget = true; // the locked cover blocks clicks on the card underneath
        }

        private static TMP_Text Text(string name, Transform parent, float cx, float cy, float w, float h,
            string text, float size, TextAlignmentOptions align, TMP_FontAsset font)
        {
            var go = NewUI(name, parent);
            Place((RectTransform)go.transform, cx, cy, w, h);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyles.Normal; // Esther's fonts are already heavy; fake bold made them look different
            t.color = Brown;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
