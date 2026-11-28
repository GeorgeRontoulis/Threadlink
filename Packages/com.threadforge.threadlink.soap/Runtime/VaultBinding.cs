namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;
    using UnityEngine.Events;
    using Object = UnityEngine.Object;

    /// <summary>
    /// The base of binding components: while enabled, they follow one field of a Vault, or of an instance assigned from
    /// code, and pass its value to a UnityEvent whenever it changes, such as a health bar following the player's Health.
    /// Wire the event in the Inspector, with no code. An Authored field is passed once, since it never changes.
    /// </summary>
    public abstract class VaultBinding : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("The Vault whose field this follows, unless code assigns an instance.")]
        private Vault vault;

        [SerializeField]
        [Tooltip("The field to follow.")]
        private VaultField field;

        [SerializeField]
        [Tooltip("Pass the current value when the component is enabled, so the bound target starts up to date.")]
        private bool passOnEnable = true;

        private VaultInstance instance;
        private SubscriptionToken token;

        /// <summary>The Vault followed when no live <see cref="Instance"/> is assigned. Changing it while enabled follows the new one.</summary>
        public Vault Vault
        {
            get => vault;
            set
            {
                vault = value;
                Rebind();
            }
        }

        /// <summary>The field followed.</summary>
        public VaultField Field
        {
            get => field;
            set
            {
                field = value;
                Rebind();
            }
        }

        /// <summary>When assigned and alive, the instance followed instead of the Vault, such as one enemy's own Health.</summary>
        public VaultInstance Instance
        {
            get => instance;
            set
            {
                instance = value;
                Rebind();
            }
        }

        private protected abstract SubscriptionToken Listen(Vault source, VaultInstance target, VaultField followed);

        private protected abstract void PassCurrent(Vault source, VaultInstance target, VaultField followed);

        private void OnEnable() => Bind();

        private void OnDisable()
        {
            token.Dispose();
            token = default;
        }

        private void Rebind()
        {
            if (isActiveAndEnabled)
                Bind();
        }

        private void Bind()
        {
            token.Dispose();
            token = default;
            var live = instance != null && instance.IsAlive ? instance : null;
            var source = live != null ? live.Vault : vault;
            if (source == null || !field.IsAssigned)
                return;
            try
            {
                if (source.IsRuntime(field) && VaultAPI.TryGetSingleton(out _))
                    token = Listen(source, live, field);
                if (passOnEnable)
                    PassCurrent(source, live, field);
            }
            catch (InvalidOperationException problem)
            {
                Debug.LogError($"{name} cannot follow {field} of {source.name}: {problem.Message}", this);
            }
        }
    }

    /// <summary>
    /// A binding that passes a field's value as <typeparamref name="T"/>, the field's own type. Derive a sealed class
    /// for a project's kind, such as <c>public sealed class DamageRangeBinding : VaultBinding&lt;Vector2&gt; { }</c>.
    /// </summary>
    public abstract class VaultBinding<T> : VaultBinding
    {
        [SerializeField]
        [Tooltip("Called with the field's value when it changes.")]
        private UnityEvent<T> changed = new UnityEvent<T>();

        private Action<T> pass;

        /// <summary>Called with the field's value when it changes.</summary>
        public UnityEvent<T> Changed => changed;

        private protected sealed override SubscriptionToken Listen(Vault source, VaultInstance target, VaultField followed) =>
            target != null ? target.Subscribe(followed, pass ??= changed.Invoke) : source.Subscribe(followed, pass ??= changed.Invoke);

        private protected sealed override void PassCurrent(Vault source, VaultInstance target, VaultField followed)
        {
            bool found = target != null ? target.TryGet(followed, out T value) : source.TryGet(followed, out value);
            if (!found)
                throw new InvalidOperationException($"it holds no {typeof(T).Name}.");
            changed.Invoke(value);
        }
    }
}
