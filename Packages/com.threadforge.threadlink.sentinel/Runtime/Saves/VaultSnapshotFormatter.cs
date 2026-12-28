namespace Threadforge.Threadlink
{
    using System;
    using global::MessagePack;
    using global::MessagePack.Formatters;
    using global::MessagePack.Resolvers;
    using UnityEngine;

    /// <summary>
    /// The MessagePack resolver Sentinel saves use: Threadlink's own formatters, such as the one for
    /// <see cref="VaultSnapshot"/>, then MessagePack's standard resolver with the generated formatters of
    /// <c>[Save]</c> types. Use it in custom <see cref="MessagePackSnapshotCodec{T}"/> schemas that hold Vault snapshots.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SentinelResolver
    {
        /// <summary>The resolver.</summary>
        public static IFormatterResolver Instance { get; } =
            CompositeResolver.Create(new IMessagePackFormatter[] { VaultSnapshotFormatter.Instance }, new IFormatterResolver[] { StandardResolver.Instance });
    }

    /// <summary>
    /// Writes a <see cref="VaultSnapshot"/> as an array of <c>[field, kind, value]</c> entries, so a <c>[Save]</c> type
    /// can hold one as a member. Kinds are stable numbers, vectors are arrays of numbers, and no Unity type is written.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class VaultSnapshotFormatter : IMessagePackFormatter<VaultSnapshot>
    {
        /// <summary>The formatter.</summary>
        public static readonly VaultSnapshotFormatter Instance = new VaultSnapshotFormatter();

        // Stable save-format values: never renumber them.
        private const int Integer = 1,
            Long = 2,
            Float = 3,
            Double = 4,
            Boolean = 5,
            Text = 6,
            Vector2Kind = 7,
            Vector3Kind = 8,
            Vector4Kind = 9,
            Vector2IntKind = 10,
            Vector3IntKind = 11,
            ColorKind = 12,
            Rotation = 13;

        /// <inheritdoc />
        public void Serialize(ref MessagePackWriter writer, VaultSnapshot value, MessagePackSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNil();
                return;
            }
            writer.WriteArrayHeader(value.Count);
            for (int i = 0; i < value.Count; i++)
            {
                var entry = value[i];
                writer.WriteArrayHeader(3);
                writer.Write(entry.Field.Value);
                switch (entry.Value)
                {
                    case int number:
                        writer.Write(Integer);
                        writer.Write(number);
                        break;
                    case long number:
                        writer.Write(Long);
                        writer.Write(number);
                        break;
                    case float number:
                        writer.Write(Float);
                        writer.Write(number);
                        break;
                    case double number:
                        writer.Write(Double);
                        writer.Write(number);
                        break;
                    case bool flag:
                        writer.Write(Boolean);
                        writer.Write(flag);
                        break;
                    case null:
                        writer.Write(Text);
                        writer.WriteNil();
                        break;
                    case string text:
                        writer.Write(Text);
                        writer.Write(text);
                        break;
                    case Vector2 vector:
                        writer.Write(Vector2Kind);
                        Floats(ref writer, vector.x, vector.y);
                        break;
                    case Vector3 vector:
                        writer.Write(Vector3Kind);
                        Floats(ref writer, vector.x, vector.y, vector.z);
                        break;
                    case Vector4 vector:
                        writer.Write(Vector4Kind);
                        Floats(ref writer, vector.x, vector.y, vector.z, vector.w);
                        break;
                    case Vector2Int vector:
                        writer.Write(Vector2IntKind);
                        writer.WriteArrayHeader(2);
                        writer.Write(vector.x);
                        writer.Write(vector.y);
                        break;
                    case Vector3Int vector:
                        writer.Write(Vector3IntKind);
                        writer.WriteArrayHeader(3);
                        writer.Write(vector.x);
                        writer.Write(vector.y);
                        writer.Write(vector.z);
                        break;
                    case Color color:
                        writer.Write(ColorKind);
                        Floats(ref writer, color.r, color.g, color.b, color.a);
                        break;
                    case Quaternion rotation:
                        writer.Write(Rotation);
                        Floats(ref writer, rotation.x, rotation.y, rotation.z, rotation.w);
                        break;
                    default:
                        throw new MessagePackSerializationException($"A {entry.Value.GetType().Name} in a Vault snapshot cannot be saved.");
                }
            }
        }

        /// <inheritdoc />
        public VaultSnapshot Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            if (reader.TryReadNil())
                return null;
            options.Security.DepthStep(ref reader);
            try
            {
                var snapshot = new VaultSnapshot();
                int count = reader.ReadArrayHeader();
                for (int i = 0; i < count; i++)
                {
                    if (reader.ReadArrayHeader() != 3)
                        throw new MessagePackSerializationException("A Vault snapshot entry has the wrong shape.");
                    var field = new VaultField(reader.ReadInt32());
                    int kind = reader.ReadInt32();
                    snapshot.Add(field, ReadValue(ref reader, kind));
                }
                return snapshot;
            }
            finally
            {
                reader.Depth--;
            }
        }

        private static object ReadValue(ref MessagePackReader reader, int kind)
        {
            switch (kind)
            {
                case Integer:
                    return reader.ReadInt32();
                case Long:
                    return reader.ReadInt64();
                case Float:
                    return reader.ReadSingle();
                case Double:
                    return reader.ReadDouble();
                case Boolean:
                    return reader.ReadBoolean();
                case Text:
                    return reader.TryReadNil() ? null : reader.ReadString();
                case Vector2Kind:
                    Expect(ref reader, 2);
                    return new Vector2(reader.ReadSingle(), reader.ReadSingle());
                case Vector3Kind:
                    Expect(ref reader, 3);
                    return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                case Vector4Kind:
                    Expect(ref reader, 4);
                    return new Vector4(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                case Vector2IntKind:
                    Expect(ref reader, 2);
                    return new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
                case Vector3IntKind:
                    Expect(ref reader, 3);
                    return new Vector3Int(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
                case ColorKind:
                    Expect(ref reader, 4);
                    return new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                case Rotation:
                    Expect(ref reader, 4);
                    return new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                default:
                    throw new MessagePackSerializationException($"A Vault snapshot holds an unknown kind of value ({kind}).");
            }
        }

        private static void Floats(ref MessagePackWriter writer, params float[] values)
        {
            writer.WriteArrayHeader(values.Length);
            for (int i = 0; i < values.Length; i++)
                writer.Write(values[i]);
        }

        private static void Expect(ref MessagePackReader reader, int length)
        {
            if (reader.ReadArrayHeader() != length)
                throw new MessagePackSerializationException("A Vault snapshot value has the wrong length.");
        }
    }
}
