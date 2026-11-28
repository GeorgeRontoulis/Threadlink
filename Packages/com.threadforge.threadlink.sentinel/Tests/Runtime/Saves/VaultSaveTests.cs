namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections;
    using Cysharp.Threading.Tasks;
    using MessagePack;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Object = UnityEngine.Object;

    [Save("threadlink-tests-sentinel-vault", 1)]
    [MessagePackObject]
    public sealed partial class SentinelVaultSave
    {
        [Key(0)]
        public int Level { get; set; }

        [Key(1)]
        public VaultSnapshot Goblin { get; set; }
    }

    public sealed class VaultSaveTests
    {
        private static readonly VaultField Health = new VaultField(701);
        private static readonly VaultField Title = new VaultField(702);

        private static IEnumerator Wait<T>(UniTask<T> running, Action<T> done)
        {
            var awaiter = running.GetAwaiter();
            while (!awaiter.IsCompleted)
                yield return null;
            done(awaiter.GetResult());
        }

        [Test]
        public void EveryKindOfValueRoundTrips()
        {
            var snapshot = new VaultSnapshot();
            object[] values =
            {
                42, 9_000_000_000L, 1.5f, 2.25, true, "text", null, new Vector2(1, 2), new Vector3(1, 2, 3),
                new Vector4(1, 2, 3, 4), new Vector2Int(5, 6), new Vector3Int(7, 8, 9), new Color(0.1f, 0.2f, 0.3f, 0.4f),
                new Quaternion(0.5f, 0.5f, 0.5f, 0.5f),
            };
            for (int i = 0; i < values.Length; i++)
                snapshot.Add(new VaultField(100 + i), values[i]);
            var options = MessagePackSerializerOptions.Standard.WithResolver(SentinelResolver.Instance);
            var read = MessagePackSerializer.Deserialize<VaultSnapshot>(MessagePackSerializer.Serialize(snapshot, options), options);
            Assert.That(read.Count, Is.EqualTo(values.Length));
            for (int i = 0; i < values.Length; i++)
            {
                Assert.That(read[i].Field, Is.EqualTo(new VaultField(100 + i)));
                Assert.That(read[i].Value, Is.EqualTo(values[i]));
                Assert.That(read[i].Value?.GetType(), Is.EqualTo(values[i]?.GetType()), "each value keeps its type");
            }
            Assert.That(MessagePackSerializer.Deserialize<VaultSnapshot>(MessagePackSerializer.Serialize<VaultSnapshot>(null, options), options), Is.Null);
        }

        [Test]
        public void UnknownKindsFailExplicitly()
        {
            // [[1, 99, 0]]: field 1 with a kind no version of Threadlink writes.
            byte[] bytes = { 0x91, 0x93, 0x01, 0x63, 0x00 };
            var options = MessagePackSerializerOptions.Standard.WithResolver(SentinelResolver.Instance);
            Assert.That(() => MessagePackSerializer.Deserialize<VaultSnapshot>(bytes, options), Throws.InstanceOf<MessagePackSerializationException>());
        }

        [UnityTest]
        public IEnumerator SavesHoldVaultSnapshots()
        {
            var goblin = ScriptableObject.CreateInstance<Vault>();
            try
            {
                goblin.SetAuthored(Health, 30, VaultFieldPersistence.Runtime);
                goblin.SetAuthored(Title, "Goblin", VaultFieldPersistence.Runtime);
                var playing = goblin.CreateInstance();
                playing.Set(Health, 11);
                PersistenceResult<SlotSummary> saved = default;
                yield return Wait(Sentinel.Saves.SaveAsync(2, new SentinelVaultSave { Level = 3, Goblin = playing.Capture() }), result => saved = result);
                Assert.That(saved.Succeeded, Is.True, saved.Message);
                playing.Dispose();

                PersistenceResult<SentinelVaultSave> loaded = default;
                yield return Wait(Sentinel.Saves.LoadAsync<SentinelVaultSave>(2), result => loaded = result);
                Assert.That(loaded.Succeeded, Is.True, loaded.Message);
                var restored = goblin.CreateInstance();
                var result = restored.Restore(loaded.Value.Goblin);
                Assert.That(result.Restored, Is.EqualTo(1));
                Assert.That(restored.Get<int>(Health), Is.EqualTo(11));
                Assert.That(restored.Get<string>(Title), Is.EqualTo("Goblin"));
                Assert.That(loaded.Value.Level, Is.EqualTo(3));
                restored.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(goblin);
            }
            PersistenceResult deleted = default;
            yield return Wait(Sentinel.Saves.DeleteAsync<SentinelVaultSave>(2), result => deleted = result);
            Assert.That(deleted.Succeeded, Is.True);
        }
    }
}
