namespace Threadforge.Threadlink.Editor
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;

    /// <summary>A <see cref="VaultReference{T}"/>: a Constant or Vault field choice, then the constant or the Vault and its field.</summary>
    [CustomPropertyDrawer(typeof(VaultReference<>))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class VaultReferenceDrawer : PropertyDrawer
    {
        internal static readonly List<string> Modes = new List<string> { "Constant", "Vault field" };
        private const float ModeWidth = 92,
            Gap = 4,
            Indent = 15;

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var useVault = property.FindPropertyRelative("useVault");
            var root = new VisualElement();
            var mode = new PopupField<string>(preferredLabel, Modes, useVault.boolValue ? 1 : 0) { tooltip = "Use a constant, or read a field of a Vault." };
            mode.AddToClassList(BaseField<string>.alignedFieldUssClassName);
            var constant = new PropertyField(property.FindPropertyRelative("constant"), "Value");
            var vault = new PropertyField(property.FindPropertyRelative("vault"), "Vault");
            var field = new PropertyField(property.FindPropertyRelative("field"), "Field");
            foreach (var child in new VisualElement[] { constant, vault, field })
                child.style.marginLeft = Indent;
            root.Add(mode);
            root.Add(constant);
            root.Add(vault);
            root.Add(field);
            void Show(bool fromVault)
            {
                constant.style.display = fromVault ? DisplayStyle.None : DisplayStyle.Flex;
                vault.style.display = field.style.display = fromVault ? DisplayStyle.Flex : DisplayStyle.None;
            }
            Show(useVault.boolValue);
            mode.RegisterValueChangedCallback(change =>
            {
                useVault.serializedObject.Update();
                useVault.boolValue = change.newValue == Modes[1];
                useVault.serializedObject.ApplyModifiedProperties();
                Show(useVault.boolValue);
            });
            return root;
        }

        // IMGUI, for inspectors drawn by Odin or other IMGUI editors.
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            foreach (var part in Parts(property))
                height += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(part, true);
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var useVault = property.FindPropertyRelative("useVault");
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var content = EditorGUI.PrefixLabel(line, label);
            int chosen = EditorGUI.Popup(new Rect(content.x, content.y, Mathf.Min(ModeWidth, content.width), content.height), useVault.boolValue ? 1 : 0, Modes.ToArray());
            useVault.boolValue = chosen == 1;
            float y = line.yMax;
            using (new EditorGUI.IndentLevelScope())
                foreach (var part in Parts(property))
                {
                    float height = EditorGUI.GetPropertyHeight(part, true);
                    EditorGUI.PropertyField(new Rect(position.x, y + EditorGUIUtility.standardVerticalSpacing, position.width, height), part, true);
                    y += EditorGUIUtility.standardVerticalSpacing + height;
                }
        }

        private static IEnumerable<SerializedProperty> Parts(SerializedProperty property)
        {
            if (property.FindPropertyRelative("useVault").boolValue)
            {
                yield return property.FindPropertyRelative("vault");
                yield return property.FindPropertyRelative("field");
            }
            else
                yield return property.FindPropertyRelative("constant");
        }
    }

    /// <summary>An event channel's Inspector: its fields, and in Play mode its listeners, how often it was raised and a Raise button.</summary>
    [CustomEditor(typeof(VaultEventChannel), true)]
    internal sealed class VaultEventChannelEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            var channel = (VaultEventChannel)target;
            var live = new Label();
            live.style.marginTop = 6;
            root.Add(live);
            if (channel is VaultEvent signal)
            {
                var raise = new Button(signal.Raise) { text = "Raise", tooltip = "Raises the channel now, in the running game." };
                root.Add(raise);
                root.schedule.Execute(() => raise.SetEnabled(EditorApplication.isPlaying)).Every(250);
            }
            void Refresh() =>
                live.text = EditorApplication.isPlaying
                    ? channel.ListenerCount + " listeners this session, raised " + channel.RaisedCount + " times."
                    : "Listeners and raises appear here in Play mode.";
            Refresh();
            root.schedule.Execute(Refresh).Every(250);
            return root;
        }
    }

    /// <summary>A runtime set's Inspector: its fields, and in Play mode its current members.</summary>
    [CustomEditor(typeof(VaultRuntimeSet), true)]
    internal sealed class VaultRuntimeSetEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            var set = (VaultRuntimeSet)target;
            var summary = new Label();
            summary.style.marginTop = 6;
            var members = new VisualElement();
            root.Add(summary);
            root.Add(members);
            void Refresh()
            {
                members.Clear();
                if (!EditorApplication.isPlaying)
                {
                    summary.text = "Members appear here in Play mode. Every session starts empty.";
                    return;
                }
                summary.text = set.Count + " members this session.";
                for (int i = 0; i < set.Count && i < 100; i++)
                {
                    var member = set.ObjectAt(i);
                    members.Add(new ObjectField { value = member, objectType = typeof(Object), allowSceneObjects = true, focusable = false });
                    members[members.childCount - 1].SetEnabled(false);
                }
            }
            Refresh();
            root.schedule.Execute(Refresh).Every(500);
            return root;
        }
    }
}
