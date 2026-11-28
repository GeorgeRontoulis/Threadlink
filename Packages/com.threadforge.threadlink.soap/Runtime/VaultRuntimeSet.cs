namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>
    /// A runtime set asset: the live objects of one kind, such as every enemy in the level, that systems read without
    /// finding them. Members add and remove themselves, usually in <c>OnEnable</c> and <c>OnDisable</c>. The members live
    /// in the session, never in the asset, so every session starts empty.
    /// </summary>
    public abstract class VaultRuntimeSet : ScriptableObject
    {
        /// <summary>The number of members in this session.</summary>
        public abstract int Count { get; }

        // For tools: a member as an object.
        internal abstract Object ObjectAt(int index);
    }

    /// <summary>
    /// A runtime set of <typeparamref name="T"/>. Derive a sealed class with a <c>CreateAssetMenu</c> for a project type,
    /// such as <c>public sealed class EnemySet : VaultRuntimeSet&lt;Enemy&gt; { }</c>, or use
    /// <see cref="GameObjectRuntimeSet"/> with <see cref="RuntimeSetMember"/>. Reading allocates nothing; to remove members
    /// while going through the set, go from the last index down.
    /// </summary>
    public abstract class VaultRuntimeSet<T> : VaultRuntimeSet
        where T : Object
    {
        /// <inheritdoc />
        public override int Count => Members()?.Count ?? 0;

        /// <summary>The member at <paramref name="index"/>, in the order they were added.</summary>
        public T this[int index] =>
            Members() is { } members ? members[index] : throw new ArgumentOutOfRangeException(nameof(index), "The set is empty.");

        /// <summary>Adds a member; false when it is already in the set or no session runs.</summary>
        public bool Add(T member)
        {
            if (member == null)
                throw new ArgumentNullException(nameof(member));
            if (!SoapSession.TryGetSingleton(out var session))
                return false;
            var state = session.Get<SoapSession.SetState<T>>(this);
            if (state == null || state.Members.Contains(member))
                return false;
            state.Members.Add(member);
            return true;
        }

        /// <summary>Removes a member; false when it was not in the set.</summary>
        public bool Remove(T member) => member != null && Members() is { } members && members.Remove(member);

        /// <summary>Whether <paramref name="member"/> is in the set.</summary>
        public bool Contains(T member) => member != null && Members() is { } members && members.Contains(member);

        /// <summary>Removes every member.</summary>
        public void Clear() => Members()?.Clear();

        internal override Object ObjectAt(int index) => this[index];

        private System.Collections.Generic.List<T> Members() =>
            SoapSession.TryGetSingleton(out var session) ? session.Find<SoapSession.SetState<T>>(this)?.Members : null;
    }
}
