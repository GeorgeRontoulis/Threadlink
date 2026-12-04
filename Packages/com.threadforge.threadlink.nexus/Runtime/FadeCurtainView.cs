namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Draws a <see cref="FadeCurtain"/>. Enabled only while it covers part of the screen.</summary>
    [AddComponentMenu("")]
    internal sealed class FadeCurtainView : MonoBehaviour
    {
        private float coverage;

        internal Color Color;

        internal float Coverage
        {
            get => coverage;
            set
            {
                coverage = Mathf.Clamp01(value);
                enabled = coverage > 0f;
            }
        }

        private void Awake()
        {
            useGUILayout = false;
            enabled = false;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            var tint = Color;
            tint.a *= coverage;
            GUI.depth = int.MinValue;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0f, tint, 0f, 0f);
        }
    }
}
