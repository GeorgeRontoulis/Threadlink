namespace Threadforge.Threadlink.Editor.Tests
{
    using NUnit.Framework;
    using UnityEditor;

    public sealed class IdGenerationScheduleTests
    {
        private IdGenerationMode mode;
        private float delay;
        private bool pending;

        [SetUp]
        public void Remember()
        {
            mode = GeneratedIds.Mode;
            delay = GeneratedIds.Delay;
            pending = GeneratedIds.Pending;
        }

        [TearDown]
        public void Restore()
        {
            GeneratedIds.ForgetPending();
            GeneratedIds.Delay = delay;
            GeneratedIds.Mode = mode;
            if (pending)
                GeneratedIds.Request();
        }

        [Test]
        public void ManualModeKeepsChangesPendingWithoutGenerating()
        {
            GeneratedIds.Mode = IdGenerationMode.Manual;
            GeneratedIds.ForgetPending();
            int changes = 0;
            void Count() => changes++;
            GeneratedIds.Changed += Count;
            try
            {
                GeneratedIds.Request();
                GeneratedIds.Request();
                Assert.That(GeneratedIds.Pending, Is.True);
                Assert.That(changes, Is.EqualTo(1), "Changed is raised when the state changes, not for every request");
            }
            finally
            {
                GeneratedIds.Changed -= Count;
            }
            Assert.That(GeneratedIds.Mode, Is.EqualTo(IdGenerationMode.Manual));
        }

        [Test]
        public void AutomaticGenerationWaitsForEditsToSettle()
        {
            GeneratedIds.Mode = IdGenerationMode.Manual;
            GeneratedIds.Delay = 3;
            GeneratedIds.Request();
            double now = EditorApplication.timeSinceStartup;
            Assert.That(GeneratedIds.IsQuiet(now), Is.False, "right after a change");
            Assert.That(GeneratedIds.IsQuiet(now + 1), Is.False, "before the delay");
            Assert.That(GeneratedIds.IsQuiet(now + 3.5), Is.EqualTo(!EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode));
        }

        [Test]
        public void TheDelayStaysInItsRange()
        {
            GeneratedIds.Delay = 0;
            Assert.That(GeneratedIds.Delay, Is.EqualTo(0.5f));
            GeneratedIds.Delay = 600;
            Assert.That(GeneratedIds.Delay, Is.EqualTo(30));
        }
    }
}
