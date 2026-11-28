namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using Object = UnityEngine.Object;

    public class VaultRuntimeTests
    {
        private static readonly VaultField Health = new VaultField(501);
        private static readonly VaultField MaximumHealth = new VaultField(502);
        private static readonly VaultField Title = new VaultField(503);
        private static readonly VaultField Portrait = new VaultField(504);
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Destroy()
        {
            foreach (var item in created)
                Object.DestroyImmediate(item);
            created.Clear();
        }

        private Vault Goblin()
        {
            var vault = ScriptableObject.CreateInstance<Vault>();
            created.Add(vault);
            JsonUtility.FromJsonOverwrite("{\"identity\":\"" + Guid.NewGuid().ToString("D") + "\",\"authoredVersion\":2}", vault);
            vault.SetAuthored(Health, 30, VaultFieldPersistence.Runtime);
            vault.SetAuthored(MaximumHealth, 30);
            vault.SetAuthored(Title, "Goblin", VaultFieldPersistence.Runtime);
            vault.SetAuthored(Portrait, vault, VaultFieldPersistence.Runtime);
            return vault;
        }

        [Test]
        public void RuntimeFieldsStartFromTheirAuthoredValueAndChangeInTheSession()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(30));
            goblin.Set(Health, 12);
            goblin.Set(Title, "Wounded goblin");
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(12));
            Assert.That(goblin.Get<string>(Title), Is.EqualTo("Wounded goblin"));
            Assert.That(goblin.Find(Health), Is.TypeOf<VaultValue.Integer>().And.Property("Value").EqualTo(30), "the asset keeps its authored value");
            Assert.That(goblin.IsRuntime(Health) && !goblin.IsRuntime(MaximumHealth), Is.True);

            goblin.Reset(Health);
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(30));
            Assert.That(goblin.Get<string>(Title), Is.EqualTo("Wounded goblin"));
            goblin.ResetAll();
            Assert.That(goblin.Get<string>(Title), Is.EqualTo("Goblin"));
        }

        [Test]
        public void RuntimeStateEndsWithTheSession()
        {
            var goblin = Goblin();
            using (Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI)))
                goblin.Set(Health, 1);
            using (Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI)))
                Assert.That(goblin.Get<int>(Health), Is.EqualTo(30), "a new session starts from the authored value");
        }

        [Test]
        public void AuthoredFieldsAreReadOnlyAtRuntime()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            Assert.That(() => goblin.Set(MaximumHealth, 99), Throws.InvalidOperationException.With.Message.Contains("Authored"));
            Assert.That(goblin.TrySet(MaximumHealth, 99), Is.False);
            Assert.That(goblin.TrySet(Health, "not a number"), Is.False, "a value of another type is refused");
            Assert.That(goblin.TrySet(new VaultField(999), 1), Is.False, "a field the Vault does not have is refused");
            Assert.That(goblin.Get<int>(MaximumHealth), Is.EqualTo(30));
        }

        [Test]
        public void RuntimeFieldsChangeOnlyWhileASessionRuns()
        {
            var goblin = Goblin();
            // A session without VaultAPI stands for no session, also when a Play mode session runs underneath.
            using var core = Threadlink.DeployIsolated(typeof(Iris));
            Assert.That(VaultAPI.TryGetSingleton(out _), Is.False);
            Assert.That(() => goblin.Set(Health, 1), Throws.InvalidOperationException.With.Message.Contains("session"));
            Assert.That(goblin.TrySet(Health, 1), Is.False);
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(30), "without VaultAPI, reads return the authored value");
        }

        [Test]
        public void EachVaultKeepsItsOwnRuntimeState()
        {
            var goblin = Goblin();
            var chief = ScriptableObject.CreateInstance<Vault>();
            created.Add(chief);
            chief.Parent = goblin;
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            chief.Set(Health, 50);
            Assert.That(chief.Get<int>(Health), Is.EqualTo(50));
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(30), "setting an inherited field changes only the Vault it is set on");
            goblin.Set(Health, 5);
            Assert.That(chief.Get<int>(Health), Is.EqualTo(50));
        }

        [Test]
        public void RuntimeReferencesReadAsTheirBaseTypes()
        {
            var goblin = Goblin();
            var other = ScriptableObject.CreateInstance<Vault>();
            created.Add(other);
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            goblin.Set(Portrait, other);
            Assert.That(goblin.Get<Object>(Portrait), Is.SameAs(other), "a derived reference sets an Object field");
            Assert.That(goblin.Get<ScriptableObject>(Portrait), Is.SameAs(other));
            Assert.That(goblin.TryGet(Portrait, out int _), Is.False);
            goblin.Set<Object>(Portrait, null);
            Assert.That(goblin.Get<Object>(Portrait), Is.Null);
        }

        [Test]
        public void ReadingAndWritingRuntimeFieldsAllocatesNothing()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            goblin.Set(Health, 1);
            goblin.Get<int>(Health);
            goblin.TryGet(Health, out string _);
            using var measurement = AllocationMeasurement.Start();
            for (int i = 0; i < 100; i++)
            {
                goblin.Set(Health, i);
                goblin.Get<int>(Health);
                goblin.TryGet(Health, out string _);
                goblin.Get<int>(MaximumHealth);
            }
            measurement.AssertNoAllocations();
        }
    }
}
