using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Splines;
using Zenject;

/// <summary>
/// Manager class for each tile inside <see cref="TilemapModel"/>
/// </summary>
public class TileElement : MonoBehaviour
{
    [Inject] TileSystemUtility utility;
    [Inject] TilemapConfig config;
    [Inject] TileSpecialDestroyEffect.Pool specialDestroyEffectPool;

    [Inject(Id = "MainMeshRenderer")] MeshRenderer mainMeshRenderer;

    public Vector3Int TilePosition { get; private set; }
    public bool IsSelected { get; private set; } = false;

    private HashSet<Guid> animations = new();
    private object animationsLock = new();

    private const string SELECT_TWEEN_ID = "MoveTileUsingSelect";


    public void Initialize(Vector3Int tilePosition)
    {
        TilePosition = tilePosition;
    }

    /// <summary>
    /// Set <see cref="IsSelectedGetter"/> state to 
    /// <paramref name="isSelected"/> with animation
    /// </summary>
    /// <param name="isSelected">new <see cref="IsSelectedGetter"/> state</param>
    /// <returns>Task which completes when animation is completed</returns>
    public async UniTask SetSelectState(bool isSelected)
    {
        if (isSelected == this.IsSelected)
            return;

        this.IsSelected = isSelected;

        await UniTask.SwitchToMainThread();
        var animId = StartAnimation();
        DOTween.Kill(transform, SELECT_TWEEN_ID);

        if (isSelected == true)
        {
            await transform.DOLocalMoveY
                (transform.localPosition.y + config.SelectedTileHeightOffset, 
                 config.SelectTime)
                .SetEase(Ease.OutCubic)
                .SetId(SELECT_TWEEN_ID);
        }
        else
        {
            await transform.DOMove
                (utility.TilePositionToWorldUnits(TilePosition),
                 config.SelectTime)
                .SetEase(Ease.OutCubic)
                .SetId(SELECT_TWEEN_ID);
        }
        StopAnimation(animId);
    }

    /// <summary>
    /// Moves this tile as <see cref="IsSelected"/> 
    /// to new <paramref name="pos"/>
    /// </summary>
    /// <remarks>Uses world coordinates</remarks>
    /// <param name="pos">New X and Y of this tile</param>
    public void MoveSelectedTileTo(Vector2 pos)
    {
        Assert.IsTrue(IsSelected);
        transform.position = new(pos.x, transform.position.y, pos.y);
    }

    /// <summary>
    /// Moves this tile to <paramref name="newTilePos"/> using animation
    /// </summary>
    /// <param name="newTilePos">New tile position in 
    /// tilemap coordinates system for this tile</param>
    /// <returns>Task that completes when move animation is completed</returns>
    public async UniTask MoveTo(Vector3Int newTilePos)
    {
        var animId = StartAnimation();
        DOTween.Kill(transform);

        // Current position of model(will be useful since transform.position
        // could be current position in animation, not real position)
        var currLogicPos = 
            transform.parent.InverseTransformPoint(
                utility.TilePositionToWorldUnits(TilePosition));
        var newPos = utility.TilePositionToWorldUnits(newTilePos);
        TilePosition = newTilePos;

        // Calculations

        // highest height point of animation
        float highestHeight = Mathf.Max(newPos.y, transform.localPosition.y) 
            + config.TileBorderLength;
        // middle point between local position and new position
        Vector3 midPoint = (transform.localPosition + newPos) / 2f;
        // middle point between midPoint and local position
        Vector3 localPosMidPoint = (transform.localPosition + midPoint) / 2f;
        // middle point between midPoint and new position
        Vector3 newPosMidPoint = (newPos + midPoint) / 2f;

        // calculate rotation for bezier spline
        short endYRot = 270;
        bool? isRight = null;
        bool? isUp = null;

        if (Mathf.Approximately(newPos.x, currLogicPos.x)) { }
        else if (newPos.x > currLogicPos.x)
            isRight = true;
        else if (newPos.x < currLogicPos.x)
            isRight = false;

        if (Mathf.Approximately(newPos.z, currLogicPos.z)) { }
        else if (newPos.z > currLogicPos.z)
            isUp = true;
        else if (newPos.z < currLogicPos.z)
            isUp = false;

        if (isRight != null && (isRight == isUp))
            endYRot = -30;
        else if (isRight != null && isUp != null && (isRight != isUp))
            endYRot = -150;
        else if (isUp != null && isRight == null)
            endYRot = -90;
        else if (isUp == null && isRight != null)
            endYRot = -270;

        // Animate

        Spline path = new(
                new BezierKnot[]
                {
                    new BezierKnot(
                        position: transform.localPosition,
                        tangentIn: Vector3.zero,
                        tangentOut: new Vector3(0, 0, -(Mathf.Abs(newPos.y - transform.position.y) * 1) - config.MoveHeight),
                        rotation: Quaternion.Euler(90, 270, 0)
                    ),
                    new BezierKnot(
                        position: newPos,
                        tangentIn: new Vector3(0, 0, -config.ColoredTileHeight * 3 - config.MoveHeight),
                        tangentOut: Vector3.zero,
                        rotation: Quaternion.Euler(90, endYRot, 0)
                )
            });

        await DOTween.To(
            getter: () => 0,
            setter: (float currTime) =>
            {
                transform.localPosition = path.EvaluatePosition(currTime);

                Vector3 tangent = path.EvaluateTangent(currTime);
                tangent.Normalize();
                Vector3 splineUp = path.EvaluateUpVector(currTime);

                Quaternion defaultRotation = Quaternion.LookRotation(tangent, splineUp);

                Quaternion fixRotation = Quaternion.Euler(-90, 0, 0);
                
                transform.rotation = defaultRotation * fixRotation;
            },
            endValue: 1,
            config.TimeToMoveTile)
            .SetEase(Ease.OutCubic);
        StopAnimation(animId);
    }

