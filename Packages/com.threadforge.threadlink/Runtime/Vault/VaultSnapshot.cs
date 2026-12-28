namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Saved Runtime fields of a <see cref="Vault"/> or <see cref="VaultInstance"/>, from <see cref="Vault.Capture"/>:
    /// each field's stable integer value with its value. Keys are the fields' values, never their names, so a snapshot
    /// survives renaming a field. Sentinel saves it inside <c>[Save]</c> types; other storage can read
    /// <see cref="this[int]"/> and rebuild one with <see cref="Add"/>.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class VaultSnapshot
    {
        /// <summary>One saved field.</summary>
        public readonly struct Entry
        {
            internal Entry(VaultField field, object value)
            {
                Field = field;
                Value = value;
            }

            /// <summary>The field.</summary>
            public VaultField Field { get; }

            /// <summary>Its value: one of the types <see cref="Supports"/> accepts. Only text can be null.</summary>
            public object Value { get; }
        }

        private static readonly HashSet<Type> supported = new HashSet<Type>
        {
            typeof(int), typeof(long), typeof(float), typeof(double), typeof(bool), typeof(string),
            typeof(Vector2), typeof(Vector3), typeof(Vector4), typeof(Vector2Int), typeof(Vector3Int),
            typeof(Color), typeof(Quaternion),
        };

        private readonly List<Entry> entries = new List<Entry>();

        /// <summary>The number of saved fields.</summary>
        public int Count => entries.Count;

        /// <summary>The saved field at <paramref name="index"/>, in capture order.</summary>
        public Entry this[int index] => entries[index];

        /// <summary>Whether values of <paramref name="type"/> can be saved: numbers, text, true/false, Unity vectors, colors and rotations.</summary>
        public static bool Supports(Type type) => type != null && supported.Contains(type);

        /// <summary>Whether the snapshot has the field.</summary>
        public bool Contains(VaultField field) => IndexOf(field) >= 0;

        /// <summary>Adds a field, or replaces its value. Throws for a field without an ID or a value saves cannot store.</summary>
        public void Add(VaultField field, object value)
        {
            if (!field.IsAssigned)
                throw new ArgumentException("The field has no ID.", nameof(field));
            if (value != null && !Supports(value.GetType()))
                throw new ArgumentException($"A {value.GetType().Name} cannot be saved. Save numbers, text, true/false, vectors, colors or rotations.", nameof(value));
            int index = IndexOf(field);
            if (index >= 0)
                entries[index] = new Entry(field, value);
            else
                entries.Add(new Entry(field, value));
        }

        private int IndexOf(VaultField field)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Field.Equals(field))
                    return i;
            return -1;
        }
    }

    /// <summary>What <see cref="Vault.Restore"/> applied.</summary>
    public readonly struct VaultRestoreResult
    {
        internal VaultRestoreResult(int restored, int skipped)
        {
            Restored = restored;
            Skipped = skipped;
        }

        /// <summary>The fields that took their saved values.</summary>
        public int Restored { get; }

        /// <summary>
        /// The saved fields left out because the Vault no longer has them as Runtime fields of the same type, such as a
        /// field removed or made Authored since the save was written.
        /// </summary>
        public int Skipped { get; }
    }
}
