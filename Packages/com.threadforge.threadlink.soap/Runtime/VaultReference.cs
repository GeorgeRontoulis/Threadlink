namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// A value chosen in the Inspector as either a constant or a field of a Vault, such as a speed that is 5 on most
    /// enemies and the player's Speed field on a follower. Code reads <see cref="Value"/> the same either way; a Vault
    /// field reads its current value, so a Runtime field changes as the game sets it.
    /// </summary>
    /// <typeparam name="T">The value's type, such as <c>float</c> or <c>Sprite</c>. A Vault field must hold it, or a type it derives from for references.</typeparam>
    [Serializable]
    public sealed class VaultReference<T>
    {
        [SerializeField]
        [Tooltip("Use a constant, or read a field of a Vault.")]
        private bool useVault;

        [SerializeField]
        private T constant;

        [SerializeField]
        private Vault vault;

        [SerializeField]
        private VaultField field;

        /// <summary>A reference holding the type's default constant.</summary>
        public VaultReference() { }

        /// <summary>A reference holding <paramref name="constant"/>.</summary>
        public VaultReference(T constant) => this.constant = constant;

        /// <summary>A reference reading <paramref name="field"/> of <paramref name="vault"/>.</summary>
        public VaultReference(Vault vault, VaultField field)
        {
            useVault = true;
            this.vault = vault;
            this.field = field;
        }

        /// <summary>Whether the reference holds a constant rather than reading a Vault.</summary>
        public bool IsConstant => !useVault;

        /// <summary>The Vault it reads, or null for a constant.</summary>
        public Vault Vault => useVault ? vault : null;

        /// <summary>The field it reads.</summary>
        public VaultField Field => field;

        /// <summary>The constant, or the Vault field's current value. Throws when the Vault is missing or has no such value.</summary>
        public T Value =>
            !useVault ? constant
            : vault == null ? throw new InvalidOperationException("The Vault reference has no Vault. Assign one, or use a constant.")
            : vault.Get<T>(field);

        /// <summary>The value, as <see cref="Value"/>; false instead of throwing.</summary>
        public bool TryGet(out T value)
        {
            if (!useVault)
            {
                value = constant;
                return true;
            }
            if (vault == null)
            {
                value = default;
                return false;
            }
            return vault.TryGet(field, out value);
        }

        /// <summary>Sets the referenced Runtime field. False for a constant, an Authored field, or when the Vault cannot take the value.</summary>
        public bool TrySet(T value) => useVault && vault != null && vault.TrySet(field, value);

        /// <summary>
        /// Calls <paramref name="callback"/> whenever the referenced Runtime field changes, as
        /// <see cref="Vault.Subscribe{T}(VaultField, Action{T})"/>. A constant or an Authored field never changes, so the
        /// token does nothing.
        /// </summary>
        public SubscriptionToken Subscribe(Action<T> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            if (!useVault || vault == null || !vault.IsRuntime(field))
                return default;
            var stored = vault.Find(field).ValueType;
            // The field's own type, or a mismatch that Subscribe reports.
            if (stored == typeof(T) || typeof(T).IsValueType || !stored.IsAssignableFrom(typeof(T)))
                return vault.Subscribe(field, callback);
            // A reference of a derived type, such as a Sprite read from an Object field.
            return vault.ListenAny(null, field, cell =>
            {
                if (cell.BoxedValue is T value)
                    callback(value);
                else if (cell.BoxedValue == null)
                    callback(default);
            });
        }

        /// <summary>As <see cref="Subscribe(Action{T})"/>, also ending when <paramref name="owner"/> is destroyed.</summary>
        public SubscriptionToken Subscribe(MonoBehaviour owner, Action<T> callback) => Iris.Own(owner, Subscribe(callback));

        /// <summary>The reference's current value.</summary>
        public static implicit operator T(VaultReference<T> reference) => reference.Value;

        /// <inheritdoc />
        public override string ToString() => useVault ? (vault != null ? vault.name : "No Vault") + "." + field : constant?.ToString() ?? "None";
    }
}
