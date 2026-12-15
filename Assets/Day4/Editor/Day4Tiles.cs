using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Day4Tiles
{
    public static void Run()
    {
        string scenePath = System.Environment.GetEnvironmentVariable("DAY4_SCENE");
        if (string.IsNullOrEmpty(scenePath)) scenePath = "Assets/Scenes/SampleScene.unity";
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var sb = new StringBuilder();
        foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tm.name.Contains("Extended") || tm.name.Contains("Day 4") || tm.name.Contains("Ice Platform") || tm.name.Contains("Mud Platform")) continue;
            var cells = new List<(Vector3Int pos, TileBase tile)>();
            foreach (var pos in tm.cellBounds.allPositionsWithin)
            {
                TileBase t = tm.GetTile(pos);
                if (t != null) cells.Add((pos, t));
            }
            sb.AppendLine($"== Tilemap [{tm.name}] parent={tm.transform.parent?.name} worldPos={tm.transform.position} cells={cells.Count} bounds={tm.cellBounds}");
            foreach (var g in cells.GroupBy(c => c.tile.name).OrderByDescending(g => g.Count()))
                sb.AppendLine($"   tile {g.Key}: {g.Count()} cells (e.g. {string.Join(" ", g.Take(6).Select(c => c.pos.x + "," + c.pos.y))})");
            if (cells.Count > 0 && cells.Count <= 900)
            {
                int minX = cells.Min(c => c.pos.x), maxX = cells.Max(c => c.pos.x), minY = cells.Min(c => c.pos.y), maxY = cells.Max(c => c.pos.y);
                var symbols = cells.Select(c => c.tile.name).Distinct().OrderBy(n => n).Select((n, i) => (n, ch: (char)('A' + i))).ToDictionary(x => x.n, x => x.ch);
                sb.AppendLine("   legend: " + string.Join(" ", symbols.Select(kv => kv.Value + "=" + kv.Key)));
                for (int y = maxY; y >= minY; y--)
                {
                    var row = new StringBuilder();
                    for (int x = minX; x <= maxX; x++)
                    {
                        TileBase t = tm.GetTile(new Vector3Int(x, y, 0));
                        row.Append(t == null ? '.' : symbols[t.name]);
                    }
                    sb.AppendLine($"   y={y,3} {row}");
                }
            }
        }
        string path = System.Environment.GetEnvironmentVariable("DAY4_REPORT");
        if (string.IsNullOrEmpty(path)) path = Path.Combine(Path.GetTempPath(), "day4_tiles.txt");
        File.WriteAllText(path, sb.ToString());
    }
}
