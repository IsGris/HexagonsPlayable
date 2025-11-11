using R3;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;

public class TilemapModel : MonoBehaviour
{
    /// <summary>
    /// Called every time when multiple tiles 
    /// is spawned somewhere on top of given position
    /// </summary>
    /// <remarks>initialization = true if this tile 
    /// is spawned only because it is generation 
    /// of map at start of game right now</remarks>
    public Subject<(Vector2Int position,
                    GameTileColor color,
                    uint amount,
                    bool initialization)> OnTilesSpawned = new();
    /// <summary>
    /// Called every time when multiples tiles is destroyed somewhere
    /// </summary>
    public Subject<(Vector2Int position,
                    uint amount)> OnTilesDestroyed = new();
    /// <summary>
    /// Called every time when x amount of multiple tiles 
    /// is moved from top of old position to top of new position
    /// </summary>
    /// <remarks><para>After move this stack of tiles 
    /// it is upside down on new position if 
    /// withRevers is true otherwise it's normal</para>
    /// <para>fromView - does move was initiated from view</para></remarks>
    public Subject<(Vector2Int oldPosition,
                    Vector2Int newPosition,
                    bool withReverse,
                    uint amount,
                    bool fromView)> OnTilesMoved = new();

    /// <summary>
    /// Dictionary with all tiles
    /// </summary>
    /// <remarks>There are possible situations where tile have empty list. 
    /// This means there are only base tile on this coordinate</remarks>
    public IReadOnlyDictionary<Vector2Int, List<GameTileColor>> Tiles
    {
        get => tiles;
    }
    private Dictionary<Vector2Int, List<GameTileColor>> tiles = new();

    /// <summary>
    /// Spawns new <paramref name="amount"/> of tiles on top of given <paramref name="pos"/>
    /// </summary>
    /// <param name="pos">Position at which tiles will be spawned</param>
    /// <param name="color">Color for each tile to spawn with</param>
    /// <param name="amount">Amount of tiles needed to spawn</param>
    /// <param name="forceNoBaseTile">If set to true, then force 
    /// <paramref name="pos"/> have no base tile initialization</param>
    public void SpawnTiles(Vector2Int pos,
        GameTileColor color,
        uint amount = 1,
        bool initialization = false,
        bool forceNoBaseTile = false)
    {
        // Add tiles and at the same time store result
        bool spawnedBaseTile = AddTiles(
                                    pos,
                                    color,
                                    amount,
                                    forceNoBaseTile);

        if (spawnedBaseTile)
            OnTilesSpawned.OnNext((
                position: new(pos.x, pos.y),
                GameTileColor.BaseTile,
                amount,
                initialization));

        OnTilesSpawned.OnNext((
            position: new(pos.x, pos.y),
            color,
            amount,
            initialization));

    }

    /// <summary>
    /// Destroy <paramref name="amount"/> of tiles 
    /// that is on top of given <paramref name="pos"/>
    /// </summary>
    /// <param name="pos">Position of tile to be destroyed</param>
    /// <param name="amount">Amount of tiles to destroy</param>
    public void DestroyTiles(Vector2Int pos, uint amount = 1)
    {
        RemoveTiles(pos, amount);

        OnTilesDestroyed.OnNext((new(pos.x, pos.y), amount));
    }

    /// <summary>
    /// Moves multiples tiles from top of given coordinate(<paramref name="oldPos"/>) 
    /// to top of new coordinate(<paramref name="newPos"/>) 
    /// and reverse moved tile stack vertically
    /// </summary>
    /// <param name="oldPos">Old position of tile</param>
    /// <param name="newPos">New position of tile</param>
    /// <param name="amount">Amount of tiles to move from 
    /// <paramref name="oldPos"/> to <paramref name="newPos"/></param>
    /// <param name="fromView">Set to true only if call 
    /// got here from <see cref="TilemapView"/></param>
    public void MoveTiles(
        Vector2Int oldPos,
        Vector2Int newPos,
        uint amount = 1,
        bool fromView = false)
    {
        if (GetColoredTilesAmount(oldPos) < amount)
            throw new ArgumentOutOfRangeException($"Given {oldPos} coordinates don't have a tile to move");
        if (!tiles.ContainsKey(newPos))
            throw new ArgumentOutOfRangeException($"Given {newPos} coordinates don't have empty space to move in");

        for (int i = 0; i < amount; i++)
        {
            var oldTileColor = tiles[oldPos].Last();
            RemoveTiles(oldPos, 1);

            AddTiles(newPos, oldTileColor, 1);
        }

        OnTilesMoved.OnNext((
            oldPosition: new(oldPos.x, oldPos.y),
            newPosition: new(newPos.x, newPos.y),
            withReverse: true,
            amount,
            fromView));
    }

