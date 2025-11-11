using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using Zenject;

public class PackshotHandler : MonoBehaviour
{
    [Inject] PackshotConfig config;
    
    [Inject] GameEvents gameEvents;
    [Inject] TilemapAnimationQueue animationQueue;
    [Inject(Id = "PackshotCanvas")] Canvas canvas;
    [Inject(Id = "PackshotCanvasGroup")] CanvasGroup canvasGroup;
    bool isActive = false;

    private void Start()
    {
        gameEvents.OnPlayerSoftLock.AddListener(async () => 
        {
            await UniTask.WaitUntil(() => !animationQueue.HaveLockedTile());
            await UniTask.WaitForSeconds(config.ShowDelay);
            Show();
        });
    }

    private void Update()
    {
        if (isActive && (Input.touchCount > 0 || Input.GetMouseButton(0)))
            OpenLink.FromURL("https://benice.games/");
    }

    private void Show()
    {
        if (isActive) return;
        isActive = true;
        canvas.gameObject.SetActive(true);
        canvasGroup.DOFade(1, config.ShowTime);
    }
}
