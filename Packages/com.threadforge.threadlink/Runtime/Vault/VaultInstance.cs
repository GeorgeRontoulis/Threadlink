namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// One entity's own Runtime fields over a <see cref="Vault"/>'s shared authored data, such as one goblin's health
    /// over the goblin Vault. Made with <see cref="Vault.CreateInstance()"/>. Authored fields read from the Vault; Runtime
    /// fields start from their authored values and change only in this instance. It lasts until it is disposed, its
    /// owner is destroyed or the session ends; after that, reads return authored values and writes are refused.
    /// </summary>
    /// <remarks>Reads and writes allocate nothing once a field has been set. Use instances from the main thread.</remarks>
    public sealed class VaultInstance : IDisposable
    {
        private readonly VaultAPI session;
        private VaultState state;

        internal VaultInstance(Vault vault, VaultAPI session)
        {
            Vault = vault;
            this.session = session;
            state = session.AddInstance(vault, this);
        }

        /// <summary>The Vault whose authored data the instance reads.</summary>
        public Vault Vault { get; }

        /// <summary>Whether the instance is in use: not disposed, and its session has not ended.</summary>
        public bool IsAlive => state != null && state.IsLive;

        internal VaultState LiveState => state != null && state.IsLive ? state : null;

        /// <summary>Whether the Vault or a parent has the field.</summary>
        public bool Contains(VaultField field) => Vault.Contains(field);

        /// <summary>Whether the field is a Runtime field that the instance can set.</summary>
        public bool IsRuntime(VaultField field) => Vault.IsRuntime(field);

        /// <summary>The field's current value in this instance. Throws when the Vault has no such field or it holds another type.</summary>
        public T Get<T>(VaultField field) => Vault.Read(this, field, out T value) ? value : throw Vault.NoValue<T>(field);

        /// <summary>Whether the field exists with a value of type <typeparamref name="T"/>, as <see cref="Vault.TryGet{T}"/>.</summary>
        public bool TryGet<T>(VaultField field, out T value) => Vault.Read(this, field, out value);

        /// <summary>Sets a Runtime field of this instance. Throws as <see cref="Vault.Set{T}"/>, and once the instance has ended.</summary>
        public void Set<T>(VaultField field, T value)
        {
            string problem = Vault.Write(this, field, value);
            if (problem != null)
                throw new InvalidOperationException(problem);
        }

        /// <summary>Sets a Runtime field of this instance; false when <see cref="Set{T}"/> would throw.</summary>
        public bool TrySet<T>(VaultField field, T value) => Vault.Write(this, field, value) == null;

        /// <summary>Returns a Runtime field to its authored value.</summary>
        public void Reset(VaultField field) => LiveState?.Find(field.Value)?.Reset();

        /// <summary>Returns every Runtime field of this instance to its authored value.</summary>
        public void ResetAll() => LiveState?.ResetAll();

        /// <summary>Calls <paramref name="callback"/> whenever the Runtime field changes in this instance, as <see cref="Vault.Subscribe{T}(VaultField, Action{T})"/>.</summary>
        public SubscriptionToken Subscribe<T>(VaultField field, Action<T> callback) => Vault.Listen(this, field, callback);

        /// <summary>As <see cref="Subscribe{T}(VaultField, Action{T})"/>, also ending when <paramref name="owner"/> is destroyed.</summary>
        public SubscriptionToken Subscribe<T>(VaultField field, MonoBehaviour owner, Action<T> callback) =>
            Iris.Own(owner, Vault.Listen(this, field, callback));

        /// <summary>The instance's changed Runtime fields, for a save, as <see cref="Vault.Capture"/>.</summary>
        public VaultSnapshot Capture() => Vault.Capture(this);

        /// <summary>Replaces the instance's Runtime fields with a snapshot, as <see cref="Vault.Restore"/>.</summary>
        public VaultRestoreResult Restore(VaultSnapshot snapshot) => Vault.Restore(this, snapshot);

        /// <summary>Ends the instance: its runtime values and listeners are dropped. Calling it again does nothing.</summary>
        public void Dispose()
        {
            var ending = state;
            state = null;
            if (ending != null)
                session.RemoveInstance(ending);
        }
    }

    /// <summary>
    /// Published through Iris whenever a Runtime field changes: set to a different value, reset, or restored. Published
    /// only while something subscribes to it, so changes cost nothing otherwise. To follow one field, prefer
    /// <see cref="Vault.Subscribe{T}(VaultField, Action{T})"/>.
    /// </summary>
    public readonly struct VaultChanged
    {
        /// <summary>Describes a change.</summary>
        public VaultChanged(Vault vault, VaultInstance instance, VaultField field)
        {
            Vault = vault;
            Instance = instance;
            Field = field;
        }

        /// <summary>The Vault whose field changed, or whose instance it is.</summary>
        public Vault Vault { get; }

        /// <summary>The instance whose field changed, or null when it is the Vault's own Runtime field.</summary>
        public VaultInstance Instance { get; }

        /// <summary>The field that changed.</summary>
        public VaultField Field { get; }
    }
}
