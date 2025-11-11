using UnityEngine;

[CreateAssetMenu(fileName = "NewLoadingConfig", menuName = "Configs/Loading Config")]
public class LoadingConfig : ScriptableObject
{
    [Tooltip("Amount of time to hide loading screen")]
    public float HideTime = 0.2f;
}
