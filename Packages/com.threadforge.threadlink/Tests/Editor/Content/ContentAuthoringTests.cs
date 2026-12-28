namespace Threadforge.Threadlink.Editor.Tests
{
    using System;
    using System.IO;
    using System.Linq;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEditor.AddressableAssets;
    using UnityEditor.AddressableAssets.Settings;
    using UnityEditor.AddressableAssets.Settings.GroupSchemas;
    using UnityEngine;

    public class ContentAuthoringTests
    {
        private string folder;
        private AddressableAssetSettings addressables;
        private AddressableAssetGroup characters;
        private ContentSettings settings;
        private AddressableAssetSettings project;
        private string text,
            prefab,
            scene;

        [OneTimeSetUp]
        public void ImportCatalog()
        {
            project = AddressableAssetSettingsDefaultObject.Settings;
            folder = "Assets/ContentTests_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
            File.WriteAllText(folder + "/Notes.txt", "notes");
            AssetDatabase.ImportAsset(folder + "/Notes.txt");
            var source = new GameObject("Probe", typeof(BoxCollider));
            try
            {
                PrefabUtility.SaveAsPrefabAsset(source, folder + "/Probe.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
            AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", folder + "/Level.unity");
            text = AssetDatabase.AssetPathToGUID(folder + "/Notes.txt");
            prefab = AssetDatabase.AssetPathToGUID(folder + "/Probe.prefab");
            scene = AssetDatabase.AssetPathToGUID(folder + "/Level.unity");
            addressables = AddressableAssetSettings.Create(folder + "/Addressables", "Settings", true, true);
            characters = addressables.CreateGroup("Characters", false, false, false, null, typeof(BundledAssetGroupSchema));
            addressables.CreateOrMoveEntry(text, addressables.DefaultGroup);
            addressables.CreateOrMoveEntry(prefab, characters);
            addressables.CreateOrMoveEntry(scene, addressables.DefaultGroup);
        }

        [SetUp]
        public void SetUp() => settings = ScriptableObject.CreateInstance<ContentSettings>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(settings);

        [OneTimeTearDown]
        public void RemoveCatalog()
        {
            if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
                return;
            // Imported groups can register with the live project. Remove only our groups, before deleting them.
            if (
                project != null
                && project.groups.RemoveAll(group =>
                    group != null
                    && AssetDatabase
                        .GetAssetPath(group)
                        .StartsWith(folder + "/", StringComparison.Ordinal)
                ) > 0
            )
            {
                EditorUtility.SetDirty(project);
                AssetDatabase.SaveAssetIfDirty(project);
            }
            Assert.That(AssetDatabase.DeleteAsset(folder), Is.True, folder);
        }

        [Test]
        public void EntriesAreListedByGroupWithTheirLoadStrategy()
        {
            var rows = ContentMapping.Load(addressables, settings);
            Assert.That(rows.Single(row => row.Guid == text).Kind, Is.EqualTo(ContentKind.Asset));
            Assert.That(rows.Single(row => row.Guid == prefab).Kind, Is.EqualTo(ContentKind.Prefab));
            Assert.That(rows.Single(row => row.Guid == scene).Kind, Is.EqualTo(ContentKind.Scene));
            Assert.That(rows.Single(row => row.Guid == prefab).Group, Is.EqualTo("Characters"));
            Assert.That(rows.All(row => !row.Mapped), Is.True, "Nothing is mapped until it is ticked.");
        }

        [Test]
        public void ApplyingFillsOneReadOnlyDictionaryPerLoadStrategyAndKeepsValues()
        {
            var rows = ContentMapping.Load(addressables, settings);
            foreach (var row in rows)
                row.Mapped = true;
            ContentMapping.Apply(rows, settings);
            Assert.That(settings.Assets.Values.Single().AssetGUID, Is.EqualTo(text));
            Assert.That(settings.Prefabs.Values.Single().AssetGUID, Is.EqualTo(prefab));
            Assert.That(settings.Scenes.Values.Single().AssetGUID, Is.EqualTo(scene));
            Assert.That(settings.AssetTypes.Values.Single(), Does.StartWith("UnityEngine.TextAsset, "), "the asset's main type is recorded");
            Assert.That(Content.AssetsOf<TextAsset>(settings), Is.EqualTo(settings.Assets.Keys.ToList()));
            Assert.That(Content.AssetsOf<UnityEngine.Object>(settings), Has.Count.EqualTo(1), "a base type finds derived assets");
            Assert.That(Content.AssetsOf<Sprite>(settings), Is.Empty);
            int value = settings.Prefabs.Keys.Single().Value;
            Assert.That(value, Is.Not.Zero);
            var original = folder + "/Probe.prefab";
            var renamed = folder + "/Renamed.prefab";
            Assert.That(AssetDatabase.MoveAsset(original, renamed), Is.Empty);
            try
            {
                rows = ContentMapping.Load(addressables, settings);
                Assert.That(rows.All(row => row.Mapped), Is.True);
                rows.Single(row => row.Guid == text).Mapped = false;
                ContentMapping.Apply(rows, settings);
                Assert.That(
                    settings.Prefabs.Keys.Single().Value,
                    Is.EqualTo(value),
                    "A renamed asset keeps its ID's value."
                );
                Assert.That(settings.Assets, Is.Empty, "Unticking removes the entry.");
                Assert.That(settings.AssetTypes, Is.Empty);
            }
            finally
            {
                Assert.That(AssetDatabase.MoveAsset(renamed, original), Is.Empty);
            }
        }

        [Test]
        public void GeneratedNamesNestByGroupAndStayUnique()
        {
            var rows = ContentMapping.Load(addressables, settings);
            foreach (var row in rows)
                row.Mapped = true;
            ContentMapping.Apply(rows, settings);
            var prefabs = ContentMapping.Names(ContentKind.Prefab, settings, addressables);
            Assert.That(prefabs.Values.Single().group, Is.EqualTo("Characters"));
            Assert.That(prefabs.Values.Single().name, Is.EqualTo("Probe"));
            Assert.That(ContentMapping.Names(ContentKind.Scene, settings, addressables).Values.Single().name, Is.EqualTo("Level"));
        }

        [Test]
        public void TheMappingIsCheckedAgainstAddressables()
        {
            var rows = ContentMapping.Load(addressables, settings);
            foreach (var row in rows)
                row.Mapped = true;
            ContentMapping.Apply(rows, settings);
            Assert.That(ContentValidator.Check(settings, addressables), Is.Empty);
            var schema = characters.GetSchema<BundledAssetGroupSchema>();
            var included = schema.IncludeGUIDInCatalog;
            try
            {
                schema.IncludeGUIDInCatalog = false;
                Assert.That(
                    ContentValidator.Check(settings, addressables).Select(issue => issue.Message),
                    Has.Some.Contains("excludes GUIDs")
                );
                addressables.RemoveAssetEntry(text);
                Assert.That(
                    ContentValidator.Check(settings, addressables).Select(issue => issue.Message),
                    Has.Some.Contains("no longer addressable")
                );
            }
            finally
            {
                schema.IncludeGUIDInCatalog = included;
                addressables.CreateOrMoveEntry(text, addressables.DefaultGroup);
            }
        }
    }
}
