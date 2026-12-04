namespace Threadforge.Threadlink
{
    using System;
    using System.Runtime.CompilerServices;
    using Unity.Collections.LowLevel.Unsafe;
    using UnityEngine;

    /// <summary>Small allocation-free helpers: enum flags without boxing, tolerant float comparison and safe disposal.</summary>
    public static class ThreadlinkExtensions
    {
        private const float Tolerance = 1E-6f;

        /// <summary>Sets the bits of <paramref name="flag"/> in <paramref name="value"/>, without boxing.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SetFlag<TEnum>(ref this TEnum value, TEnum flag)
            where TEnum : unmanaged, Enum
        {
            unsafe
            {
                fixed (TEnum* target = &value)
                    switch (sizeof(TEnum))
                    {
                        case 1: *(byte*)target |= *(byte*)&flag; break;
                        case 2: *(ushort*)target |= *(ushort*)&flag; break;
                        case 4: *(uint*)target |= *(uint*)&flag; break;
                        case 8: *(ulong*)target |= *(ulong*)&flag; break;
                        default: throw new NotSupportedException("Size does not match a known Enum backing type.");
                    }
            }
        }

        /// <summary>Clears the bits of <paramref name="flag"/> in <paramref name="value"/>, without boxing.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ClearFlag<TEnum>(ref this TEnum value, TEnum flag)
            where TEnum : unmanaged, Enum
        {
            unsafe
            {
                fixed (TEnum* target = &value)
                    switch (sizeof(TEnum))
                    {
                        case 1: *(byte*)target &= (byte)~*(byte*)&flag; break;
                        case 2: *(ushort*)target &= (ushort)~*(ushort*)&flag; break;
                        case 4: *(uint*)target &= ~*(uint*)&flag; break;
                        case 8: *(ulong*)target &= ~*(ulong*)&flag; break;
                        default: throw new NotSupportedException("Size does not match a known Enum backing type.");
                    }
            }
        }

        /// <summary>Whether <paramref name="lhs"/> shares any set bit with <paramref name="rhs"/>, without boxing.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasFlagUnsafe<TEnum>(this TEnum lhs, TEnum rhs)
            where TEnum : unmanaged, Enum
        {
            unsafe
            {
                return sizeof(TEnum) switch
                {
                    1 => (*(byte*)&lhs & *(byte*)&rhs) != 0,
                    2 => (*(ushort*)&lhs & *(ushort*)&rhs) != 0,
                    4 => (*(uint*)&lhs & *(uint*)&rhs) != 0,
                    8 => (*(ulong*)&lhs & *(ulong*)&rhs) != 0,
                    _ => throw new NotSupportedException("Size does not match a known Enum backing type."),
                };
            }
        }

        /// <summary>Whether two floats are equal within a relative tolerance of 1e-6 (NaN equals nothing).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsSimilarTo(this float a, float b)
        {
            if (float.IsNaN(a) || float.IsNaN(b))
                return false;
            if (a == b)
                return true;
            return Math.Abs(a - b) <= Math.Max(Tolerance * Math.Max(Math.Abs(a), Math.Abs(b)), Tolerance);
        }

        /// <summary>Whether two vectors are equal component-wise within <see cref="IsSimilarTo(float, float)"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsSimilarTo(this Vector2 a, Vector2 b) => a.x.IsSimilarTo(b.x) && a.y.IsSimilarTo(b.y);

        /// <summary>Whether two vectors are equal component-wise within <see cref="IsSimilarTo(float, float)"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsSimilarTo(this Vector3 a, Vector3 b) => a.x.IsSimilarTo(b.x) && a.y.IsSimilarTo(b.y) && a.z.IsSimilarTo(b.z);

        /// <summary>Disposes the list if it was created, so disposing twice or never creating it is safe.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void DisposeSafely<T>(ref this UnsafeList<T> target)
            where T : unmanaged
        {
            if (target.IsCreated)
                target.Dispose();
        }

        /// <summary>
        /// Assigns the sibling component of type <typeparamref name="T"/> to <paramref name="target"/> when the object has
        /// one, typically from <c>OnValidate</c> so references are serialized instead of looked up at runtime.
        /// </summary>
        public static void CacheSibling<T>(this Component source, ref T target)
            where T : Component
        {
            if (source.TryGetComponent(out T sibling) && target != sibling)
                target = sibling;
        }
    }
}
