namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using NUnit.Framework;
    using UnityEngine;
    using Object = UnityEngine.Object;

    // The runtime type, the definition's BuildRuntime and the variant's overrides are generated.
    public sealed partial class GeneratedEnemy { }

    public sealed partial class GeneratedEnemyDefinition : VaultAsset<GeneratedEnemy>
    {
        public string DisplayName = "Slime";

        [SerializeField, Tooltip("Hit points.")]
        private int health = 30;

        public List<int> Drops = new List<int> { 1, 2 };

        public void SetHealth(int value) => health = value;
    }

    public sealed partial class GeneratedEnemyVariant : VaultVariant<GeneratedEnemy> { }

    // A hand-written runtime type: the generated BuildRuntime calls its constructor by parameter name.
    public sealed class Blade
    {
        public Blade(string name, int damage)
        {
            Name = name;
            Damage = damage;
        }

        public string Name { get; }
        public int Damage { get; }
    }

    public sealed partial class BladeDefinition : VaultAsset<Blade>
    {
        public int Damage = 4;
        public string Name = "Dagger";
    }

    [Serializable]
    public struct ProbeStats
    {
        public int Attack;
        public int Defense;
    }

    // A project's own kind of Vault value.
    [Serializable]
    public sealed class ProbeStatsValue : VaultValue.Stored<ProbeStats>
    {
        public ProbeStatsValue(ProbeStats value) : base(value) { }
    }

    public class VaultAuthoringTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Destroy()
        {
            foreach (var item in created)
                Object.DestroyImmediate(item);
            created.Clear();
        }

        private T Create<T>(string json = null)
            where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            JsonUtility.FromJsonOverwrite("{\"identity\":\"" + Guid.NewGuid().ToString("D") + "\",\"authoredVersion\":" + (asset is Vault vaultAsset ? vaultAsset.SchemaVersion : 1) + "}", asset);
            if (json != null)
                JsonUtility.FromJsonOverwrite(json, asset);
            return asset;
        }

        [Test]
        public void GeneratedRuntimeTypeCopiesTheAuthoredFields()
        {
            var definition = Create<GeneratedEnemyDefinition>();
            definition.SetHealth(45);
            var enemy = new VaultContext().Prepare(definition).Value;
            definition.Drops.Add(3);
            definition.DisplayName = "Changed";

            Assert.That(enemy.DisplayName, Is.EqualTo("Slime"));
            Assert.That(enemy.Health, Is.EqualTo(45));
            Assert.That(enemy.Drops, Is.EqualTo(new[] { 1, 2 }), "collections are copied when prepared");
            Assert.Throws<NotSupportedException>(() => ((IList<int>)enemy.Drops).Add(9));
        }

        [Test]
        public void GeneratedVariantInheritsAndAppliesEnabledOverrides()
        {
            var basis = Create<GeneratedEnemyDefinition>();
            var variant = Create<GeneratedEnemyVariant>("{\"health\":{\"Enabled\":true,\"Value\":99},\"displayName\":{\"Enabled\":false,\"Value\":\"Ignored\"}}");
            variant.Parent = basis;

            var enemy = new VaultContext().Prepare(variant).Value;

            Assert.That(enemy.Health, Is.EqualTo(99));
            Assert.That(enemy.DisplayName, Is.EqualTo("Slime"));
            Assert.That(enemy.Drops, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void GeneratedVariantWithoutParentUsesItsOverrideValues()
        {
            var variant = Create<GeneratedEnemyVariant>("{\"health\":{\"Enabled\":false,\"Value\":12},\"displayName\":{\"Enabled\":false,\"Value\":\"Bat\"}}");

            var enemy = new VaultContext().Prepare(variant).Value;

            Assert.That(enemy.Health, Is.EqualTo(12));
            Assert.That(enemy.DisplayName, Is.EqualTo("Bat"));
            Assert.That(enemy.Drops, Is.Empty);
        }

        [Test]
        public void GeneratedBuildRuntimeCallsAHandWrittenConstructor()
        {
            var blade = new VaultContext().Prepare(Create<BladeDefinition>()).Value;
            Assert.That(blade.Name, Is.EqualTo("Dagger"));
            Assert.That(blade.Damage, Is.EqualTo(4));
        }

        [Test]
        public void DefaultSchemaIsStableAndSharedByDefinitionsOfOneRuntimeType()
        {
            var definition = Create<GeneratedEnemyDefinition>();
            var variant = Create<GeneratedEnemyVariant>();
            // RFC 4122 version 5 of the runtime type's name; the value never depends on assembly versions.
            Assert.That(definition.Schema, Is.EqualTo(new Guid("07857da5-b5df-5f20-9f55-1840d37ac0a0")));
            Assert.That(variant.Schema, Is.EqualTo(definition.Schema));
            Assert.That(definition.SchemaVersion, Is.EqualTo(1));
            Assert.That(VaultSchema.StableName(typeof(List<int>)), Is.EqualTo("System.Collections.Generic.List<System.Int32>"));
            Assert.That(VaultSchema.Of(typeof(List<int>)), Is.EqualTo(new Guid("4e1af7d9-a8c9-5024-8500-52ad56836cb9")));
        }

        [Test]
        public void VaultsReadTypedValuesAndInheritFromTheirParent()
        {
            var damage = new VaultField(101);
            var speed = new VaultField(102);
            var spawn = new VaultField(103);
            var facing = new VaultField(104);
            var basis = Create<Vault>();
            basis.SetAuthored(damage, 10);
            basis.SetAuthored(speed, 2.5f);
            basis.SetAuthored(spawn, new Vector3(1, 2, 3));
            basis.SetAuthored(facing, Quaternion.Euler(0, 90, 0));
            var child = Create<Vault>();
            child.Parent = basis;
            child.SetAuthored(damage, 25);

            Assert.That(child.Get<int>(damage), Is.EqualTo(25));
            Assert.That(child.Get<float>(speed), Is.EqualTo(2.5f));
            Assert.That(child.Get<Vector3>(spawn), Is.EqualTo(new Vector3(1, 2, 3)));
            Assert.That(Quaternion.Angle(child.Get<Quaternion>(facing), Quaternion.Euler(0, 90, 0)), Is.LessThan(0.01f));
            Assert.That(child.Contains(new VaultField(999)), Is.False);
            Assert.That(child.TryGet(damage, out string _), Is.False);
            Assert.That(child.Count, Is.EqualTo(1), "inherited fields are not the set's own");
            Assert.That(child.Schema, Is.EqualTo(basis.Schema));
        }

        [Test]
        public void VaultsAreReadDirectlyFromTheAssetWithoutARuntimeCopy()
        {
            var damage = new VaultField(201);
            var portrait = new VaultField(202);
            var range = new VaultField(203);
            var basis = Create<Vault>();
            basis.SetAuthored(damage, 10);
            basis.SetAuthored(portrait, basis);
            basis.SetAuthored(range, 4.5f);
            var child = Create<Vault>();
            child.Parent = basis;
            child.SetAuthored(damage, 25);

            Assert.That(child.Get<int>(damage), Is.EqualTo(25), "the set's own value");
            Assert.That(child.Get<float>(range), Is.EqualTo(4.5f), "inherited from the parent");
            basis.SetAuthored(range, 6f);
            Assert.That(child.Get<float>(range), Is.EqualTo(6f), "reading the asset follows its edits");
            Assert.That(child.Get<ScriptableObject>(portrait), Is.SameAs(basis), "a reference reads as any of its base types");
            Assert.That(child.Get<object>(damage), Is.EqualTo(25));
            Assert.That(child.TryGet(damage, out string _), Is.False, "a value of another type is not returned");
            Assert.That(child.Contains(new VaultField(999)), Is.False);
            Assert.That(() => child.Get<int>(new VaultField(999)), Throws.InvalidOperationException);
            Assert.That(child.Find(damage), Is.TypeOf<VaultValue.Integer>());

            var cyclic = Create<Vault>();
            cyclic.Parent = cyclic;
            Assert.That(() => cyclic.Get<int>(damage), Throws.InvalidOperationException.With.Message.Contains("cycle"));
        }

        [Test]
        public void ProjectsAddTheirOwnKindsOfValue()
        {
            var stats = new VaultField(301);
            var set = Create<Vault>();
            set.SetAuthored(stats, new ProbeStatsValue(new ProbeStats { Attack = 3, Defense = 5 }));
            Assert.That(set.Get<ProbeStats>(stats).Defense, Is.EqualTo(5));
            Assert.That(set.TryGet(stats, out int _), Is.False);
            Assert.That(VaultValue.Of(7), Is.TypeOf<VaultValue.Integer>());
            Assert.That(VaultValue.Of(Color.red), Is.TypeOf<VaultValue.Color>());
        }

        [Test]
        public void VaultKeysAreUniqueAndAssigned()
        {
            var set = Create<Vault>();
            set.SetAuthored(new VaultField(5), 1);
            set.SetAuthored(new VaultField(5), 2);
            Assert.That(set.Count, Is.EqualTo(1), "setting a field again replaces its value");
            Assert.That(set.Get<int>(new VaultField(5)), Is.EqualTo(2));
            Assert.Throws<ArgumentException>(() => set.SetAuthored(default, 1), "a field needs an ID");
            Assert.That(set.RemoveAuthored(new VaultField(5)), Is.True);
            Assert.That(set.Count, Is.Zero);

            var cyclic = Create<Vault>();
            cyclic.Parent = cyclic;
            Assert.That(() => cyclic.ValidateDefinition(), Throws.InvalidOperationException);
        }

        [Test]
        public void AuthoredDataHasNoPublicWayToChange()
        {
            var type = typeof(Vault);
            var authoring = type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(method => method.Name.Contains("Authored") || method.Name == "Remove" || method.Name == "Clear" || method.Name.StartsWith("Add"))
                .ToList();
            Assert.That(authoring, Is.Empty, "game code cannot change authored data");
            Assert.That(type.GetProperty(nameof(Vault.Parent)).GetSetMethod(), Is.Null, "the parent has no public setter");
            Assert.That(typeof(VaultValue).Assembly.GetTypes()
                .Where(t => typeof(VaultValue).IsAssignableFrom(t))
                .SelectMany(t => t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                .Where(property => property.GetSetMethod() != null), Is.Empty, "values expose no setters");
            Assert.That(typeof(IVaultSource<>).MakeGenericType(typeof(object)).IsAssignableFrom(type), Is.False, "VaultAPI.Get builds no copy of a Vault");
        }

        [Test]
        public void ReadingWithTheWrongTypeAllocatesNothing()
        {
            var amount = new VaultField(401);
            var set = Create<Vault>();
            set.SetAuthored(amount, 12);
            set.TryGet(amount, out string _);
            set.TryGet(amount, out int _);
            set.TryGet(amount, out float _);
            // Typed and mismatched reads must not box.
            using var measurement = AllocationMeasurement.Start();
            for (int i = 0; i < 100; i++)
            {
                set.TryGet(amount, out int _);
                set.TryGet(amount, out string _);
                set.TryGet(amount, out float _);
            }
            measurement.AssertNoAllocations();
        }

        [Test]
        public void VaultsKeepEveryKindOfValue()
        {
            var set = Create<Vault>();
            var values = new object[] { 7, 8L, 1.5f, 2.25, true, "text", new Vector2(1, 2), new Vector4(1, 2, 3, 4), new Vector2Int(3, 4), new Vector3Int(5, 6, 7), Color.red, set };
            for (int i = 0; i < values.Length; i++)
                set.SetAuthored(new VaultField(i + 1), values[i]);
            for (int i = 0; i < values.Length; i++)
                Assert.That(set.Get<object>(new VaultField(i + 1)), Is.EqualTo(values[i]), values[i].GetType().Name);
            Assert.Throws<ArgumentException>(() => set.SetAuthored(new VaultField(99), new object()));
        }
    }
}
