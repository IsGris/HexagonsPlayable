using Cysharp.Threading.Tasks;
using DG.Tweening;
using R3;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using Zenject;

public class TilemapView : MonoBehaviour
{
    [Inject] DiContainer container;
    [Inject] TilemapConfig config;
    [Inject] TileSystemUtility utility;
    [Inject(Id = "TilesSpawn")] Transform tilesSpawn;
    [Inject] TilemapAnimationQueue animationQueue;

    /// <summary>
    /// Called every time tile stack moves from 
    /// old tile position to new tile position
    /// </summary>
    public Subject<(Vector2Int oldPos, Vector2Int newPos)> OnTileStackMove = new();

    /// <summary>
    /// Dictionary of all colored tiles at given coordinates
    /// </summary>
    /// <remarks>
    /// Z is starting from 0
    /// </remarks>
    private Dictionary<Vector3Int, TileElement> coloredTiles = new();
    private Dictionary<Vector2Int, TileBaseElement> baseTiles = new();

    /// <summary>
    /// Stack of tile which is selected right now
    /// </summary>
    private Vector2Int? selectedTileStack = null;
    private TileBaseElement highlightedBaseTile = null;

    /// <summary>
    /// The offset from the top tile's pivot to the actual world-space click position
    /// </summary>
    private Vector3 selectionOffset;

    public bool TileStackSelectable(Vector2Int stackPos)
    {
        var tiles = GetAllTilesInStack(stackPos);

        if (tiles.Count == 0 ||
            animationQueue.IsTileLocked(stackPos)) return false;
        foreach (var tile in tiles)
            if (!tile.IsSelectable())
                return false;

        return true;
    }

    /// <summary>
    /// Selects tile stack to interact with it
    /// </summary>
    /// <param name="stackPos">Tile position of stack</param>
    /// <param name="selectedPosition">World position where user pressed to select stack. 
    /// This will be used to move tile stack relative to this position</param>
    /// <returns>Task which completes when animation of stack select ends</returns>
    public async UniTask SelectTileStack(Vector2Int stackPos, Vector3 selectedPosition)
    {
        if (selectedTileStack == stackPos || 
            DoesHaveBaseTile(stackPos))
            return;
        else if (selectedTileStack != null)
            await UnselectTileStack().calculations;

        var tiles = GetAllTilesInStack(stackPos);

        selectedTileStack = stackPos;

        // Get the top tile's position
        TileElement topTile = tiles[tiles.Count - 1];
        Vector3 topTilePos = topTile.transform.position;
        // Calculate and store the offset from the tile's pivot to the world-space click position
        selectionOffset = new Vector3(
            topTilePos.x - selectedPosition.x,
            0, // We only care about the XZ plane for dragging
            topTilePos.z - selectedPosition.z
        );

        UpdateHighlightUnderSelectedTileStack();
        for (int i = 0; i < tiles.Count; i++)
        {
            if (i == tiles.Count - 1) // Wait for last tile to animate
                await tiles[i].SetSelectState(true);
            else // Select tile without waiting it's animation
                _ = tiles[i].SetSelectState(true);
        }
    }

    /// <summary>
    /// Unselects currently selected tile stack
    /// </summary>
    /// <returns>
    /// First value - calculations - completes when all calculations is completed
    /// Second value - animation - completes when animation is completed
    /// </returns>
    public (UniTask calculations, UniTask animation) UnselectTileStack()
    {
        if (selectedTileStack == null)
            return (UniTask.CompletedTask, UniTask.CompletedTask);
        var calculationsTcs = new UniTaskCompletionSource();
        var animationTcs = new UniTaskCompletionSource();

        _ = UniTask.Create(async () =>
        {
            var tiles = GetAllTilesInStack(selectedTileStack.Value);
            for (int i = 0; i < tiles.Count; i++)
            {
                // Last tile, make all internal changes before waiting for animation
                if (i == tiles.Count - 1)
                {
                    calculationsTcs.TrySetResult();
                    selectedTileStack = null;
                    selectionOffset = Vector3.zero; // Reset offset
                    UpdateHighlightUnderSelectedTileStack();
                    await tiles[i].SetSelectState(false);
                }
                // Set selected state without waiting animation
                else
                    _ = tiles[i].SetSelectState(false);
            }
            animationTcs.TrySetResult();
        });

        return (calculationsTcs.Task, animationTcs.Task);
    }

    /// <summary>
    /// Moves currently selected tile stack 
    /// to given <paramref name="newWorldPos"/>
    /// </summary>
    /// <param name="newWorldPos">New world position (X and Z)
    /// of the cursor</param>
    public void MoveSelectedTileStack(Vector2 newWorldPos)
    {
        if (!selectedTileStack.HasValue) return;

        // Calculate the new position for the tile's *pivot* based on the cursor's new position
        // and the saved offset from when the tile was selected.
        Vector2 newTilePivotPos = new Vector2(
          newWorldPos.x + selectionOffset.x,
          newWorldPos.y + selectionOffset.z
        );

        var tiles = GetAllTilesInStack(selectedTileStack.Value);
        foreach (var tile in tiles)
            tile.MoveSelectedTileTo(newTilePivotPos);

        UpdateHighlightUnderSelectedTileStack();
    }

