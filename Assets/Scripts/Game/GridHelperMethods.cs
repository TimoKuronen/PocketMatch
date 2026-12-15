using UnityEngine;

public static class GridHelperMethods
{
    public static bool IsInBounds(int width, int height, int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    public static bool IsInBounds(int width, int height, Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;
    }

    public static bool IsInsideGrid(Vector2Int pos, int width, int height) => IsInBounds(width, height, pos);

    public static bool IsCellEmpty(TileData[,] gridData, int x, int y, int width, int height)
    {
        if (!IsInBounds(width, height, x, y))
            return false;

        var data = gridData[x, y];

        if (data == null || data.State == TileState.Empty)
            return true;
        if (data.State == TileState.Destroyable && data is DestroyableTileData d && d.IsDestroyed)
            return true;

        return false;
    }

    public static bool IsMovable(TileData[,] gridData, int x, int y, int width, int height)
    {
        if (!IsInBounds(width, height, x, y))
            return false;

        var data = gridData[x, y];
        return data != null && data.State == TileState.Normal;
    }

    /// <summary>
    /// True when a destroy pass actually removes this tile from the board: a normal tile, or a destroyable
    /// that has run out of hit points. Blocked, empty, and still-alive destroyable tiles stay put.
    /// </summary>
    public static bool IsCleared(TileData data)
    {
        if (data == null)
            return false;

        if (data.State == TileState.Normal)
            return true;

        return data.State == TileState.Destroyable && data is DestroyableTileData destroyable && destroyable.IsDestroyed;
    }

    public static TileData CreateEmptyTile(Vector2Int position)
    {
        return new TileData(TileType.Red, position, TilePower.None, TileState.Empty);
    }

    public static TileType GetRandomTileType(MapData mapData)
    {
        return mapData.AllowedTileColors[UnityEngine.Random.Range(0, mapData.AllowedTileColors.Length)];
    }

    public static void UpdateTilePosition(TileData data, TileView view, Vector2Int newPosition)
    {
        data.GridPosition = newPosition;
        if (view.Data != null)
            view.Data.GridPosition = newPosition;
    }
}
