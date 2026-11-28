namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using Object = UnityEngine.Object;

    public sealed class SoapTestOwner : MonoBehaviour { }

    public class SoapTests
    {
        private static readonly VaultField Health = new VaultField(1101);
        private static readonly VaultField Speed = new VaultField(1102);
        private static readonly VaultField Target = new VaultField(1103);
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Destroy()
        {
            foreach (var item in created)
                if (item != null)
                    Object.DestroyImmediate(item);
            created.Clear();
        }

        private static IDisposable Session() => Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI), typeof(SoapSession));

        private T Asset<T>(string name = null)
            where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name ?? typeof(T).Name;
            created.Add(asset);
            return asset;
        }

        private Vault Player()
        {
            var vault = Asset<Vault>("Player");
            vault.SetAuthored(Health, 100, VaultFieldPersistence.Runtime);
            vault.SetAuthored(Speed, 4.5f);
            vault.SetAuthored(Target, vault, VaultFieldPersistence.Runtime);
            return vault;
        }

        private GameObject Host(string name = "SOAP host")
        {
            var host = new GameObject(name);
            created.Add(host);
            return host;
        }

        [Test]
        public void ReferencesReadAConstantOrAVaultField()
        {
            var player = Player();
            var constant = new VaultReference<float>(2f);
            var fromVault = new VaultReference<float>(player, Speed);
            Assert.That(constant.IsConstant && !fromVault.IsConstant, Is.True);
            Assert.That((float)constant, Is.EqualTo(2f));
            Assert.That(fromVault.Value, Is.EqualTo(4.5f));
            Assert.That(fromVault.TrySet(1f), Is.False, "an Authored field is read-only");
            Assert.That(constant.TrySet(1f), Is.False);
            Assert.That(constant.Subscribe(_ => { }), Is.EqualTo(default(SubscriptionToken)), "a constant never changes");
            Assert.That(() => new VaultReference<float>(null, Speed).Value, Throws.InvalidOperationException);
            Assert.That(new VaultReference<int>(player, Speed).TryGet(out _), Is.False);

            using var core = Session();
            var health = new VaultReference<int>(player, Health);
            var heard = new List<int>();
            health.Subscribe(heard.Add);
            Assert.That(health.TrySet(80), Is.True);
            Assert.That(health.Value, Is.EqualTo(80));
            Assert.That(heard, Is.EqualTo(new[] { 80 }));
        }

        [Test]
        public void ReferencesOfADerivedTypeFollowObjectFields()
        {
            var player = Player();
            var other = Asset<Vault>("Other");
            using var core = Session();
            var target = new VaultReference<Vault>(player, Target);
            Vault heard = null;
            target.Subscribe(value => heard = value);
            Assert.That(target.Value, Is.SameAs(player));
            player.Set<Object>(Target, other);
            Assert.That(heard, Is.SameAs(other));
            Assert.That(target.Value, Is.SameAs(other));
            Assert.That(() => new VaultReference<float>(player, Health).Subscribe(_ => { }), Throws.InvalidOperationException, "a value type must match the field");
        }

        [Test]
        public void ChannelsDeliverToTheirListenersInTheSessionOnly()
        {
            var died = Asset<VaultEvent>("Died");
            var damaged = Asset<VaultIntEvent>("Damaged");
            using (Threadlink.DeployIsolated(typeof(Iris)))
            {
                died.Raise();
                damaged.Raise(1);
                Assert.That(() => died.Subscribe(() => { }), Throws.InvalidOperationException, "listening needs a session");
            }

            int deaths = 0;
            var damage = new List<int>();
            using (Session())
            {
                var token = died.Subscribe(() => deaths++);
                damaged.Subscribe(damage.Add);
                died.Raise();
                damaged.Raise(7);
                damaged.Raise(3);
                Assert.That(died.ListenerCount, Is.EqualTo(1));
                Assert.That(damaged.RaisedCount, Is.EqualTo(2));
                token.Dispose();
                died.Raise();
            }
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(damage, Is.EqualTo(new[] { 7, 3 }));
            using (Session())
            {
                damaged.Raise(9);
                Assert.That(damaged.ListenerCount, Is.Zero, "a new session starts with no listeners");
                Assert.That(damaged.RaisedCount, Is.EqualTo(1));
            }
            Assert.That(damage, Has.Count.EqualTo(2));
        }

        [Test]
        public void ChannelListenersEndWithTheirOwnerAndRaisesAreAnnounced()
        {
            var died = Asset<VaultEvent>("Died");
            using var core = Session();
            var owner = Host().AddComponent<SoapTestOwner>();
            int heard = 0;
            died.Subscribe(owner, () => heard++);
            var raised = new List<VaultEventChannel>();
            using var announced = Iris.Subscribe<VaultEventRaised>(change => raised.Add(change.Channel));
            died.Raise();
            Object.DestroyImmediate(owner.gameObject);
            died.Raise();
            Assert.That(heard, Is.EqualTo(1));
            Assert.That(raised, Is.EqualTo(new[] { died, died }));
        }

        [Test]
        public void RaisingAllocatesNothing()
        {
            var damaged = Asset<VaultIntEvent>();
            var died = Asset<VaultEvent>();
            using var core = Session();
            int total = 0;
            Action<int> add = value => total += value;
            damaged.Subscribe(add);
            died.Subscribe(() => total++);
            damaged.Raise(1);
            died.Raise();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                damaged.Raise(1);
                died.Raise();
            }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
            Assert.That(total, Is.EqualTo(202));
        }

        [Test]
        public void ListenerComponentsRespondWhileEnabled()
        {
            var died = Asset<VaultEvent>();
            var damaged = Asset<VaultIntEvent>();
            using var core = Session();
            var host = Host();
            var listener = host.AddComponent<VaultEventListener>();
            var typed = host.AddComponent<VaultIntEventListener>();
            int deaths = 0;
            var damage = new List<int>();
            listener.Response.AddListener(() => deaths++);
            typed.Response.AddListener(damage.Add);
            listener.Channel = died;
            typed.Channel = damaged;
            died.Raise();
            damaged.Raise(5);
            host.SetActive(false);
            died.Raise();
            damaged.Raise(6);
            host.SetActive(true);
            damaged.Raise(7);
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(damage, Is.EqualTo(new[] { 5, 7 }));
        }

        [Test]
        public void RuntimeSetsTrackMembersInTheSessionOnly()
        {
            var enemies = Asset<GameObjectRuntimeSet>("Enemies");
            var goblin = Host("Goblin");
            using (Threadlink.DeployIsolated(typeof(Iris)))
                Assert.That(enemies.Add(goblin), Is.False, "without a session nothing is tracked");
            using (Session())
            {
                Assert.That(enemies.Add(goblin), Is.True);
                Assert.That(enemies.Add(goblin), Is.False);
                var member = Host("Orc").AddComponent<RuntimeSetMember>();
                member.Set = enemies;
                Assert.That(enemies.Count, Is.EqualTo(2));
                Assert.That(enemies[0], Is.SameAs(goblin));
                Assert.That(enemies.Contains(member.gameObject), Is.True);
                member.gameObject.SetActive(false);
                Assert.That(enemies.Count, Is.EqualTo(1));
                Assert.That(enemies.Remove(goblin), Is.True);
                Assert.That(enemies.Remove(goblin), Is.False);
                enemies.Add(goblin);
            }
            using (Session())
            {
                Assert.That(enemies.Count, Is.Zero, "every session starts empty");
                Assert.That(() => enemies[0], Throws.TypeOf<ArgumentOutOfRangeException>());
            }
        }

        [Test]
        public void BindingsPassFieldValuesWhileEnabled()
        {
            var player = Player();
            using var core = Session();
            var host = Host();
            host.SetActive(false);
            var health = host.AddComponent<VaultIntBinding>();
            var text = host.AddComponent<VaultTextBinding>();
            var speed = host.AddComponent<VaultFloatBinding>();
            var values = new List<int>();
            var texts = new List<string>();
            var speeds = new List<float>();
            health.Changed.AddListener(values.Add);
            text.Changed.AddListener(texts.Add);
            speed.Changed.AddListener(speeds.Add);
            health.Vault = text.Vault = speed.Vault = player;
            health.Field = text.Field = Health;
            speed.Field = Speed;
            text.Format = "HP {0}";
            host.SetActive(true);
            player.Set(Health, 90);
            host.SetActive(false);
            player.Set(Health, 80);
            Assert.That(values, Is.EqualTo(new[] { 100, 90 }), "the current value is passed on enable, then each change");
            Assert.That(texts, Is.EqualTo(new[] { "HP 100", "HP 90" }));
            Assert.That(speeds, Is.EqualTo(new[] { 4.5f }), "an Authored field is passed once");

            host.SetActive(true);
            var instance = player.CreateInstance();
            health.Instance = instance;
            instance.Set(Health, 10);
            player.Set(Health, 70);
            Assert.That(values, Is.EqualTo(new[] { 100, 90, 80, 100, 10 }), "an assigned instance is followed instead of the Vault");
        }
    }
}
