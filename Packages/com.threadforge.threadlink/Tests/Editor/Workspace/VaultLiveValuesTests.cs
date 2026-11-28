namespace Threadforge.Threadlink.Editor.Tests
{
    using System;
    using NUnit.Framework;
    using UnityEngine;
    using Object = UnityEngine.Object;

    public class VaultLiveValuesTests
    {
        private static readonly VaultField Health = new VaultField(951);
        private static readonly VaultField Speed = new VaultField(952);
        private static readonly VaultField Title = new VaultField(953);

        [Test]
        public void LiveRowsShowRuntimeFieldsWithTheirCurrentAndAuthoredValues()
        {
            var basis = ScriptableObject.CreateInstance<Vault>();
            var goblin = ScriptableObject.CreateInstance<Vault>();
            try
            {
                basis.SetAuthored(Title, "Goblin", VaultFieldPersistence.Runtime);
                goblin.SetAuthored(Health, 30, VaultFieldPersistence.Runtime);
                goblin.SetAuthored(Speed, 2.5f);
                goblin.Parent = basis;
                using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
                goblin.Set(Health, 12);
                var rows = VaultLiveValues.Rows(goblin);
                Assert.That(rows, Has.Count.EqualTo(2), "Authored fields are not listed; inherited Runtime fields are");
                Assert.That(rows[0], Is.EqualTo((Health.ToString(), "12", "30", true)));
                Assert.That(rows[1], Is.EqualTo((Title.ToString(), "\"Goblin\"", "\"Goblin\"", false)));
                goblin.Reset(Health);
                Assert.That(VaultLiveValues.Rows(goblin)[0].changed, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(goblin);
                Object.DestroyImmediate(basis);
            }
        }

        [Test]
        public void FieldsAreNamedFromTheProjectsIdDomains()
        {
            foreach (var (value, name) in VaultFieldNames.Known())
            {
                Assert.That(VaultFieldLabels.Name(value), Is.EqualTo(name));
                Assert.That(new VaultField(value).ToString(), Is.EqualTo(name));
            }
            Assert.That(VaultFieldLabels.Name(int.MinValue + 7), Is.Null);
            Assert.That(new VaultField(int.MinValue + 7).ToString(), Does.StartWith("Vault field "));
        }
    }
}
