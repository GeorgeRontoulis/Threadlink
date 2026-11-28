namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;

    /// <summary>The runtime values of one Vault, or of one <see cref="VaultInstance"/>, in one session.</summary>
    internal sealed class VaultState
    {
        internal readonly VaultAPI Session;
        internal readonly Vault Vault;
        internal readonly VaultInstance Instance;
        private readonly Dictionary<int, VaultCell> cells = new Dictionary<int, VaultCell>();

        // In creation order, so resetting can run while listeners create cells.
        private readonly List<VaultCell> ordered = new List<VaultCell>();
        private bool released;

        internal VaultState(VaultAPI session, Vault vault, VaultInstance instance)
        {
            Session = session;
            Vault = vault;
            Instance = instance;
        }

        /// <summary>Whether reads and writes use this state: it is not released and its session has not ended.</summary>
        internal bool IsLive => !released && !Session.Ended;

        internal int Count => ordered.Count;

        internal VaultCell this[int index] => ordered[index];

        /// <summary>The runtime value of a field, or null while it has never been set or listened to.</summary>
        internal VaultCell Find(int field) => cells.TryGetValue(field, out var cell) ? cell : null;

        /// <summary>The runtime value of a field, created from its authored value on first use.</summary>
        internal VaultCell Cell(int field, VaultValue authored)
        {
            if (!cells.TryGetValue(field, out var cell))
            {
                cell = authored.CreateCell(this, field);
                cells.Add(field, cell);
                ordered.Add(cell);
            }
            return cell;
        }

        /// <summary>The number of fields set since they last had their authored value.</summary>
        internal int ModifiedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < ordered.Count; i++)
                    if (ordered[i].Modified)
                        count++;
                return count;
            }
        }

        internal int ListenerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < ordered.Count; i++)
                    count += ordered[i].ListenerCount;
                return count;
            }
        }

        internal void ResetAll()
        {
            for (int i = 0; i < ordered.Count; i++)
                ordered[i].Reset();
        }

        /// <summary>Ends the state: its values and listeners are dropped, and reads return authored values.</summary>
        internal void Release()
        {
            if (released)
                return;
            released = true;
            for (int i = 0; i < ordered.Count; i++)
                ordered[i].ReleaseListeners();
            cells.Clear();
            ordered.Clear();
        }
    }

    /// <summary>The runtime value of one Runtime field in one <see cref="VaultState"/>.</summary>
    internal abstract class VaultCell
    {
        internal readonly VaultState State;
        internal readonly int Field;

        /// <summary>Whether the field was set since it last had its authored value. Saves capture only these.</summary>
        internal bool Modified;

        protected VaultCell(VaultState state, int field)
        {
            State = state;
            Field = field;
        }

        internal abstract Type ValueType { get; }

        internal abstract object BoxedValue { get; }

        internal abstract int ListenerCount { get; }

        private Listeners<VaultCell> anyListeners;

        /// <summary>Listens to changes without knowing the field's type; the callback reads <see cref="BoxedValue"/>.</summary>
        internal SubscriptionToken SubscribeAny(Action<VaultCell> callback) => (anyListeners ??= new Listeners<VaultCell>()).Add(callback);

        protected int AnyListenerCount => anyListeners?.Count ?? 0;

        protected void NotifyAny() => anyListeners?.Notify(this);

        protected void ReleaseAnyListeners() => anyListeners?.Clear();

        /// <summary>Assigns a value as an object: a restored save value, or a reference of a derived type such as a
        /// sprite for an Object field. False when the value is of another type.</summary>
        internal abstract bool TryAssignBoxed(object value);

        /// <summary>Returns the field to its authored value.</summary>
        internal abstract void Reset();

        internal abstract void ReleaseListeners();

        // The session-wide event, published only while something listens to it, so changes cost nothing otherwise.
        protected void Announce()
        {
            if (Iris.TryGetSingleton(out var iris) && iris.Bus.ListenerCount<VaultChanged>() > 0)
                iris.Bus.PublishIsolated(new VaultChanged(State.Vault, State.Instance, new VaultField(Field)));
        }
    }

    internal sealed class VaultCell<T> : VaultCell
    {
        private readonly VaultValue<T> authored;
        private T value;
        private Listeners<T> listeners;

        internal VaultCell(VaultState state, int field, VaultValue<T> authored)
            : base(state, field)
        {
            this.authored = authored;
            value = authored.Value;
        }

        internal T Value => value;

        internal override Type ValueType => typeof(T);

        internal override object BoxedValue => value;

        internal override int ListenerCount => (listeners?.Count ?? 0) + AnyListenerCount;

        /// <summary>Sets the value, notifying listeners when it changes.</summary>
        internal void Assign(T next)
        {
            Modified = true;
            if (EqualityComparer<T>.Default.Equals(value, next))
                return;
            value = next;
            Notify();
        }

        internal override bool TryAssignBoxed(object boxed)
        {
            if (boxed is T typed)
                Assign(typed);
            else if (boxed == null && !typeof(T).IsValueType)
                Assign(default);
            else
                return false;
            return true;
        }

        internal override void Reset()
        {
            Modified = false;
            var initial = authored.Value;
            if (EqualityComparer<T>.Default.Equals(value, initial))
                return;
            value = initial;
            Notify();
        }

        internal SubscriptionToken Subscribe(Action<T> callback) => (listeners ??= new Listeners<T>()).Add(callback);

        internal override void ReleaseListeners()
        {
            listeners?.Clear();
            ReleaseAnyListeners();
        }

        private void Notify()
        {
            listeners?.Notify(value);
            NotifyAny();
            Announce();
        }
    }
}
