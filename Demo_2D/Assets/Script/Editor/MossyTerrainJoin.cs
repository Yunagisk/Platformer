using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// 只在用户点菜单时运行，不参与游戏运行、场景加载或保存。
internal static class MossyTerrainJoin
{
    private const string MenuPath = "Tools/Mossy 地形/一键接平";
    private const string TilePath = "Assets/Mossy Assets/Mossy Tileset/Mossy - TileSet_";
    private const string ActionName = "Mossy 地形一键接平";

    // 下标与 TileSet_0..48 对应。低 4 位为露出的上、右、下、左，
    // 高 4 位为缺少对角邻格的右上、右下、左下、左上（两侧必须都有砖）。
    // 42、43 是内部装饰变体，和 8 一样实心，已存在时保留。
    private static readonly int[] Profiles =
    {
         9,   1,   3,  11,  32,  64, 144,
         8,   0,   2,  10,  16, 128, 192,
        12,   4,   6,  14, 176, 224,  48,
        13,   5,   7,  15, 112, 208,  96,
        40,  66,  33,  65,  41,  97,  67,
        24, 130,  20, 132,  56, 240, 194,
         0,   0,  80, 160,  28, 148, 134
    };

    [MenuItem(MenuPath, false, 2010)]
    private static void Run()
    {
        GameObject selected = Selection.activeGameObject;
        Tilemap map = selected != null ? selected.GetComponent<Tilemap>() : null;
        if (map == null || EditorUtility.IsPersistent(map) ||
            !map.gameObject.scene.isLoaded || !map.GetComponent<TilemapCollider2D>())
        {
            EditorUtility.DisplayDialog(ActionName,
                "请在 Hierarchy 中选中 Grid 下带 Tilemap Collider 2D 的地形层（如 MainMap）。", "知道了");
            return;
        }

        try
        {
            int count = Align(map);
            string result = count == 0 ? "接缝已对齐，已刷新碰撞。" :
                $"已校准 {count} 格。Ctrl+Z 可撤销，Ctrl+S 保存场景。";
            Debug.Log($"[{ActionName}] {map.name}  {result}", map);
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.ShowNotification(new GUIContent(result));
        }
        catch (Exception ex)
        {
            Debug.LogException(ex, map);
            EditorUtility.DisplayDialog(ActionName, ex.Message, "知道了");
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool CanRun()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    }

    internal static int Align(Tilemap map)
    {
        if (!CanRun()) throw new InvalidOperationException("请先退出播放模式并等待编译完成。");
        var tiles = new Tile[Profiles.Length];
        var indices = new Dictionary<TileBase,int>();
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i] = AssetDatabase.LoadAssetAtPath<Tile>(TilePath + i + ".asset");
            if (tiles[i] == null) throw new InvalidOperationException($"找不到 Mossy 地砖 {i}，本次没有改动。");
            indices.Add(tiles[i], i);
        }

        // 先从原图读取占用情况，浮台、背景和其他图集不参与邻接计算。
        var cells = new Dictionary<Vector3Int,int>();
        foreach (Vector3Int p in map.cellBounds.allPositionsWithin)
        {
            TileBase tile = map.GetTile(p);
            if (tile != null && indices.TryGetValue(tile, out int id)) cells.Add(p, id);
        }
        if (cells.Count == 0) throw new InvalidOperationException("所选层没有 Mossy 标准地砖。");

        var changes = new List<TileChangeData>();
        var flags = new List<TileFlags>();
        var dirs = new Vector3Int[4];
        foreach (var pair in cells)
        {
            Vector3Int p = pair.Key;
            Matrix4x4 matrix = map.GetTransformMatrix(p);
            // 用局部方向查世界格，保留 90 度旋转和翻转，不用旋转后的图片替换原图。
            dirs[0] = Cardinal(matrix.MultiplyVector(Vector3.up), p);
            dirs[1] = Cardinal(matrix.MultiplyVector(Vector3.right), p);
            dirs[2] = -dirs[0];
            dirs[3] = -dirs[1];
            if (matrix.MultiplyPoint3x4(Vector3.zero).sqrMagnitude > 0.000001f ||
                dirs[0] == dirs[1] || dirs[0] == -dirs[1])
                throw new InvalidOperationException($"格子 {p} 有额外位移或变形，请先恢复网格对齐。本次没有改动。");

            int code = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3Int a = dirs[i], b = dirs[(i + 1) % 4];
                if (!cells.ContainsKey(p + a)) code |= 1 << i;
                else if (cells.ContainsKey(p + b) && !cells.ContainsKey(p + a + b)) code |= 16 << i;
            }
            if (Profiles[pair.Value] == code) continue;
            int next = Array.IndexOf(Profiles, code);
            if (next < 0) throw new InvalidOperationException($"格子 {p} 无匹配砖型。本次没有改动。");
            changes.Add(new TileChangeData(p, tiles[next], map.GetColor(p), matrix));
            flags.Add(map.GetTileFlags(p));
        }

        if (changes.Count > 0)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(ActionName);
            Undo.RegisterCompleteObjectUndo(map, ActionName);
            try
            {
                map.SetTiles(changes.ToArray(), true);
                for (int i = 0; i < changes.Count; i++)
                {
                    TileChangeData change = changes[i];
                    Vector3Int p = change.position;
                    map.SetTileFlags(p, TileFlags.None);
                    map.SetColor(p, change.color);
                    map.SetTransformMatrix(p, change.transform);
                    map.SetTileFlags(p, flags[i]);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(map);
                EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            finally { Undo.IncrementCurrentGroup(); }
        }
        // 不对整层 RefreshAllTiles，以免瓦片默认颜色和标记覆盖手动设置。
        var collider = map.GetComponent<TilemapCollider2D>();
        if (collider != null && collider.isActiveAndEnabled)
        {
            collider.ProcessTilemapChanges();
        }
        var composite = map.GetComponent<CompositeCollider2D>();
        if (composite != null && composite.isActiveAndEnabled) composite.GenerateGeometry();
        SceneView.RepaintAll();
        return changes.Count;
    }

    private static Vector3Int Cardinal(Vector3 direction, Vector3Int cell)
    {
        Vector3Int d = Vector3Int.RoundToInt(direction);
        if (d.z != 0 || Mathf.Abs(d.x) + Mathf.Abs(d.y) != 1 ||
            ((Vector3)d - direction).sqrMagnitude > 0.000001f)
            throw new InvalidOperationException($"格子 {cell} 含缩放或非直角旋转。本次没有改动。");
        return d;
    }
}
