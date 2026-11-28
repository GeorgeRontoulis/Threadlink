namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// A Vault asset: an authored definition with a permanent identity, a schema and an authored version, validated and
    /// migrated explicitly. <see cref="VaultAsset{T}"/> definitions prepare into a runtime value with
    /// <c>VaultAPI.Get</c>; <see cref="Vault"/> containers are read as they are.
    /// </summary>
    public abstract class VaultAuthoring : ScriptableObject
    {
        [SerializeField, HideInInspector]
        private string identity;

        // Zero until the asset records the version it is authored with: the type's current version when it is created.
        [SerializeField, HideInInspector]
        private int authoredVersion;

        /// <summary>The asset's permanent identity, assigned when it is created and kept when it is moved or renamed.</summary>
        public Guid Identity
        {
            get
            {
                if (Guid.TryParse(identity, out var value) && value != Guid.Empty)
                    return value;
#if UNITY_EDITOR
                if (UnityEditor.AssetDatabase.Contains(this))
                    throw new InvalidOperationException("Definition identity is missing. Select the asset so the Inspector assigns one.");
#endif
                // A definition created at runtime is identified for its lifetime only.
                identity = Guid.NewGuid().ToString("D");
                authoredVersion = SchemaVersion;
                return new Guid(identity);
            }
        }

        /// <summary>Identifies the definition type; definitions and variants that share data share it.</summary>
        public abstract Guid Schema { get; }

        /// <summary>The current authoring layout version. Defaults to 1; raise it and implement
        /// <see cref="MigrateAuthoring"/> when the authored fields change.</summary>
        public virtual int SchemaVersion => 1;

        /// <summary>The schema version the asset was authored with.</summary>
        public int AuthoredVersion => authoredVersion == 0 ? SchemaVersion : authoredVersion;

        /// <summary>
        /// Records the current schema version on a new asset. A loaded asset keeps the version it was saved with. Call the
        /// base method when overriding.
        /// </summary>
        protected virtual void Awake()
        {
            if (authoredVersion == 0)
                authoredVersion = SchemaVersion;
        }

        /// <summary>The asset this one inherits from, or null.</summary>
        public virtual VaultAuthoring ParentSource => null;

        /// <summary>Checks the asset as the game would use it, throwing with the problem.</summary>
        public abstract void ValidateDefinition();

        /// <summary>Optional checks of the authored data. Throw to reject the asset.</summary>
        protected virtual void ValidateAuthoring() { }

        /// <summary>Game-defined explicit conversion. Implement old-version readers rather than silently reinterpreting data.</summary>
        protected virtual void MigrateAuthoring(int sourceVersion) =>
            throw new NotSupportedException("No authoring migration is registered.");

        /// <summary>Throws unless the asset is authored with the current schema version.</summary>
        protected void RequireCurrentVersion()
        {
            if (AuthoredVersion != SchemaVersion)
                throw new InvalidOperationException("Explicit authoring migration is required.");
        }

        /// <summary>Runs an explicit migration in authoring tools; version commits only after successful conversion/validation.</summary>
        public void ApplyAuthoringMigration()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                throw new InvalidOperationException("Authoring migrations run in Edit mode only.");
            if (AuthoredVersion == SchemaVersion)
                return;
            MigrateAuthoring(AuthoredVersion);
            ValidateAuthoring();
            authoredVersion = SchemaVersion;
#else
            throw new NotSupportedException("Migrate authored definitions in the Editor before building.");
#endif
        }

#if UNITY_EDITOR
        /// <summary>Assigns the identity of a new asset. Call the base method when overriding.</summary>
        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(identity))
            {
                identity = Guid.NewGuid().ToString("D");
                authoredVersion = SchemaVersion;
                UnityEditor.EditorUtility.SetDirty(this);
            }
            else if (authoredVersion == 0)
            {
                authoredVersion = SchemaVersion;
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }
#endif
    }
}
