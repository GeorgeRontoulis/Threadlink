namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>
    /// The serialized layout of a Threadlink 4.1 field set, so that Unity itself reads an old asset's fields, references
    /// and text when <see cref="VaultMigration"/> converts it. Never created as an asset of its own.
    /// </summary>
    internal sealed class VaultFieldSetV1 : ScriptableObject
    {
        /// <summary>One field as 4.1 stored it: the generated field name, a kind and the value's storage.</summary>
        [Serializable]
        internal sealed class Entry
        {
            public string field = string.Empty;
            public int kind;
            public long whole;
            public double number;
            public bool flag;
            public string text = string.Empty;
            public Vector4 vector;
            public Vector3Int wholes;
            public Object reference;

            // The 4.1 kinds, in their serialized order.
            internal object Value =>
                kind switch
                {
                    0 => (int)whole,
                    1 => (float)number,
                    2 => flag,
                    3 => text ?? string.Empty,
                    4 => whole,
                    5 => number,
                    6 => (Vector2)vector,
                    7 => (Vector3)vector,
                    8 => vector,
                    9 => new Vector2Int(wholes.x, wholes.y),
                    10 => wholes,
                    11 => (Color)vector,
                    12 => Quaternion.Euler(vector.x, vector.y, vector.z),
                    13 => reference,
                    _ => throw new InvalidOperationException($"The field {field} has an unknown 4.1 kind ({kind})."),
                };
        }

        public List<Entry> fields = new List<Entry>();
    }
}
