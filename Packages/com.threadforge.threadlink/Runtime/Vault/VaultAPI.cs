namespace Threadforge.Threadlink
{
    using System.Collections.Generic;

    /// <summary>
    /// VaultAPI: Vault for the session. It holds the runtime state of every <see cref="Vault"/>'s Runtime fields and of
    /// every <see cref="VaultInstance"/>, created on first use and discarded when the session ends, so assets are never
    /// changed by play. It also prepares <see cref="VaultAsset{T}"/> typed definitions into immutable values, once per
    /// session.
    /// </summary>
    public sealed class VaultAPI : ThreadlinkSubsystem<VaultAPI>
    {
        private VaultContext context;
        private readonly Dictionary<Vault, VaultState> shared = new Dictionary<Vault, VaultState>();
        private readonly List<VaultState> instances = new List<VaultState>();

        /// <summary>Whether the session has ended. Its states then read as authored values and refuse writes.</summary>
        internal bool Ended { get; private set; }

        /// <inheritdoc />
        protected override void OnSubsystemBoot() => context = new VaultContext();

        /// <inheritdoc />
        protected override void OnSubsystemShutdown()
        {
            Ended = true;
            context = null;
            foreach (var state in shared.Values)
                state.Release();
            shared.Clear();
            for (int i = 0; i < instances.Count; i++)
                instances[i].Release();
            instances.Clear();
        }

        /// <inheritdoc />
        public override void Report(MonitorReport report)
        {
            int changedVaults = 0,
                changedFields = 0,
                listeners = 0;
            foreach (var state in shared.Values)
            {
                int modified = state.ModifiedCount;
                changedFields += modified;
                if (modified > 0)
                    changedVaults++;
                listeners += state.ListenerCount;
            }
            for (int i = 0; i < instances.Count; i++)
                listeners += instances[i].ListenerCount;
            report.Summary(changedVaults + " Vaults changed, " + instances.Count + " instances, " + (context?.PreparedCount ?? 0) + " definitions prepared");
            if (!report.Detailed)
                return;
            report.Section("Runtime fields");
            report.Field("Vaults with changed fields", changedVaults);
            report.Field("Changed fields", changedFields);
            report.Field("Instances", instances.Count);
            report.Field("Field listeners", listeners);
            foreach (var pair in shared)
            {
                var state = pair.Value;
                if (pair.Key == null || state.ModifiedCount == 0)
                    continue;
                report.Reference(pair.Key.name, pair.Key, state.ModifiedCount + " changed");
                for (int i = 0; i < state.Count; i++)
                    if (state[i].Modified)
                        report.Field("    " + new VaultField(state[i].Field), VaultValue.Format(state[i].BoxedValue), MonitorTone.Caution);
            }
            report.Section("Typed definitions");
            report.Field("Prepared this session", context?.PreparedCount ?? 0);
        }

        /// <summary>The prepared value of a typed definition. Preparation validates the schema, variants and references once.</summary>
        public static T Get<T>(IVaultSource<T> definition) => Instance.context.Prepare(definition).Value;

        /// <summary>The prepared typed definition with its identity, schema and version.</summary>
        public static VaultRecord<T> Prepare<T>(IVaultSource<T> definition) => Instance.context.Prepare(definition);

        /// <summary>The Vault's own runtime state in this session; created when <paramref name="create"/> is true.</summary>
        internal VaultState Shared(Vault vault, bool create)
        {
            if (shared.TryGetValue(vault, out var state))
                return state;
            if (!create || Ended)
                return null;
            state = new VaultState(this, vault, null);
            shared.Add(vault, state);
            return state;
        }

        internal VaultState AddInstance(Vault vault, VaultInstance instance)
        {
            var state = new VaultState(this, vault, instance);
            instances.Add(state);
            return state;
        }

        /// <summary>The live instances of <paramref name="vault"/>.</summary>
        internal int InstanceCount(Vault vault)
        {
            int count = 0;
            for (int i = 0; i < instances.Count; i++)
                if (instances[i].Vault == vault)
                    count++;
            return count;
        }

        internal void RemoveInstance(VaultState state)
        {
            state.Release();
            instances.Remove(state);
        }
    }
}
