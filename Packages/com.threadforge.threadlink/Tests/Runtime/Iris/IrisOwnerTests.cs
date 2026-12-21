namespace Threadforge.Threadlink.Tests
{
    using NUnit.Framework;
    using UnityEngine;

    public sealed class IrisOwnerTests
    {
        [Test]
        public void PostedShutdownDoesNotPublishToTheDisposedFrameBus()
        {
            using var core = Threadlink.DeployIsolated(typeof(Iris));
            using var driver = Iris.DriveFramesExternally();
            Iris.Subscribe<Ping>(_ => core.Dispose());
            Assert.That(Iris.TryPost(new Ping(1)), Is.True);
            Assert.DoesNotThrow(() => Iris.RunUpdate(1));
        }

        private sealed class Listener : MonoBehaviour
        {
            internal int Heard;
            internal float Elapsed;
            internal float Fixed;
            internal float Late;
        }

        private readonly struct Ping
        {
            public readonly int Value;

            public Ping(int value) => Value = value;
        }

        [Test]
        public void OwnerCallbacksReceiveTheirOwnerUntilItIsDestroyed()
        {
            using var core = Threadlink.DeployIsolated(typeof(Iris));
            var listener = new GameObject(nameof(IrisOwnerTests)).AddComponent<Listener>();
            try
            {
                using (Iris.DriveFramesExternally())
                {
                    Iris.Subscribe(listener, static (Listener self, Ping ping) => self.Heard += ping.Value);
                    Iris.OnUpdate(listener, static (self, deltaTime) => self.Elapsed += deltaTime);
                    Iris.OnFixedUpdate(listener, static (self, deltaTime) => self.Fixed += deltaTime);
                    Iris.OnLateUpdate(listener, static (self, deltaTime) => self.Late += deltaTime);
                    Iris.Publish(new Ping(2));
                    Iris.RunUpdate(0.5f);
                    Iris.RunFixedUpdate(0.25f);
                    Iris.RunLateUpdate(0.125f);
                    Assert.That(listener.Heard, Is.EqualTo(2));
                    Assert.That(listener.Elapsed, Is.EqualTo(0.5f));
                    Assert.That(listener.Fixed, Is.EqualTo(0.25f));
                    Assert.That(listener.Late, Is.EqualTo(0.125f));

                    var destroyed = listener;
                    Object.DestroyImmediate(listener.gameObject);
                    Iris.Publish(new Ping(3));
                    Iris.RunUpdate(0.5f);
                    Assert.That(destroyed.Heard, Is.EqualTo(2), "Destroying the owner ends its subscriptions.");
                    Assert.That(destroyed.Elapsed, Is.EqualTo(0.5f));
                    Assert.That(Iris.ListenerCount<Ping>(), Is.Zero);
                }
            }
            finally
            {
                if (listener != null)
                    Object.DestroyImmediate(listener.gameObject);
            }
        }

        [Test]
        public void FramesDeliveredToOwnerCallbacksDoNotAllocate()
        {
            using var core = Threadlink.DeployIsolated(typeof(Iris));
            var listener = new GameObject(nameof(IrisOwnerTests)).AddComponent<Listener>();
            try
            {
                using (Iris.DriveFramesExternally())
                {
                    Iris.OnUpdate(listener, static (self, deltaTime) => self.Elapsed += deltaTime);
                    Iris.RunUpdate(1f);
                    using var measurement = AllocationMeasurement.Start();
                    for (int i = 0; i < 1000; i++)
                        Iris.RunUpdate(1f);
                    measurement.AssertNoAllocations();
                    Assert.That(listener.Elapsed, Is.EqualTo(1001f));
                }
            }
            finally
            {
                Object.DestroyImmediate(listener.gameObject);
            }
        }
    }
}
