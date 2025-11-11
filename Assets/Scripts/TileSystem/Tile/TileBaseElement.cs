using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Splines;
using Zenject;

/// <summary>
/// Manager class for each base tile inside <see cref="TilemapModel"/>
/// </summary>
public class TileBaseElement : MonoBehaviour
{
    [Inject] TilemapConfig config;

    [Inject(Id = "PadMeshRenderer")] MeshRenderer padMeshRenderer;

    private MaterialPropertyBlock mPB;
    private float highlightProgress = 0f;
    private Tween highlightTween;

    public bool IsHighlighted { get; private set; } = false;

    private void Awake()
    {
        mPB = new MaterialPropertyBlock();
        padMeshRenderer.GetPropertyBlock(mPB);
    }

    public void Highlight()
    {
        if (IsHighlighted) return;
        IsHighlighted = true;

        highlightTween.Kill();

        highlightTween = DOTween.To(() => highlightProgress, x => highlightProgress = x, 1f, config.BaseTileHighlightTime)
            .OnUpdate(ApplyHighlightProgress)
            .SetEase(Ease.OutQuad)
            .SetId(this);

        ApplyHighlightProgress();
    }

    public void Unhighlight()
    {
        if (!IsHighlighted) return;

        IsHighlighted = false;

        highlightTween.Kill();

        highlightTween = DOTween.To(
                () => highlightProgress, 
                x => highlightProgress = x, 
                0f, 
                config.BaseTileHighlightTime)
            .OnUpdate(ApplyHighlightProgress)
            .SetEase(Ease.OutQuad)
            .SetId(this);

        ApplyHighlightProgress();
    }

    private void ApplyHighlightProgress()
    {
        mPB.SetFloat("_HighlightProgress", highlightProgress);
        padMeshRenderer.SetPropertyBlock(mPB);
    }
}
