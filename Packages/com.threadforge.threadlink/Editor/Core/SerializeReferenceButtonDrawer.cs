namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.Serialization;
    using UnityEditor;
    using UnityEditor.Compilation;
    using UnityEditor.IMGUI.Controls;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;

    /// <summary>The types a <c>[SerializeReference]</c> field can hold, and changing a field's type.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ManagedReferenceTypes
    {
        private static readonly Dictionary<Type, List<Type>> cache = new Dictionary<Type, List<Type>>();
        private static HashSet<string> editorOnly;

        /// <summary>The declared type of a <c>[SerializeReference]</c> property, or null when it cannot be resolved.</summary>
        public static Type FieldType(SerializedProperty property)
        {
            // "Assembly Namespace.Type", with nested types written as Outer/Inner.
            string name = property?.managedReferenceFieldTypename;
            if (string.IsNullOrEmpty(name))
                return null;
            int space = name.IndexOf(' ');
            return space < 0 ? null : Type.GetType(name.Substring(space + 1).Replace('/', '+') + ", " + name.Substring(0, space), false);
        }

        /// <summary>
        /// The types a field of <paramref name="baseType"/> can hold: concrete, non-generic, <c>[Serializable]</c> classes
        /// that are not Unity objects and are compiled into players, ordered by name.
        /// </summary>
        public static IReadOnlyList<Type> Candidates(Type baseType)
        {
            if (baseType == null)
                return Array.Empty<Type>();
            lock (cache)
            {
                if (cache.TryGetValue(baseType, out var known))
                    return known;
                editorOnly ??= new HashSet<string>(
                    CompilationPipeline.GetAssemblies(AssembliesType.Editor).Select(assembly => assembly.name)
                        .Except(CompilationPipeline.GetAssemblies(AssembliesType.Player).Select(assembly => assembly.name))
                );
                var found = TypeCache.GetTypesDerivedFrom(baseType).Append(baseType).Distinct().Where(IsCandidate)
                    .OrderBy(type => Label(type), StringComparer.OrdinalIgnoreCase).ToList();
                cache.Add(baseType, found);
                return found;
            }
        }

        // Types from Editor-only assemblies cannot be serialized into players; tests include them to check the other rules.
        internal static List<Type> Candidates(Type baseType, bool includeEditorOnly)
        {
            Candidates(baseType);
            return TypeCache.GetTypesDerivedFrom(baseType).Append(baseType).Distinct()
                .Where(type => IsConcreteSerializable(type) && (includeEditorOnly || !editorOnly.Contains(type.Assembly.GetName().Name)))
                .OrderBy(type => Label(type), StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static bool IsCandidate(Type type) => IsConcreteSerializable(type) && !editorOnly.Contains(type.Assembly.GetName().Name);

        private static bool IsConcreteSerializable(Type type) =>
            type.IsClass
            && !type.IsAbstract
            && !type.IsGenericTypeDefinition
            && !type.ContainsGenericParameters
            && !typeof(UnityEngine.Object).IsAssignableFrom(type)
            && type.IsDefined(typeof(SerializableAttribute), false);

        /// <summary>The name a picker shows for <paramref name="type"/>; "None" for null.</summary>
        public static string Label(Type type) => type == null ? "None" : ObjectNames.NicifyVariableName(type.Name);

        /// <summary>
        /// Gives <paramref name="property"/> a new instance of <paramref name="type"/> (null clears it), keeping the
        /// values of fields both types share, with Undo.
        /// </summary>
        public static void Assign(SerializedProperty property, Type type)
        {
            var previous = property.managedReferenceValue;
            object next = type == null ? null : Create(type);
            if (previous != null && next != null)
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(previous), next);
            property.managedReferenceValue = next;
            property.isExpanded = next != null;
            property.serializedObject.ApplyModifiedProperties();
        }

        private static object Create(Type type) =>
            type.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null) != null
                ? Activator.CreateInstance(type, true)
                : FormatterServices.GetUninitializedObject(type);

        /// <summary>The visible child properties of a managed reference, in order.</summary>
        internal static IEnumerable<SerializedProperty> Children(SerializedProperty property)
        {
            var child = property.Copy();
            var end = property.GetEndProperty();
            if (!child.NextVisible(true))
                yield break;
            while (!SerializedProperty.EqualContents(child, end))
            {
                yield return child.Copy();
                if (!child.NextVisible(false))
                    yield break;
            }
        }

        /// <summary>Opens the type menu under <paramref name="area"/>; <paramref name="chosen"/> receives the type (null for None).</summary>
        internal static void ShowMenu(Rect area, Type baseType, Type current, Action<Type> chosen) =>
            new TypeDropdown(baseType, current, chosen).Show(area);

        private sealed class TypeDropdown : AdvancedDropdown
        {
            private readonly Type baseType;
            private readonly Type current;
            private readonly Action<Type> chosen;
            private readonly Dictionary<int, Type> types = new Dictionary<int, Type>();

            internal TypeDropdown(Type baseType, Type current, Action<Type> chosen)
                : base(new AdvancedDropdownState())
            {
                this.baseType = baseType;
                this.current = current;
                this.chosen = chosen;
                minimumSize = new Vector2(240, 280);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem(Label(baseType));
                var none = new AdvancedDropdownItem("None") { id = -1 };
                root.AddChild(none);
                int id = 0;
                var candidates = Candidates(baseType);
                var duplicates = new HashSet<string>(candidates.GroupBy(type => Label(type)).Where(group => group.Count() > 1).Select(group => group.Key));
                foreach (var type in candidates)
                {
                    string name = Label(type) + (duplicates.Contains(Label(type)) ? "  (" + type.Namespace + ")" : string.Empty);
                    var item = new AdvancedDropdownItem(type == current ? name + "  ✓" : name) { id = id };
                    types[id++] = type;
                    root.AddChild(item);
                }
                if (candidates.Count == 0)
                    root.AddChild(new AdvancedDropdownItem("No [Serializable] types fit this field") { enabled = false });
                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item) => chosen(item.id >= 0 && types.TryGetValue(item.id, out var type) ? type : null);
        }
    }

    /// <summary>
    /// The type picker of <c>[SerializeReference]</c> properties, in UI Toolkit and IMGUI (Odin): a button that shows the
    /// current type and opens the type menu, with the chosen type's fields beneath it. A compact picker keeps a value
    /// with one single-line field, such as an integer or a color, on the button's line.
    /// </summary>
    internal abstract class ManagedReferenceDrawer : PropertyDrawer
    {
        private const float ButtonWidth = 120;

        /// <summary>Whether a value with one single-line field is drawn on the button's line.</summary>
        protected virtual bool Compact => false;

        protected virtual string Requirement => "needs a [SerializeReference] field";

        // The value's only field, when it fits on one line; null otherwise.
        private SerializedProperty InlineChild(SerializedProperty property)
        {
            if (!Compact)
                return null;
            var children = ManagedReferenceTypes.Children(property).Take(2).ToList();
            return children.Count == 1 && EditorGUI.GetPropertyHeight(children[0], true) <= EditorGUIUtility.singleLineHeight + 2 ? children[0] : null;
        }

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
                return new HelpBox(property.displayName + ": " + Requirement + ".", HelpBoxMessageType.Warning);
            var root = new VisualElement();
            var data = property.serializedObject;
            string path = property.propertyPath;
            string label = preferredLabel;
            Action build = null;

            Button Picker(Type type)
            {
                var button = new Button { text = ManagedReferenceTypes.Label(type) + "  ▾", tooltip = "Choose the type this field holds." };
                button.style.width = ButtonWidth;
                button.SetEnabled(!data.isEditingMultipleObjects);
                // The button may sit on a foldout's toggle; a click on it must not fold or unfold.
                button.RegisterCallback<PointerDownEvent>(click => click.StopPropagation());
                button.RegisterCallback<ClickEvent>(click => click.StopPropagation());
                button.clicked += () =>
                {
                    var current = data.FindProperty(path);
                    ManagedReferenceTypes.ShowMenu(button.worldBound, ManagedReferenceTypes.FieldType(current), current.managedReferenceValue?.GetType(), chosen =>
                    {
                        data.Update();
                        ManagedReferenceTypes.Assign(data.FindProperty(path), chosen);
                        build();
                    });
                };
                return button;
            }

            void Build()
            {
                root.Clear();
                data.Update();
                var current = data.FindProperty(path);
                if (current == null)
                    return;
                var type = current.managedReferenceValue?.GetType();
                var inline = InlineChild(current);
                if (Compact && (inline != null || type == null))
                {
                    var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
                    if (!string.IsNullOrEmpty(label))
                    {
                        var name = new Label(label);
                        name.AddToClassList(BaseField<int>.labelUssClassName);
                        row.Add(name);
                    }
                    row.Add(Picker(type));
                    if (inline != null)
                    {
                        var field = new PropertyField(inline, string.Empty);
                        field.BindProperty(inline);
                        field.style.flexGrow = 1;
                        row.Add(field);
                    }
                    root.Add(row);
                    return;
                }
                var foldout = new Foldout { text = label, value = current.isExpanded || Compact };
                foldout.RegisterValueChangedCallback(change =>
                {
                    if (change.target != foldout)
                        return;
                    var expanded = data.FindProperty(path);
                    if (expanded != null)
                        expanded.isExpanded = change.newValue;
                });
                foldout.Q<Toggle>().Add(Picker(type));
                foreach (var child in ManagedReferenceTypes.Children(current))
                {
                    var field = new PropertyField(child);
                    field.BindProperty(child);
                    foldout.Add(field);
                }
                if (type != null && foldout.contentContainer.childCount == 0)
                    foldout.Add(new Label(ManagedReferenceTypes.Label(type) + " has no serialized fields.") { style = { opacity = 0.6f } });
                root.Add(foldout);
            }

            build = Build;
            // Undo, or another inspector changing the type, rebuilds the layout.
            Type shown = property.managedReferenceValue?.GetType();
            root.TrackPropertyValue(property, changed =>
            {
                var now = changed.managedReferenceValue?.GetType();
                if (now == shown)
                    return;
                shown = now;
                Build();
            });
            Build();
            return root;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (property.propertyType != SerializedPropertyType.ManagedReference || InlineChild(property) != null)
                return height;
            if (!property.isExpanded && !Compact)
                return height;
            foreach (var child in ManagedReferenceTypes.Children(property))
                height += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(child, true);
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.HelpBox(position, label.text + ": " + Requirement + ".", MessageType.Warning);
                return;
            }
            EditorGUI.BeginProperty(position, label, property);
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var type = property.managedReferenceValue?.GetType();
            var inline = InlineChild(property);
            var area = label == GUIContent.none || string.IsNullOrEmpty(label.text) ? line : EditorGUI.PrefixLabel(line, label);
            var button = Compact ? new Rect(area.x, area.y, Mathf.Min(ButtonWidth, area.width), area.height) : area;
            if (!Compact)
                property.isExpanded = EditorGUI.Foldout(new Rect(line.x, line.y, EditorGUIUtility.labelWidth, line.height), property.isExpanded, GUIContent.none, true);
            using (new EditorGUI.DisabledScope(property.serializedObject.isEditingMultipleObjects))
                if (EditorGUI.DropdownButton(button, new GUIContent(ManagedReferenceTypes.Label(type), "Choose the type this field holds."), FocusType.Keyboard))
                {
                    var data = property.serializedObject;
                    string path = property.propertyPath;
                    ManagedReferenceTypes.ShowMenu(button, ManagedReferenceTypes.FieldType(property), type, chosen =>
                    {
                        data.Update();
                        ManagedReferenceTypes.Assign(data.FindProperty(path), chosen);
                    });
                }
            int indent = EditorGUI.indentLevel;
            if (inline != null)
            {
                EditorGUI.indentLevel = 0;
                EditorGUI.PropertyField(new Rect(button.xMax + 4, line.y, Mathf.Max(0, area.xMax - button.xMax - 4), line.height), inline, GUIContent.none, true);
            }
            else if (property.isExpanded || Compact)
            {
                EditorGUI.indentLevel++;
                float y = line.yMax;
                foreach (var child in ManagedReferenceTypes.Children(property))
                {
                    y += EditorGUIUtility.standardVerticalSpacing;
                    float height = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(position.x, y, position.width, height), child, true);
                    y += height;
                }
            }
            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }

    /// <summary>The type picker of <see cref="SerializeReferenceButtonAttribute"/> fields.</summary>
    [CustomPropertyDrawer(typeof(SerializeReferenceButtonAttribute))]
    internal sealed class SerializeReferenceButtonDrawer : ManagedReferenceDrawer
    {
        protected override string Requirement => "[SerializeReferenceButton] needs a [SerializeReference] field";
    }

    /// <summary>Vault values: the kind of value and, for single-line kinds, the value on the same line.</summary>
    [CustomPropertyDrawer(typeof(VaultValue), true)]
    internal sealed class VaultValueDrawer : ManagedReferenceDrawer
    {
        protected override bool Compact => true;

        protected override string Requirement => "Vault values need a [SerializeReference] field";
    }
}
