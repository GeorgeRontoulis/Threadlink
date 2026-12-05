namespace Threadforge.Threadlink.Editor.Tests
{
    using System;
    using System.Linq;
    using NUnit.Framework;
    using UnityEditor;

    public class VaultPageTests
    {
        private const string Folder = "Assets/ThreadlinkVaultPageTests";

        [TearDown]
        public void Clean()
        {
            if (AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void VaultsAreCreatableFromTheVaultPage()
        {
            var types = VaultPage.CreatableTypes();
            Assert.That(types, Does.Contain((typeof(Vault), "Threadlink/Vault")));
            Assert.That(types.Select(entry => entry.type), Has.All.Matches<Type>(type => typeof(VaultAuthoring).IsAssignableFrom(type) && !type.IsAbstract));
        }

        [Test]
        public void CreatedAndDuplicatedDefinitionsHaveTheirOwnIdentity()
        {
            var created = VaultPage.Create(typeof(Vault), Folder);
            Assert.That(AssetDatabase.GetAssetPath(created), Does.StartWith(Folder + "/New Vault"));
            Assert.That(created.Identity, Is.Not.EqualTo(Guid.Empty));
            Assert.That(created.AuthoredVersion, Is.EqualTo(created.SchemaVersion));
            Assert.That(VaultPage.Selected, Is.SameAs(created));

            var copy = VaultPage.Duplicate(created);
            Assert.That(copy, Is.Not.Null.And.Not.SameAs(created));
            Assert.That(copy.Identity, Is.Not.EqualTo(created.Identity));
            Assert.That(VaultPage.Selected, Is.SameAs(copy));
            Assert.That(VaultValidator.FindDefinitions(), Has.Member(created).And.Member(copy));
        }

        // Duplicating in the Project window copies the file, identity included: the copy must get its own.
        [Test]
        public void ACopiedFileGetsItsOwnIdentityOnImport()
        {
            var original = VaultPage.Create(typeof(Vault), Folder);
            string from = AssetDatabase.GetAssetPath(original);
            string to = AssetDatabase.GenerateUniqueAssetPath(from);
            Assert.That(AssetDatabase.CopyAsset(from, to), Is.True);
            var copy = AssetDatabase.LoadAssetAtPath<Vault>(to);
            Assert.That(copy.Identity, Is.Not.EqualTo(Guid.Empty));
            Assert.That(copy.Identity, Is.Not.EqualTo(original.Identity));
            Assert.That(AssetDatabase.LoadAssetAtPath<Vault>(from).Identity, Is.EqualTo(original.Identity), "The original keeps its identity.");
        }
    }
}
