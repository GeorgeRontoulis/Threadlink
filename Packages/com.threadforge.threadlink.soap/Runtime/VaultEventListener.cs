namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;
    using UnityEngine.Events;

    /// <summary>Calls its <b>Response</b> whenever a <see cref="VaultEvent"/> is raised, while the component is enabled. Wire the response in the Inspector, with no code.</summary>
    [AddComponentMenu("Threadlink/SOAP/Event Listener")]
    public sealed class VaultEventListener : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("The event channel to listen to.")]
        private VaultEvent channel;

        [SerializeField]
        [Tooltip("What happens when the channel is raised.")]
        private UnityEvent response = new UnityEvent();

        private SubscriptionToken token;
        private Action respond;

        /// <summary>The channel listened to. Changing it while enabled listens to the new one.</summary>
        public VaultEvent Channel
        {
            get => channel;
            set
            {
                channel = value;
                if (isActiveAndEnabled)
                    Listen();
            }
        }

        /// <summary>What happens when the channel is raised.</summary>
        public UnityEvent Response => response;

        private void OnEnable() => Listen();

        private void OnDisable() => token.Dispose();

        private void Listen()
        {
            token.Dispose();
            token = default;
            if (channel != null && SoapSession.TryGetSingleton(out _))
                token = channel.Subscribe(respond ??= response.Invoke);
        }
    }

    /// <summary>
    /// The base of listener components for channels that carry a value: calls its <b>Response</b> with the value while
    /// enabled. Derive a sealed class for a project's channel type, such as
    /// <c>public sealed class DamageListener : VaultEventListener&lt;Damage, DamageEvent&gt; { }</c>.
    /// </summary>
    public abstract class VaultEventListener<T, TChannel> : MonoBehaviour
        where TChannel : VaultEvent<T>
    {
        [SerializeField]
        [Tooltip("The event channel to listen to.")]
        private TChannel channel;

        [SerializeField]
        [Tooltip("What happens when the channel is raised, with its value.")]
        private UnityEvent<T> response = new UnityEvent<T>();

        private SubscriptionToken token;
        private Action<T> respond;

        /// <summary>The channel listened to. Changing it while enabled listens to the new one.</summary>
        public TChannel Channel
        {
            get => channel;
            set
            {
                channel = value;
                if (isActiveAndEnabled)
                    Listen();
            }
        }

        /// <summary>What happens when the channel is raised.</summary>
        public UnityEvent<T> Response => response;

        private void OnEnable() => Listen();

        private void OnDisable() => token.Dispose();

        private void Listen()
        {
            token.Dispose();
            token = default;
            if (channel != null && SoapSession.TryGetSingleton(out _))
                token = channel.Subscribe(respond ??= response.Invoke);
        }
    }
}
