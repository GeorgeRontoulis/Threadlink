namespace Threadforge.Threadlink.Tests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;

    public sealed class AuraListenerTests
    {
        // Aura's own listener is DontSave, which FindObjectsByType never returns: this counts every other one.
        private static int OtherEnabledListeners()
        {
            int count = 0;
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include))
                if (listener.enabled && listener != Aura.Listener)
                    count++;
            return count;
        }

        [Test]
        public void AuraOwnsTheOnlyEnabledListenerAndGivesOthersBackAtShutdown()
        {
            var camera = new GameObject("Camera with a listener", typeof(AudioListener));
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Aura owns the game's AudioListener"));
                var runtime = Threadlink.DeployIsolated(typeof(Iris), typeof(Aura));
                try
                {
                    Assert.That(Aura.Listener, Is.Not.Null);
                    Assert.That(Aura.Listener.enabled, Is.True);
                    Assert.That(camera.GetComponent<AudioListener>().enabled, Is.False, "A scene listener is disabled while Aura runs.");
                    Assert.That(OtherEnabledListeners(), Is.EqualTo(0));
                    Assert.That(Aura.Instance.Engine.ActiveListeners, Is.EqualTo(1), "The monitor counts Aura's own listener.");
                }
                finally
                {
                    runtime.Dispose();
                }
                Assert.That(camera.GetComponent<AudioListener>().enabled, Is.True, "Shutdown enables it again.");
            }
            finally
            {
                Object.DestroyImmediate(camera);
            }
        }

        [UnityTest]
        public IEnumerator TheListenerFollowsItsTargetAfterItMoves()
        {
            var target = new GameObject("Listener target");
            var runtime = Threadlink.DeployIsolated(typeof(Iris), typeof(Aura));
            try
            {
                target.transform.SetPositionAndRotation(new Vector3(1, 2, 3), Quaternion.Euler(0, 90, 0));
                Aura.FollowListener(target.transform);
                Assert.That(Vector3.Distance(Aura.Listener.transform.position, new Vector3(1, 2, 3)), Is.LessThan(1e-4f), "Following snaps at once.");
                target.transform.position = new Vector3(-4, 0, 9);
                yield return null;
                Assert.That(Vector3.Distance(Aura.Listener.transform.position, new Vector3(-4, 0, 9)), Is.LessThan(1e-4f));
                Assert.That(Quaternion.Angle(Aura.Listener.transform.rotation, Quaternion.Euler(0, 90, 0)), Is.LessThan(0.01f));
                Assert.That(Aura.ListenerTarget, Is.SameAs(target.transform));
                Object.Destroy(target);
                yield return null;
                yield return null;
                Assert.That(Aura.ListenerTarget, Is.Null, "A destroyed target is dropped; the listener stays where it was.");
                Assert.That(Vector3.Distance(Aura.Listener.transform.position, new Vector3(-4, 0, 9)), Is.LessThan(1e-4f));
            }
            finally
            {
                runtime.Dispose();
                if (target != null)
                    Object.Destroy(target);
            }
        }

        [Test]
        public void DrivingPlacesTheListenerAndStopsFollowing()
        {
            var target = new GameObject("Listener target");
            using var runtime = Threadlink.DeployIsolated(typeof(Iris), typeof(Aura));
            try
            {
                Aura.FollowListener(target.transform);
                Aura.DriveListener(new Vector3(5, 0, 0), Quaternion.identity);
                Assert.That(Aura.ListenerTarget, Is.Null);
                Assert.That(Aura.Listener.transform.position, Is.EqualTo(new Vector3(5, 0, 0)));
                Aura.DriveListener(new Vector3(6, 0, 0));
                Aura.DriveListener(Quaternion.Euler(0, 180, 0));
                Assert.That(Aura.Listener.transform.position, Is.EqualTo(new Vector3(6, 0, 0)));
            }
            finally
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
