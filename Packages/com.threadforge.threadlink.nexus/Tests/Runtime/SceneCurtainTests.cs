namespace Threadforge.Threadlink.Tests
{
    using Cysharp.Threading.Tasks;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Threading;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;

    public sealed class SceneCurtainTests
    {
        [Test]
        public void CancelledInstantFadeLeavesCoverageUntouched()
        {
            using var curtain = new FadeCurtain(0);
            var close = curtain.CloseAsync(default, new CancellationToken(true));
            Assert.Catch<OperationCanceledException>(() => close.GetAwaiter().GetResult());
            Assert.That(curtain.Coverage, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => new FadeCurtain(float.PositiveInfinity));
        }

        private sealed class RecordingCurtain : ISceneCurtain
        {
            internal readonly List<string> Heard;

            internal RecordingCurtain(List<string> heard) => Heard = heard;

            public UniTask CloseAsync(SceneTransitionStarted transition, CancellationToken token)
            {
                Heard.Add("closed");
                return UniTask.CompletedTask;
            }

            public UniTask OpenAsync(CancellationToken token)
            {
                Heard.Add("opened");
                return UniTask.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator TheCurtainClosesBeforeLoadingAndOpensAgainWhenATransitionFails()
        {
            var runtime = Threadlink.DeployIsolated(typeof(Iris), typeof(Nexus));
            try
            {
                var heard = new List<string>();
                Iris.Subscribe<SceneTransitionStarted>(e => heard.Add("started"));
                Iris.Subscribe<SceneTransitionFailed>(e => heard.Add("failed"));
                var curtain = Nexus.UseCurtain(new RecordingCurtain(heard));
                Assert.That(() => Nexus.UseCurtain(new RecordingCurtain(heard)), Throws.InvalidOperationException, "One curtain at a time.");

                // An ID that no Content mapping holds: the transition fails after the curtain closes.
                var transition = Nexus.LoadAsync(new ContentSceneId(int.MaxValue - 9));
                var awaiter = transition.GetAwaiter();
                while (!awaiter.IsCompleted)
                    yield return null;
                Assert.That(() => awaiter.GetResult(), Throws.Exception);
                Assert.That(heard, Is.EqualTo(new[] { "started", "closed", "opened", "failed" }));

                curtain.Dispose();
                heard.Clear();
                transition = Nexus.LoadAsync(new ContentSceneId(int.MaxValue - 9));
                awaiter = transition.GetAwaiter();
                while (!awaiter.IsCompleted)
                    yield return null;
                Assert.That(() => awaiter.GetResult(), Throws.Exception);
                Assert.That(heard, Is.EqualTo(new[] { "started", "failed" }), "A removed curtain takes no part.");
            }
            finally
            {
                runtime.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator AFadeCurtainCoversAndUncoversTheScreen()
        {
            var curtain = new FadeCurtain(0.05f, 0.05f, Color.black);
            try
            {
                Assert.That(curtain.Coverage, Is.Zero);
                var closing = curtain.CloseAsync(default, CancellationToken.None).GetAwaiter();
                while (!closing.IsCompleted)
                    yield return null;
                closing.GetResult();
                Assert.That(curtain.Coverage, Is.EqualTo(1f));

                var opening = curtain.OpenAsync(CancellationToken.None).GetAwaiter();
                while (!opening.IsCompleted)
                    yield return null;
                opening.GetResult();
                Assert.That(curtain.Coverage, Is.Zero);

                var instant = new FadeCurtain(0f);
                var cover = instant.CloseAsync(default, CancellationToken.None).GetAwaiter();
                Assert.That(cover.IsCompleted, Is.True, "A zero-length fade covers at once.");
                Assert.That(instant.Coverage, Is.EqualTo(1f));
                instant.Dispose();
                Assert.That(() => new FadeCurtain(-1f), Throws.InstanceOf<ArgumentOutOfRangeException>());
            }
            finally
            {
                curtain.Dispose();
            }
        }
    }
}
