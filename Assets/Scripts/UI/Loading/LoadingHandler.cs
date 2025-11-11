using DG.Tweening;
using UnityEngine;
using Zenject;

public class LoadingHandler : MonoBehaviour
{
    [Inject] GameEvents gameEvents;
    [Inject] LoadingConfig config;
    [Inject(Id = "LoadingCanvasGroup")] CanvasGroup canvasGroup;

    private void Start()
    {
        gameEvents.OnTilemapViewInitialized.AddListener(Hide);
    }

    void Hide() =>
        _ = canvasGroup.DOFade(0, config.HideTime);
}
