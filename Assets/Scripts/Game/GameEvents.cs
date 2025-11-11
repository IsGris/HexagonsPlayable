using UnityEngine;
using UnityEngine.Events;

public class GameEvents : MonoBehaviour
{
    public UnityEvent OnTilemapModelInitialized;
    public UnityEvent OnTilemapViewInitialized;
    // Calls when player have no places to move tiles
    public UnityEvent OnPlayerSoftLock;
}
