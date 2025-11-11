using R3;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UIElements;
using Zenject;

/// <summary>
/// Updates <see cref="TilemapModel"/> according to game design
/// </summary>
public class TilemapUpdater : MonoBehaviour
{
    /// <summary>
    /// Minimum amount of tiles of the 
    /// same color that should be 
    /// on top of some tile position 
    /// to destroy this stack of tiles
    /// </summary>
    private const int minTilesToDestroy = 10;

    /// <summary>
    /// All directions from one tile on hexagonal tilemap
    /// </summary>
    /// <remarks>Used if Y of hexagonal is even number</remarks>
    private static readonly Vector2Int[] evenHexaDirections = new Vector2Int[]
    {
        new(1, 0),
        new(0, 1),
        new(0, -1),
        new(-1, 1),
        new(-1, 0),
        new(-1, -1),
    };

    /// <inheritdoc cref="evenHexaDirections"/>
    /// <remarks>Used if Y of hexagonal is odd number</remarks>
    private static readonly Vector2Int[] oddHexaDirections = new Vector2Int[]
    {
        new(1, -1),
        new(1, 0),
        new(1, 1),
        new(0, -1),
        new(0, 1),
        new(-1, 0),
    };

    [Inject] TilemapModel model;
    [Inject] TilemapConfig config;
    [Inject] GameEvents gameEvents;

    // List of tiles that player can move
    private List<Vector2Int> playerTiles = new();
    private int playerTilesSpawnIteration = 0;

    private void Awake()
    {
        gameEvents.OnTilemapModelInitialized.AddListener(InitializeUpdater);
        model.OnTilesMoved.Subscribe((data) => UpdatePlayerTiles());
        model.OnTilesMoved.Subscribe((data) => UpdateTilemap(data.newPosition));
        model.OnTilesDestroyed.Subscribe((data) => UpdateTilemap());
    }

    /// <summary>
    /// Updates <see cref="playerTiles"/> if there are no left in it
    /// </summary>
    private void UpdatePlayerTiles()
    {
        // Apply changes only if player have no tiles
        foreach (Vector2Int tile in playerTiles)
        {
            if (model.Tiles.ContainsKey(tile) &&
                model.Tiles[tile].Count > 0)
                return;
        }

        for (int i = 0; i < playerTiles.Count; i++)
        {
            var gameTile =
                config.SpawnablePlayerTiles
                        [(playerTilesSpawnIteration * playerTiles.Count + i)
                            % config.SpawnablePlayerTiles.Count];
            var tilesToSpawn = gameTile.tilesColorList;
            
            for (int k = 0; k < tilesToSpawn.Count; k++)
            {
                model.SpawnTiles(
                    pos: playerTiles[i],
                    color: tilesToSpawn[k],
                    forceNoBaseTile: true);
            }
        }
        playerTilesSpawnIteration++;
    }

