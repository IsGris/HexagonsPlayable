using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class BasicTutorial : MonoBehaviour
{
    [Inject] Camera _camera;
    [Inject] GameEvents gameEvents;
    [Inject] BasicTutorialConfig config;
    [Inject(Id = "HandImage")] Image hand;
    [Inject(Id = "GhostTileStack")] GameObject tileStack;

    bool handPressed = false;
    [SerializeField] bool showTutorial = true;
    private CancellationTokenSource tutorialCts = new();

    const string HAND_ROTATE_TWEEN_ID = "HandRotation";

    void Start()
    {
        if (showTutorial)
        {
            gameEvents.OnTilemapViewInitialized
                .AddListener(() => UniTask.Void(async () =>
                {
                    await UniTask.Delay(System.TimeSpan.FromSeconds(config.TutorialDelay), 
                        cancellationToken: tutorialCts.Token);
                    if (tutorialCts.Token.IsCancellationRequested) return;

                    StartTutorialCycle(tutorialCts.Token).Forget();

                    WatchForUserInput(tutorialCts.Token).Forget();
                }));
        }
        else
            _ = HideHand(0);
    }

    private void OnDestroy()
    {
        tutorialCts?.Cancel();
        tutorialCts?.Dispose();
    }

    private async UniTaskVoid WatchForUserInput(CancellationToken token)
    {
        // Stop tutorial on first input
        while (!token.IsCancellationRequested && 
            Input.GetMouseButton(0) == false && 
            Input.touchCount == 0)
            await UniTask.WaitForEndOfFrame(token);

        if (token.IsCancellationRequested) return;

        CancelTutorial();
    }

    private void CancelTutorial()
    {
        if (tutorialCts == null || tutorialCts.IsCancellationRequested) return;

        showTutorial = false;

        tutorialCts.Cancel();
    }
    private async UniTaskVoid StartTutorialCycle(CancellationToken token = default)
    {
        try
        {
            if (token.IsCancellationRequested) return;

            _ = ShowHand(config.MoveHandTime / 2f).AttachExternalCancellation(token);

            await MoveHand(
                _camera.WorldToScreenPoint(config.StartHandPressLocation),
                config.MoveHandTime / 2f)
                .AttachExternalCancellation(token);

            if (token.IsCancellationRequested) return;

            while (!token.IsCancellationRequested)
            {
                await PressHand().AttachExternalCancellation(token);
                if (token.IsCancellationRequested) break;

                await MoveTileStack(
                    config.StartGhostTileStackLocation,
                    0).AttachExternalCancellation(token);

                ShowTileStack();

                _ = MoveTileStack(
                    config.EndGhostTileStackLocation,
                    config.MoveHandTime).AttachExternalCancellation(token);

                await MoveHand(_camera.WorldToScreenPoint(config.EndHandPressLocation),
                    config.MoveHandTime).AttachExternalCancellation(token);
                if (token.IsCancellationRequested) break;

                HideTileStack();

                await UnpressHand().AttachExternalCancellation(token);
                if (token.IsCancellationRequested) break;

                await MoveHand(_camera.WorldToScreenPoint(config.StartHandPressLocation),
                    config.MoveHandTime).AttachExternalCancellation(token);
            }
        } finally
        {
            _ = HideHand(config.HideHandTime);
            Destroy(tileStack);
        }
    }

    private async UniTask MoveTileStack(
        Vector3 endLocation, 
        float time, 
        CancellationToken token = default) =>
        await tileStack.transform.DOMove(endLocation, time)
            .ToUniTask(TweenCancelBehaviour.Kill, token);

    private void ShowTileStack() =>
        tileStack.SetActive(true);
    private void HideTileStack() =>
        tileStack.SetActive(false);

    private async UniTask ShowHand(float time, CancellationToken token = default) =>
        await hand.DOColor(
            new Color(
                hand.color.r, 
                hand.color.g, 
                hand.color.b, 
                1), 
            time)
        .ToUniTask(TweenCancelBehaviour.Kill, token);
    private async UniTask HideHand(float time, CancellationToken token = default) =>
        await hand.DOColor(
            new Color(
                hand.color.r,
                hand.color.g,
                hand.color.b,
                0),
            time)
        .ToUniTask(TweenCancelBehaviour.Kill, token);

    private async UniTask PressHand(CancellationToken token = default)
    {
        if (handPressed) return;
        handPressed = true;

        DOTween.Kill(hand.transform, HAND_ROTATE_TWEEN_ID, true);

        await hand.transform.DOBlendableRotateBy(
            new Vector3(0, 0, config.PressedHandZ), 
            config.PressedHandTime)
            .SetId(HAND_ROTATE_TWEEN_ID)
            .ToUniTask(TweenCancelBehaviour.Kill, token);
    }
    private async UniTask UnpressHand(CancellationToken token = default)
    {
        if (!handPressed) return;
        handPressed = false;

        DOTween.Kill(hand.transform, HAND_ROTATE_TWEEN_ID, true);

        await hand.transform.DOBlendableRotateBy(
            new Vector3(0, 0, -config.PressedHandZ),
            config.PressedHandTime)
            .SetId(HAND_ROTATE_TWEEN_ID)
            .ToUniTask(TweenCancelBehaviour.Kill, token);
    }

    private async UniTask MoveHand(
        Vector3 endLocation, 
        float time, 
        CancellationToken token = default) =>
        await hand.transform
            .DOBlendableMoveBy(endLocation - hand.transform.position, time)
            .ToUniTask(TweenCancelBehaviour.Kill, token);
}
