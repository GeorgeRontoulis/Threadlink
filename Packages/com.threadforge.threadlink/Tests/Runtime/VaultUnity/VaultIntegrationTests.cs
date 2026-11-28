namespace Threadforge.Threadlink.Tests
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Object = UnityEngine.Object;

    public class VaultIntegrationTests
    {
        private static readonly VaultField Damage = new VaultField(901);
        private static readonly VaultField Health = new VaultField(902);
        private readonly List<Object> created = new List<Object>();
        private readonly List<VaultAnimationEvent> heard = new List<VaultAnimationEvent>();

        [TearDown]
        public void Destroy()
        {
            foreach (var item in created)
                if (item != null)
                    Object.DestroyImmediate(item);
            created.Clear();
            heard.Clear();
        }

        private Vault Attack()
        {
            var vault = ScriptableObject.CreateInstance<Vault>();
            vault.name = "Slash";
            created.Add(vault);
            vault.SetAuthored(Damage, 12);
            vault.SetAuthored(Health, 30, VaultFieldPersistence.Runtime);
            return vault;
        }

        private VaultAnimationEvents Receiver()
        {
            var host = new GameObject("Animated");
            created.Add(host);
            return host.AddComponent<VaultAnimationEvents>();
        }

        [Test]
        public void AnimationEventsPassTheirVaultToListeners()
        {
            var slash = Attack();
            var events = Receiver();
            Assert.That(events.Animator, Is.SameAs(events.GetComponent<Animator>()));
            var token = events.Subscribe(heard.Add);
            events.ReceiveVault(new AnimationEvent { objectReferenceParameter = slash, stringParameter = "swing", intParameter = 2 });
            Assert.That(heard, Has.Count.EqualTo(1));
            Assert.That(heard[0].Vault, Is.SameAs(slash));
            Assert.That(heard[0].Animator, Is.SameAs(events.Animator));
            Assert.That(heard[0].Event.stringParameter, Is.EqualTo("swing"));
            Assert.That(heard[0].Vault.Get<int>(Damage), Is.EqualTo(12));
            token.Dispose();
            events.ReceiveVault(new AnimationEvent { objectReferenceParameter = slash });
            Assert.That(heard, Has.Count.EqualTo(1));
        }

        [Test]
        public void AnimationEventsWithoutAVaultAreReported()
        {
            var events = Receiver();
            events.Subscribe(heard.Add);
            LogAssert.Expect(LogType.Warning, new Regex("without a Vault"));
            events.ReceiveVault(new AnimationEvent { objectReferenceParameter = events.gameObject });
            LogAssert.Expect(LogType.Warning, new Regex("none"));
            events.ReceiveVault(new AnimationEvent());
            Assert.That(heard, Is.Empty);
        }

        [Test]
        public void AnimationEventListenersEndWithTheirOwner()
        {
            var slash = Attack();
            var events = Receiver();
            var host = new GameObject("Listener");
            created.Add(host);
            var owner = host.AddComponent<VaultTestOwner>();
            events.Subscribe(owner, heard.Add);
            Object.DestroyImmediate(host);
            events.ReceiveVault(new AnimationEvent { objectReferenceParameter = slash });
            Assert.That(heard, Is.Empty);
            Assert.That(() => events.Subscribe(null, heard.Add), Throws.ArgumentNullException);
        }

        [Test]
        public void TheRuntimeMonitorShowsChangedValues()
        {
            var slash = Attack();
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            VaultAPI.TryGetSingleton(out var api);
            slash.Set(Health, 7);
            var instance = slash.CreateInstance();
            slash.Subscribe<int>(Health, _ => { });
            var report = new MonitorReport();
            report.Begin(true);
            api.Report(report);
            Assert.That(report.Caption, Does.StartWith("1 Vaults changed, 1 instances"));
            Assert.That(report.Lines.Any(line => line.Kind == MonitorLineKind.Reference && line.Target == slash && line.Value == "1 changed"), Is.True);
            Assert.That(report.Lines.Any(line => line.Label.Trim() == Health.ToString() && line.Value == "7"), Is.True, "changed fields show their current values");
            Assert.That(report.Lines.Any(line => line.Label == "Field listeners" && line.Value == "1"), Is.True);
            instance.Dispose();
        }

        [Test]
        public void ValuesFormatForTools()
        {
            Assert.That(VaultValue.Format(1.23456f), Is.EqualTo("1.235"));
            Assert.That(VaultValue.Format("Goblin"), Is.EqualTo("\"Goblin\""));
            Assert.That(VaultValue.Format(null), Is.EqualTo("None"));
            var slash = Attack();
            Assert.That(VaultValue.Format(slash), Is.EqualTo("Slash"));
            Assert.That(new VaultField(987654).ToString(), Is.EqualTo("Vault field 987654"), "a field no ID domain defines shows its value");
        }
    }
}
