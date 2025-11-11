using UnityEngine;

[CreateAssetMenu(fileName = "NewPackshotConfig", menuName = "Configs/Packshot Config")]
public class PackshotConfig : ScriptableObject
{
    [Tooltip("Delay before showing packshot screen")]
    public float ShowDelay = 0.2f;
    [Tooltip("Amount of time to show packshot screen")]
    public float ShowTime = 0.2f;
}
