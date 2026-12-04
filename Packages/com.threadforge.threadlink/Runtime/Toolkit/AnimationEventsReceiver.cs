namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Receives Animation Events and forwards them as C# events, so code subscribes instead of naming methods in clips.
    /// Point an Animation Event at <c>ReceiveVoid</c>, <c>ReceiveFloat</c>, <c>ReceiveInteger</c>, <c>ReceiveString</c>,
    /// <c>ReceiveUnityObject</c> or <c>ReceiveEvent</c>. The script keeps Threadlink 6.6's GUID, so components and clips
    /// authored with 6.6 keep working.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class AnimationEventsReceiver : MonoBehaviour
    {
        public event Action<Animator> OnVoidReceived = null;
        public event Action<Animator, UnityEngine.Object> OnUnityObjectReceived = null;
        public event Action<Animator, float> OnFloatReceived = null;
        public event Action<Animator, int> OnIntegerReceived = null;
        public event Action<Animator, string> OnStringReceived = null;
        public event Action<Animator, AnimationEvent> OnEventReceived = null;

#if ODIN_INSPECTOR
        [Sirenix.OdinInspector.ReadOnly]
#endif
        [SerializeField]
        private Animator animator = null;

        protected virtual void OnDestroy()
        {
            OnVoidReceived = null;
            OnUnityObjectReceived = null;
            OnFloatReceived = null;
            OnIntegerReceived = null;
            OnStringReceived = null;
            OnEventReceived = null;
        }

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            if (animator == null)
                animator = GetComponent<Animator>();
        }
#endif

        public virtual void ReceiveVoid() => OnVoidReceived?.Invoke(animator);

        /// <summary>Threadlink 6.6's name for <see cref="ReceiveUnityObject"/>, kept for clips that call it.</summary>
        public virtual void ReceiveVault(UnityEngine.Object data) => OnUnityObjectReceived?.Invoke(animator, data);

        public virtual void ReceiveUnityObject(UnityEngine.Object data) => OnUnityObjectReceived?.Invoke(animator, data);

        public virtual void ReceiveFloat(float data) => OnFloatReceived?.Invoke(animator, data);

        public virtual void ReceiveInteger(int data) => OnIntegerReceived?.Invoke(animator, data);

        public virtual void ReceiveString(string data) => OnStringReceived?.Invoke(animator, data);

        public virtual void ReceiveEvent(AnimationEvent data) => OnEventReceived?.Invoke(animator, data);
    }
}
