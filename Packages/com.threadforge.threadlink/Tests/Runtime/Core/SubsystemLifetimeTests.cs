namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;

    public sealed class SubsystemLifetimeTests
    {
        private sealed class Record : IDisposable
        {
            private readonly List<int> log;
            private readonly int id;

            public Record(List<int> log, int id)
            {
                this.log = log;
                this.id = id;
            }

            public void Dispose()
            {
                log.Add(id);
                if (id < 0)
                    throw new InvalidOperationException("cleanup error");
            }
        }

        [ManualRegistration]
        public sealed class Client : ThreadlinkSubsystem<Client>
        {
            public readonly List<int> Log = new List<int>();
            public bool BlockedAdd;
            public bool BlockedReplacement;

            protected override void OnSubsystemBoot()
            {
                Retain(new Record(Log, 1));
                try
                {
                    Core.Add<Chronos>();
                }
                catch (InvalidOperationException)
                {
                    BlockedAdd = true;
                }
            }

            protected override void OnSubsystemInit()
            {
                Retain(new Record(Log, 2));
                Retain(new Record(Log, -1));
                try
                {
                    using var other = Threadlink.DeployIsolated();
                }
                catch (InvalidOperationException)
                {
                    BlockedReplacement = true;
                }
            }

            protected override void OnSubsystemDeinit() => Log.Add(3);

            protected override void OnSubsystemShutdown() => Log.Add(4);
        }

        [ManualRegistration]
        public sealed class FailedBoot : ThreadlinkSubsystem<FailedBoot>
        {
            public int Calls;

            protected override void OnSubsystemBoot()
            {
                Retain(Iris.Subscribe<int>(_ => Calls++));
                throw new InvalidOperationException("failed boot");
            }
        }

        [ManualRegistration]
        public sealed class FailedInit : ThreadlinkSubsystem<FailedInit>
        {
            public readonly List<int> Log = new List<int>();

            protected override void OnSubsystemBoot() => Retain(new Record(Log, 1));

            protected override void OnSubsystemInit()
            {
                Retain(new Record(Log, 2));
                throw new InvalidOperationException("failed init");
            }
        }

        [Test]
        public void FailedStartupDisconnectsImmediatelyWithoutRepeatingOnShutdown()
        {
            using var core = Threadlink.DeployIsolated();
            LogAssert.Expect(LogType.Exception, new Regex("failed boot"));
            var boot = core.Add<FailedBoot>();
            LogAssert.Expect(LogType.Exception, new Regex("failed init"));
            var init = core.Add<FailedInit>();
            Iris.Publish(1);
            Assert.That(boot.Calls, Is.Zero);
            Assert.That(Iris.ListenerCount<int>(), Is.Zero);
            Assert.That(init.Log, Is.EqualTo(new[] { 2, 1 }));
            core.Dispose();
            Assert.That(init.Log, Is.EqualTo(new[] { 2, 1 }));
        }

        [Test]
        public void OwnershipUnwindsInReverseOrderAndSurvivesCleanupFailure()
        {
            using var core = Threadlink.DeployIsolated();
            var client = core.Add<Client>();
            Assert.That(client.BlockedAdd && client.BlockedReplacement, Is.True);
            Assert.That(Chronos.TryGetSingleton(out _), Is.False);
            LogAssert.Expect(LogType.Exception, new Regex("cleanup error"));
            core.Dispose();
            core.Dispose();
            Assert.That(client.Log, Is.EqualTo(new[] { 3, -1, 2, 1, 4 }));
        }

        [Test]
        public void AHiddenCoreCannotReplaceTheCurrentSessionsBindings()
        {
            using var outer = Threadlink.DeployIsolated();
            using var inner = Threadlink.DeployIsolated();
            var active = inner.Add<Chronos>();
            Assert.Throws<InvalidOperationException>(() => outer.Add<Chronos>());
            Assert.That(Chronos.Instance, Is.SameAs(active));
            Assert.That(outer.Subsystems, Is.Empty);
        }
    }
}
