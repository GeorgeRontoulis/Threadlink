namespace Threadforge.Threadlink.Tests
{
    using System;
    using NUnit.Framework;
    using UnityEngine;

    public sealed class TuningDefinition : VaultDefinition
    {
        public float Speed = 2;

        protected override void ValidateAuthoring()
        {
            if (Speed <= 0)
                throw new InvalidOperationException("Speed must be positive.");
        }
    }

    public sealed class VaultDefinitionTests
    {
        [Test]
        public void ADefinitionIsReadAsItIsAndValidatesItsOwnData()
        {
            var definition = ScriptableObject.CreateInstance<TuningDefinition>();
            try
            {
                Assert.That(definition.Schema, Is.EqualTo(VaultSchema.Of(typeof(TuningDefinition))));
                Assert.That(definition.Schema, Is.Not.EqualTo(Guid.Empty));
                Assert.That(definition.AuthoredVersion, Is.EqualTo(definition.SchemaVersion));
                Assert.DoesNotThrow(definition.ValidateDefinition);
                definition.Speed = 3;
                Assert.That(definition.Speed, Is.EqualTo(3), "Edits apply at once; nothing is prepared.");
                definition.Speed = 0;
                Assert.That(() => definition.ValidateDefinition(), Throws.InvalidOperationException.With.Message.Contains("Speed"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }
    }
}