    /// <summary>
    /// Tries to place selected stack of tiles 
    /// to base tile that is below this stack
    /// </summary>
    /// <remarks>
    /// If below this stack base tile already have stack of tiles 
    /// or don't have base tile at all then this function 
    /// will only invoke <see cref="UnselectTileStack"/>
    /// </remarks>
    /// <returns>Task which completes when animation completes</returns>
    public async UniTask PerformSelectedMove()
    {
        if (!selectedTileStack.HasValue) return;

        var targetTile = GetTilePositionUnderSelected();
        // Already have tiles at this tile position
        if (GetAmountOfTiles(targetTile) != 0 || (!DoesHaveBaseTile(targetTile)))
        {
            await UnselectTileStack();
            return;
        }

        OnTileStackMove.OnNext((selectedTileStack.Value, targetTile));
        
        var tiles = GetAllTilesInStack(selectedTileStack.Value);
        var oldTilePos = selectedTileStack.Value;
        selectedTileStack = null;
        UpdateHighlightUnderSelectedTileStack();

        for (int i = 0; i < tiles.Count; i++)
        {
            coloredTiles[new(targetTile.x, targetTile.y, i)]
              = coloredTiles[new(oldTilePos.x, oldTilePos.y, i)];
            coloredTiles.Remove(new(oldTilePos.x, oldTilePos.y, i));

            if (i == tiles.Count - 1)
                await tiles[i].SimpleMoveTo(new(targetTile.x, targetTile.y, i), 
                    config.SelectTime);
            else
                _ = tiles[i].SimpleMoveTo(new(targetTile.x, targetTile.y, i),
                    config.SelectTime);
        }
    }

    public async UniTask SpawnTile(
        Vector2Int tilePos, 
        GameTileColor color, 
        uint amount, 
        float timeMultiplier)
    {
        if (color == GameTileColor.BaseTile)
        {
            baseTiles[tilePos] = container.InstantiatePrefabForComponent<TileBaseElement>(
              config.BaseTilePrefab,
              tilesSpawn);
            var oldScale = baseTiles[tilePos].transform.localScale;
            baseTiles[tilePos].transform.localScale = Vector3.zero;
            baseTiles[tilePos].transform.localPosition =
              utility.TilePositionToWorldUnits(new(tilePos.x, tilePos.y, -1));
            baseTiles[tilePos].gameObject.name = 
                $"{baseTiles[tilePos].name}({tilePos.x};{tilePos.y})";
            await baseTiles[tilePos].transform.DOScale(oldScale, 
                config.TileSpawnTime * timeMultiplier);
        }
        else
        {
            var tilesAmount = GetAmountOfTiles(tilePos);
            for (int i = 0; i < amount; i++)
            {
                var currZ = tilesAmount + i;
                var coloredTile = container.InstantiatePrefabForComponent<TileElement>(
                  config.GetPrefabFromTileColor(color),
                  tilesSpawn);
                var currTilePos = new Vector3Int(tilePos.x, tilePos.y, currZ);
                var oldScale = coloredTile.transform.localScale;
                coloredTile.transform.localScale = Vector3.zero;
                coloredTile.transform.localPosition =
                  utility.TilePositionToWorldUnits(currTilePos);
                coloredTile.gameObject.name = $"{coloredTile.gameObject.name}" +
                  $"({currTilePos})";

                coloredTiles[currTilePos] = coloredTile;
                coloredTile.Initialize(currTilePos);

                if (i == (amount - 1))
                    await coloredTile.transform.DOScale(oldScale, 
                        config.TileSpawnTime * timeMultiplier);
                else
                    _ = coloredTile.transform.DOScale(oldScale, 
                        config.TileSpawnTime * timeMultiplier);
            }
        }
    }

    public async UniTask MoveTile(
      Vector2Int oldPos,
      Vector2Int newPos,
      uint amount,
      bool withReverse, 
      float timeMultiplier)
    {
        var oldPosTilesAmount = GetAmountOfTiles(oldPos);
        Assert.IsTrue(oldPosTilesAmount >= amount,
          $"Trying to move more tiles({amount}) " +
          $"than have on {oldPos} space({oldPosTilesAmount})");
        var newPosTilesAmount = GetAmountOfTiles(newPos);
        for (int i = 1; i <= amount; i++)
        {
            Vector3Int currTile;
            Vector3Int targetTile;
            UniTask moveTask;
            if (withReverse)
            {
                currTile = new(oldPos.x, oldPos.y, oldPosTilesAmount - i);
                targetTile = new(newPos.x, newPos.y, newPosTilesAmount + i - 1);
                moveTask = coloredTiles[currTile]
                  .MoveTo(
                    newTilePos: targetTile);
            } else
            {
                currTile = new(oldPos.x, oldPos.y, oldPosTilesAmount - i);
                targetTile = new(newPos.x, newPos.y, newPosTilesAmount + ((int)amount) - i);
                moveTask = coloredTiles[currTile]
                  .SimpleMoveTo(
                    newTilePos: targetTile,
                    config.TimeToMoveTile * timeMultiplier);

            }

            coloredTiles[targetTile]
                  = coloredTiles[currTile];
            coloredTiles.Remove(currTile);
            if (i == amount)
                await moveTask;
            else
                await UniTask.WaitForSeconds(config.TimeBetweenTilesMove);
        }
    }

