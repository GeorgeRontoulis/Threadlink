namespace Threadforge.Threadlink.Tests
{
    using System;
    using NUnit.Framework;

    public class VaultTests
    {
        private sealed class Source : IVaultSource<string>
        {
            public Guid Identity { get; set; } = Guid.NewGuid();
            public Guid Schema => new Guid("8abfe96c-44ac-43ea-83a7-eaf13b3b6732");
            public int SchemaVersion => 1;
            public Source Parent;

            public string Build(VaultContext context) =>
                Parent == null ? "immutable" : context.Prepare(Parent).Value;
        }

        [Test]
        public void ReferenceCyclesAndDuplicateIdentitiesAreRejected()
        {
            var a = new Source();
            var b = new Source { Parent = a };
            a.Parent = b;
            Assert.Throws<InvalidOperationException>(() => new VaultContext().Prepare(a));
            a.Parent = null;
            var context = new VaultContext();
            var prepared = context.Prepare(a);
            Assert.That(context.Prepare(a), Is.SameAs(prepared));
            Assert.Throws<InvalidOperationException>(
                () => context.Prepare(new Source { Identity = a.Identity })
            );
        }

        [Test]
        public void OverridesResetToInheritance()
        {
            var field = new VaultOverride<int> { Enabled = true, Value = 42 };
            Assert.That(field.Resolve(5), Is.EqualTo(42));
            field.Reset();
            Assert.That(field.Resolve(5), Is.EqualTo(5));
        }

        [Test]
        public void FieldIdsCompareByTheirStableValue()
        {
            var damage = new VaultField(1958);
            Assert.That(damage, Is.EqualTo(new VaultField(1958)));
            Assert.That(damage, Is.Not.EqualTo(new VaultField(77)));
            Assert.That(damage.GetHashCode(), Is.EqualTo(1958));
            Assert.That(damage.IsAssigned && !default(VaultField).IsAssigned, Is.True);
        }
    }
}
