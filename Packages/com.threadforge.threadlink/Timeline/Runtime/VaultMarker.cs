namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.Timeline;
    using Object = UnityEngine.Object;

    /// <summary>
    /// A Timeline marker that sets Runtime fields of a Vault when the playhead reaches it, such as a cutscene that
    /// unlocks a door or changes a character's mood. Place it on a <see cref="VaultTrack"/> bound to a
    /// <see cref="VaultReceiver"/>, which names the Vault or instance it changes. Markers change Runtime fields only:
    /// an Authored field, a field of another type or a missing field is reported and the other values still apply.
    /// </summary>
    [DisplayName("Threadlink/Vault Marker")]
    public sealed class VaultMarker : Marker, INotification, INotificationOptionProvider
    {
        /// <summary>One value the marker sets.</summary>
        [Serializable]
        internal sealed class Change
        {
            [Tooltip("The Runtime field to set.")]
            public VaultField Field;

            [SerializeReference]
            [Tooltip("The value it takes. Its kind must match the field's.")]
            public VaultValue Value;
        }

        private static readonly PropertyName Identity = new PropertyName("Threadlink.VaultMarker");

        [SerializeField]
        [Tooltip("When the marker notifies: Retroactive also fires it when playback starts past it, Trigger Once fires it once per play.")]
        private NotificationFlags options;

        [SerializeField]
        [Tooltip("The Runtime fields the marker sets, in order.")]
        private List<Change> changes = new List<Change>();

        /// <inheritdoc />
        public PropertyName id => Identity;

        /// <inheritdoc />
        public NotificationFlags flags => options;

        /// <summary>The number of values the marker sets.</summary>
        public int Count => changes.Count;

        /// <summary>Sets the marker's values on the Vault's own Runtime fields; the number of values that applied.</summary>
        public int ApplyTo(Vault vault) => Apply(vault, null, null);

        /// <summary>Sets the marker's values on the instance's Runtime fields; the number of values that applied.</summary>
        public int ApplyTo(VaultInstance instance) =>
            instance == null ? throw new ArgumentNullException(nameof(instance)) : Apply(instance.Vault, instance, null);

        internal int Apply(Vault vault, VaultInstance instance, Object context)
        {
            if (vault == null)
                throw new ArgumentNullException(nameof(vault));
            int applied = 0;
            for (int i = 0; i < changes.Count; i++)
            {
                var change = changes[i];
                if (change?.Value == null)
                {
                    Debug.LogError($"The Vault marker at {time:0.##}s has a value without a kind. Choose its kind.", context != null ? context : this);
                    continue;
                }
                string problem = change.Value.WriteTo(vault, instance, change.Field);
                if (problem == null)
                    applied++;
                else
                    Debug.LogError($"The Vault marker at {time:0.##}s could not set it: {problem}", context != null ? context : this);
            }
            return applied;
        }

        // Tests and tools only.
        internal void Add(VaultField field, VaultValue value) => changes.Add(new Change { Field = field, Value = value });
    }
}
