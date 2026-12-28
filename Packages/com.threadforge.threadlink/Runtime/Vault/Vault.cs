namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Whether a Vault field can change while the game runs.</summary>
    public enum VaultFieldPersistence
    {
        /// <summary>Authored data: read-only at runtime, the same in every session.</summary>
        Authored,

        /// <summary>
        /// Game state: starts each session at its authored value and can be set while the game runs. The runtime value
        /// lives in the session, never in the asset, and is discarded when the session ends.
        /// </summary>
        Runtime,
    }

    /// <summary>
    /// Threadlink's designer-friendly data container: a dictionary from generated <see cref="VaultField"/> IDs to typed
    /// <see cref="VaultValue"/>s, made without code (<b>Create ▸ Threadlink ▸ Vault</b>). Use one per entity: an enemy, a
    /// weapon, a level. Authored fields are tuning data and read-only at runtime; Runtime fields are game state that code
    /// sets with <see cref="Set{T}"/>, listens to with <see cref="Subscribe{T}(VaultField, Action{T})"/> and saves with
    /// <see cref="Capture"/>, and that resets every session. <see cref="CreateInstance()"/> gives an entity its own
    /// Runtime fields over the shared authored data. A Vault can inherit every field of a <see cref="Parent"/> Vault and
    /// add or replace fields.
    /// </summary>
    /// <remarks>
    /// Reads and writes are allocation-free once a Runtime field has been set in the session. Runtime state belongs to
    /// the Vault it is set on: a child Vault that inherits a Runtime field keeps its own value. Use Vaults from the main
    /// thread.
    /// </remarks>
    [CreateAssetMenu(menuName = "Threadlink/Vault", order = 10)]
    // The editor installs the legacy reader at code load.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Vault : VaultAuthoring
    {
        // Parent chains deeper than this are treated as cycles.
        private const int MaximumDepth = 64;

        private const string NoSession = "Runtime fields change only while a Threadlink session runs.";

        /// <summary>One field. Unity does not take [SerializeReference] on dictionaries, so the reference sits inside.</summary>
        [Serializable]
        internal sealed class Slot
        {
            [SerializeReference]
            public VaultValue Value;

            [Tooltip("Authored: read-only at runtime. Runtime: game state that starts from this value every session.")]
            public VaultFieldPersistence Persistence;
        }

        [SerializeField]
        [Tooltip("Optional Vault this one inherits every field from. Fields listed here are added or replace inherited ones.")]
        private Vault parent;

        [SerializeField]
        [Tooltip("The fields: a Vault field ID, its value, and whether it is authored data or runtime state.")]
        [DictionaryDisplay(keyLabel = "Field", valueLabel = "Value", keyColumnFraction = 0.3f)]
        private Dictionary<VaultField, Slot> fields = new Dictionary<VaultField, Slot>();

        /// <summary>The Vault this one inherits from, or null.</summary>
        public Vault Parent
        {
            get => parent;
            internal set => parent = value;
        }

        /// <summary>The fields authored on this Vault with their authored values, without inherited ones. For tools.</summary>
        public IEnumerable<KeyValuePair<VaultField, VaultValue>> Fields
        {
            get
            {
                if (fields == null)
                    yield break;
                foreach (var pair in fields)
                    yield return new KeyValuePair<VaultField, VaultValue>(pair.Key, pair.Value?.Value);
            }
        }

        /// <summary>The number of fields authored on this Vault, without inherited ones.</summary>
        public int Count => fields?.Count ?? 0;

        /// <inheritdoc />
        public override Guid Schema => VaultSchema.Of(typeof(Vault));

        /// <summary>2: fields keyed by their stable values, each Authored or Runtime. Version 1 is the 4.1 field set.</summary>
        public override int SchemaVersion => 2;

#if UNITY_EDITOR
        // Reads a 4.1 field set's fields from its asset file, for the migration to version 2; null when the file already
        // has the current layout. Set by the Editor.
        internal static Func<Vault, List<(VaultField field, object value)>> ReadVersion1;
#endif

        /// <summary>Converts a 4.1 field set: each field keeps its value as an Authored field, keyed by its stable value.</summary>
        protected override void MigrateAuthoring(int sourceVersion)
        {
            if (sourceVersion != 1)
            {
                base.MigrateAuthoring(sourceVersion);
                return;
            }
#if UNITY_EDITOR
            if (ReadVersion1 == null)
                throw new InvalidOperationException("Vault migrations run in the Editor.");
            var legacy = ReadVersion1(this);
            if (legacy == null)
                return;
            fields.Clear();
            foreach (var (field, value) in legacy)
                fields[field] = new Slot { Value = VaultValue.Of(value), Persistence = VaultFieldPersistence.Authored };
#endif
        }

        /// <inheritdoc />
        public override VaultAuthoring ParentSource => parent;

        /// <summary>Whether this Vault or a parent has the field.</summary>
        public bool Contains(VaultField field) => FindSlot(field) != null;

        /// <summary>Whether the field, here or in a parent, is a Runtime field that code can set.</summary>
        public bool IsRuntime(VaultField field) => FindSlot(field)?.Persistence == VaultFieldPersistence.Runtime;

        /// <summary>The field's authored value, from this Vault or the nearest parent, or null. Runtime changes are not included.</summary>
        public VaultValue Find(VaultField field) => FindSlot(field)?.Value;

        /// <summary>
        /// The field's current value: its runtime value when a Runtime field has been set this session, otherwise its
        /// authored value, from this Vault or the nearest parent. Throws when no Vault has the field or it holds another
        /// type.
        /// </summary>
        public T Get<T>(VaultField field) => Read(null, field, out T value) ? value : throw NoValue<T>(field);

        /// <summary>
        /// Whether the field exists with a value of type <typeparamref name="T"/>. A reference reads as any of its base
        /// types, such as <c>Object</c> for a sprite. Allocation-free, except that reading a value type as <c>object</c> boxes it.
        /// </summary>
        public bool TryGet<T>(VaultField field, out T value) => Read(null, field, out value);

        /// <summary>
        /// Sets a Runtime field for the rest of the session and notifies its listeners when the value changes. Throws when
        /// no Vault has the field, it is Authored, it holds another type, or no Threadlink session is running.
        /// </summary>
        public void Set<T>(VaultField field, T value)
        {
            string problem = Write(null, field, value);
            if (problem != null)
                throw new InvalidOperationException(problem);
        }

        /// <summary>Sets a Runtime field for the rest of the session; false when <see cref="Set{T}"/> would throw.</summary>
        public bool TrySet<T>(VaultField field, T value) => Write(null, field, value) == null;

        /// <summary>Returns a Runtime field to its authored value, notifying its listeners when that changes it.</summary>
        public void Reset(VaultField field) => StateOf(null, false)?.Find(field.Value)?.Reset();

        /// <summary>Returns every Runtime field of this Vault to its authored value.</summary>
        public void ResetAll() => StateOf(null, false)?.ResetAll();

        /// <summary>
        /// Calls <paramref name="callback"/> with the new value whenever the Runtime field changes in this session, until
        /// the token is disposed or the session ends. <typeparamref name="T"/> is the field's own type, such as
        /// <c>Object</c> for a reference. Throws for an Authored field, which never changes, or when no session runs.
        /// </summary>
        public SubscriptionToken Subscribe<T>(VaultField field, Action<T> callback) => Listen(null, field, callback);

        /// <summary>As <see cref="Subscribe{T}(VaultField, Action{T})"/>, also ending when <paramref name="owner"/> is destroyed.</summary>
        public SubscriptionToken Subscribe<T>(VaultField field, MonoBehaviour owner, Action<T> callback) =>
            Iris.Own(owner, Listen(null, field, callback));

        /// <summary>
        /// A new set of Runtime fields over this Vault's authored data, for one entity such as one goblin. It starts from
        /// the authored values, not from this Vault's runtime values, and lasts until it is disposed or the session ends.
        /// Throws when no session runs.
        /// </summary>
        public VaultInstance CreateInstance()
        {
            if (!VaultAPI.TryGetSingleton(out var api))
                throw new InvalidOperationException("Vault instances exist only while a Threadlink session runs.");
            return new VaultInstance(this, api);
        }

        /// <summary>As <see cref="CreateInstance()"/>, also disposed when <paramref name="owner"/> is destroyed.</summary>
        public VaultInstance CreateInstance(MonoBehaviour owner)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner), "The owner is missing or destroyed.");
            var instance = CreateInstance();
            owner.destroyCancellationToken.Register(static state => ((VaultInstance)state).Dispose(), instance);
            return instance;
        }

        /// <summary>
        /// The Runtime fields set this session, for a save. Fields at their authored value are left out, so a restored game
        /// picks up retuned authored values. Throws when no session runs, or when a changed field holds a value saves
        /// cannot store, such as an asset reference.
        /// </summary>
        public VaultSnapshot Capture() => Capture(null);

        /// <summary>
        /// Replaces the Runtime fields with a captured snapshot: fields in it take its values, the others return to their
        /// authored values, and listeners hear each change. Entries for a field that no longer exists, is no longer a
        /// Runtime field or now holds another type are skipped and counted. Throws when no session runs.
        /// </summary>
        public VaultRestoreResult Restore(VaultSnapshot snapshot) => Restore(null, snapshot);

        // Reads, writes, listeners and saves of this Vault's own Runtime fields (instance null) or of an instance's.

        internal bool Read<T>(VaultInstance instance, VaultField field, out T value)
        {
            var slot = FindSlot(field);
            if (slot == null)
            {
                value = default;
                return false;
            }
            if (slot.Persistence == VaultFieldPersistence.Runtime)
            {
                var cell = StateOf(instance, false)?.Find(field.Value);
                if (cell is VaultCell<T> typed)
                {
                    value = typed.Value;
                    return true;
                }
                if (cell != null)
                    return Convert(cell.ValueType, cell, out value);
            }
            if (slot.Value is VaultValue<T> authored)
            {
                value = authored.Value;
                return true;
            }
            return Convert(slot.Value.ValueType, slot.Value, out value);
        }

        // Only a reference, or a value type T can hold, is looked at as an object, so a mismatch never boxes.
        private static bool Convert<T>(Type stored, object source, out T value)
        {
            if (!stored.IsValueType || typeof(T).IsAssignableFrom(stored))
            {
                object boxed = source is VaultCell cell ? cell.BoxedValue : ((VaultValue)source).BoxedValue;
                if (boxed is T converted)
                {
                    value = converted;
                    return true;
                }
            }
            value = default;
            return false;
        }

        internal string Write<T>(VaultInstance instance, VaultField field, T value)
        {
            var slot = FindSlot(field);
            if (slot == null)
                return $"{name} has no {field}.";
            if (slot.Persistence != VaultFieldPersistence.Runtime)
                return $"{field} of {name} is Authored, so it is read-only at runtime. Make it a Runtime field to change it while the game runs.";
            var state = StateOf(instance, true);
            if (state == null)
                return instance == null ? NoSession : "This Vault instance was disposed or its session ended.";
            // Checked against the authored value first, so a refused write leaves no runtime state behind.
            if (!(slot.Value is VaultValue<T>) && (typeof(T).IsValueType || slot.Value.ValueType.IsValueType || !slot.Value.ValueType.IsAssignableFrom(typeof(T))))
                return Mismatch<T>(field, slot);
            var cell = state.Cell(field.Value, slot.Value);
            if (cell is VaultCell<T> typed)
                typed.Assign(value);
            else if (!cell.TryAssignBoxed(value))
                return Mismatch<T>(field, slot);
            return null;
        }

        // Built only when a write is refused, so a successful write allocates nothing.
        private string Mismatch<T>(VaultField field, Slot slot) =>
            $"{field} of {name} holds a {slot.Value.ValueType.Name}, not a {typeof(T).Name}.";

        internal InvalidOperationException NoValue<T>(VaultField field) =>
            new InvalidOperationException($"{name} has no {typeof(T).Name} value for {field}.");

        internal SubscriptionToken Listen<T>(VaultInstance instance, VaultField field, Action<T> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            var slot = FindSlot(field) ?? throw new InvalidOperationException($"{name} has no {field}.");
            if (slot.Persistence != VaultFieldPersistence.Runtime)
                throw new InvalidOperationException($"{field} of {name} is Authored, so it never changes. Make it a Runtime field to listen to it.");
            if (!(slot.Value is VaultValue<T>))
                throw new InvalidOperationException($"{field} of {name} holds a {slot.Value.ValueType.Name}: listen with an Action<{slot.Value.ValueType.Name}>.");
            var state = StateOf(instance, true) ?? throw new InvalidOperationException(instance == null ? NoSession : "This Vault instance was disposed or its session ended.");
            return ((VaultCell<T>)state.Cell(field.Value, slot.Value)).Subscribe(callback);
        }

        // For bindings and tools that show any kind of value: listens to a Runtime field of this Vault or an instance.
        internal SubscriptionToken ListenAny(VaultInstance instance, VaultField field, Action<VaultCell> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            var slot = FindSlot(field) ?? throw new InvalidOperationException($"{name} has no {field}.");
            if (slot.Persistence != VaultFieldPersistence.Runtime)
                throw new InvalidOperationException($"{field} of {name} is Authored, so it never changes. Make it a Runtime field to listen to it.");
            var state = StateOf(instance, true) ?? throw new InvalidOperationException(instance == null ? NoSession : "This Vault instance was disposed or its session ended.");
            return state.Cell(field.Value, slot.Value).SubscribeAny(callback);
        }

        // For bindings and tools: the field's current value as an object (boxed), or false when the Vault has no such field.
        internal bool TryGetBoxed(VaultInstance instance, VaultField field, out object value)
        {
            var slot = FindSlot(field);
            if (slot == null)
            {
                value = null;
                return false;
            }
            var cell = slot.Persistence == VaultFieldPersistence.Runtime ? StateOf(instance, false)?.Find(field.Value) : null;
            value = cell != null ? cell.BoxedValue : slot.Value.BoxedValue;
            return true;
        }

        internal VaultSnapshot Capture(VaultInstance instance)
        {
            var state = StateOf(instance, true) ?? throw new InvalidOperationException(instance == null ? "Vaults are captured while a Threadlink session runs." : "This Vault instance was disposed or its session ended.");
            var snapshot = new VaultSnapshot();
            for (int i = 0; i < state.Count; i++)
            {
                var cell = state[i];
                if (!cell.Modified)
                    continue;
                var field = new VaultField(cell.Field);
                if (!VaultSnapshot.Supports(cell.ValueType))
                    throw new NotSupportedException(
                        $"{field} of {name} holds a {cell.ValueType.Name}, which saves cannot store. Runtime fields that are saved hold numbers, text, true/false, vectors, colors or rotations; save an ID or an index for an asset."
                    );
                snapshot.Add(field, cell.BoxedValue);
            }
            return snapshot;
        }

        internal VaultRestoreResult Restore(VaultInstance instance, VaultSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));
            var state = StateOf(instance, true) ?? throw new InvalidOperationException(instance == null ? "Vaults are restored while a Threadlink session runs." : "This Vault instance was disposed or its session ended.");
            // Fields the snapshot leaves out return to their authored values; the others change once, to the saved value.
            for (int i = 0; i < state.Count; i++)
                if (!snapshot.Contains(new VaultField(state[i].Field)))
                    state[i].Reset();
            int restored = 0,
                skipped = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                var entry = snapshot[i];
                var slot = FindSlot(entry.Field);
                bool fits = slot != null
                    && slot.Persistence == VaultFieldPersistence.Runtime
                    && (entry.Value != null ? slot.Value.ValueType == entry.Value.GetType() : slot.Value.ValueType == typeof(string));
                if (fits && state.Cell(entry.Field.Value, slot.Value).TryAssignBoxed(entry.Value))
                    restored++;
                else
                    skipped++;
            }
            return new VaultRestoreResult(restored, skipped);
        }

        // The runtime state reads and writes use: the instance's own, or this Vault's in the current session. Null when
        // there is none, and then reads return authored values.
        private VaultState StateOf(VaultInstance instance, bool create)
        {
            if (instance != null)
                return instance.LiveState;
            return VaultAPI.TryGetSingleton(out var api) ? api.Shared(this, create) : null;
        }

        // For tools: every field this Vault reads, inherited ones included, the nearest Vault's first, by field value.
        internal List<(VaultField field, VaultValue authored, bool runtime)> AllFields()
        {
            var all = new List<(VaultField, VaultValue, bool)>();
            var seen = new HashSet<VaultField>();
            var vault = this;
            for (int depth = 0; vault != null && depth < MaximumDepth; depth++, vault = vault.parent)
                if (vault.fields != null)
                    foreach (var pair in vault.fields)
                        if (pair.Value?.Value != null && seen.Add(pair.Key))
                            all.Add((pair.Key, pair.Value.Value, pair.Value.Persistence == VaultFieldPersistence.Runtime));
            all.Sort((a, b) => a.Item1.Value.CompareTo(b.Item1.Value));
            return all;
        }

        // For tools: the Vault's own runtime value of a field in the current session, or null while it has its authored value.
        internal VaultCell LiveCell(VaultField field) => StateOf(null, false)?.Find(field.Value);

        private Slot FindSlot(VaultField field)
        {
            var vault = this;
            for (int depth = 0; vault != null; depth++, vault = vault.parent)
            {
                if (depth == MaximumDepth)
                    throw new InvalidOperationException(name + " has a parent cycle.");
                if (vault.fields != null && vault.fields.TryGetValue(field, out var slot) && slot?.Value != null)
                    return slot;
            }
            return null;
        }

        /// <inheritdoc />
        public override void ValidateDefinition()
        {
            _ = Identity;
            RequireCurrentVersion();
            var seen = new HashSet<Vault>();
            for (var vault = this; vault != null; vault = vault.parent)
                if (!seen.Add(vault))
                    throw new InvalidOperationException(name + " has a parent cycle.");
            ValidateAuthoring();
        }

        /// <inheritdoc />
        protected override void ValidateAuthoring()
        {
            if (fields == null)
                return;
            foreach (var pair in fields)
            {
                if (!pair.Key.IsAssigned)
                    throw new InvalidOperationException("A field has no ID. Choose one of the Vault fields.");
                if (pair.Value?.Value == null)
                    throw new InvalidOperationException(pair.Key + " has no value. Choose its kind.");
            }
        }

        // Authoring tools and tests only: game code changes Runtime fields with Set, and never the authored data.
        internal void SetAuthored(VaultField field, VaultValue value, VaultFieldPersistence persistence = VaultFieldPersistence.Authored)
        {
            if (!field.IsAssigned)
                throw new ArgumentException("The field has no ID.", nameof(field));
            fields[field] = new Slot { Value = value ?? throw new ArgumentNullException(nameof(value)), Persistence = persistence };
        }

        internal void SetAuthored(VaultField field, object value, VaultFieldPersistence persistence = VaultFieldPersistence.Authored) =>
            SetAuthored(field, VaultValue.Of(value), persistence);

        internal bool RemoveAuthored(VaultField field) => fields.Remove(field);
    }
}
