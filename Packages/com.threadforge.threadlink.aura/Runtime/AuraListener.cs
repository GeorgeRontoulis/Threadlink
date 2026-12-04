namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>
    /// The game's one AudioListener, owned by Aura. After every other LateUpdate it takes the pose of the transform
    /// <see cref="Aura.FollowListener"/> named, so it hears from where a camera ended up this frame.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(32000)]
    [RequireComponent(typeof(AudioListener))]
    internal sealed class AuraListener : MonoBehaviour
    {
        /// <summary>The transform the listener follows, or null when it is placed directly.</summary>
        internal Transform Target;

        /// <summary>The listener component.</summary>
        internal AudioListener Listener { get; private set; }

        /// <summary>The listener's own transform.</summary>
        internal Transform Self { get; private set; }

        private void Awake()
        {
            Self = transform;
            Listener = GetComponent<AudioListener>();
        }

        private void LateUpdate() => Follow();

        /// <summary>Takes the target's pose now. A destroyed target leaves the listener where it was.</summary>
        internal void Follow()
        {
            if (ReferenceEquals(Target, null))
                return;
            if (Target == null)
            {
                Target = null;
                return;
            }
            Target.GetPositionAndRotation(out var position, out var rotation);
            Self.SetPositionAndRotation(position, rotation);
        }
    }
}