    /// <summary>
    /// Iterate through every tile on <see cref="TilemapModel"/> 
    /// and try to move one tile stack 
    /// to another based on color condition<br/>
    /// If there are no tiles to move 
    /// it tries to destroy stack which have 
    /// (tiles_of_same_color >= <see cref="minTilesToDestroy"/>)
    /// </summary>
    /// <remarks>Also calls <see cref="CheckPlayerSoftLock"/> 
    /// if nothing happend on this update</remarks>
    /// <param name="priorityTile">Tile that should 
    /// be prioritized for moving into it other tiles</param>
    private void UpdateTilemap(in Vector2Int? priorityTile = null)
    {
        // Checks for tile movement according to game desing
        // And if so make a move and return true otherwise false
        // isPriorityTile - if this is set to true and tile
        // have adjacent tile to move then adjacent tile
        // will always be moved into given tile
        bool TryTileMove(
            in Vector2Int tile,
            in bool isPriorityTile = false)
        {
            // Check does this tile have colored tiles
            var topTileColor = model.GetTopTileColor(tile);
            if (topTileColor == null ||
                topTileColor == GameTileColor.BaseTile)
                return false;

            // Check for adjacent tile that pass our condition
            var adjacent = CheckForAdjacent(tile, topTileColor);
            if (adjacent == null)
                return false;

            // Calculation of tiles movement
            Vector2Int oldPos;
            Vector2Int newPos;
            uint amountToMove;
            if (isPriorityTile)
            {
                oldPos = adjacent.Value;
                newPos = tile;
                amountToMove = 
                    GetTopTilesOfSameColorAmount(adjacent.Value);
            }
            else
            {
                var currTilesAmount = GetTopTilesOfSameColorAmount(tile);
                var adjacentTilesAmount = GetTopTilesOfSameColorAmount(adjacent.Value);
                amountToMove = ((uint)Mathf.Min(adjacentTilesAmount, currTilesAmount));

                if (adjacentTilesAmount < currTilesAmount)
                {
                    oldPos = adjacent.Value;
                    newPos = tile;
                }
                else
                {
                    oldPos = tile;
                    newPos = adjacent.Value;
                }
            }

            model.MoveTiles(oldPos, newPos, amountToMove);
            return true;
        }

        // Tile stack with maximum amount of tiles with same color on top
        (Vector2Int? pos, uint amount) maxTile = (null, 0);

        // Try to move tiles and at the same time update maxTile
        if (priorityTile != null)
            TryTileMove(priorityTile.Value, true);
        var tiles = model.Tiles;
        foreach (var tile in tiles)
        {
            if (TryTileMove(tile.Key)) return;

            var currTilesAmount = GetTopTilesOfSameColorAmount(tile.Key);
            if (currTilesAmount > maxTile.amount)
                maxTile = (tile.Key, currTilesAmount);
        }

        // Try to destroy tiles since no movement happend
        if (maxTile.pos != null &&
            maxTile.amount >= minTilesToDestroy)
        {
            model.DestroyTiles(maxTile.pos.Value, maxTile.amount);
            return;
        }

        CheckPlayerSoftLock();
    }

    /// <summary>
    /// Checks does player in soft lock and if so then 
    /// invoke <see cref="GameEvents.OnPlayerSoftLock"/>
    /// </summary>
    /// <remarks>Soft lock - when player have 
    /// no places to move tiles</remarks>
    private void CheckPlayerSoftLock()
    {
        foreach (var tile in model.Tiles)
        {
            if (tile.Value.Count == 1 && 
                tile.Value.First() == GameTileColor.BaseTile)
                return;
        }
        gameEvents.OnPlayerSoftLock?.Invoke();
    }

    /// <summary>
    /// Calculates does <paramref name="pos"/> have adjacent tile that 
    /// have top tile of the same color as <paramref name="pos"/> and 
    /// if so then return position of this adjacent tile
    /// </summary>
    /// <param name="pos">Position of tile to check for 
    /// adjacent tile with same top tile color</param>
    /// <remarks>If <paramref name="pos"/> have only 
    /// <see cref="GameTileColor.BaseTile"/> then 
    /// this function will return null</remarks>
    /// <param name="color">If not null then look for this 
    /// color at adjacent tiles of <paramref name="pos"/></param>
    /// <returns>Null if not found otherwise position 
    /// of found adjacent tile</returns>
    private Vector2Int? CheckForAdjacent(Vector2Int pos, GameTileColor? color = null)
    {
        if (model.Tiles[pos].Count == 0) return null;

        var targetColor = color ?? model.Tiles[pos].First();

        foreach (var direction in 
                    (pos.y % 2 == 0 ? 
                    evenHexaDirections : 
                    oddHexaDirections))
            if (model.GetTopTileColor(pos + direction) == targetColor)
                return pos + direction;

        return null;
    }

    /// <summary>
    /// Calculates amount of tiles on top of <paramref name="pos"/> 
    /// tiles stack that have same color
    /// </summary>
    /// <param name="pos">Position of tiles stack to calculate</param>
    /// <returns>Amount of tiles of the same color at <paramref name="pos"/></returns>
    private uint GetTopTilesOfSameColorAmount(Vector2Int pos)
    {
        uint result = 0;

        var realTilesAmount = model.Tiles[pos].Count; // 4
        var tilesAmount = model.GetColoredTilesAmount(pos); // 4
        var topTileColor = model.GetTopTileColor(pos); // Pink
        for (int i = 0; i < tilesAmount; i++)
        {
            if (model.Tiles[pos][realTilesAmount - 1 - i] == topTileColor)
                result++;
            else
                return result;
        }
        return result;
    }

    private void InitializeUpdater()
    {
        foreach (var tile in model.Tiles)
        {
            // Ignore spaces with base tile
            if (tile.Value[0] == GameTileColor.BaseTile)
                continue;

            playerTiles.Add(tile.Key);
        }
    }
}
