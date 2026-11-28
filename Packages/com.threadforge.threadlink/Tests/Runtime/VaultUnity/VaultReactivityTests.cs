namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Object = UnityEngine.Object;

    public sealed class VaultTestOwner : MonoBehaviour { }

    public class VaultReactivityTests
    {
        private static readonly VaultField Health = new VaultField(601);
        private static readonly VaultField MaximumHealth = new VaultField(602);
        private static readonly VaultField Title = new VaultField(603);
        private static readonly VaultField Portrait = new VaultField(604);
        private static readonly VaultField Position = new VaultField(605);
        private readonly List<Object> created = new List<Object>();
        private readonly List<int> heard = new List<int>();

        [TearDown]
        public void Destroy()
        {
            foreach (var item in created)
                if (item != null)
                    Object.DestroyImmediate(item);
            created.Clear();
            heard.Clear();
        }

        private Vault Goblin()
        {
            var vault = ScriptableObject.CreateInstance<Vault>();
            vault.name = "Goblin";
            created.Add(vault);
            JsonUtility.FromJsonOverwrite("{\"identity\":\"" + Guid.NewGuid().ToString("D") + "\",\"authoredVersion\":2}", vault);
            vault.SetAuthored(Health, 30, VaultFieldPersistence.Runtime);
            vault.SetAuthored(MaximumHealth, 30);
            vault.SetAuthored(Title, "Goblin", VaultFieldPersistence.Runtime);
            vault.SetAuthored(Portrait, vault, VaultFieldPersistence.Runtime);
            vault.SetAuthored(Position, Vector3.zero, VaultFieldPersistence.Runtime);
            return vault;
        }

        private VaultTestOwner Owner()
        {
            var host = new GameObject("Vault test owner");
            created.Add(host);
            return host.AddComponent<VaultTestOwner>();
        }

        private void Heard(int value) => heard.Add(value);

        [Test]
        public void ListenersHearChangesUntilTheirTokenIsDisposed()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            var token = goblin.Subscribe<int>(Health, Heard);
            goblin.Set(Health, 20);
            goblin.Set(Health, 20);
            goblin.Set(Health, 10);
            goblin.Reset(Health);
            Assert.That(heard, Is.EqualTo(new[] { 20, 10, 30 }), "a listener hears each change once, resets included");
            token.Dispose();
            token.Dispose();
            goblin.Set(Health, 5);
            Assert.That(heard, Has.Count.EqualTo(3));
        }

        [Test]
        public void ListenersEndWithTheirOwnerAndWithTheSession()
        {
            var goblin = Goblin();
            var owner = Owner();
            using (Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI)))
            {
                goblin.Subscribe<int>(Health, owner, Heard);
                goblin.Subscribe<int>(Health, value => heard.Add(-value));
                goblin.Set(Health, 1);
                Object.DestroyImmediate(owner.gameObject);
                goblin.Set(Health, 2);
            }
            Assert.That(heard, Is.EqualTo(new[] { 1, -1, -2 }));
            using (Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI)))
                goblin.Set(Health, 3);
            Assert.That(heard, Has.Count.EqualTo(3), "a new session starts with no listeners");
        }

        [Test]
        public void ListenersAreCheckedAndIsolatedFromEachOther()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            Assert.That(() => goblin.Subscribe<int>(MaximumHealth, Heard), Throws.InvalidOperationException.With.Message.Contains("never changes"));
            Assert.That(() => goblin.Subscribe<float>(Health, _ => { }), Throws.InvalidOperationException.With.Message.Contains("Int32"));
            Assert.That(() => goblin.Subscribe<int>(Health, null), Throws.ArgumentNullException);

            goblin.Subscribe<int>(Health, _ => throw new InvalidOperationException("listener failure"));
            goblin.Subscribe<int>(Health, value =>
            {
                Heard(value);
                if (value > 10)
                    goblin.Set(Health, 10);
            });
            LogAssert.Expect(LogType.Exception, new Regex("listener failure"));
            LogAssert.Expect(LogType.Exception, new Regex("listener failure"));
            goblin.Set(Health, 15);
            Assert.That(heard, Is.EqualTo(new[] { 15, 10 }), "a throwing listener does not stop the others, and a listener can set the field");
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(10));
        }

        [Test]
        public void ChangesArePublishedThroughIris()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            var changes = new List<VaultChanged>();
            using var token = Iris.Subscribe<VaultChanged>(changes.Add);
            var instance = goblin.CreateInstance();
            goblin.Set(Title, "Boss");
            goblin.Set(Title, "Boss");
            instance.Set(Health, 4);
            Assert.That(changes, Has.Count.EqualTo(2));
            Assert.That(changes[0].Vault, Is.SameAs(goblin));
            Assert.That(changes[0].Instance, Is.Null);
            Assert.That(changes[0].Field, Is.EqualTo(Title));
            Assert.That(changes[1].Instance, Is.SameAs(instance));
            Assert.That(changes[1].Field, Is.EqualTo(Health));
        }

        [Test]
        public void InstancesKeepTheirOwnRuntimeFields()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            goblin.Set(Health, 1);
            var first = goblin.CreateInstance();
            var second = goblin.CreateInstance();
            Assert.That(first.Get<int>(Health), Is.EqualTo(30), "an instance starts from the authored value");
            first.Set(Health, 12);
            Assert.That(first.Get<int>(Health), Is.EqualTo(12));
            Assert.That(second.Get<int>(Health), Is.EqualTo(30));
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(1));
            Assert.That(first.Get<int>(MaximumHealth), Is.EqualTo(30), "authored fields read from the Vault");
            Assert.That(() => first.Set(MaximumHealth, 1), Throws.InvalidOperationException);
            first.Subscribe<int>(Health, Heard);
            second.Set(Health, 7);
            first.Set(Health, 8);
            first.ResetAll();
            Assert.That(heard, Is.EqualTo(new[] { 8, 30 }));
            Assert.That(first.Vault, Is.SameAs(goblin));
            Assert.That(first.IsAlive, Is.True);
        }

        [Test]
        public void InstancesEndWhenDisposedWhenTheirOwnerIsDestroyedAndWithTheSession()
        {
            var goblin = Goblin();
            VaultInstance outlived;
            using (Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI)))
            {
                var instance = goblin.CreateInstance();
                instance.Set(Health, 3);
                instance.Dispose();
                instance.Dispose();
                Assert.That(instance.IsAlive, Is.False);
                Assert.That(instance.Get<int>(Health), Is.EqualTo(30), "an ended instance reads authored values");
                Assert.That(() => instance.Set(Health, 1), Throws.InvalidOperationException.With.Message.Contains("disposed"));
                Assert.That(instance.TrySet(Health, 1), Is.False);

                var owner = Owner();
                var owned = goblin.CreateInstance(owner);
                Object.DestroyImmediate(owner.gameObject);
                Assert.That(owned.IsAlive, Is.False, "an owned instance ends with its owner");

                outlived = goblin.CreateInstance();
                outlived.Set(Health, 9);
            }
            Assert.That(outlived.IsAlive, Is.False);
            Assert.That(outlived.Get<int>(Health), Is.EqualTo(30));
            using (Threadlink.DeployIsolated(typeof(Iris)))
                Assert.That(() => goblin.CreateInstance(), Throws.InvalidOperationException.With.Message.Contains("session"));
        }

        [Test]
        public void SnapshotsCaptureChangedFieldsAndRestoreThem()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            goblin.Set(Health, 12);
            goblin.Set(Title, "Boss");
            goblin.Reset(Title);
            goblin.Set(Position, new Vector3(1, 2, 3));
            goblin.Get<string>(Title);
            var snapshot = goblin.Capture();
            Assert.That(snapshot.Count, Is.EqualTo(2), "only fields changed from their authored value are saved");
            Assert.That(snapshot.Contains(Health) && snapshot.Contains(Position) && !snapshot.Contains(Title), Is.True);

            var restored = goblin.CreateInstance();
            restored.Set(Title, "Stale");
            restored.Subscribe<string>(Title, title => heard.Add(title.Length));
            var result = restored.Restore(snapshot);
            Assert.That(result.Restored, Is.EqualTo(2));
            Assert.That(result.Skipped, Is.Zero);
            Assert.That(restored.Get<int>(Health), Is.EqualTo(12));
            Assert.That(restored.Get<Vector3>(Position), Is.EqualTo(new Vector3(1, 2, 3)));
            Assert.That(restored.Get<string>(Title), Is.EqualTo("Goblin"), "fields the snapshot leaves out return to their authored values");
            Assert.That(heard, Is.EqualTo(new[] { "Goblin".Length }));
            Assert.That(restored.Capture().Count, Is.EqualTo(2));
        }

        [Test]
        public void RestoringSkipsFieldsThatNoLongerFit()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            var snapshot = new VaultSnapshot();
            snapshot.Add(Health, 5);
            snapshot.Add(MaximumHealth, 99);
            snapshot.Add(Title, 3);
            snapshot.Add(new VaultField(999), 1);
            snapshot.Add(Health, 6);
            Assert.That(snapshot.Count, Is.EqualTo(4), "adding a field again replaces its value");
            var result = goblin.Restore(snapshot);
            Assert.That(result.Restored, Is.EqualTo(1));
            Assert.That(result.Skipped, Is.EqualTo(3), "a removed field, an Authored field and a changed type are skipped");
            Assert.That(goblin.Get<int>(Health), Is.EqualTo(6));
            Assert.That(goblin.Get<int>(MaximumHealth), Is.EqualTo(30));
        }

        [Test]
        public void SnapshotsRefuseValuesSavesCannotStore()
        {
            var goblin = Goblin();
            using (Threadlink.DeployIsolated(typeof(Iris)))
                Assert.That(() => goblin.Capture(), Throws.InvalidOperationException, "capturing needs a session");
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            goblin.Set<Object>(Portrait, null);
            Assert.That(() => goblin.Capture(), Throws.TypeOf<NotSupportedException>().With.Message.Contains(Portrait.ToString()));
            goblin.Reset(Portrait);
            Assert.That(goblin.Capture().Count, Is.Zero);
            var snapshot = new VaultSnapshot();
            Assert.That(() => snapshot.Add(Health, goblin), Throws.ArgumentException);
            Assert.That(() => snapshot.Add(default, 1), Throws.ArgumentException);
            Assert.That(VaultSnapshot.Supports(typeof(Quaternion)) && !VaultSnapshot.Supports(typeof(Object)), Is.True);
        }

        [Test]
        public void ListenedAndInstancedFieldsReadAndWriteWithoutAllocating()
        {
            var goblin = Goblin();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            Action<int> listener = Heard;
            goblin.Subscribe(Health, listener);
            var instance = goblin.CreateInstance();
            instance.Subscribe(Health, listener);
            using var changes = Iris.Subscribe<VaultChanged>(OnChanged);
            heard.Capacity = 1024;
            for (int i = 0; i < 2; i++)
            {
                goblin.Set(Health, i);
                instance.Set(Health, i);
                instance.Get<int>(Health);
            }
            using var measurement = AllocationMeasurement.Start();
            for (int i = 2; i < 102; i++)
            {
                goblin.Set(Health, i);
                instance.Set(Health, i);
                instance.Get<int>(Health);
                instance.Get<int>(MaximumHealth);
            }
            measurement.AssertNoAllocations();
            Assert.That(heard, Has.Count.EqualTo(204));
        }

        private static void OnChanged(VaultChanged change) { }
    }
}