    /// <summary>
    /// Moves <paramref name="amount"/> of tiles 
    /// from top of <paramref name="oldPos"/> 
    /// to top of <paramref name="newPos"/> using copy
    /// </summary>
    /// <inheritdoc cref="MoveTiles(Vector2Int, Vector2Int, uint, bool)"/>
    public void MoveTilesCopy(
        Vector2Int oldPos,
        Vector2Int newPos,
        uint amount = 1,
        bool fromView = false)
    {
        if (GetColoredTilesAmount(oldPos) < amount)
            throw new ArgumentOutOfRangeException(
                $"Given {oldPos} coordinates don't have enough " +
                $"tiles to move/copy. Required: {amount}, " +
                $"available: {GetColoredTilesAmount(oldPos)}");

        if ((!tiles.ContainsKey(newPos)) || 
            (tiles[newPos].First() != GameTileColor.BaseTile))
            throw new ArgumentOutOfRangeException(
                $"Given {newPos} coordinates don't " +
                $"have empty space to move in");

        var tilesToMove = tiles[oldPos]
            .TakeLast((int)amount)
            .ToList();

        RemoveTiles(oldPos, amount);
        AddTiles(newPos, tilesToMove);

        OnTilesMoved.OnNext((
            oldPosition: new(oldPos.x, oldPos.y),
            newPosition: new(newPos.x, newPos.y),
            withReverse: false,
            amount,
            fromView));
    }

    /// <summary>
    /// Calculates amount of colored tiles at given <paramref name="pos"/>
    /// </summary>
    /// <param name="pos">Coordinate of tile to look for amount of tiles in it</param>
    /// <returns>amount of tiles at given <paramref name="pos"/></returns>
    public int GetColoredTilesAmount(Vector2Int pos)
    {
        if (!tiles.ContainsKey(pos))
            return 0;
        bool haveBaseTile = tiles[pos][0] == GameTileColor.BaseTile;

        return tiles[pos].Count - (haveBaseTile ? 1 : 0);
    }

    /// <summary>
    /// Calculates color of top tile at <paramref name="pos"/>
    /// </summary>
    /// <param name="pos">Position to look for top tile</param>
    /// <returns>Null if <paramref name="pos"/> have no tiles 
    /// otherwise color of top tile</returns>
    public GameTileColor? GetTopTileColor(Vector2Int pos)
    {
        if (Tiles.ContainsKey(pos))
        {
            if (Tiles[pos].Count == 0)
                return null;
            return Tiles[pos].Last();
        }
        return null;
    }

    /// <summary>
    /// Removes <paramref name="amount"/> of tiles on top 
    /// of <paramref name="pos"/> from <see cref="tiles"/> dictionary
    /// </summary>
    /// <remarks>This function is only changes <see cref="tiles"/> 
    /// it doesn't call any events</remarks>
    /// <param name="pos">Position of tile to be removed</param>
    private void RemoveTiles(Vector2Int pos, uint amount = 1)
    {
        if (!tiles.ContainsKey(pos))
            throw new ArgumentOutOfRangeException($"Given {pos} coordinates don't have a tile to remove");
        if (GetColoredTilesAmount(pos) < amount)
            throw new ArgumentException($"Given {pos} coordinates " +
                $"don't have given amount of tiles to remove");

        while (amount-- > 0)
            tiles[pos].RemoveAt(tiles[pos].Count - 1);
        if (tiles[pos].Count == 0)
            tiles.Remove(pos);
    }

    /// <summary>
    /// Spawns new <paramref name="amount"/> of tiles 
    /// on top of given <paramref name="pos"/>
    /// using <see cref="tiles"/> dictionary
    /// </summary>
    /// <remarks>This function is only changes <see cref="tiles"/> 
    /// it doesn't call any events</remarks>
    /// <param name="pos">Position of tile to be spawned</param>
    /// <param name="color">Color of tile to be spawned</param>
    /// <param name="amount">Amount of tiles to spawn</param>
    /// <param name="forceNoBaseTile">If set to true, then force 
    /// <paramref name="pos"/> have no base tile initialization</param>
    /// <returns>True if initialized empty space(base tile)
    /// for new tile otherwise false</returns>
    private bool AddTiles(Vector2Int pos, GameTileColor color, uint amount = 1, bool forceNoBaseTile = false)
    {
        if (!tiles.ContainsKey(pos))
            tiles.Add(pos, new ());

        bool needBaseTile = tiles[pos].Count == 0 &&
                            (!forceNoBaseTile);
        if (needBaseTile)
            tiles[pos].Add(GameTileColor.BaseTile);
        
        if (color != GameTileColor.BaseTile)
            while (amount-- > 0)
                tiles[pos].Add(color);
        
        return needBaseTile;
    }

    /// <inheritdoc cref="AddTiles(Vector2Int, GameTileColor, uint, bool)"/>
    /// <param name="colors">Tile colors to spawn at <paramref name="pos"/>. 
    /// Last element of this list will be top tile of <paramref name="pos"/></param>
    private bool AddTiles(Vector2Int pos, List<GameTileColor> colors)
    {
        Assert.IsFalse(colors.Count == 0);

        bool result = false;
        GameTileColor lastColor = colors.First();
        uint amountToSpawn = 0;
        foreach (var color in colors)
        {
            if (color != lastColor)
            {
                result |= AddTiles(pos, lastColor, amountToSpawn);
                lastColor = color;
                amountToSpawn = 1;
            }
            else
                amountToSpawn++;
        }
        result |= AddTiles(pos, lastColor, amountToSpawn);
        return result;
    }
}