    public async UniTask DestroyTile(
      Vector2Int tilePos,
      uint amount, 
      float timeMultiplier)
    {
        var tilesAmount = GetAmountOfTiles(tilePos);
        for (int i = 0; i < amount; i++)
        {
            var currZ = tilesAmount - 1 - i;

            if (i == amount - 1) // Check does destroying last tile
            {
                // Destroy and wait for full destroy
                if (currZ == 0)
                    await coloredTiles[new(tilePos.x, tilePos.y, currZ)]
                      .DestroySpecialEffect(
                        config.DestroyTileTime * timeMultiplier, 
                        config.DestroyLastTileDelay * timeMultiplier, 
                        config.DestroyLastTileTime * timeMultiplier);
                else
                    await coloredTiles[new(tilePos.x, tilePos.y, currZ)]
                      .DestroyEffect(config.DestroyTileTime * timeMultiplier);
            }
            else // Destroy and wait for delay to destroy next
            {
                _ = coloredTiles[new(tilePos.x, tilePos.y, currZ)]
                  .DestroyEffect(config.DestroyTileTime * timeMultiplier);
                await UniTask.WaitForSeconds(config.TimeBetweenDestroy);
            }

            coloredTiles.Remove(new(tilePos.x, tilePos.y, currZ));
        }
    }

    /// <summary>
    /// Returns <see cref="TileElement"/> that is 
    /// on top of given <paramref name="stackPos"/>
    /// </summary>
    /// <param name="stackPos">Position of stack 
    /// from which we are trying to get top tile</param>
    /// <returns><see cref="TileElement"/> if stack have 
    /// tiles otherwise <see cref="null"/></returns>
    public TileElement GetTopTileOfStack(Vector2Int stackPos)
    {
        var tilesAmount = GetAmountOfTiles(stackPos);
        if (tilesAmount == 0)
            return null;
        else
            return coloredTiles[new(stackPos.x, stackPos.y, tilesAmount - 1)];
    }

    private int GetAmountOfTiles(Vector2Int pos)
    {
        int currZ = 0;
        while (coloredTiles.ContainsKey(new(pos.x, pos.y, currZ)))
            currZ++;

        return currZ;
    }

    /// <summary>
    /// Find position of tile that is under <see cref="selectedTileStack"/>
    /// </summary>
    /// <returns>Position of tile that is under <see cref="selectedTileStack"/> 
    /// in tilemap coordinate space</returns>
    /// <exception cref="AssertionException">Thrown 
    /// if <see cref="selectedTileStack"/> is null</exception>
    private Vector2Int GetTilePositionUnderSelected()
    {
        Assert.IsTrue(selectedTileStack.HasValue);

        var firstTile = 
            coloredTiles[
                new(
                    selectedTileStack.Value.x,
                    selectedTileStack.Value.y,
                    0)];

        return utility.GetNearestTilePosition(firstTile.transform.position);
    }

    /// <summary>
    /// Checks does <paramref name="pos"/> 
    /// have base tile
    /// </summary>
    /// <param name="pos">Position in tilemap 
    /// coordinate system to check for base tile</param>
    /// <returns>True if have base tile otherwise false</returns>
    private bool DoesHaveBaseTile(Vector2Int pos) =>
        baseTiles.ContainsKey(pos);

    /// <summary>
    /// Returns all <see cref="TileElement"/> which is located at <paramref name="stackPos"/>
    /// </summary>
    /// <param name="stackPos">Position of stack of tiles</param>
    /// <returns>List of <see cref="TileElement"/> inside stack
    /// (order from lowest to highest)</returns>
    private List<TileElement> GetAllTilesInStack(Vector2Int stackPos)
    {
        var tilesAmount = GetAmountOfTiles(stackPos);
        List<TileElement> result = new();
        for (int i = 0; i < tilesAmount; i++)
            result.Add(coloredTiles[new(stackPos.x, stackPos.y, i)]);
        return result;
    }

    /// <summary>
    /// Updates highlight effect of base tile that 
    /// is under <see cref="selectedTileStack"/>
    /// </summary>
    private void UpdateHighlightUnderSelectedTileStack()
    {
        // Clear highlight
        highlightedBaseTile?.Unhighlight();
        highlightedBaseTile = null;
        
        // Make new highlight
        if (selectedTileStack.HasValue)
        {
            var highlightPos = GetTilePositionUnderSelected();
            if (baseTiles.ContainsKey(highlightPos))
            {
                baseTiles[highlightPos].Highlight();
                highlightedBaseTile = baseTiles[highlightPos];
            }
        }
    }
}