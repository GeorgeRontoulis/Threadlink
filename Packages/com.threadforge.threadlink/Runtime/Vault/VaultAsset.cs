namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// A typed definition: designer-edited authoring that <c>VaultAPI.Get</c> prepares into an immutable runtime value of
    /// <typeparamref name="T"/>, once per session, on first use.
    /// </summary>
    public abstract class VaultAsset<T> : VaultAuthoring, IVaultSource<T>
    {
        /// <summary>
        /// The definition type's schema. Defaults to a value derived from the runtime type <typeparamref name="T"/>, so a
        /// definition and its variants share it; override it to keep the schema when <typeparamref name="T"/> is renamed.
        /// </summary>
        public override Guid Schema => VaultSchema.Of(typeof(T));

        /// <inheritdoc />
        public override void ValidateDefinition() => new VaultContext().Prepare(this);

        /// <summary>
        /// Maps serialized/nested/polymorphic authoring into an immutable DTO. No runtime reflection is required. In a
        /// <c>partial</c> class, Threadlink generates it from the serialized fields when it is not written by hand.
        /// </summary>
        protected abstract T BuildRuntime(VaultContext context);

        /// <summary>A read-only copy of an authored collection, for runtime values; empty for null.</summary>
        protected static System.Collections.Generic.IReadOnlyList<TItem> ReadOnly<TItem>(System.Collections.Generic.IEnumerable<TItem> items) =>
            items == null ? Array.Empty<TItem>() : Array.AsReadOnly(System.Linq.Enumerable.ToArray(items));

        /// <summary>Validates the authoring and builds the runtime value. <c>VaultAPI.Get</c> calls this through preparation.</summary>
        public T Build(VaultContext context)
        {
            RequireCurrentVersion();
            ValidateAuthoring();
            return BuildRuntime(context);
        }
    }

    /// <summary>Explicit typed variant composition; no behavior graph or implicit gameplay system is supplied.</summary>
    public abstract class VaultVariant<T> : VaultAsset<T>
    {
        [SerializeField]
        [Tooltip("The Vault asset this variant inherits from. Enabled overrides replace its values.")]
        private VaultAsset<T> parent;
        public VaultAsset<T> Parent
        {
            get => parent;
            set => parent = value;
        }
        public override VaultAuthoring ParentSource => parent;

        /// <summary>Builds the root default if no parent is selected. Generated in a <c>partial</c> variant when not
        /// written by hand: every override's value.</summary>
        protected abstract T BuildDefault(VaultContext context);

        /// <summary>Applies only enabled overrides. Construct a new immutable representation. Generated in a
        /// <c>partial</c> variant when not written by hand.</summary>
        protected abstract T ApplyOverrides(T inherited, VaultContext context);

        protected sealed override T BuildRuntime(VaultContext context)
        {
            if (parent == null)
                return ApplyOverrides(BuildDefault(context), context);
            if (parent.Schema != Schema || parent.SchemaVersion != SchemaVersion)
                throw new InvalidOperationException(
                    "Variant schema is incompatible; explicit migration is required."
                );
            return ApplyOverrides(context.Prepare(parent).Value, context);
        }

        /// <summary>Reports the immediate inherited origin for inspector/user tools.</summary>
        public Guid InheritedOrigin => parent == null ? Identity : parent.Identity;
    }
}
