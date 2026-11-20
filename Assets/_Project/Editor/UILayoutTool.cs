using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MazeGame.EditorTools
{
    /// <summary>
    /// Menu: MazeGame > Auto Layout Level UI.
    /// Arranges the HUD and the Pause/Win/Lose panels in the open scene:
    ///   KeysText top-left, TimerText top-right, MessageText top-centre, ResourceBar bottom-centre,
    ///   and each panel full-screen and dark, with its texts and buttons stacked in the centre.
    /// Objects are found by name, so keep the names from the README. Supports Undo (Ctrl+Z).
    /// </summary>
    public static class UILayoutTool
    {
        [MenuItem("MazeGame/Auto Layout Level UI")]
        public static void LayoutLevelUI()
        {
            var all = CollectRects();
            var missing = new List<string>();

            PlaceText(all, "KeysText", new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(500f, 80f), TextAlignmentOptions.TopLeft, 48f, missing);
            PlaceText(all, "TimerText", new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(400f, 80f), TextAlignmentOptions.TopRight, 48f, missing);
            PlaceText(all, "MessageText", new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(1400f, 100f), TextAlignmentOptions.Center, 56f, missing);
            PlaceRect(all, "ResourceBar", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(600f, 30f), missing);

            foreach (string panel in new[] { "PausePanel", "WinPanel", "LosePanel" })
                StackPanel(all, panel, missing);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            if (missing.Count > 0)
                Debug.LogWarning("MazeGame UI layout: could not find " + string.Join(", ", missing) + ". Check the object names.");
            Debug.Log("MazeGame UI layout: done. Press Ctrl+S to save the scene.");
        }

        // ------------------------------------------------------------------

        private static Dictionary<string, RectTransform> CollectRects()
        {
            var result = new Dictionary<string, RectTransform>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (RectTransform rt in root.GetComponentsInChildren<RectTransform>(true))
                    if (!result.ContainsKey(rt.name)) result[rt.name] = rt;
            return result;
        }

        private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Undo.RecordObject(rt, "Auto Layout UI");
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void PlaceRect(Dictionary<string, RectTransform> all, string name, Vector2 anchor,
            Vector2 position, Vector2 size, List<string> missing)
        {
            if (!all.TryGetValue(name, out RectTransform rt)) { missing.Add(name); return; }
            Anchor(rt, anchor, position, size);
        }

        private static void PlaceText(Dictionary<string, RectTransform> all, string name, Vector2 anchor,
            Vector2 position, Vector2 size, TextAlignmentOptions alignment, float fontSize, List<string> missing)
        {
            if (!all.TryGetValue(name, out RectTransform rt)) { missing.Add(name); return; }
            Anchor(rt, anchor, position, size);

            var text = rt.GetComponent<TMP_Text>();
            if (text == null) return;
            Undo.RecordObject(text, "Auto Layout UI");
            text.alignment = alignment;
            text.fontSize = fontSize;
        }

        private static void StackPanel(Dictionary<string, RectTransform> all, string name, List<string> missing)
        {
            if (!all.TryGetValue(name, out RectTransform panel)) { missing.Add(name); return; }

            Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Auto Layout UI");

            // Full-screen panel
            Undo.RecordObject(panel, "Auto Layout UI");
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var image = panel.GetComponent<Image>();
            if (image != null)
            {
                Undo.RecordObject(image, "Auto Layout UI");
                image.color = new Color(0f, 0f, 0f, 0.75f);
            }

            // Stack children vertically in the centre
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            if (layout == null) layout = Undo.AddComponent<VerticalLayoutGroup>(panel.gameObject);
            Undo.RecordObject(layout, "Auto Layout UI");
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 30f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // Texts first (title, summary), then buttons, keeping their relative order
            var texts = new List<RectTransform>();
            var buttons = new List<RectTransform>();
            foreach (Transform child in panel)
            {
                var rt = child as RectTransform;
                if (rt == null) continue;
                if (rt.GetComponent<Button>() != null) buttons.Add(rt);
                else if (rt.GetComponent<TMP_Text>() != null) texts.Add(rt);
            }

            int index = 0;
            for (int i = 0; i < texts.Count; i++)
            {
                RectTransform rt = texts[i];
                rt.SetSiblingIndex(index++);
                Undo.RecordObject(rt, "Auto Layout UI");
                bool isTitle = i == 0;
                rt.sizeDelta = new Vector2(1200f, isTitle ? 130f : 80f);

                var text = rt.GetComponent<TMP_Text>();
                Undo.RecordObject(text, "Auto Layout UI");
                text.alignment = TextAlignmentOptions.Center;
                text.fontSize = isTitle ? 80f : 44f;
            }

            foreach (RectTransform rt in buttons)
            {
                rt.SetSiblingIndex(index++);
                Undo.RecordObject(rt, "Auto Layout UI");
                rt.sizeDelta = new Vector2(400f, 90f);

                var label = rt.GetComponentInChildren<TMP_Text>(true);
                if (label == null) continue;
                Undo.RecordObject(label, "Auto Layout UI");
                label.fontSize = 40f;

                // "ResumeButton" -> "Resume", but only if the label still says the default "Button"
                string guess = rt.name.Replace("Button", "").Trim();
                if (label.text == "Button" && guess.Length > 0 && !guess.StartsWith("("))
                    label.text = guess;
            }
        }
    }
}
