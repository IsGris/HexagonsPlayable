using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

/// <summary>
/// Helper class to manage animation queues
/// </summary>
public class TilemapAnimationQueue : MonoBehaviour
{
    public enum Type
    {
        Spawn,
        Move,
        Destroy
    }

    private Dictionary<Vector2Int,
            LinkedList<
                (uint queuePlace, Type animType, Guid actionId)
            >
        > animationQueue = new();
    private object animationQueueLock = new();

    private int activeMoveAnimationCount = 0;

    /// <summary>
    /// Returns true if there are at
    /// least one tile in animation
    /// </summary>
    public bool HaveLockedTile()
    {
        lock (animationQueueLock)
            return animationQueue.Count > 0;
    }

    /// <summary>
    /// Checks does tile is in animation
    /// or waiting in queue to be animated
    /// </summary>
    public bool IsTileLocked(Vector2Int tilePos)
    {
        lock (animationQueueLock)
            return animationQueue.TryGetValue(tilePos, out var queue) && queue.Count > 0;
    }

    /// <summary>
    /// Checks for a deadlock situation
    /// This is called when a destroy animation is ready to play,
    /// but activeMoveAnimationCount > 0
    /// It checks if all currently active move animations are part of
    /// the same action (blockedMoveActionId) that is waiting right behind this destroy
    /// </summary>
    /// <param name="blockedMoveActionId">ActionId of the move
    /// task that is blocked by the current destroy task</param>
    /// <remarks>This method MUST be called from within a lock (animationQueueLock) block</remarks>
    private bool IsDeadlocked(Guid blockedMoveActionId)
    {
        int movesFromBlockedAction = 0;

        foreach (var queue in animationQueue.Values)
        {
            if (queue.Count > 0)
            {
                var (queuePlace, animType, actionId) = queue.First.Value;

                if (animType == Type.Move)
                {
                    if (actionId == blockedMoveActionId)
                        movesFromBlockedAction++;
                    else
                        return false;
                }
            }
        }

        return activeMoveAnimationCount > 0 && activeMoveAnimationCount == movesFromBlockedAction;
    }


    /// <summary>
    /// Adds <paramref name="tilePositions"/> in animation queue
    /// and returns tasks which is waiting for all <paramref name="tilePositions"/>
    /// in animation queue to be ready to animate
    /// </summary>
    public List<UniTask> StartTileAnimation(
        out uint queuePlace,
        Type animType,
        params Vector2Int[] tilePositions)
    {
        queuePlace = 0;
        if (tilePositions == null || tilePositions.Length == 0)
            return new List<UniTask>();

        var waitingTasks = new List<UniTask>(tilePositions.Length);

        Guid actionId = Guid.NewGuid();

        lock (animationQueueLock)
        {
            foreach (var tilePos in tilePositions)
            {
                uint currentQueuePlace = 0;

                if (!animationQueue.TryGetValue(tilePos, out var queue))
                {
                    queue = new();
                    animationQueue[tilePos] = queue;
                }
                else if (queue.Count > 0)
                    currentQueuePlace = queue.Last.Value.queuePlace + 1;

                queuePlace = currentQueuePlace;

                queue.AddLast((currentQueuePlace, animType, actionId));

                var waitTask = UniTask.WaitUntil(() =>
                {
                    lock (animationQueueLock)
                    {
                        if (animationQueue.TryGetValue(tilePos, out var currentQueue))
                        {
                            if (currentQueue.Count == 0 || 
                                currentQueue.First.Value.queuePlace != currentQueuePlace)
                                return false;

                            var (currentPlace, currentType, currentActionId) = currentQueue.First.Value;

                            if (currentType == Type.Destroy)
                            {
                                if (activeMoveAnimationCount == 0)
                                    return true;

                                if (currentQueue.Count > 1)
                                {
                                    var nextInQueue = currentQueue.First.Next.Value;

                                    if (nextInQueue.animType == Type.Move && 
                                        IsDeadlocked(nextInQueue.actionId))
                                        return true;
                                }

                                return false;
                            }

                            return true;
                        }
                        return true;
                    }
                });

                if (animType == Type.Move && currentQueuePlace == 0)
                    activeMoveAnimationCount++;

                waitingTasks.Add(waitTask);
            }
        }
        return waitingTasks;
    }

    /// <summary>
    /// Makes all current animations in all
    /// <paramref name="tilePositions"/> end
    /// </summary>
    /// <param name="tilePositions">
    /// All tile positions to end animations</param>
    public void EndTileAnimation(params Vector2Int[] tilePositions)
    {
        if (tilePositions == null || tilePositions.Length == 0) return;

        lock (animationQueueLock)
        {
            foreach (var tilePos in tilePositions)
            {
                Assert.IsTrue(animationQueue.ContainsKey(tilePos),
                    $"Attempting to end animation for {tilePos}, but it was not in the queue.");
                if (animationQueue.TryGetValue(tilePos, out var queue))
                {
                    Assert.IsTrue(queue.Count > 0,
                        $"Queue for {tilePos} is empty, but EndTileAnimation was called.");

                    var (finishedPlace, finishedAnimType, finishedActionId) = queue.First.Value;

                    queue.RemoveFirst();

                    if (finishedAnimType == Type.Move)
                        activeMoveAnimationCount--;

                    if (queue.Count == 0)
                        animationQueue.Remove(tilePos);
                    else if (queue.First.Value.animType == Type.Move)
                        activeMoveAnimationCount++;
                }
            }
        }
    }
}
