namespace Threadforge.Threadlink
{
    using System;

    /// <summary>
    /// A definition the game reads as it is, straight from the asset, like a <see cref="Vault"/>: for data a system
    /// compiles or reads while it runs, such as a level generator's recipe or a controller's tuning, where an edit in
    /// Play mode should apply at once. It has a permanent identity, a schema and an authored version, explicit
    /// migrations, and its own checks in <see cref="VaultAuthoring.ValidateAuthoring"/>, and it is listed and edited on
    /// the Vault page. Use <see cref="VaultAsset{T}"/> instead for data that must not change during a session: it
    /// prepares once into an immutable value.
    /// </summary>
    public abstract class VaultDefinition : VaultAuthoring
    {
        /// <summary>Identifies the definition type; derived from the type's name. Override with a fixed GUID only to keep
        /// it when the type is renamed.</summary>
        public override Guid Schema => VaultSchema.Of(GetType());

        /// <summary>Checks that the asset is authored with the current schema version, then runs its own checks.</summary>
        public sealed override void ValidateDefinition()
        {
            RequireCurrentVersion();
            ValidateAuthoring();
        }
    }
}
