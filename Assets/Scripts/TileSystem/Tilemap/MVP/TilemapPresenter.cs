using Cysharp.Threading.Tasks;
using R3;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Assertions;
using Zenject;

using AnimationTaskData =
    System.Tuple<
        TilemapAnimationQueue.Type/*type of animation to be played*/,
        UnityEngine.Vector2Int[]/*all tile positions that will be animated*/,
        System.Func<float, Cysharp.Threading.Tasks.UniTask>/*Action to call*/
    >;

public class TilemapPresenter : MonoBehaviour
{
    [Inject] TilemapModel tilemap;
    [Inject] TilemapView tilemapView;
    [Inject] TilemapConfig tilemapViewConfig;
    [Inject] TilemapAnimationQueue animationQueue;

    private void Awake()
    {
        // Make one subscription for all animation functions to use it
        // inside StartAnimationTask to prevent race conditions
        // This all is to makes sure that all event goes in right order
        // Using StartAnimationTask and StartTileAnimation
        tilemap.OnTilesSpawned
            // Convert this function to AnimationTaskData
            .Select((data) =>
                new AnimationTaskData(
                    TilemapAnimationQueue.Type.Spawn,
                    new[] { data.position },
                    async (timeMultiplier) => 
                        await HandleTileSpawnAnimation(data, 
                        // Make instant on initialization
                            (data.initialization ? 0 : timeMultiplier)))
                )
            // Merge with another animation functions and
            // make same conversion to AnimationTaskData            
            .Merge(
                tilemap.OnTilesMoved
                .Where((data) => !data.fromView)
                .Select((data) =>
                    new AnimationTaskData(
                        TilemapAnimationQueue.Type.Move,
                        new[] { data.oldPosition, data.newPosition },
                        async (timeMultiplier) => 
                            await HandleTileMoveAnimation(data, timeMultiplier))
                    )
                )
            .Merge(
                tilemap.OnTilesDestroyed
                .Select((data) =>
                    new AnimationTaskData(
                        TilemapAnimationQueue.Type.Destroy,
                        new[] { data.position },
                        async (timeMultiplier) => 
                            await HandleTileDestroyAnimation(data, timeMultiplier))
                    )
                )
            // Now every time some animation event is called we will place it in queue
            // and once it is in queue we can handle next event
            .SubscribeAwait(async (data, _) => await StartAnimationTask(data), AwaitOperation.Sequential);

        // Subscribe to view events to pass them to model
        tilemapView.OnTileStackMove.Subscribe((data) =>
            tilemap.MoveTilesCopy(
                data.oldPos,
                data.newPos,
                amount: ((uint)tilemap.GetColoredTilesAmount(data.oldPos)),
                fromView: true
                )
            );
    }

    /// <summary>
    /// Starts new awaitable task that will be completed when StartTileAnimation will handle queue start. 
    /// IMPORTANT: This function return task doesn't wait for queue, only for calculations of queue
    /// </summary>
    /// <param name="data">All data needed for creating animation task</param>
    /// <returns>Task that waits for completion of queue calculations for this animation function</returns>
    /// <seealso cref="AnimationTaskData"/>
    private UniTask StartAnimationTask(AnimationTaskData data)
    {
        float CalculateMoveTime(uint queuePlace) =>
            tilemapViewConfig.TimeToMoveTile *
                Mathf.Pow(1 - tilemapViewConfig.SpeedMultiplierPerMove,
                            queuePlace);

        var tcs = new UniTaskCompletionSource<bool>();

        _ = UniTask.Create(async () =>
        {
            // Calculate queue tasks
            var queueTasks = animationQueue
                                .StartTileAnimation(out uint queuePlace, 
                                                    animType: data.Item1, 
                                                    tilePositions: data.Item2);

            // Return result for calculations task
            tcs.TrySetResult(true);

            // Wait for queue
            await UniTask.WhenAll(queueTasks);

            // Animation calls
            await data.Item3.Invoke(
                    (data.Item1 == TilemapAnimationQueue.Type.Move) ? 
                    CalculateMoveTime(queuePlace) :
                    1);

            animationQueue.EndTileAnimation(data.Item2);
        });

        return tcs.Task;
    }

    private async UniTask HandleTileSpawnAnimation((
        Vector2Int tilePos, 
        GameTileColor color, 
        uint amount,
        bool initialization) data, 
        float timeMultipler) =>
            await tilemapView
                .SpawnTile(data.tilePos, data.color, data.amount, timeMultipler);

    private async UniTask HandleTileMoveAnimation((
        Vector2Int oldPos, 
        Vector2Int newPos, 
        bool withReverse,
        uint amount,
        bool fromView) data,
        float timeMultiplier) =>
            await tilemapView.MoveTile(
                data.oldPos, 
                data.newPos, 
                data.amount, 
                data.withReverse, 
                timeMultiplier);

    private async UniTask HandleTileDestroyAnimation((
        Vector2Int tilePos,
        uint amount) data,
        float timeMultiplier) =>
            await tilemapView.DestroyTile(data.tilePos, data.amount, timeMultiplier);
}
