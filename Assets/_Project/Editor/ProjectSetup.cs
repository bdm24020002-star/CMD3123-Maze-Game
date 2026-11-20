using System.IO;
using UnityEditor;
using UnityEngine;

namespace MazeGame.EditorTools
{
    /// <summary>
    /// Menu: MazeGame > Create Folder Structure.
    /// Creates the agreed folder layout so everyone puts files in the same places.
    /// Safe to run more than once.
    /// </summary>
    public static class ProjectSetup
    {
        private static readonly string[] Folders =
        {
            "Assets/_Project/Scenes",
            "Assets/_Project/Scenes/Test",
            "Assets/_Project/Prefabs",
            "Assets/_Project/Art/Materials",
            "Assets/_Project/Art/Models",
            "Assets/_Project/Art/Textures",
            "Assets/_Project/Art/VFX",
            "Assets/_Project/Animation",
            "Assets/_Project/Audio/Music",
            "Assets/_Project/Audio/SFX",
            "Assets/_Project/UI",
            "Assets/_Project/ScriptableObjects/Levels",
            "Assets/FYP",
        };

        [MenuItem("MazeGame/Create Folder Structure")]
        public static void CreateFolders()
        {
            int created = 0;
            foreach (string folder in Folders)
            {
                if (Directory.Exists(folder)) continue;
                Directory.CreateDirectory(folder);
                // An empty folder is not tracked by Git, so leave a placeholder file in it.
                File.WriteAllText(Path.Combine(folder, ".keep"), "");
                created++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"MazeGame: created {created} folder(s).");
        }
    }
}
