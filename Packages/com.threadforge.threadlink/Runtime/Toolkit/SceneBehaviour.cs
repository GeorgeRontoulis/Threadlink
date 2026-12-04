namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>
    /// A MonoBehaviour with a transform cached at edit time and an owner-called <see cref="Discard"/> that destroys it.
    /// Scene objects use Unity's own messages (Awake, Start, OnDestroy) for their lifecycle; pooled and generated objects
    /// are prepared and discarded by their owner. The serialized <c>cachedTransform</c> keeps the name Threadlink 6.6's
    /// <c>LinkableBehaviour</c> used, so objects authored then keep their data.
    /// </summary>
    public abstract class SceneBehaviour : MonoBehaviour
    {
        /// <summary>The transform, cached when the component is validated or booted.</summary>
        public Transform CachedTransform => cachedTransform;

        [HideInInspector, SerializeField]
        protected Transform cachedTransform = null;

        protected virtual void OnValidate()
        {
            if (cachedTransform != transform)
                cachedTransform = transform;
        }

        /// <summary>Releases the object and destroys its GameObject. Called by the object's owner.</summary>
        public virtual void Discard()
        {
            cachedTransform = null;
            if (this != null)
                Destroy(gameObject);
        }
    }
}
