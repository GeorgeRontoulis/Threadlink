namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using UnityEngine;

    /// <summary>
    /// A serialized array of polymorphic values (<c>[SerializeReference]</c>), wrapped so it can be a value of other
    /// serialized collections, such as <see cref="FieldHashMap{TKey, TValue}"/>.
    /// </summary>
    [Serializable]
    public class RefArray<T>
    {
        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => collection[index];

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => collection[index] = value;
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => collection.Length;
        }

        public IList<T> Collection
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => collection;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => collection = (T[])value;
        }

        [SerializeReference]
        private T[] collection = new T[0];
    }
}
