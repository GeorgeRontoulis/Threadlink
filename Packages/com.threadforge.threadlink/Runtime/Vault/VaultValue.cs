namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>
    /// One value of a <see cref="Vault"/> field, stored with <c>[SerializeReference]</c> so each value keeps only
    /// its own data. The nested types cover the built-in kinds; a project adds a kind by deriving a <c>[Serializable]</c>
    /// class from <see cref="VaultValue{T}"/>, which then appears in the Vault's kind picker.
    /// </summary>
    [Serializable]
    public abstract class VaultValue
    {
        /// <summary>The value as an object. Value types are boxed; prefer <see cref="VaultValue{T}.Value"/>.</summary>
        public abstract object BoxedValue { get; }

        /// <summary>The type of <see cref="BoxedValue"/>.</summary>
        public abstract Type ValueType { get; }

        // The mutable runtime value of a Runtime field, starting from this authored value. Kinds derive from VaultValue<T>.
        internal abstract VaultCell CreateCell(VaultState state, int field);

        // Sets a Runtime field of a Vault, or of an instance, to this value, typed and without boxing. Null on success,
        // otherwise why the write was refused.
        internal abstract string WriteTo(Vault vault, VaultInstance instance, VaultField field);

        // A value as tools show it: an asset by name, numbers briefly.
        internal static string Format(object value) =>
            value switch
            {
                null => "None",
                Object asset => asset == null ? "Missing" : asset.name,
                float number => number.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                double number => number.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                string text => '"' + text + '"',
                _ => value.ToString(),
            };

        /// <summary>A value of the built-in kind that holds <paramref name="value"/>, such as an <see cref="Integer"/> for an <c>int</c>.</summary>
        public static VaultValue Of(object value) =>
            value switch
            {
                VaultValue already => already,
                int number => new Integer(number),
                long number => new Long(number),
                float number => new Float(number),
                double number => new Double(number),
                bool truth => new Boolean(truth),
                string words => new Text(words),
                UnityEngine.Vector2 two => new Vector2(two),
                UnityEngine.Vector3 three => new Vector3(three),
                UnityEngine.Vector4 four => new Vector4(four),
                UnityEngine.Vector2Int two => new Vector2Int(two),
                UnityEngine.Vector3Int three => new Vector3Int(three),
                UnityEngine.Color color => new Color(color),
                Quaternion rotation => new Rotation(rotation),
                Object reference => new ObjectReference(reference),
                null => new ObjectReference(null),
                _ => throw new ArgumentException("A Vault has no built-in kind for " + value.GetType().Name + "; derive one from VaultValue<T>.", nameof(value)),
            };

        /// <summary>A 32-bit integer.</summary>
        [Serializable]
        public sealed class Integer : Stored<int>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Integer(int value = 0) : base(value) { }
        }

        /// <summary>A 64-bit integer.</summary>
        [Serializable]
        public sealed class Long : Stored<long>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Long(long value = 0) : base(value) { }
        }

        /// <summary>A single-precision number.</summary>
        [Serializable]
        public sealed class Float : Stored<float>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Float(float value = 0) : base(value) { }
        }

        /// <summary>A double-precision number.</summary>
        [Serializable]
        public sealed class Double : Stored<double>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Double(double value = 0) : base(value) { }
        }

        /// <summary>True or false.</summary>
        [Serializable]
        public sealed class Boolean : Stored<bool>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Boolean(bool value = false) : base(value) { }
        }

        /// <summary>A string.</summary>
        [Serializable]
        public sealed class Text : VaultValue<string>
        {
            [SerializeField, TextArea(1, 4)]
            private string value;

            /// <summary>Holds <paramref name="value"/>.</summary>
            public Text(string value = "") => this.value = value ?? string.Empty;

            /// <inheritdoc />
            public override string Value => value ?? string.Empty;
        }

        /// <summary>A <see cref="UnityEngine.Vector2"/>.</summary>
        [Serializable]
        public sealed class Vector2 : Stored<UnityEngine.Vector2>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Vector2(UnityEngine.Vector2 value = default) : base(value) { }
        }

        /// <summary>A <see cref="UnityEngine.Vector3"/>.</summary>
        [Serializable]
        public sealed class Vector3 : Stored<UnityEngine.Vector3>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Vector3(UnityEngine.Vector3 value = default) : base(value) { }
        }

        /// <summary>A <see cref="UnityEngine.Vector4"/>.</summary>
        [Serializable]
        public sealed class Vector4 : Stored<UnityEngine.Vector4>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Vector4(UnityEngine.Vector4 value = default) : base(value) { }
        }

        /// <summary>A <see cref="UnityEngine.Vector2Int"/>.</summary>
        [Serializable]
        public sealed class Vector2Int : Stored<UnityEngine.Vector2Int>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Vector2Int(UnityEngine.Vector2Int value = default) : base(value) { }
        }

        /// <summary>A <see cref="UnityEngine.Vector3Int"/>.</summary>
        [Serializable]
        public sealed class Vector3Int : Stored<UnityEngine.Vector3Int>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Vector3Int(UnityEngine.Vector3Int value = default) : base(value) { }
        }

        /// <summary>A <see cref="UnityEngine.Color"/>.</summary>
        [Serializable]
        public sealed class Color : Stored<UnityEngine.Color>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public Color(UnityEngine.Color value = default) : base(value) { }
        }

        /// <summary>A rotation, authored as Euler angles in degrees.</summary>
        [Serializable]
        public sealed class Rotation : VaultValue<Quaternion>
        {
            [SerializeField, Tooltip("Euler angles in degrees.")]
            private UnityEngine.Vector3 eulerAngles;

            /// <summary>Holds <paramref name="value"/>.</summary>
            public Rotation(Quaternion value) => eulerAngles = value.eulerAngles;

            /// <summary>No rotation.</summary>
            public Rotation() { }

            /// <inheritdoc />
            public override Quaternion Value => Quaternion.Euler(eulerAngles);
        }

        /// <summary>A reference to a Unity object, such as a sprite, clip or prefab.</summary>
        [Serializable]
        public sealed class ObjectReference : Stored<Object>
        {
            /// <summary>Holds <paramref name="value"/>.</summary>
            public ObjectReference(Object value = null) : base(value) { }
        }

        /// <summary>A value kept as one serialized field.</summary>
        [Serializable]
        public abstract class Stored<T> : VaultValue<T>
        {
            [SerializeField]
            private T value;

            /// <summary>Holds <paramref name="value"/>.</summary>
            protected Stored(T value) => this.value = value;

            /// <inheritdoc />
            public override T Value => value;
        }
    }

    /// <summary>A Vault value of type <typeparamref name="T"/>; derive from it to add a kind of value.</summary>
    [Serializable]
    public abstract class VaultValue<T> : VaultValue
    {
        /// <summary>The authored value. A Runtime field starts from it in each session.</summary>
        public abstract T Value { get; }

        /// <inheritdoc />
        public sealed override object BoxedValue => Value;

        /// <inheritdoc />
        public sealed override Type ValueType => typeof(T);

        internal sealed override VaultCell CreateCell(VaultState state, int field) => new VaultCell<T>(state, field, this);

        internal sealed override string WriteTo(Vault vault, VaultInstance instance, VaultField field) => vault.Write(instance, field, Value);
    }
}
