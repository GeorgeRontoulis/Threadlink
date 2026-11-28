namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>An event channel without a value, such as "Level complete". Raise it from code or a UnityEvent; listen with <see cref="VaultEventListener"/> or <see cref="Subscribe(Action)"/>.</summary>
    [CreateAssetMenu(menuName = "Threadlink/SOAP/Event", order = 0)]
    public sealed class VaultEvent : VaultEventChannel
    {
        // The listeners take no value; this marks their calls.
        internal readonly struct Signal { }

        /// <inheritdoc />
        public override int ListenerCount => Find()?.Listeners.Count ?? 0;

        /// <inheritdoc />
        public override int RaisedCount => Find()?.Raised ?? 0;

        /// <summary>Calls every listener, in subscription order. Outside a session nothing happens. Allocates nothing.</summary>
        public void Raise()
        {
            if (!SoapSession.TryGetSingleton(out var session))
                return;
            var state = session.Get<SoapSession.ChannelState<Signal>>(this);
            if (state == null)
                return;
            state.Raised++;
            state.Listeners.Notify(default);
            Announce();
        }

        /// <summary>Calls <paramref name="callback"/> whenever the channel is raised, until the token is disposed or the session ends.</summary>
        public SubscriptionToken Subscribe(Action callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            var state = Session("are listened to").Get<SoapSession.ChannelState<Signal>>(this) ?? throw new InvalidOperationException("The session has ended.");
            return state.Listeners.Add(_ => callback());
        }

        /// <summary>As <see cref="Subscribe(Action)"/>, also ending when <paramref name="owner"/> is destroyed.</summary>
        public SubscriptionToken Subscribe(MonoBehaviour owner, Action callback) => Iris.Own(owner, Subscribe(callback));

        private SoapSession.ChannelState<Signal> Find() =>
            SoapSession.TryGetSingleton(out var session) ? session.Find<SoapSession.ChannelState<Signal>>(this) : null;
    }
}
