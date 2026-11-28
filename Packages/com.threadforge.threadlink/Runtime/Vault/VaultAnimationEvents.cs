namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Passes Vaults from animation events to code. Add it beside an <see cref="UnityEngine.Animator"/>, and in an
    /// animation event choose the function <b>ReceiveVault</b> and a Vault as its Object, such as the data of an attack.
    /// Code listens with <see cref="Subscribe(Action{VaultAnimationEvent})"/>; the event's string, float and int
    /// parameters come along.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [AddComponentMenu("Threadlink/Vault Animation Events")]
    public sealed class VaultAnimationEvents : MonoBehaviour
    {
        private readonly Listeners<VaultAnimationEvent> listeners = new Listeners<VaultAnimationEvent>();
        private Animator animator;

        /// <summary>The Animator whose animation events this component receives.</summary>
        public Animator Animator => animator != null ? animator : animator = GetComponent<Animator>();

        /// <summary>Calls <paramref name="callback"/> for every animation event that passes a Vault, until the token is disposed or this component is destroyed.</summary>
        public SubscriptionToken Subscribe(Action<VaultAnimationEvent> callback) => listeners.Add(callback);

        /// <summary>As <see cref="Subscribe(Action{VaultAnimationEvent})"/>, also ending when <paramref name="owner"/> is destroyed.</summary>
        public SubscriptionToken Subscribe(MonoBehaviour owner, Action<VaultAnimationEvent> callback) => Iris.Own(owner, listeners.Add(callback));

        /// <summary>Called by animation events; choose it as the event's function and a Vault as its Object.</summary>
        public void ReceiveVault(AnimationEvent animationEvent)
        {
            if (animationEvent == null)
                return;
            if (!(animationEvent.objectReferenceParameter is Vault vault))
            {
                Debug.LogWarning(
                    $"An animation event on {name} called ReceiveVault without a Vault as its Object ({(animationEvent.objectReferenceParameter == null ? "none" : animationEvent.objectReferenceParameter.GetType().Name)}).",
                    this
                );
                return;
            }
            listeners.Notify(new VaultAnimationEvent(Animator, vault, animationEvent));
        }

        private void OnDestroy() => listeners.Clear();
    }

    /// <summary>An animation event that passed a Vault, received by <see cref="VaultAnimationEvents"/>.</summary>
    public readonly struct VaultAnimationEvent
    {
        internal VaultAnimationEvent(Animator animator, Vault vault, AnimationEvent animationEvent)
        {
            Animator = animator;
            Vault = vault;
            Event = animationEvent;
        }

        /// <summary>The Animator that played the event.</summary>
        public Animator Animator { get; }

        /// <summary>The Vault the event passed.</summary>
        public Vault Vault { get; }

        /// <summary>The animation event, with its string, float and int parameters, time and clip.</summary>
        public AnimationEvent Event { get; }
    }
}
