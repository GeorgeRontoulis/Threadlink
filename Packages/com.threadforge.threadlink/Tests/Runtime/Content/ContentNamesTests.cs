namespace Threadforge.Threadlink.Tests
{
    using System;
    using NUnit.Framework;

    public sealed class ContentNamesTests
    {
        [Test]
        public void RegisteredIdsPrintTheirNamesAndOthersTheirKindAndValue()
        {
            ContentNames.Register(ContentKind.Prefab, new[] { 914_003_271 }, new[] { "Crate_Wooden" });
            Assert.That(new ContentPrefabId(914_003_271).ToString(), Is.EqualTo("Crate_Wooden"));
            Assert.That(new ContentPrefabId(914_003_271).TryGetName(out string name), Is.True);
            Assert.That(name, Is.EqualTo("Crate_Wooden"));
            Assert.That(new ContentAssetId(914_003_271).ToString(), Is.EqualTo("Asset 914003271"), "Names are per kind.");
            Assert.That(new ContentSceneId(914_003_272).ToString(), Is.EqualTo("Scene 914003272"));
            Assert.That(new ContentPrefabId(0).TryGetName(out _), Is.False);
        }

        [Test]
        public void RegistrationReplacesNamesAndRejectsMismatchedLists()
        {
            ContentNames.Register(ContentKind.Scene, new[] { 914_003_273 }, new[] { "Old" });
            ContentNames.Register(ContentKind.Scene, new[] { 914_003_273 }, new[] { "New" });
            Assert.That(new ContentSceneId(914_003_273).ToString(), Is.EqualTo("New"));
            Assert.That(() => ContentNames.Register(ContentKind.Scene, new[] { 1, 2 }, new[] { "One" }), Throws.InstanceOf<ArgumentException>());
        }
    }
}
