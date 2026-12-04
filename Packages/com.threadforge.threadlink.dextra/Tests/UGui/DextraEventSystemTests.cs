namespace Threadforge.Threadlink.Tests
{
    using System.Text.RegularExpressions;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.InputSystem.UI;
    using UnityEngine.TestTools;

    public sealed class DextraEventSystemTests
    {
        // Dextra's own EventSystem is DontSave, which FindObjectsByType never returns: this counts every other one.
        private static int OtherEnabledEventSystems()
        {
            int count = 0;
            foreach (var system in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include))
                if (system.enabled && system != DextraEventSystem.Current)
                    count++;
            return count;
        }

        [Test]
        public void DextraProvidesTheOnlyEventSystemAndGivesSceneOnesBackAtShutdown()
        {
            var scene = new GameObject("Scene event system", typeof(EventSystem), typeof(StandaloneInputModule));
            try
            {
                LogAssert.Expect(LogType.Warning, new Regex("Dextra provides the game's EventSystem"));
                var runtime = Threadlink.DeployIsolated(typeof(Iris), typeof(DextraEventSystem));
                try
                {
                    var provided = DextraEventSystem.Current;
                    Assert.That(provided, Is.Not.Null);
                    Assert.That(provided.enabled && provided.gameObject.activeInHierarchy, Is.True);
                    Assert.That(DextraEventSystem.Module, Is.InstanceOf<InputSystemUIInputModule>());
                    Assert.That(DextraEventSystem.Module.point, Is.Not.Null, "The module reads the default UI actions when none are set.");
                    Assert.That(scene.GetComponent<EventSystem>().enabled, Is.False);
                    Assert.That(scene.GetComponent<StandaloneInputModule>().enabled, Is.False);
                    Assert.That(OtherEnabledEventSystems(), Is.EqualTo(0));
                    Assert.That(EventSystem.current, Is.SameAs(provided));
                }
                finally
                {
                    runtime.Dispose();
                }
                Assert.That(scene.GetComponent<EventSystem>().enabled, Is.True, "Shutdown enables it again.");
                Assert.That(scene.GetComponent<StandaloneInputModule>().enabled, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(scene);
            }
        }
    }
}
