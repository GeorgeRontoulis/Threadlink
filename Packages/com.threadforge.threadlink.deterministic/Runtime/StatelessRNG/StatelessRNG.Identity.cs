namespace Threadforge.Threadlink
{
    using System.Runtime.CompilerServices;

    public static partial class StatelessRNG
    {
        /// <summary>
        /// Identity parts that belong together, added in one place and always in the same order: an attack's attacker,
        /// target and tick. Keep contexts <see langword="readonly"/> structs made for the call.
        /// <code>
        /// public readonly struct AttackRoll : StatelessRNG.IContext
        /// {
        ///     public readonly uint Attacker, Target, Tick;
        ///
        ///     public void Compose(ref StatelessRNG.Identity identity)
        ///     {
        ///         identity.Add(Attacker);
        ///         identity.Add(Target);
        ///         identity.Add(Tick);
        ///     }
        /// }
        /// </code>
        /// </summary>
        public interface IContext
        {
            void Compose(ref Identity identity);
        }

        /// <summary>
        /// The identity a stream is made from, built one part at a time. Order matters: (a, b) and (b, a) differ.
        /// <para>
        /// An identity is also a deterministic, order-sensitive 64-bit hash of its parts, the same on every machine:
        /// start one from a seed, add parts, and read <see cref="Key"/>. Use it to digest state for replay, save and
        /// desync checks. It is not a cryptographic hash.
        /// </para>
        /// </summary>
        public struct Identity
        {
            /// <summary>The parts folded so far: the seed of the stream this identity makes, or a digest of the parts.</summary>
            public ulong Key { get; private set; }

            /// <summary>Starts an identity at <paramref name="seed"/>, such as a digest's version or a world seed.</summary>
            public Identity(ulong seed) => Key = seed;

            /// <summary>1 for true and 0 for false.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Add(bool part) => Add(part ? 1UL : 0UL);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Add(ulong part) => Key = Fold(Key, part);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Add(long part) => Add(unchecked((ulong)part));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Add(uint part) => Add((ulong)part);

            /// <summary>Sign-extended, so −1 and <see cref="uint.MaxValue"/> are different parts.</summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Add(int part) => Add(unchecked((ulong)(long)part));

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Add(FP part) => Add(part.RawValue);

            /// <summary>A string's hash (<see cref="Part"/>): hash a fixed string once and add the part instead where it repeats.</summary>
            public void Add(string part) => Add(Part(part));
        }
    }
}
