namespace Threadforge.Threadlink
{
    using System.ComponentModel;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.Timeline;

    /// <summary>
    /// Receives <see cref="VaultMarker"/>s and applies them to a Vault. Bind it to a <see cref="VaultTrack"/>, or put it
    /// on the GameObject of the Playable Director for markers on the timeline's own marker row. Set
    /// <see cref="Instance"/> from code to change one entity's <see cref="VaultInstance"/> instead of the Vault's own
    /// Runtime fields. Markers apply only while a Threadlink session runs, so previewing a timeline in Edit mode changes
    /// nothing.
    /// </summary>
    [AddComponentMenu("Threadlink/Vault Receiver")]
    public sealed class VaultReceiver : MonoBehaviour, INotificationReceiver
    {
        [SerializeField]
        [Tooltip("The Vault whose Runtime fields markers set, unless code assigns an instance.")]
        private Vault vault;

        /// <summary>The Vault whose own Runtime fields markers set when no <see cref="Instance"/> is assigned.</summary>
        public Vault Vault
        {
            get => vault;
            set => vault = value;
        }

        /// <summary>When assigned and alive, the instance whose Runtime fields markers set instead.</summary>
        public VaultInstance Instance { get; set; }

        /// <inheritdoc />
        public void OnNotify(Playable origin, INotification notification, object context)
        {
            if (!(notification is VaultMarker marker) || !VaultAPI.TryGetSingleton(out _))
                return;
            if (Instance != null && Instance.IsAlive)
                marker.Apply(Instance.Vault, Instance, this);
            else if (vault != null)
                marker.Apply(vault, null, this);
            else
                Debug.LogWarning($"{name} received a Vault marker but has no Vault. Assign one to its Vault Receiver.", this);
        }
    }

    /// <summary>A Timeline track of <see cref="VaultMarker"/>s, bound to the <see cref="VaultReceiver"/> they change.</summary>
    [TrackColor(0.2f, 1f, 0.6f)]
    [TrackBindingType(typeof(VaultReceiver))]
    [DisplayName("Threadlink/Vault Track")]
    public sealed class VaultTrack : MarkerTrack { }
}
