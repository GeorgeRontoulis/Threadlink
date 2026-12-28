namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// A typed key of a <see cref="Vault"/>: the stable value of an ID domain entry that extends Vault fields,
    /// generated as <c>VaultFields.Name</c>. Renaming the entry keeps the value, so Vaults and code that use it keep
    /// working. Fields of this type show a dropdown of the project's Vault fields.
    /// </summary>
    [Serializable]
    // The editor registers the name resolver at code load.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public struct VaultField : IEquatable<VaultField>
    {
        [SerializeField]
        private int value;

        /// <summary>A field by its stable value. Generated code calls this.</summary>
        public VaultField(int value) => this.value = value;

        /// <summary>The stable value; zero is none.</summary>
        public int Value => value;

        /// <summary>Whether the key names a field.</summary>
        public bool IsAssigned => value != 0;

        /// <inheritdoc />
        public bool Equals(VaultField other) => value == other.value;

        /// <inheritdoc />
        public override bool Equals(object other) => other is VaultField field && Equals(field);

        /// <inheritdoc />
        public override int GetHashCode() => value;

        /// <summary>The field's generated name when the Editor knows it, such as <c>Health</c>, otherwise "Vault field" and its value.</summary>
        public override string ToString() => (Names?.Invoke(value)) ?? "Vault field " + value;

        // Set by the Editor from the project's ID domains, so messages and tools name fields. Players have no names.
        internal static Func<int, string> Names;
    }
}
