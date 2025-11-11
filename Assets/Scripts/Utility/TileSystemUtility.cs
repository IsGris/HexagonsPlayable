using System;
using UnityEngine;
using Zenject;

public class TileSystemUtility : MonoBehaviour
{
    [Inject(Id = "TilesSpawn")] Transform tilesSpawn;
    [Inject] TilemapConfig config;

    /// <summary>
    /// Calculates nearest tile position to <paramref name="worldPos"/>
    /// </summary>
    /// <param name="worldPos">World position 
    /// to calculate nearest tile positiom(X and Z)</param>
    /// <returns>Coordinate of nearest tile position</returns>
    public Vector2Int GetNearestTilePosition(Vector3 worldPos)
    {
        // get local coordinates relative to the tile spawn point
        Vector3 localPos = tilesSpawn.InverseTransformPoint(worldPos);

        // convert "pixel" (world) coordinates to fractional axial coordinates
        // this is the inverse matrix for axial -> world transformation
        float r_f = localPos.z / (config.TileBorderLength * 1.5f);
        float q_f = (localPos.x - r_f * (config.TileWidth / 2f)) / config.TileWidth;

        // convert fractional axial (q, r) to fractional cubic (x, y, z)
        Vector3 fracCube = new Vector3(
            q_f,
            -q_f - r_f,
            r_f
        );

        // round fractional cubic coordinates to integers (maintaining x+y+z=0)
        Vector3Int cube = HexRound(fracCube);

        // convert integer cubic coordinates to "odd-q" (vertical) offset
        return CubeToOddQ(cube);
    }

    /// <summary>
    /// Rounds fractional cubic coordinates to the nearest integers,
    /// maintaining the constraint x+y+z=0
    /// </summary>
    private Vector3Int HexRound(Vector3 frac)
    {
        int rx = Mathf.RoundToInt(frac.x);
        int ry = Mathf.RoundToInt(frac.y);
        int rz = Mathf.RoundToInt(frac.z);

        float x_diff = Mathf.Abs(rx - frac.x);
        float y_diff = Mathf.Abs(ry - frac.y);
        float z_diff = Mathf.Abs(rz - frac.z);

        // Reset the component with the largest error
        // to satisfy the condition x+y+z=0
        if (x_diff > y_diff && x_diff > z_diff)
        {
            rx = -ry - rz;
        }
        else if (y_diff > z_diff)
        {
            ry = -rx - rz;
        }
        else
        {
            rz = -rx - ry;
        }

        return new Vector3Int(rx, ry, rz);
    }

    /// <summary>
    /// Converts integer cubic coordinates to "odd-q" (vertical layout) offset
    /// (col, row) -> (Vector2Int.x, Vector2Int.y)
    /// </summary>
    private Vector2Int CubeToOddQ(Vector3Int cube)
    {
        // cube.x is the axial 'q'
        // cube.z is the axial 'r'
        int col = cube.x + (cube.z - (cube.z & 1)) / 2;
        int row = cube.z;
        return new Vector2Int(col, row);
    }


    /// <summary>
    /// Calculates where tile position should be at 
    /// based on <paramref name="tilePos"/> and <see cref="config"/>
    /// </summary>
    /// <remarks><paramref name="tilePos"/> Z coordinate -1 
    /// is always used for base tiles and couldn't be lower than -1</remarks>
    /// <param name="tilePos">Position of tile to calculate</param>
    /// <returns>Local position where tile should be at in world</returns>
    public Vector3 TilePositionToWorldUnits(Vector3Int tilePos)
    {
        Vector3 result = new();
        result.z = 
            config.TileBorderLength
            * 1.5f
            * tilePos.y;
        result.x =
            config.TileWidth
            * tilePos.x;

        if (Convert.ToBoolean(tilePos.y % 2))
            result.x +=
                config.TileWidth
                / 2;

        if (tilePos.z != -1)
            result.y =
                config.BaseTileHeight +
                config.ColoredTileHeight * tilePos.z;

        return tilesSpawn.TransformPoint(result);
    }
}