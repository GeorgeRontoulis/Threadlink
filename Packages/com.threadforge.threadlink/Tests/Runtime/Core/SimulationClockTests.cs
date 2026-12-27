namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections.Generic;
    using NUnit.Framework;

    public sealed class SimulationClockTests
    {
        private sealed class Source : ISimulationTimeSource
        {
            public double Now;
            public bool Suspended;
            public Action OnRead;

            public bool TryGetTime(out double seconds)
            {
                seconds = Now;
                OnRead?.Invoke();
                return !Suspended;
            }
        }

        [Test]
        public void SimulationAndRealPlaytimeUseTheirOwnInputs()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var clock = Chronos.Simulation;
            var delivered = new List<SimulationStep>();
            using var listener = clock.Subscribe(delivered.Add);
            Iris.RunUpdate(0.25f, 0.5f);
            using (Chronos.Pause())
                Iris.RunUpdate(1, 1);
            Iris.RunUpdate(0, 0.5f);
            Chronos.CountsPlaytime = false;
            Iris.RunUpdate(0.125f);
            Assert.That(clock.Tick, Is.EqualTo(2));
            Assert.That(clock.Elapsed, Is.EqualTo(0.375));
            Assert.That(delivered.Count, Is.EqualTo(2));
            Assert.That(delivered[1].Elapsed, Is.EqualTo(clock.Elapsed));
            Assert.That(delivered[1].Tick, Is.EqualTo(clock.Tick));
            Assert.That(delivered[1].DeltaTime, Is.EqualTo(0.125f));
            Assert.That(delivered[1].IsExternal, Is.False);
            Assert.That(Chronos.Playtime, Is.EqualTo(TimeSpan.FromSeconds(1)));
        }

        [Test]
        public void OnlyOneSourceDrivesSimulationAndHandoffsKeepElapsedTime()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var clock = Chronos.Simulation;
            Iris.RunUpdate(0.25f);
            var source = new Source { Now = 5000 };
            var delivered = new List<SimulationStep>();
            using var listener = clock.Subscribe(delivered.Add);
            using var connection = Chronos.UseSimulationTime(source);
            Assert.Throws<InvalidOperationException>(() => Chronos.UseSimulationTime(source));
            Assert.That(clock.IsExternal, Is.True);
            using (Chronos.Pause())
            {
                Iris.RunUpdate(1);
                source.Now += 0.125;
                Iris.RunUpdate(0);
            }
            Assert.That(delivered.Count, Is.EqualTo(1));
            Assert.That(delivered[0].IsExternal, Is.True);
            Assert.That(delivered[0].Elapsed, Is.EqualTo(0.375));
            connection.Dispose();
            Iris.RunUpdate(0.25f);
            Assert.That(clock.Elapsed, Is.EqualTo(0.625));
            Assert.That(clock.IsExternal, Is.False);
            using var second = Chronos.UseSimulationTime(new Source { Now = 100 });
            connection.Dispose();
            Iris.RunUpdate(1);
            Assert.That(clock.IsExternal, Is.True);
            Assert.That(clock.Tick, Is.EqualTo(3));
        }

        [Test]
        public void MissingDuplicateBackwardAndInvalidReadingsDoNotChangeTheBaseline()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var clock = Chronos.Simulation;
            foreach (float delta in new[] { -1f, 0f, float.NaN, float.PositiveInfinity })
                Iris.RunUpdate(delta);
            var source = new Source { Now = -1 };
            using var connection = Chronos.UseSimulationTime(source);
            Iris.RunUpdate(1);
            source.Now = 20;
            Iris.RunUpdate(1);
            source.Suspended = true;
            source.Now = 30;
            Iris.RunUpdate(1);
            source.Suspended = false;
            foreach (
                double value in new[]
                {
                    20,
                    19,
                    double.NaN,
                    double.PositiveInfinity,
                    double.MaxValue,
                }
            )
            {
                source.Now = value;
                Iris.RunUpdate(1);
            }
            Assert.That(clock.Tick, Is.Zero);
            source.Now = 21;
            Iris.RunUpdate(1);
            Assert.That(clock.Elapsed, Is.EqualTo(1));
            Assert.That(clock.Tick, Is.EqualTo(1));
        }

        [Test]
        public void ShutdownAndDisconnectDuringSamplingRevokePendingWork()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var clock = Chronos.Simulation;
            using var listener = clock.Subscribe(_ => Assert.Fail("Unexpected callback."));
            var source = new Source();
            var connection = Chronos.UseSimulationTime(source);
            Iris.RunUpdate(1);
            source.Now = 2;
            source.OnRead = connection.Dispose;
            Iris.RunUpdate(1);
            Assert.That(clock.Tick, Is.Zero);
            Assert.That(clock.IsExternal, Is.False);
            source.OnRead = null;
            var old = Chronos.UseSimulationTime(source);
            session.Dispose();
            Assert.That(clock.IsExternal, Is.False);
            Assert.Throws<ObjectDisposedException>(() => clock.Subscribe(_ => { }));
            using var next = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var replacement = Chronos.UseSimulationTime(source);
            old.Dispose();
            Assert.That(Chronos.Simulation.IsExternal, Is.True);
            Assert.That(Chronos.Simulation.Tick, Is.Zero);
        }

        [Test]
        public void CallbackMutationAndNestedFramesCannotDoubleStep()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var clock = Chronos.Simulation;
            int calls = 0;
            SubscriptionToken first = default;
            SubscriptionToken second = default;
            first = clock.Subscribe(_ =>
            {
                calls++;
                first.Dispose();
                second = clock.Subscribe(_ => calls++);
                Iris.RunUpdate(1);
            });
            Iris.RunUpdate(1);
            Assert.That(calls, Is.EqualTo(1));
            Iris.RunUpdate(1);
            second.Dispose();
            Iris.RunUpdate(1);
            Assert.That(calls, Is.EqualTo(2));
            Assert.That(clock.Tick, Is.EqualTo(3));
            Assert.That(clock.ListenerCount, Is.Zero);
            Assert.That(Chronos.Playtime, Is.EqualTo(TimeSpan.FromSeconds(3)));
        }

        [Test]
        public void PlaytimePreservesLargeSavesAndAccumulatesFractionalTicks()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var restored = TimeSpan.FromTicks(long.MaxValue - 7);
            Chronos.SetPlaytime(restored);
            Assert.That(Chronos.Playtime, Is.EqualTo(restored));
            for (int i = 0; i < 5; i++)
                Iris.RunUpdate(0, 0.00000005f);
            Assert.That(Chronos.Playtime.Ticks, Is.EqualTo(restored.Ticks + 2));
            Iris.RunUpdate(1);
            Assert.That(Chronos.Playtime, Is.EqualTo(TimeSpan.MaxValue));
            Chronos.SetPlaytime(TimeSpan.Zero);
            Iris.RunUpdate(0, float.MaxValue);
            Assert.That(Chronos.Playtime, Is.EqualTo(TimeSpan.MaxValue));
        }

        [Test]
        public void SteadyStateDeliveryDoesNotAllocate()
        {
            using var session = Threadlink.DeployIsolated(typeof(Iris), typeof(Chronos));
            using var frames = Iris.DriveFramesExternally();
            var source = new Source();
            using var connection = Chronos.UseSimulationTime(source);
            long last = 0;
            using var token = Chronos.Simulation.Subscribe(step => last = step.Tick);
            for (int i = 0; i < 32; i++)
            {
                source.Now = i;
                Iris.RunUpdate(1);
            }
            using var measurement = AllocationMeasurement.Start();
            for (int i = 32; i < 1032; i++)
            {
                source.Now = i;
                Iris.RunUpdate(1);
            }
            measurement.AssertNoAllocations();
            Assert.That(last, Is.EqualTo(1031));
        }
    }
}
