using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public enum GameTileColor
{
    // Base tile is tile on which can be placed
    // all other colored tiles
    BaseTile, 
    Red,
    Green,
    Yellow,
    White,
    Pink,
    Blue,
    DarkBlue,
    Black
};

/// <summary>
/// Paired value of <see cref="GameTileColor"/> 
/// and amount of needed tiles of this color
/// </summary>
[Serializable]
public class GameTileColorAmountPair
{
    public GameTileColor Color;
    [Range(1, 20)] public int Amount;
}

[CreateAssetMenu(fileName = "NewGameTile", menuName = "Tiles/Game Tile")]
public class GameTile : Tile
{
    [Tooltip("If set to true, then this tile " +
        "wouldn't have base tile automatically")]
    public bool withoutBaseTile = false;
    
    public List<GameTileColorAmountPair> tiles;
    public List<GameTileColor> tilesColorList 
    {
        get
        {
            List<GameTileColor> result = new();
            foreach (var item in tiles)
                result.AddRange(Enumerable.Repeat(item.Color, item.Amount));
            return result;
        }
    }
}
