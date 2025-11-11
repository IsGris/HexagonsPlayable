using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ColorPrefabPair
{
    public GameTileColor Color;
    public GameObject Prefab;
}

[CreateAssetMenu(fileName = "NewTilemapConfig", menuName = "Configs/Tilemap Config")]
public class TilemapConfig : ScriptableObject
{
    [Tooltip("List of prefabs of colored tiles for each color")]
    public List<ColorPrefabPair> ColoredTiles;
    [Tooltip("Prefab of tile that is located at the very bottom")]
    public GameObject BaseTilePrefab;
    [Tooltip("List of all available tiles to spawn for player to control")]
    public List<GameTile> SpawnablePlayerTiles;

    [Header("Colored tile")]
    [Tooltip("Amount of height in units of colored tile")]
    public float ColoredTileHeight = 0.2f;
    
    [Header("Base tile")]
    [Tooltip("Amount of height in units of base tile")]
    public float BaseTileHeight = 0.2f;
    [Tooltip("How much seconds to highlight base tile")]
    public float BaseTileHighlightTime = 0.2f;

    [Header("All tiles")]
    [Tooltip("Amount of length of left/right in units of tile" +
        "(if watching on tile from top then this is taken " +
        "from vertical length from most left/most right border of tile)")]
    public float TileBorderLength = 0.2f;
    [Tooltip("Amount of width in units of tile" +
        "(if watching on tile from top then this is taken from horizontal length)")]
    public float TileWidth = 0.2f;
    [Tooltip("Amount of time to spawn one tile")]
    public float TileSpawnTime = 0.2f;

    [Header("Select effect")]
    [Tooltip("How much add Y to selected tile stack when it is selected")]
    public float SelectedTileHeightOffset = 0.1f;
    [Tooltip("Amount of time how long select animation will be playing")]
    public float SelectTime = 0.1f;

    [Header("Move effect")]
    [Tooltip("How much high will be tile when moving")]
    public float MoveHeight = 1f;
    [Tooltip("Amount of delay in seconds between " +
        "each tile move from one stack to another")]
    public float TimeBetweenTilesMove = 0.1f;
    [Tooltip("Amount of time in seconds to move one tile from one spot to another")]
    public float TimeToMoveTile = 0.2f;
    [Tooltip("How much multiply speed for each move that was made " +
        "before this move passed queue")]
    public float SpeedMultiplierPerMove = 0.3f;

    [Header("Destroy effect")]
    [Tooltip("Amount of between destroying multiple tiles")]
    public float TimeBetweenDestroy = 0.1f;
    [Tooltip("Amount of seconds to destroy one tile")]
    public float DestroyTileTime = 0.2f;
    [Tooltip("Delay between two bright hexagons to appear when last tile is destroyed")]
    public float DestroyLastTileDelay = 0.1f;
    [Tooltip("Amount of seconds to destroy each bright hexagon for last tile")]
    public float DestroyLastTileTime = 0.1f;
    [Tooltip("Amount of units to add to last tile localPosition.y " +
        "to get height(Y) of special destroy effects")]
    public float DestroyLastTileHeightOffset = 0.1f;
    [Tooltip("Scale of the bright hexagon in the last frame of destroying last tile")]
    public float DestroyLastTileEndSize = 0.18f;
    [Tooltip("Amount of width of hexagon needed for each scale. " +
        "X - Scale; Y - Width")]
    public AnimationCurve DestroyLastTileWidthPerScale;

    public GameObject GetPrefabFromTileColor(GameTileColor color)
    {
        foreach (ColorPrefabPair pair in ColoredTiles)
        {
            if (pair.Color == color)
                return pair.Prefab;
        }

        throw new NotImplementedException($"Prefab for {color} not found in ColoredTiles list in GameTileSettings");
    }
}
