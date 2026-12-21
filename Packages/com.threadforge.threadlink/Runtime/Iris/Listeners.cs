namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Callbacks of one source, such as a Vault field or a component, behind generation-safe <see cref="SubscriptionToken"/>s.
    /// Notifying allocates nothing; listeners added while notifying hear the next notification, and one that throws is
    /// logged while the others still run. Main thread only.
    /// </summary>
    internal sealed class Listeners<T> : ISubscription
    {
        private sealed class Listener
        {
            internal long Generation;
            internal Action<T> Callback;
        }

        private readonly List<Listener> items = new List<Listener>();
        private readonly Stack<Listener> available = new Stack<Listener>();
        private long generation;
        private int depth;

        /// <summary>The number of active listeners.</summary>
        internal int Count { get; private set; }

        internal SubscriptionToken Add(Action<T> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            // Never wrap a generation into the identity of an old token.
            long next = checked(generation + 1);
            var listener = available.Count == 0 ? new Listener() : available.Pop();
            listener.Generation = generation = next;
            listener.Callback = callback;
            items.Add(listener);
            Count++;
            return new SubscriptionToken(this, next);
        }

        public void Release(long tokenGeneration)
        {
            for (int i = 0; i < items.Count; i++)
                if (items[i].Generation == tokenGeneration && items[i].Callback != null)
                {
                    items[i].Callback = null;
                    Count--;
                    break;
                }
            Compact();
        }

        /// <summary>Removes every listener; their tokens then do nothing.</summary>
        internal void Clear()
        {
            for (int i = 0; i < items.Count; i++)
                items[i].Callback = null;
            Count = 0;
            Compact();
        }

        internal void Notify(T value)
        {
            if (Count == 0)
                return;
            int total = items.Count;
            depth++;
            try
            {
                for (int i = 0; i < total; i++)
                {
                    var callback = items[i].Callback;
                    if (callback == null)
                        continue;
                    try
                    {
                        callback(value);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                }
            }
            finally
            {
                depth--;
                Compact();
            }
        }

        private void Compact()
        {
            if (depth != 0 || items.Count == Count)
                return;
            int remaining = 0;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Callback != null)
                    items[remaining++] = items[i];
                else
                    available.Push(items[i]);
            if (remaining < items.Count)
                items.RemoveRange(remaining, items.Count - remaining);
        }
    }
}
