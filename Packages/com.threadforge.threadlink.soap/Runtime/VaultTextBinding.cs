namespace Threadforge.Threadlink
{
    using System;
    using System.Globalization;
    using UnityEngine;
    using UnityEngine.Events;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Passes any field's value as text, through a format such as <c>"HP {0}"</c> or <c>"{0:0.0} m/s"</c>, for labels
    /// and text components. Assets pass their name.
    /// </summary>
    [AddComponentMenu("Threadlink/SOAP/Bindings/Text Binding")]
    public sealed class VaultTextBinding : VaultBinding
    {
        [SerializeField]
        [Tooltip("How the value is written: {0} is the value, with an optional format such as {0:0.0}.")]
        private string format = "{0}";

        [SerializeField]
        [Tooltip("Called with the formatted text when the field changes, such as a Text component's text.")]
        private UnityEvent<string> changed = new UnityEvent<string>();

        private Action<VaultCell> pass;

        /// <summary>Called with the formatted text when the field changes.</summary>
        public UnityEvent<string> Changed => changed;

        /// <summary>How the value is written; <c>{0}</c> is the value.</summary>
        public string Format
        {
            get => format;
            set => format = value;
        }

        private protected override SubscriptionToken Listen(Vault source, VaultInstance target, VaultField followed) =>
            source.ListenAny(target, followed, pass ??= cell => changed.Invoke(Text(cell.BoxedValue)));

        private protected override void PassCurrent(Vault source, VaultInstance target, VaultField followed)
        {
            if (source.TryGetBoxed(target, followed, out var value))
                changed.Invoke(Text(value));
        }

        private string Text(object value)
        {
            object shown = value is Object asset ? (asset != null ? asset.name : string.Empty) : value;
            try
            {
                return string.Format(CultureInfo.CurrentCulture, string.IsNullOrEmpty(format) ? "{0}" : format, shown);
            }
            catch (FormatException)
            {
                return shown?.ToString() ?? string.Empty;
            }
        }
    }
}
