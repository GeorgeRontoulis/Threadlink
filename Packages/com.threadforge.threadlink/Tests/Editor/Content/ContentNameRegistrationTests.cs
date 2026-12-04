namespace Threadforge.Threadlink.Editor.Tests
{
    using NUnit.Framework;

    public sealed class ContentNameRegistrationTests
    {
        [Test]
        public void GeneratedContentClassesRegisterTheirEntryNamesOutsideReleaseBuilds()
        {
            string code = ContentIdGenerator.NameRegistration(ContentKind.Prefab, new[] { (7, "Crate \"B\""), (3, "Barrel"), (0, "None"), (9, "") });
            StringAssert.StartsWith("#if UNITY_EDITOR || DEVELOPMENT_BUILD", code);
            StringAssert.Contains("[global::UnityEditor.InitializeOnLoadMethod]", code);
            StringAssert.Contains("RuntimeInitializeLoadType.SubsystemRegistration", code);
            StringAssert.Contains("global::Threadforge.Threadlink.ContentKind.Prefab", code);
            StringAssert.Contains("new int[] { 3, 7 }", code);
            StringAssert.Contains("new string[] { \"Barrel\", \"Crate \\\"B\\\"\" }", code);
            Assert.That(ContentIdGenerator.NameRegistration(ContentKind.Asset, new (int, string)[0]), Is.Null);
        }
    }
}
