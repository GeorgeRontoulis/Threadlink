namespace Threadforge.Threadlink.Tests
{
    using Cysharp.Threading.Tasks;
    using System;
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine.TestTools;

    public sealed class TaskSharingTests
    {
        private static async UniTask<int> SingleAwaiter(UniTaskCompletionSource<int> gate) => await gate.Task;

        private static async UniTask SingleAwaiter(UniTaskCompletionSource gate) => await gate.Task;

        private sealed class Outcome
        {
            internal bool Done;
            internal int Value;
            internal Exception Error;

            internal static Outcome Of(UniTask<int> task)
            {
                var outcome = new Outcome();
                outcome.Run(task).Forget();
                return outcome;
            }

            internal static Outcome Of(UniTask task)
            {
                var outcome = new Outcome();
                outcome.Run(task).Forget();
                return outcome;
            }

            private async UniTaskVoid Run(UniTask<int> task)
            {
                try
                {
                    Value = await task;
                }
                catch (Exception error)
                {
                    Error = error;
                }
                Done = true;
            }

            private async UniTaskVoid Run(UniTask task)
            {
                try
                {
                    await task;
                }
                catch (Exception error)
                {
                    Error = error;
                }
                Done = true;
            }
        }

        private static IEnumerator Until(Func<bool> done)
        {
            for (int i = 0; i < 120 && !done(); i++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator EveryAwaiterOfAPendingTaskGetsItsResult()
        {
            var gate = new UniTaskCompletionSource<int>();
            var shared = SingleAwaiter(gate).Share();
            var first = Outcome.Of(shared);
            var second = Outcome.Of(shared);
            yield return null;
            Assert.That(first.Done || second.Done, Is.False);
            gate.TrySetResult(7);
            yield return Until(() => first.Done && second.Done);
            Assert.That(first.Error, Is.Null);
            Assert.That(second.Error, Is.Null);
            Assert.That(first.Value, Is.EqualTo(7));
            Assert.That(second.Value, Is.EqualTo(7));
            Assert.That(shared.GetAwaiter().GetResult(), Is.EqualTo(7), "Awaitable again after completion.");
        }

        [UnityTest]
        public IEnumerator FailureAndCancellationReachEveryAwaiter()
        {
            var failing = new UniTaskCompletionSource();
            var failed = SingleAwaiter(failing).Share();
            var cancelling = new UniTaskCompletionSource();
            var cancelled = SingleAwaiter(cancelling).Share();
            var failures = new[] { Outcome.Of(failed), Outcome.Of(failed) };
            var cancellations = new[] { Outcome.Of(cancelled), Outcome.Of(cancelled) };
            yield return null;
            failing.TrySetException(new InvalidOperationException("failed"));
            cancelling.TrySetCanceled();
            yield return Until(() => failures[0].Done && failures[1].Done && cancellations[0].Done && cancellations[1].Done);
            foreach (var outcome in failures)
                Assert.That(outcome.Error, Is.TypeOf<InvalidOperationException>());
            foreach (var outcome in cancellations)
                Assert.That(outcome.Error, Is.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void ACompletedTaskIsSharedWithoutWaiting()
        {
            var shared = UniTask.FromResult(3).Share();
            Assert.That(shared.Status.IsCompletedSuccessfully(), Is.True);
            Assert.That(shared.GetAwaiter().GetResult(), Is.EqualTo(3));
            Assert.That(shared.GetAwaiter().GetResult(), Is.EqualTo(3));
        }
    }
}
