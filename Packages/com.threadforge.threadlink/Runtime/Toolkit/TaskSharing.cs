namespace Threadforge.Threadlink
{
    using Cysharp.Threading.Tasks;
    using System;

    /// <summary>
    /// Shares one task between any number of awaiters. UniTask's <c>Preserve()</c> memoizes only a task that has already
    /// completed: while the task is pending it forwards every awaiter to the one underlying source, and a source that
    /// accepts a single continuation, such as an <c>async UniTask</c> method, throws "Already continuation registered"
    /// on the second. <see cref="Share(UniTask)"/> returns a task backed by a completion source instead, which any number
    /// of awaiters may await, before or after it completes. It allocates one completion source while the task is pending.
    /// </summary>
    public static class TaskSharing
    {
        /// <summary>A task that completes, fails or is cancelled with <paramref name="task"/>, and that every caller may await.</summary>
        public static UniTask Share(this UniTask task)
        {
            if (task.Status.IsCompleted())
                return task.Preserve();
            var shared = new UniTaskCompletionSource();
            Forward(task, shared).Forget();
            return shared.Task;
        }

        /// <summary>A task with <paramref name="task"/>'s result, failure or cancellation, which every caller may await.</summary>
        public static UniTask<T> Share<T>(this UniTask<T> task)
        {
            if (task.Status.IsCompleted())
                return task.Preserve();
            var shared = new UniTaskCompletionSource<T>();
            Forward(task, shared).Forget();
            return shared.Task;
        }

        private static async UniTaskVoid Forward(UniTask task, UniTaskCompletionSource shared)
        {
            try
            {
                await task;
                shared.TrySetResult();
            }
            catch (OperationCanceledException cancelled)
            {
                shared.TrySetCanceled(cancelled.CancellationToken);
            }
            catch (Exception error)
            {
                shared.TrySetException(error);
            }
        }

        private static async UniTaskVoid Forward<T>(UniTask<T> task, UniTaskCompletionSource<T> shared)
        {
            try
            {
                shared.TrySetResult(await task);
            }
            catch (OperationCanceledException cancelled)
            {
                shared.TrySetCanceled(cancelled.CancellationToken);
            }
            catch (Exception error)
            {
                shared.TrySetException(error);
            }
        }
    }
}
