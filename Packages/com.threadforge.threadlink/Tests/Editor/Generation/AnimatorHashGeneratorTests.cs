namespace Threadforge.Threadlink.Editor.Tests
{
    using System.IO;
    using System.Linq;
    using NUnit.Framework;
    using UnityEditor.Animations;
    using UnityEngine;

    public sealed class AnimatorHashGeneratorTests
    {
        private const string Folder = "Temp/ThreadlinkAnimatorHashTests";
        private AnimatorController first;
        private AnimatorController second;

        [SetUp]
        public void SetUp()
        {
            if (Directory.Exists(Folder))
                Directory.Delete(Folder, true);
            first = Controller("Player", "Speed", "Grounded", "Idle", "Run");
            second = Controller("Enemy", "Speed", "speed", "Idle", "None");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        private static AnimatorController Controller(string name, string parameter, string other, string state, string otherState)
        {
            var controller = new AnimatorController { name = name };
            controller.AddLayer("Base Layer");
            controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(other, AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            machine.AddState(state);
            machine.AddStateMachine("Locomotion").AddState(otherState);
            return controller;
        }

        [Test]
        public void EveryParameterAndStateShortNameIsOneMemberValuedByItsHash()
        {
            var members = AnimatorHashGenerator.Members(new[] { first, second });
            Assert.That(members.Select(member => member.Key), Is.EqualTo(new[] { "Grounded", "Idle", "None", "Run", "Speed", "speed" }));
            foreach (var member in members)
                Assert.That(member.Value, Is.EqualTo(Animator.StringToHash(member.Key).ToString()));
            var speed = members.Single(member => member.Key == "Speed");
            StringAssert.Contains("Float parameter in Enemy, Player", speed.Summary);
            StringAssert.Contains("State in Enemy, Player", members.Single(member => member.Key == "Idle").Summary);
            StringAssert.Contains("in Player", members.Single(member => member.Key == "Run").Summary, "States in sub-state machines count.");
        }

        [Test]
        public void NamesThatClashAsIdentifiersStayDistinct()
        {
            var names = AnimatorHashGenerator.Members(new[] { first, second }).Select(member => member.Name).ToList();
            Assert.That(names, Is.Unique);
            Assert.That(names, Does.Not.Contain("None"), "None is the enumeration's zero.");
            Assert.That(names, Has.Some.StartsWith("Speed_"), "A second name that sanitizes to Speed gets its hash appended.");
        }

        [Test]
        public void TheEnumerationCompilesFromTheMembersAndKeepsRemovedNamesAsTombstones()
        {
            GeneratedIds.WriteEnumTo(Folder, "TestAnimatorHashes", "Test.", AnimatorHashGenerator.Members(new[] { first, second }));
            string code = File.ReadAllText(Folder + "/TestAnimatorHashes.cs");
            StringAssert.Contains("public enum TestAnimatorHashes : int", code);
            StringAssert.Contains("Grounded = " + Animator.StringToHash("Grounded") + ",", code);
            GeneratedIds.WriteEnumTo(Folder, "TestAnimatorHashes", "Test.", AnimatorHashGenerator.Members(new[] { second }));
            code = File.ReadAllText(Folder + "/TestAnimatorHashes.cs");
            StringAssert.Contains("[global::System.Obsolete(\"This ID no longer exists in its source.\")]\n    Grounded = ", code);
        }
    }
}
