namespace Threadforge.Threadlink.Editor.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using Object = UnityEngine.Object;

    public class VaultMigrationTests
    {
        private const string Folder = "Assets/ThreadlinkVaultMigrationTests";
        private Func<Dictionary<string, int>> projectValues;

        [SetUp]
        public void Prepare()
        {
            projectValues = VaultMigration.FieldValues;
            VaultMigration.FieldValues = () => new Dictionary<string, int> { ["Damage"] = 1201, ["Title"] = 1202, ["Portrait"] = 1203, ["Spin"] = 1204 };
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets", "ThreadlinkVaultMigrationTests");
        }

        [TearDown]
        public void Clean()
        {
            VaultMigration.FieldValues = projectValues;
            AssetDatabase.DeleteAsset(Folder);
        }

        // A field set exactly as Threadlink 4.1 wrote it.
        private static string FieldSet41(string name, string portraitGuid, params string[] entries) =>
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n"
            + "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n"
            + "  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
            + "  m_Script: {fileID: 11500000, guid: 5d53f1070afdaba4f8f515bb2e3423a8, type: 3}\n"
            + "  m_Name: " + name + "\n  m_EditorClassIdentifier: Threadforge.Threadlink::Threadforge.Threadlink.VaultFieldSetAsset\n"
            + "  identity: " + Guid.NewGuid().ToString("D") + "\n  authoredVersion: 1\n  parent: {fileID: 0}\n  fields:\n"
            + string.Concat(entries).Replace("PORTRAIT", portraitGuid);

        private static string Entry(string field, int kind, string whole = "0", string number = "0", string text = "", string vector = "{x: 0, y: 0, z: 0, w: 0}", string reference = "{fileID: 0}") =>
            $"  - field: {field}\n    kind: {kind}\n    whole: {whole}\n    number: {number}\n    flag: 0\n    text: {text}\n    vector: {vector}\n    wholes: {{x: 0, y: 0, z: 0}}\n    reference: {reference}\n";

        private static Vault Import(string name, string yaml)
        {
            string path = Folder + "/" + name + ".asset";
            File.WriteAllText(path, yaml);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Vault>(path);
        }

        [Test]
        public void FieldSetsFromThreadlink41MigrateToVaults()
        {
            var portrait = ScriptableObject.CreateInstance<Vault>();
            AssetDatabase.CreateAsset(portrait, Folder + "/Portrait.asset");
            string portraitGuid = AssetDatabase.AssetPathToGUID(Folder + "/Portrait.asset");
            var goblin = Import("Goblin", FieldSet41("Goblin", portraitGuid,
                Entry("Damage", 0, whole: "12"),
                Entry("Title", 3, text: "'Goblin: the Great'"),
                Entry("Portrait", 13, reference: "{fileID: 11400000, guid: PORTRAIT, type: 2}"),
                Entry("Spin", 12, vector: "{x: 0, y: 90, z: 0, w: 0}")));
            Assert.That(goblin, Is.Not.Null);
            Assert.That(goblin.AuthoredVersion, Is.EqualTo(1));
            Assert.That(goblin.SchemaVersion, Is.EqualTo(2));
            Assert.That(() => goblin.ValidateDefinition(), Throws.InvalidOperationException, "an unmigrated field set fails explicitly");

            var (migrated, problems) = VaultMigration.MigrateAll();
            Assert.That(problems, Is.Empty);
            Assert.That(migrated, Is.GreaterThanOrEqualTo(1));
            Assert.That(goblin.AuthoredVersion, Is.EqualTo(2));
            Assert.That(goblin.Get<int>(new VaultField(1201)), Is.EqualTo(12));
            Assert.That(goblin.Get<string>(new VaultField(1202)), Is.EqualTo("Goblin: the Great"));
            Assert.That(goblin.Get<Object>(new VaultField(1203)), Is.SameAs(portrait));
            Assert.That(Quaternion.Angle(goblin.Get<Quaternion>(new VaultField(1204)), Quaternion.Euler(0, 90, 0)), Is.LessThan(0.01f));
            Assert.That(goblin.IsRuntime(new VaultField(1201)), Is.False, "4.1 fields become Authored fields");
            goblin.ValidateDefinition();
            Assert.That(File.ReadAllText(Folder + "/Goblin.asset"), Does.Contain("- key:").And.Not.Contain("- field:"), "the asset is saved in the current layout");
        }

        [Test]
        public void FieldSetsWithUnknownFieldsAreLeftUnchanged()
        {
            var orc = Import("Orc", FieldSet41("Orc", string.Empty, Entry("Damage", 0, whole: "3"), Entry("Missing", 0, whole: "1")));
            Assert.That(() => orc.ApplyAuthoringMigration(), Throws.InvalidOperationException.With.Message.Contains("Missing"));
            Assert.That(orc.AuthoredVersion, Is.EqualTo(1));
            Assert.That(File.ReadAllText(Folder + "/Orc.asset"), Does.Contain("- field: Missing"), "nothing is lost: the file still holds the 4.1 fields");
        }

        [Test]
        public void CurrentVaultsNeedNoConversion()
        {
            var vault = ScriptableObject.CreateInstance<Vault>();
            AssetDatabase.CreateAsset(vault, Folder + "/Current.asset");
            Assert.That(vault.AuthoredVersion, Is.EqualTo(vault.SchemaVersion), "a new Vault is authored with the current version");
            Assert.That(VaultMigration.ReadVersion1(vault), Is.Null);
        }
    }
}