    /// <summary>
    /// Uses DOTween.Move to move this tile to 
    /// new place without complex animations
    /// </summary>
    /// <param name="newTilePos">New tile position in 
    /// tilemap coordinates system for this tile</param>
    /// <param name="time">Amount of time for animation</param>
    /// <returns>Task that completes when move animation 
    /// is completed</returns>
    public async UniTask SimpleMoveTo(Vector3Int newTilePos, float time)
    {
        var animId = StartAnimation();
        DOTween.Kill(transform);

        TilePosition = newTilePos;
        var newPos = utility.TilePositionToWorldUnits(newTilePos);

        await transform
            .DOMove(newPos, time)
            .SetEase(Ease.OutCubic);
        StopAnimation(animId);
    }

    /// <summary>
    /// Destroys this tile using animation
    /// </summary>
    /// <param name="withObjectDestroy">Does this gameobject should be 
    /// destroyed at the end of animation</param>
    /// <returns>Task that completes when destroy animation is completed</returns>
    public async UniTask DestroyEffect(float time, bool withObjectDestroy = true)
    {
        var animId = StartAnimation();
        await transform.DOScale(new Vector3(0, transform.localScale.y, 0), time);
        StopAnimation(animId);
        if (withObjectDestroy)
            Destroy(gameObject);
    }

    /// <inheritdoc cref="Destroy()"/>
    /// <remarks>Uses special effect instead of default one</remarks>
    public async UniTask DestroySpecialEffect(
        float destroyTileTime, 
        float delayBetweenHexagons, 
        float destroyHexagonTime)
    {
        var animId = StartAnimation();

        var specialDestroyEffect = specialDestroyEffectPool
            .Spawn(
                new Vector3(
                    transform.localPosition.x, 
                    transform.localPosition.y + config.DestroyLastTileHeightOffset,
                    transform.localPosition.z
                    )
                );
        var initialScale = transform.localScale;
        
        // Wait for default destroy
        await DestroyEffect(destroyTileTime, withObjectDestroy: false);

        // Revert destroy effect.
        // We want to only display animation.
        // Local scale needs to be != 0 to make next animations
        mainMeshRenderer.enabled = false;
        transform.localScale = initialScale;

        // Play special effect
        await specialDestroyEffect.Play(
            delayBetweenHexagons, 
            destroyHexagonTime);
        specialDestroyEffectPool.Despawn(specialDestroyEffect);

        StopAnimation(animId);
        Destroy(gameObject);
    }

    public bool IsSelectable() => !IsInAnimation();

    public bool IsInAnimation()
    {
        lock (animationsLock)
            return animations.Count > 0;
    }

    /// <summary>
    /// Starts animation in <see cref="animations"/> 
    /// with random <see cref="Guid"/>
    /// </summary>
    /// <returns><see cref="Guid"/> of animations 
    /// inside <see cref="animations"/></returns>
    private Guid StartAnimation()
    {
        var animationId = Guid.NewGuid();
        lock (animationsLock)
            animations.Add(animationId);
        return animationId;
    }

    /// <summary>
    /// Stops animation in <see cref="animations"/> 
    /// with given <paramref name="animationId"/>
    /// </summary>
    /// <param name="animationId">animations id 
    /// that should be stopped</param>
    private void StopAnimation(Guid animationId)
    {
        lock (animationsLock)
            animations.Remove(animationId);
    }
}
