using UnityEngine;

namespace MazeGame.TopDown
{
    /// <summary>
    /// The maze, drawn as text. Edit the layout in the Inspector, then run
    /// MazeGame > 2D Look > Build Maze In Open Scene to (re)generate walls, floor, and to move
    /// the player, keys, exit and enemy onto their cells.
    ///
    /// Legend:
    ///   #  wall              .  floor              (space) nothing (no floor)
    ///   P  player start      K  key                N  enemy start
    ///   E  exit door (put it in the outer wall)    X  exit zone (the cell just behind E)
    ///   1-9 enemy patrol points, visited in number order
    ///
    /// Row 0 is the top of the screen. Keep the outer border closed except for E.
    /// Owner: Kevin (level design). No runtime behaviour: this only stores data + draws gizmos.
    /// </summary>
    public class MazeLayout : MonoBehaviour
    {
        [TextArea(8, 30)]
        public string layout =
            "#################\n" +
            "#P....#.....#..K#\n" +
            "#.###.#.###.#.#.#\n" +
            "#.#...#...#...#.#\n" +
            "#.#.#####.#####.#\n" +
            "#...#1..#.....#.#\n" +
            "###.#.#.#.###.#.#\n" +
            "#K..#.#N..#...#2#\n" +
            "#.###.#####.###.#\n" +
            "#.#4......#.#...#\n" +
            "#.#.#####.#.#.#.#\n" +
            "#...#..K....3.#.EX\n" +
            "#################";

        [Header("Size")]
        [Min(0.5f)] public float cellSize = 2f;
        [Tooltip("Tall enough to block the enemy's line of sight (eye height 1.5).")]
        [Min(0.5f)] public float wallHeight = 2.5f;

        [Header("Colours (flat, unlit = 2D look; matches the UI mockup)")]
        public Color floorColor = new Color32(0xD0, 0xE3, 0xB5, 0xFF);
        public Color wallColor = new Color32(0x7E, 0xA8, 0x5E, 0xFF);
        public Color doorColor = new Color32(0xA6, 0x74, 0x55, 0xFF);
        public Color exitColor = new Color32(0xF6, 0xC4, 0x55, 0xFF);
        public Color backgroundColor = new Color32(0xB9, 0xD2, 0x9A, 0xFF);

        public string[] Rows()
        {
            var raw = layout.Replace("\r", "").Split('\n');
            var list = new System.Collections.Generic.List<string>();
            foreach (var r in raw)
            {
                string t = r.TrimEnd();
                if (t.Length > 0) list.Add(t);
            }
            return list.ToArray();
        }

        public int Width()
        {
            int w = 0;
            foreach (var r in Rows()) w = Mathf.Max(w, r.Length);
            return w;
        }

        /// <summary>World position (y = 0) of the centre of cell (column, row).</summary>
        public Vector3 CellToWorld(int column, int row)
        {
            var rows = Rows();
            float x = (column - (Width() - 1) * 0.5f) * cellSize;
            float z = ((rows.Length - 1) * 0.5f - row) * cellSize;
            return transform.position + new Vector3(x, 0f, z);
        }

        private void OnDrawGizmos()
        {
            var rows = Rows();
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    char ch = rows[r][c];
                    if (ch == '#' || ch == ' ' || ch == '.') continue;
                    Gizmos.color = ch == 'P' ? Color.blue : ch == 'K' ? Color.yellow : ch == 'N' ? Color.red
                        : ch == 'E' || ch == 'X' ? Color.green : Color.magenta;
                    Gizmos.DrawWireCube(CellToWorld(c, r) + Vector3.up * 0.1f, new Vector3(cellSize * 0.6f, 0.2f, cellSize * 0.6f));
                }
        }
    }
}
