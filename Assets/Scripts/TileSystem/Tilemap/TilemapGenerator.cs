using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Tilemaps;
using Zenject;

public class TilemapGenerator : MonoBehaviour
{
    [Inject(Id = "InitializeTilemap")] Tilemap tilemap;
    [Inject] TilemapModel tilemapModel;
    [Inject] TilemapAnimationQueue animQueue;
    [Inject] GameEvents gameEvents;

    private void Start()
    {
        _ = InitializeTilemapModel();
    }

    private async Task InitializeTilemapModel()
    {
        foreach (var pair in GetAllGameTiles(tilemap))
        {
            Vector3Int position = pair.Key;
            GameTile tile = pair.Value;

            for (var i = 0; i < tile.tiles.Count; i++)
                tilemapModel.SpawnTiles(
                    new(position.x, position.y),
                    tile.tiles[i].Color,
                    amount: ((uint)tile.tiles[i].Amount),
                    initialization: true,
                    forceNoBaseTile: tile.withoutBaseTile);
        }
        gameEvents.OnTilemapModelInitialized?.Invoke();
        
        // Wait for all animations
        await UniTask.WaitUntil(() => !animQueue.HaveLockedTile());
        
        gameEvents.OnTilemapViewInitialized?.Invoke();
    }

    /// <summary>
    /// Retrieves all <see cref="GameTile"/> from <paramref name="tilemap"/>
    /// </summary>
    /// <param name="tilemap">Tilemap to retrieve all <see cref="GameTile"/> from</param>
    /// <returns><see cref="GameTile"/> from <paramref name="tilemap"/></returns>
    private IEnumerable<KeyValuePair<Vector3Int, GameTile>> GetAllGameTiles(Tilemap tilemap)
    {
        if (tilemap == null)
            yield break;

        BoundsInt bounds = tilemap.cellBounds;

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int position = new Vector3Int(x, y, 0);

                TileBase tileBase = tilemap.GetTile(position);

                if (tileBase is GameTile gameTile)
                    yield return new KeyValuePair<Vector3Int, GameTile>(position, gameTile);
            }
        }
    }
}