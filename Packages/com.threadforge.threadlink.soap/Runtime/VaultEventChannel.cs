namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// An event channel asset: code and components raise it and listen to it without referencing each other, such as a
    /// "Player died" event a HUD and a music change both hear. Listeners live in the session, never in the asset, and end
    /// with their token, their owner or the session. Use <see cref="VaultEvent"/> for events without a value and a
    /// <see cref="VaultEvent{T}"/> such as <see cref="VaultIntEvent"/> for events that carry one.
    /// </summary>
    public abstract class VaultEventChannel : ScriptableObject
    {
        /// <summary>The number of listeners in this session.</summary>
        public abstract int ListenerCount { get; }

        /// <summary>How many times the channel was raised in this session.</summary>
        public abstract int RaisedCount { get; }

        // Published only while something listens to it, so raising costs nothing extra otherwise.
        private protected void Announce()
        {
            if (Iris.TryGetSingleton(out var iris) && iris.Bus.ListenerCount<VaultEventRaised>() > 0)
                iris.Bus.PublishIsolated(new VaultEventRaised(this));
        }

        private protected static SoapSession Session(string action) =>
            SoapSession.TryGetSingleton(out var session) ? session : throw new InvalidOperationException("Event channels " + action + " only while a Threadlink session runs.");
    }

    /// <summary>
    /// An event channel that carries a value. Derive a sealed class with a <c>CreateAssetMenu</c> for a project type,
    /// such as <c>public sealed class DamageEvent : VaultEvent&lt;Damage&gt; { }</c>.
    /// </summary>
    public abstract class VaultEvent<T> : VaultEventChannel
    {
        /// <inheritdoc />
        public override int ListenerCount => Find()?.Listeners.Count ?? 0;

        /// <inheritdoc />
        public override int RaisedCount => Find()?.Raised ?? 0;

        /// <summary>
        /// Calls every listener with <paramref name="value"/>, in subscription order. A listener that throws is logged and
        /// the others still run. Outside a session there are no listeners, so nothing happens. Allocates nothing.
        /// </summary>
        public void Raise(T value)
        {
            if (!SoapSession.TryGetSingleton(out var session))
                return;
            var state = session.Get<SoapSession.ChannelState<T>>(this);
            if (state == null)
                return;
            state.Raised++;
            state.Listeners.Notify(value);
            Announce();
        }

        /// <summary>Calls <paramref name="callback"/> whenever the channel is raised, until the token is disposed or the session ends.</summary>
        public SubscriptionToken Subscribe(Action<T> callback) =>
            (Session("are listened to").Get<SoapSession.ChannelState<T>>(this) ?? throw new InvalidOperationException("The session has ended.")).Listeners.Add(callback);

        /// <summary>As <see cref="Subscribe(Action{T})"/>, also ending when <paramref name="owner"/> is destroyed.</summary>
        public SubscriptionToken Subscribe(MonoBehaviour owner, Action<T> callback) => Iris.Own(owner, Subscribe(callback));

        private SoapSession.ChannelState<T> Find() =>
            SoapSession.TryGetSingleton(out var session) ? session.Find<SoapSession.ChannelState<T>>(this) : null;
    }

    /// <summary>Published through Iris whenever an event channel is raised, only while something subscribes to it. For tools and logs.</summary>
    public readonly struct VaultEventRaised
    {
        /// <summary>Describes a raised channel.</summary>
        public VaultEventRaised(VaultEventChannel channel) => Channel = channel;

        /// <summary>The channel that was raised.</summary>
        public VaultEventChannel Channel { get; }
    }
}
