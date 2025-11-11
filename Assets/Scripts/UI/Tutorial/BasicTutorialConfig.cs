using UnityEngine;

[CreateAssetMenu(fileName = "NewBasicTutorialConfig", menuName = "Configs/Basic Tutorial Config")]
public class BasicTutorialConfig : ScriptableObject
{
    [Tooltip("Amount of delay for tutorial to start showing itself")]
    public float TutorialDelay = 0.5f;

    [Header("Hand")]
    [Tooltip("Amount of time it takes for hand to go into press state")]
    public float PressedHandTime = 1;
    [Tooltip("Amount of time it takes for hand " +
        "to move from start to end press location")]
    public float MoveHandTime = 1;
    [Tooltip("Amount of time it takes to hide hand")]
    public float HideHandTime = 1;
    [Tooltip("Z rotation of hand when it's in pressed state")]
    public float PressedHandZ = 40;

    [Tooltip("Locaiton where hand will start pressing itself for tutorial")]
    public Vector3 StartHandPressLocation = new Vector3(-6.88f, 0.725f, 0);
    [Tooltip("Locaiton where hand will end pressing itself for tutorial")]
    public Vector3 EndHandPressLocation = new Vector3(0.86f, 0.725f, -1.5f);
    
    [Header("Ghost tile stack")]
    [Tooltip("Locaiton from where ghost tile stack will be start moving")]
    public Vector3 StartGhostTileStackLocation = new Vector3(-6.83f, 0.15f, 0);
    [Tooltip("Locaiton where ghost tile stack will end up")]
    public Vector3 EndGhostTileStackLocation = new Vector3(0.86f, 0.2f, -1.5f);
    [Tooltip("Alpha of ghost tile stack when it's visible")]
    public float GhostTileStackAlpha = 0.45f;
}
