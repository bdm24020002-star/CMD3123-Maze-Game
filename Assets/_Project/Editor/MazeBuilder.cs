using System.Collections.Generic;
using System.Linq;
using MazeGame.Core;
using MazeGame.Data;
using MazeGame.Enemy;
using MazeGame.Level;
using MazeGame.TopDown;
using MazeGame.UI;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace MazeGame.EditorTools
{
    /// <summary>
    /// MazeGame > 2D Look > Build Maze In Open Scene
    ///
    /// Reads the MazeLayout text in the open scene and turns the 3D greybox into the flat 2D look:
    ///   - flat unlit floor + walls (merged per row), door and exit marker
    ///   - moves the Player, keys, ExitDoor, ExitZone and enemy onto their cells
    ///   - creates the enemy + patrol points if the layout has N / 1-9 (and enables it in LevelData)
    ///   - adds TopDownSprite visuals (Puddle frames for the player, Esther's art for keys/enemy)
    ///   - switches the Main Camera to the orthographic TopDownCamera
    ///   - bakes the NavMesh
    /// Safe to run again after editing the layout: it rebuilds everything it generated.
    /// Everything is undoable (Ctrl+Z). Save the scene afterwards.
    /// </summary>
    public static class MazeBuilder
    {
        private const string MaterialFolder = "Assets/_Project/Art/Materials/Maze";
        private const string KeySpritePath = "Assets/Esther/In-game/key game.png";
        private const string EnemySpritePath = "Assets/Esther/In-game/enemy.png";
        private const string EnemyFramesFolder = "Sprites/Enemy";   // Idle_*/Walk_* frames from Blender, if present
        private const string PlayerFramesFolder = "Sprites/Puddle";
        private const string GeneratedName = "Generated";

        [MenuItem("MazeGame/2D Look/Build Maze In Open Scene")]
        public static void Build()
        {
            var layout = Object.FindFirstObjectByType<MazeLayout>();
            if (layout == null)
            {
                var go = new GameObject("Maze");
                Undo.RegisterCreatedObjectUndo(go, "Create Maze");
                layout = go.AddComponent<MazeLayout>();
                Debug.Log("[MazeBuilder] Added a 'Maze' object with the default layout. Edit its MazeLayout text, then run this again.");
            }

            Undo.SetCurrentGroupName("Build 2D Maze");
            int undoGroup = Undo.GetCurrentGroup();

            var rows = layout.Rows();
            float cell = layout.cellSize;
            var mats = new Materials(layout);

            // ---- fresh "Generated" container -------------------------------------------
            var old = layout.transform.Find(GeneratedName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var gen = new GameObject(GeneratedName).transform;
            Undo.RegisterCreatedObjectUndo(gen.gameObject, "Build 2D Maze");
            gen.SetParent(layout.transform, false);
            var wallsRoot = Child(gen, "Walls");
            var floorRoot = Child(gen, "Floor");
            var markers = Child(gen, "Markers");

            // ---- floor and walls (one box per horizontal run = few objects) --------------
            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                foreach (var (start, len) in Runs(row, ch => ch != ' '))
                    Box(floorRoot, $"Floor_{r}_{start}", layout, start, r, len, -0.1f, 0.2f, mats.Floor);
                foreach (var (start, len) in Runs(row, ch => ch == '#'))
                    Box(wallsRoot, $"Wall_{r}_{start}", layout, start, r, len, layout.wallHeight * 0.5f, layout.wallHeight, mats.Wall);
            }

            // ---- collect special cells ---------------------------------------------------
            var cells = new Dictionary<char, List<Vector3>>();
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    char ch = rows[r][c];
                    if (ch == '#' || ch == '.' || ch == ' ') continue;
                    if (!cells.TryGetValue(ch, out var list)) cells[ch] = list = new List<Vector3>();
                    list.Add(layout.CellToWorld(c, r));
                }
            List<Vector3> Get(char ch) => cells.TryGetValue(ch, out var l) ? l : new List<Vector3>();

            if (Get('E').Count > 0) EnsureDoor();   // give the door its script first so it is not treated as greybox
            HideOldGreybox(layout);

            // ---- player ---------------------------------------------------------------------
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && Get('P').Count > 0)
            {
                Move(player.transform, Get('P')[0] + Vector3.up * 1.05f);
                EnsureSprite(player, PlayerFramesFolder, null, 2.1f, layout.wallHeight + 0.15f, 10);
                IgnoreInNavMesh(player);
            }
            else if (player == null) Debug.LogWarning("[MazeBuilder] No object tagged 'Player' in the scene.");

            // ---- keys -------------------------------------------------------------------------
            PlaceKeys(Get('K'), layout);

            // ---- exit door + exit zone --------------------------------------------------
            var door = Get('E').Count > 0 ? EnsureDoor() : null;
            if (door != null)
            {
                Move(door.transform, Get('E')[0] + Vector3.up * layout.wallHeight * 0.5f);
                Undo.RecordObject(door.transform, "Build 2D Maze");
                door.transform.rotation = Quaternion.identity;
                door.transform.localScale = new Vector3(cell, layout.wallHeight, cell);
                var rend = door.GetComponent<Renderer>();
                if (rend != null) { Undo.RecordObject(rend, "Build 2D Maze"); rend.sharedMaterial = mats.Door; }
            }
            var zone = Object.FindFirstObjectByType<ExitZone>();
            if (zone != null && Get('X').Count > 0)
            {
                Move(zone.transform, Get('X')[0]);
                Undo.RecordObject(zone.transform, "Build 2D Maze");
                zone.transform.localScale = Vector3.one;
                zone.transform.rotation = Quaternion.identity;
                var box = zone.GetComponent<BoxCollider>();
                if (box != null)
                {
                    Undo.RecordObject(box, "Build 2D Maze");
                    box.isTrigger = true;
                    box.size = new Vector3(cell * 0.9f, 2f, cell * 0.9f);
                    box.center = new Vector3(0f, 1f, 0f);
                }
                var marker = GameObject.CreatePrimitive(PrimitiveType.Quad);
                marker.name = "ExitMarker";
                Object.DestroyImmediate(marker.GetComponent<Collider>());
                marker.transform.SetParent(markers, false);
                marker.transform.position = Get('X')[0] + Vector3.up * 0.02f;
                marker.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                marker.transform.localScale = new Vector3(cell * 0.9f, cell * 0.9f, 1f);
                marker.GetComponent<Renderer>().sharedMaterial = mats.Exit;
            }

            // ---- enemy --------------------------------------------------------------------
            if (Get('N').Count > 0) PlaceEnemy(Get('N')[0], cells, markers);

            // ---- camera, NavMesh, done ----------------------------------------------------
            SetupCamera(layout, rows, player);
            DisableExtraCameras(GameObject.FindGameObjectWithTag("MainCamera"));
            SetupKeyPopup();
            WireHud();
            BakeNavMesh();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
            Selection.activeGameObject = layout.gameObject;
            Debug.Log($"[MazeBuilder] Built a {layout.Width()}x{rows.Length} maze. Press Play to test, then save the scene (Ctrl+S).");
        }

        // ================================================================== pieces
        private static void PlaceKeys(List<Vector3> spots, MazeLayout layout)
        {
            var keys = Object.FindObjectsByType<KeyItem>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                             .OrderBy(k => k.name).ToList();
            if (keys.Count == 0 && spots.Count > 0)
            {
                Debug.LogWarning("[MazeBuilder] Layout has K cells but the scene has no KeyItem to copy. Add one key first.");
                return;
            }
            while (keys.Count < spots.Count)
            {
                var src = keys[0].gameObject;
                var prefab = PrefabUtility.GetCorrespondingObjectFromSource(src);
                var copy = prefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, src.transform.parent)
                    : Object.Instantiate(src, src.transform.parent);
                copy.name = $"Key ({keys.Count + 1})";
                Undo.RegisterCreatedObjectUndo(copy, "Build 2D Maze");
                keys.Add(copy.GetComponent<KeyItem>());
            }

            var keySprite = LoadSprite(KeySpritePath);
            for (int i = 0; i < keys.Count; i++)
            {
                var go = keys[i].gameObject;
                Undo.RecordObject(go, "Build 2D Maze");
                if (i < spots.Count)
                {
                    go.SetActive(true);
                    Move(go.transform, spots[i] + Vector3.up * 1f);
                    EnsureSprite(go, "", keySprite, 1.1f, layout.wallHeight + 0.05f, 5);
                    IgnoreInNavMesh(go);
                }
                else
                {
                    go.SetActive(false);   // more keys in the scene than K cells
                }
            }

            var gm = Object.FindFirstObjectByType<GameManager>();
            var data = gm != null ? new SerializedObject(gm).FindProperty("levelData").objectReferenceValue as LevelData : null;
            if (data != null && data.keysRequired != spots.Count)
                Debug.LogWarning($"[MazeBuilder] The layout has {spots.Count} keys but {data.name}.keysRequired = {data.keysRequired}.");
        }

        private static void PlaceEnemy(Vector3 spawn, Dictionary<char, List<Vector3>> cells, Transform markers)
        {
            var enemy = Object.FindFirstObjectByType<EnemyAI>(FindObjectsInactive.Include);
            GameObject go;
            if (enemy == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Enemy";
                Object.DestroyImmediate(go.GetComponent<Collider>()); // catching is distance-based
                Undo.RegisterCreatedObjectUndo(go, "Build 2D Maze");
                var agent = go.AddComponent<NavMeshAgent>();
                agent.baseOffset = 1f;
                agent.radius = 0.45f;
                agent.height = 2f;
                agent.angularSpeed = 540f;
                agent.acceleration = 16f;
                enemy = go.AddComponent<EnemyAI>();
            }
            go = enemy.gameObject;
            Undo.RecordObject(go, "Build 2D Maze");
            go.SetActive(true);
            Move(go.transform, spawn + Vector3.up * 1f);

            // patrol points 1..9 in order
            var points = new List<Transform>();
            for (char ch = '1'; ch <= '9'; ch++)
            {
                if (!cells.TryGetValue(ch, out var list)) continue;
                var p = new GameObject($"PatrolPoint_{ch}").transform;
                p.SetParent(markers, false);
                p.position = list[0];
                points.Add(p);
            }
            var so = new SerializedObject(enemy);
            var prop = so.FindProperty("patrolPoints");
            prop.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            so.ApplyModifiedProperties();

            bool hasFrames = Resources.LoadAll<Sprite>(EnemyFramesFolder).Length > 0;
            EnsureSprite(go, hasFrames ? EnemyFramesFolder : "", hasFrames ? null : LoadSprite(EnemySpritePath), 2.0f, 2.7f, 10);
            Debug.Log(hasFrames ? "[MazeBuilder] Enemy uses animated frames from Resources/" + EnemyFramesFolder
                                : "[MazeBuilder] Enemy uses Esther's static enemy.png (no frames in Resources/" + EnemyFramesFolder + " yet).");
            IgnoreInNavMesh(go);

            // The enemy only runs if this level's LevelData enables it.
            var gm = Object.FindFirstObjectByType<GameManager>();
            var data = gm != null ? new SerializedObject(gm).FindProperty("levelData").objectReferenceValue as LevelData : null;
            if (data != null && !data.enemyEnabled)
            {
                Undo.RecordObject(data, "Build 2D Maze");
                data.enemyEnabled = true;
                EditorUtility.SetDirty(data);
                Debug.Log($"[MazeBuilder] Enabled the enemy in {data.name} (layout has an N).");
            }
        }

        private static void SetupCamera(MazeLayout layout, string[] rows, GameObject player)
        {
            var camGo = GameObject.FindGameObjectWithTag("MainCamera");
            if (camGo == null) { Debug.LogWarning("[MazeBuilder] No Main Camera found."); return; }
            var cam = camGo.GetComponent<Camera>();
            Undo.RecordObject(cam, "Build 2D Maze");
            Undo.RecordObject(camGo.transform, "Build 2D Maze");
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = layout.backgroundColor;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Vector3 focus = player != null ? player.transform.position : layout.transform.position;
            camGo.transform.position = new Vector3(focus.x, 30f, focus.z);

            var follow = camGo.GetComponent<TopDownCamera>();
            if (follow == null) follow = Undo.AddComponent<TopDownCamera>(camGo);
            Undo.RecordObject(follow, "Build 2D Maze");
            float halfW = layout.Width() * layout.cellSize * 0.5f, halfH = rows.Length * layout.cellSize * 0.5f;
            Vector3 c = layout.transform.position;
            follow.SetBounds(new Vector2(c.x - halfW - 1f, c.z - halfH - 1f), new Vector2(c.x + halfW + 1f, c.z + halfH + 1f));
            if (player != null) follow.SetTarget(player.transform);
            EditorUtility.SetDirty(follow);

            // A Cinemachine Brain would fight the top-down camera; switch Cinemachine off (kept in the scene).
            foreach (var b in camGo.GetComponents<Behaviour>())
                if (b != null && b.GetType().Name == "CinemachineBrain") { Undo.RecordObject(b, "Build 2D Maze"); b.enabled = false; }
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "CinemachineCamera")
                {
                    Undo.RecordObject(mb.gameObject, "Build 2D Maze");
                    mb.gameObject.SetActive(false);
                }
        }

        private static void BakeNavMesh()
        {
            var surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
            if (surfaces.Length == 0)
            {
                var nav = new GameObject("Navigation");
                Undo.RegisterCreatedObjectUndo(nav, "Build 2D Maze");
                surfaces = new[] { nav.AddComponent<NavMeshSurface>() };
            }
            NavMeshAssetManager.instance.StartBakingSurfaces(surfaces.Cast<Object>().ToArray());
        }

        // ================================================================== helpers
        /// <summary>The scene's ExitDoor. Adds the script to an object named "ExitDoor" (Level1's door
        /// had no script, so it could never open) or creates a door if there is none.</summary>
        private static ExitDoor EnsureDoor()
        {
            var door = Object.FindFirstObjectByType<ExitDoor>(FindObjectsInactive.Include);
            if (door != null) return door;
            var go = GameObject.Find("ExitDoor");
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "ExitDoor";
                Undo.RegisterCreatedObjectUndo(go, "Build 2D Maze");
            }
            Debug.Log("[MazeBuilder] Added the missing ExitDoor script to the exit door.");
            return Undo.AddComponent<ExitDoor>(go);
        }

        /// <summary>Switches off old greybox meshes (Level1's "Floor" and "Cube" walls) that would poke
        /// through the new maze and block its corridors. Gameplay objects are never touched.
        /// Nothing is deleted: they are just deactivated (undoable) and listed in the Console.</summary>
        private static void HideOldGreybox(MazeLayout layout)
        {
            var hidden = new List<string>();
            var done = new HashSet<GameObject>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                var t = r.transform;
                if (t.IsChildOf(layout.transform) || IsGameplay(t)) continue;

                // A 3D model dropped into the scene (.blend / .fbx) is switched off as a whole,
                // including the camera and lights Unity imported with it.
                GameObject target = r.gameObject;
                var root = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);
                if (root != null && PrefabUtility.GetPrefabAssetType(root) == PrefabAssetType.Model && !IsGameplay(root.transform))
                    target = root;
                if (!done.Add(target) || !target.activeSelf) continue;

                Undo.RecordObject(target, "Build 2D Maze");
                target.SetActive(false);
                hidden.Add(target == r.gameObject ? target.name : target.name + " (3D model)");
            }
            if (hidden.Count > 0)
                Debug.Log($"[MazeBuilder] Switched off {hidden.Count} old greybox / 3D model object(s): {string.Join(", ", hidden)}");
        }

        private static bool IsGameplay(Transform t)
        {
            return t.GetComponentInParent<KeyItem>(true) || t.GetComponentInParent<ExitDoor>(true) ||
                   t.GetComponentInParent<ExitZone>(true) || t.GetComponentInParent<EnemyAI>(true) ||
                   t.GetComponentInParent<CharacterController>(true) || t.GetComponentInParent<TopDownSprite>(true) ||
                   t.GetComponentInParent<Canvas>(true) || t.CompareTag("Player") || t.name == "ExitDoor";
        }

        /// <summary>Only the Main Camera may render; any other camera (e.g. one imported inside a
        /// .blend model) would take over the Game view.</summary>
        private static void DisableExtraCameras(GameObject mainCam)
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mainCam != null && cam.gameObject == mainCam) continue;
                if (cam.targetTexture != null) continue;        // render-texture cameras (minimaps etc.) are fine
                if (!cam.enabled) continue;
                Undo.RecordObject(cam, "Build 2D Maze");
                cam.enabled = false;
                Debug.Log($"[MazeBuilder] Disabled extra camera '{cam.name}' (only the Main Camera should render).");
            }
        }

        /// <summary>Fills in HUD references that are empty: the timer text inside TimerPanel, and the
        /// panel behind Message Text (InstructionPanel) so the HUD hides the whole box, not just the text.</summary>
        private static void WireHud()
        {
            var hud = Object.FindFirstObjectByType<HUDController>(FindObjectsInactive.Include);
            if (hud == null) return;
            var so = new SerializedObject(hud);
            var timer = so.FindProperty("timerText");
            if (timer.objectReferenceValue == null)
            {
                var panel = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                  .FirstOrDefault(t => t.name == "TimerPanel");
                var text = panel != null ? panel.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
                if (text != null) { timer.objectReferenceValue = text; Debug.Log($"[MazeBuilder] HUD Timer Text -> {panel.name}/{text.name}"); }
            }
            var message = so.FindProperty("messageText").objectReferenceValue as Component;
            var msgPanel = so.FindProperty("messagePanel");
            if (message != null && msgPanel.objectReferenceValue == null && message.transform.parent != null
                && message.transform.parent.GetComponent<Canvas>() == null)
            {
                msgPanel.objectReferenceValue = message.transform.parent.gameObject;
                Debug.Log($"[MazeBuilder] HUD Message Panel -> {message.transform.parent.name}");
            }
            so.ApplyModifiedProperties();
        }

        /// <summary>Esther's "You found a key!" KeyPanel is visible from the start; make it pop up
        /// only when a key is collected.</summary>
        private static void SetupKeyPopup()
        {
            var panel = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                              .FirstOrDefault(t => t.name == "KeyPanel");
            if (panel == null || panel.parent == null) return;
            var host = panel.parent.gameObject;
            var popup = host.GetComponent<KeyFoundPopup>();
            if (popup == null) popup = Undo.AddComponent<KeyFoundPopup>(host);
            var so = new SerializedObject(popup);
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.ApplyModifiedProperties();
        }

        /// <summary>Moving objects must not be baked into the NavMesh (they would cut holes in it).</summary>
        private static void IgnoreInNavMesh(GameObject go)
        {
            var mod = go.GetComponent<NavMeshModifier>();
            if (mod == null) mod = Undo.AddComponent<NavMeshModifier>(go);
            Undo.RecordObject(mod, "Build 2D Maze");
            mod.ignoreFromBuild = true;
        }

        private static TopDownSprite EnsureSprite(GameObject go, string folder, Sprite sprite, float size, float height, int order)
        {
            var s = go.GetComponent<TopDownSprite>();
            if (s == null) s = Undo.AddComponent<TopDownSprite>(go);
            var so = new SerializedObject(s);
            so.FindProperty("resourcesFolder").stringValue = folder;
            so.FindProperty("staticSprite").objectReferenceValue = sprite;
            so.FindProperty("worldSize").floatValue = size;
            so.FindProperty("drawHeight").floatValue = height;
            so.FindProperty("sortingOrder").intValue = order;
            so.ApplyModifiedProperties();
            return s;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null) Debug.LogWarning($"[MazeBuilder] No sprite found at {path}.");
            return sprite;
        }

        private static void Move(Transform t, Vector3 position)
        {
            Undo.RecordObject(t, "Build 2D Maze");
            t.position = position;
        }

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static IEnumerable<(int start, int len)> Runs(string row, System.Func<char, bool> match)
        {
            int c = 0;
            while (c < row.Length)
            {
                if (!match(row[c])) { c++; continue; }
                int s = c;
                while (c < row.Length && match(row[c])) c++;
                yield return (s, c - s);
            }
        }

        private static void Box(Transform parent, string name, MazeLayout layout, int col, int row, int len,
                                float centerY, float height, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            Vector3 a = layout.CellToWorld(col, row), b = layout.CellToWorld(col + len - 1, row);
            go.transform.position = (a + b) * 0.5f + Vector3.up * centerY;
            go.transform.localScale = new Vector3(len * layout.cellSize, height, layout.cellSize);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Flat unlit colour materials saved as assets (so the scene keeps them).</summary>
        private class Materials
        {
            public readonly Material Floor, Wall, Door, Exit;

            public Materials(MazeLayout l)
            {
                Floor = Get("Maze_Floor", l.floorColor);
                Wall = Get("Maze_Wall", l.wallColor);
                Door = Get("Maze_Door", l.doorColor);
                Exit = Get("Maze_Exit", l.exitColor);
                AssetDatabase.SaveAssets();
            }

            private static Material Get(string name, Color color)
            {
                EnsureFolder(MaterialFolder);
                string path = $"{MaterialFolder}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                    mat = new Material(shader) { name = name };
                    AssetDatabase.CreateAsset(mat, path);
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            private static void EnsureFolder(string path)
            {
                if (AssetDatabase.IsValidFolder(path)) return;
                string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
            }
        }
    }

    /// <summary>Imports everything under a Resources/Sprites folder as clean 2D sprites.</summary>
    public class TopDownSpriteImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Sprites/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 512;
        }
    }
}
