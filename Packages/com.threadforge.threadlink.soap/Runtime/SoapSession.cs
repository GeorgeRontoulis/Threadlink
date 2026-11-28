namespace Threadforge.Threadlink
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// The session memory of SOAP assets: the listeners of event channels and the members of runtime sets. Assets keep
    /// no runtime state themselves, so it is created on first use and discarded when the session ends, and nothing
    /// carries over between Play sessions, with or without a domain reload.
    /// </summary>
    internal sealed class SoapSession : ThreadlinkSubsystem<SoapSession>
    {
        /// <summary>The runtime state of one asset.</summary>
        internal interface IState
        {
            /// <summary>Drops listeners and members when the session ends.</summary>
            void End();
        }

        internal sealed class ChannelState<T> : IState
        {
            internal readonly Listeners<T> Listeners = new Listeners<T>();
            internal int Raised;

            public void End() => Listeners.Clear();
        }

        internal sealed class SetState<T> : IState
            where T : Object
        {
            internal readonly List<T> Members = new List<T>();

            public void End() => Members.Clear();
        }

        private readonly Dictionary<ScriptableObject, IState> states = new Dictionary<ScriptableObject, IState>();
        private bool ended;

        /// <inheritdoc />
        public override string Name => "SOAP";

        /// <summary>The asset's state, or null when it has none in this session.</summary>
        internal TState Find<TState>(ScriptableObject asset)
            where TState : class, IState => states.TryGetValue(asset, out var state) ? state as TState : null;

        /// <summary>The asset's state, created on first use. Null after the session ended.</summary>
        internal TState Get<TState>(ScriptableObject asset)
            where TState : class, IState, new()
        {
            if (states.TryGetValue(asset, out var state))
                return (TState)state;
            if (ended)
                return null;
            var created = new TState();
            states.Add(asset, created);
            return created;
        }

        /// <inheritdoc />
        protected override void OnSubsystemShutdown()
        {
            ended = true;
            foreach (var state in states.Values)
                state.End();
            states.Clear();
        }

        /// <inheritdoc />
        public override void Report(MonitorReport report)
        {
            int channels = 0,
                sets = 0;
            foreach (var pair in states)
                if (pair.Key is VaultEventChannel)
                    channels++;
                else if (pair.Key is VaultRuntimeSet)
                    sets++;
            report.Summary(channels + " channels, " + sets + " runtime sets");
            if (!report.Detailed)
                return;
            report.Section("Event channels");
            foreach (var pair in states)
                if (pair.Key is VaultEventChannel channel && pair.Key != null)
                    report.Reference(channel.name, channel, channel.ListenerCount + " listeners, raised " + channel.RaisedCount + " times");
            report.Section("Runtime sets");
            foreach (var pair in states)
                if (pair.Key is VaultRuntimeSet set && pair.Key != null)
                    report.Reference(set.name, set, set.Count + " members");
        }
    }
}
