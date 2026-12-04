namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.Animations;
    using UnityEngine;

    /// <summary>
    /// Generates <c>AnimatorHashes</c>: one project-wide enumeration of every parameter and state short name in the Animator
    /// Controllers under <c>Assets</c>, each valued by <see cref="Animator.StringToHash"/>. Cast a member to <c>int</c> for
    /// Animator calls, or serialize it in a field to pick a name from a list. Controllers regenerate it when they change.
    /// </summary>
    public sealed class AnimatorHashGenerator : IIdGenerator
    {
        /// <summary>The generated enumeration.</summary>
        public const string EnumName = "AnimatorHashes";

        private const string Summary =
            "Animator parameter and state short names in the project's Animator Controllers. Each value is Animator.StringToHash of the name; cast to int for Animator calls.";

        /// <inheritdoc />
        public string Title => "Animator Hashes";

        /// <inheritdoc />
        public string Source => "Animator Controllers under Assets";

        /// <inheritdoc />
        public IEnumerable<string> Outputs => new[] { EnumName };

        /// <inheritdoc />
        public void OpenSource()
        {
            var first = Controllers().FirstOrDefault();
            if (first != null)
                EditorGUIUtility.PingObject(first);
        }

        /// <inheritdoc />
        public bool Generate()
        {
            var members = Members(Controllers());
            if (members.Count == 0 && !File.Exists(GeneratedIds.PathOf(EnumName)))
                return false;
            return GeneratedIds.WriteEnum(EnumName, Summary, members);
        }

        private static IEnumerable<AnimatorController> Controllers() =>
            AssetDatabase
                .FindAssets("t:" + nameof(AnimatorController), new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<AnimatorController>)
                .Where(controller => controller != null);

        /// <summary>
        /// One member per distinct parameter or state short name in <paramref name="controllers"/>, in name order. The
        /// key is the name, so a member survives a rename of its identifier; a name that sanitizes to a taken identifier
        /// gets its hash appended.
        /// </summary>
        internal static List<GeneratedIds.Member> Members(IEnumerable<AnimatorController> controllers)
        {
            var uses = new SortedDictionary<string, (SortedSet<string> kinds, SortedSet<string> owners)>(StringComparer.Ordinal);
            void Add(string name, string kind, string owner)
            {
                if (string.IsNullOrEmpty(name))
                    return;
                if (!uses.TryGetValue(name, out var use))
                    uses[name] = use = (new SortedSet<string>(StringComparer.Ordinal), new SortedSet<string>(StringComparer.Ordinal));
                use.kinds.Add(kind);
                use.owners.Add(owner);
            }
            foreach (var controller in controllers)
            {
                if (controller == null)
                    continue;
                foreach (var parameter in controller.parameters)
                    Add(parameter.name, parameter.type + " parameter", controller.name);
                foreach (var layer in controller.layers)
                    AddStates(layer.stateMachine, controller.name, Add);
            }
            var taken = new HashSet<string>(StringComparer.Ordinal) { "None" };
            var members = new List<GeneratedIds.Member>(uses.Count);
            foreach (var pair in uses)
            {
                int hash = Animator.StringToHash(pair.Key);
                string identifier = GeneratedIds.Identifier(pair.Key);
                if (!taken.Add(identifier))
                {
                    identifier += "_" + ((uint)hash).ToString("X8", CultureInfo.InvariantCulture);
                    taken.Add(identifier);
                }
                members.Add(
                    new GeneratedIds.Member
                    {
                        Name = identifier,
                        Key = pair.Key,
                        Value = hash.ToString(CultureInfo.InvariantCulture),
                        Summary = "\"" + pair.Key + "\": " + string.Join(", ", pair.Value.kinds) + " in " + string.Join(", ", pair.Value.owners) + ".",
                    }
                );
            }
            return members;
        }

        private static void AddStates(AnimatorStateMachine machine, string owner, Action<string, string, string> add)
        {
            if (machine == null)
                return;
            foreach (var state in machine.states)
                if (state.state != null)
                    add(state.state.name, "State", owner);
            foreach (var child in machine.stateMachines)
                AddStates(child.stateMachine, owner, add);
        }
    }
}
