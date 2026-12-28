namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;

    /// <summary>The Vault fields the project defines: the entries of ID domains that extend Vault fields.</summary>
    internal static class VaultFieldNames
    {
        public const string Target = "Vault.Fields";

        /// <summary>Each field's stable value and its generated member name, ordered by name.</summary>
        public static List<(int value, string name)> Known() =>
            IdDomain
                .FindAll()
                .Where(domain => domain.Extends == Target)
                .SelectMany(domain => domain.Entries)
                .Where(entry => entry.Value != 0 && !string.IsNullOrWhiteSpace(entry.Name))
                .GroupBy(entry => entry.Value)
                .Select(group => (group.Key, GeneratedIds.Identifier(group.First().Name)))
                .OrderBy(field => field.Item2, StringComparer.Ordinal)
                .ToList();

        /// <summary>The choices of a field dropdown: None, every known field, and <paramref name="current"/> when it is unknown.</summary>
        public static (List<int> values, List<string> labels) Choices(int current)
        {
            var values = new List<int> { 0 };
            var labels = new List<string> { "(None)" };
            foreach (var (value, name) in Known())
            {
                values.Add(value);
                labels.Add(name);
            }
            if (!values.Contains(current))
            {
                values.Add(current);
                labels.Add("(Unknown " + current + ")");
            }
            return (values, labels);
        }
    }

    /// <summary>
    /// Names Vault fields in messages and tools while in the Editor: <see cref="VaultField.ToString"/> returns the
    /// generated name, such as <c>Health</c>. The names are read again after the project changes.
    /// </summary>
    [InitializeOnLoad]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class VaultFieldLabels
    {
        private static readonly int MainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
        private static Dictionary<int, string> names;
        private static bool stale = true;

        static VaultFieldLabels()
        {
            VaultField.Names = Name;
            EditorApplication.projectChanged += () => stale = true;
        }

        internal static string Name(int value)
        {
            // Asset lookups run on the main thread only; other threads read the last names.
            if ((stale || names == null) && System.Threading.Thread.CurrentThread.ManagedThreadId == MainThread)
            {
                var fresh = new Dictionary<int, string>();
                try
                {
                    foreach (var (known, name) in VaultFieldNames.Known())
                        fresh[known] = name;
                }
                catch (Exception)
                {
                    // Domains that cannot be read yet name nothing; the value stands in.
                }
                names = fresh;
                stale = false;
            }
            return names != null && names.TryGetValue(value, out var found) ? found : null;
        }
    }

    /// <summary>A dropdown of the project's Vault fields for <see cref="VaultField"/> fields and Vault keys; stores the stable value.</summary>
    [CustomPropertyDrawer(typeof(VaultField))]
    internal sealed class VaultFieldDrawer : PropertyDrawer
    {
        private const string Hint = "A Vault field: an entry of an ID domain that extends Vault fields.";

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var value = property.FindPropertyRelative("value");
            var (values, labels) = VaultFieldNames.Choices(value.intValue);
            var popup = new PopupField<string>(preferredLabel, labels, values.IndexOf(value.intValue)) { tooltip = string.IsNullOrEmpty(property.tooltip) ? Hint : property.tooltip };
            popup.AddToClassList(BaseField<string>.alignedFieldUssClassName);
            popup.RegisterValueChangedCallback(change =>
            {
                value.intValue = values[labels.IndexOf(change.newValue)];
                property.serializedObject.ApplyModifiedProperties();
            });
            return popup;
        }

        // IMGUI, for inspectors drawn by Odin or other IMGUI editors.
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var value = property.FindPropertyRelative("value");
            var (values, labels) = VaultFieldNames.Choices(value.intValue);
            EditorGUI.BeginProperty(position, label, property);
            if (string.IsNullOrEmpty(label.tooltip))
                label.tooltip = Hint;
            int chosen = EditorGUI.Popup(position, label, values.IndexOf(value.intValue), labels.Select(text => new GUIContent(text)).ToArray());
            if (chosen >= 0 && values[chosen] != value.intValue)
                value.intValue = values[chosen];
            EditorGUI.EndProperty();
        }
    }

    /// <summary>A Vault field's dictionary value: whether it is authored data or runtime state, then its kind and value.</summary>
    [CustomPropertyDrawer(typeof(Vault.Slot))]
    internal sealed class VaultFieldSlotDrawer : PropertyDrawer
    {
        private const float PersistenceWidth = 82,
            Gap = 4;

        private const string PersistenceHint = "Authored: read-only at runtime. Runtime: game state that starts from this value every session and can be set while the game runs.";

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.FlexStart } };
            var persistence = new EnumField { tooltip = PersistenceHint };
            persistence.BindProperty(property.FindPropertyRelative(nameof(Vault.Slot.Persistence)));
            persistence.style.width = PersistenceWidth;
            persistence.style.flexShrink = 0;
            var value = property.FindPropertyRelative(nameof(Vault.Slot.Value));
            var field = new PropertyField(value, string.Empty);
            field.BindProperty(value);
            field.style.flexGrow = 1;
            row.Add(persistence);
            row.Add(field);
            return row;
        }

        // IMGUI, for inspectors drawn by Odin or other IMGUI editors.
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUI.GetPropertyHeight(property.FindPropertyRelative(nameof(Vault.Slot.Value)), GUIContent.none, true);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var line = new Rect(position.x, position.y, PersistenceWidth, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(line, property.FindPropertyRelative(nameof(Vault.Slot.Persistence)), new GUIContent(string.Empty, PersistenceHint));
            var rest = new Rect(position.x + PersistenceWidth + Gap, position.y, Mathf.Max(0, position.width - PersistenceWidth - Gap), position.height);
            EditorGUI.PropertyField(rest, property.FindPropertyRelative(nameof(Vault.Slot.Value)), GUIContent.none, true);
        }
    }
}
