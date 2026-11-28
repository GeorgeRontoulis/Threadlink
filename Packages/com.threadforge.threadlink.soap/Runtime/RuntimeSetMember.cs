namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Keeps its GameObject in a <see cref="GameObjectRuntimeSet"/> while it is enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Runtime Set Member")]
    public sealed class RuntimeSetMember : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("The set this GameObject joins while it is enabled.")]
        private GameObjectRuntimeSet set;

        /// <summary>The set the GameObject joins. Changing it while enabled moves the GameObject to the new set.</summary>
        public GameObjectRuntimeSet Set
        {
            get => set;
            set
            {
                if (isActiveAndEnabled && set != null)
                    set.Remove(gameObject);
                set = value;
                if (isActiveAndEnabled && set != null)
                    set.Add(gameObject);
            }
        }

        private void OnEnable()
        {
            if (set != null)
                set.Add(gameObject);
        }

        private void OnDisable()
        {
            if (set != null)
                set.Remove(gameObject);
        }
    }
}
