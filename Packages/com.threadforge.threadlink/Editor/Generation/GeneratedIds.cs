namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// A source of generated, typed IDs, such as input actions or Build Profile scenes. Discovered with TypeCache and
    /// listed on the Workspace's Code Generation page.
    /// </summary>
    public interface IIdGenerator
    {
        /// <summary>Writes the generated class. Return false when there is nothing to generate yet.</summary>
        bool Generate();

        /// <summary>Name shown on the Code Generation page.</summary>
        string Title => GetType().Name;

        /// <summary>Where the IDs come from, in a few words.</summary>
        string Source => string.Empty;

        /// <summary>The generated class names.</summary>
        IEnumerable<string> Outputs => Array.Empty<string>();

        /// <summary>Opens the place the IDs are authored, such as a Project Settings page.</summary>
        void OpenSource() { }
    }

    /// <summary>When Threadlink regenerates IDs after their sources change.</summary>
    public enum IdGenerationMode
    {
        /// <summary>Once edits have settled: <see cref="GeneratedIds.Delay"/> seconds after the last change, and not while a text field is being edited.</summary>
        Automatic,

        /// <summary>Only on request: <b>Threadlink ▸ Generate IDs</b>, the Code Generation page or a Generate button. Changes are shown as pending until then.</summary>
        Manual,
    }

    /// <summary>
    /// Writes generated ID classes into the project's <see cref="Folder"/>. Each member keeps a stable key; when a key
    /// disappears its member stays as an [Obsolete] tombstone (recorded in a ledger next to the file), so code that still
    /// uses it warns instead of silently breaking.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GeneratedIds
    {
        /// <summary>Where generated classes are written.</summary>
        public const string Folder = "Assets/Threadforge/Threadlink User/Engineering/Codebase/Generated";

        /// <summary>One generated member.</summary>
        [Serializable]
        public sealed class Member
        {
            /// <summary>Nested class holding the member, or empty for the top level. Enumerations have no groups.</summary>
            public string Group = string.Empty;

            /// <summary>Member name; sanitized into a C# identifier.</summary>
            public string Name;

            /// <summary>Member type, fully qualified. Unused for enumerations.</summary>
            public string Type;

            /// <summary>Stable key: a GUID, name or value that identifies the source across renames.</summary>
            public string Key;

            /// <summary>Initializer expression, or the constant of an enumeration member.</summary>
            public string Value;

            /// <summary>Optional documentation.</summary>
            public string Summary;
        }

        [Serializable]
        private sealed class Ledger
        {
            public List<Member> Members = new List<Member>();
        }

        private enum Layout
        {
            Class,
            Enumeration,
        }

        private static bool ensured;

        // Once per Editor update: generated IDs compile in their own assembly with every Threadlink reference they use.
        private static void EnsureAssembly()
        {
            if (ensured)
                return;
            ensured = true;
            EditorApplication.delayCall += () => ensured = false;
            ProjectSetup.EnsureGeneratedAssembly();
        }

        /// <summary>Generates a static class of typed members. Returns whether the file changed.</summary>
        public static bool Write(string className, string summary, IEnumerable<Member> members, string footer = null) =>
            WriteTo(Folder, className, summary, members, footer);

        /// <summary>
        /// Generates an <c>int</c> enumeration with <c>None = 0</c>. Member values are the keys, so they stay stable across
        /// renames and removed values remain as obsolete tombstones. Returns whether the file changed.
        /// </summary>
        public static bool WriteEnum(string enumName, string summary, IEnumerable<Member> members) =>
            WriteTo(Folder, enumName, summary, members, null, Layout.Enumeration);

        /// <summary>Keys recorded for a generated class, including removed (tombstoned) ones. Never reuse them.</summary>
        public static HashSet<string> RecordedKeys(string className) => RecordedKeys(Folder, className);

        /// <summary>Members of a generated class as its ledger records them, removed (tombstoned) ones included.</summary>
        internal static IReadOnlyList<Member> RecordedMembers(string className) => ReadLedger(Folder + "/" + className + ".cs.ids.json").Members;

        /// <summary>Path of a generated class.</summary>
        public static string PathOf(string className) => Folder + "/" + className + ".cs";

        internal static HashSet<string> RecordedKeys(string folder, string className)
        {
            var ledger = ReadLedger(folder + "/" + className + ".cs.ids.json");
            return new HashSet<string>(ledger.Members.Select(member => member.Key));
        }

        /// <summary>Members of a generated class as recorded in its ledger, and how many are tombstones.</summary>
        public static (int live, int tombstones) Count(string className)
        {
            string path = PathOf(className);
            if (!File.Exists(path))
                return (0, 0);
            var ledger = ReadLedger(path + ".ids.json");
            int tombstones = File.ReadAllText(path).Split('\n').Count(line => line.Contains("[global::System.Obsolete("));
            return (ledger.Members.Count - tombstones, tombstones);
        }

        internal static bool WriteTo(string folder, string className, string summary, IEnumerable<Member> members, string footer = null) =>
            WriteTo(folder, className, summary, members, footer, Layout.Class);

        internal static bool WriteEnumTo(string folder, string enumName, string summary, IEnumerable<Member> members) =>
            WriteTo(folder, enumName, summary, members, null, Layout.Enumeration);

        private static bool WriteTo(string folder, string className, string summary, IEnumerable<Member> members, string footer, Layout layout)
        {
            if (folder == Folder)
                EnsureAssembly();
            var current = members.Select(Clean).ToList();
            string path = folder + "/" + className + ".cs";
            string ledgerPath = path + ".ids.json";
            var ledger = ReadLedger(ledgerPath);
            var keys = new HashSet<string>(current.Select(member => member.Group + "|" + member.Key));
            var names = new HashSet<string>(current.Select(member => member.Group + "|" + member.Name));
            var tombstones = ledger
                .Members.Where(old => !keys.Contains(old.Group + "|" + old.Key) && !names.Contains(old.Group + "|" + old.Name))
                .ToList();
            var all = current.Concat(tombstones).ToList();
            ValidateNames(className, all, layout);
            var code = new StringBuilder();
            code.AppendLine("// <auto-generated>Threadlink generated IDs. Regenerate with Threadlink ▸ Generate IDs; do not edit.</auto-generated>");
            code.AppendLine("#pragma warning disable CS0618");
            code.AppendLine();
            code.AppendLine("/// <summary>" + Escape(summary) + "</summary>");
            if (layout == Layout.Enumeration)
                WriteEnumeration(code, className, current, tombstones);
            else
                WriteClass(code, className, all, tombstones, footer);
            Directory.CreateDirectory(folder);
            string text = code.ToString().Replace("\r\n", "\n");
            string ledgerText = JsonUtility.ToJson(new Ledger { Members = all }, true);
            if (!File.Exists(ledgerPath) || File.ReadAllText(ledgerPath) != ledgerText)
                File.WriteAllText(ledgerPath, ledgerText);
            if (File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == text)
                return false;
            File.WriteAllText(path, text);
            if (path.StartsWith("Assets/", StringComparison.Ordinal))
                AssetDatabase.ImportAsset(path);
            return true;
        }

        private static void ValidateNames(string type, List<Member> members, Layout layout)
        {
            // Fields and nested groups share the containing type's declaration space.
            var root = new HashSet<string>(StringComparer.Ordinal) { type };
            if (layout == Layout.Enumeration)
                root.Add("None");
            var groups = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var member in members)
            {
                var names = root;
                if (layout == Layout.Class && !string.IsNullOrEmpty(member.Group))
                {
                    if (!groups.TryGetValue(member.Group, out names))
                    {
                        if (!root.Add(member.Group))
                            throw new InvalidOperationException($"Conflicting ID group {type}.{member.Group}.");
                        names = new HashSet<string>(StringComparer.Ordinal) { member.Group };
                        groups.Add(member.Group, names);
                    }
                }
                if (!names.Add(member.Name))
                    throw new InvalidOperationException($"Conflicting ID '{member.Name}' in {type} (group '{member.Group}'). Rename the source entry.");
            }
        }

        private static void WriteClass(StringBuilder code, string className, List<Member> all, List<Member> tombstones, string footer)
        {
            code.AppendLine("public static partial class " + className);
            code.AppendLine("{");
            foreach (var group in all.GroupBy(member => member.Group).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                string indent = "    ";
                if (group.Key.Length > 0)
                {
                    code.AppendLine("    public static class " + group.Key);
                    code.AppendLine("    {");
                    indent = "        ";
                }
                foreach (var member in group.OrderBy(member => tombstones.Contains(member)).ThenBy(member => member.Name, StringComparer.Ordinal))
                {
                    if (!string.IsNullOrEmpty(member.Summary))
                        code.Append(indent).AppendLine("/// <summary>" + Escape(member.Summary) + "</summary>");
                    if (tombstones.Contains(member))
                        code.Append(indent).AppendLine(Obsolete);
                    code.Append(indent).Append("public static readonly ").Append(member.Type).Append(' ').Append(member.Name).Append(" = ").Append(member.Value).AppendLine(";");
                }
                if (group.Key.Length > 0)
                    code.AppendLine("    }");
            }
            if (!string.IsNullOrEmpty(footer))
                code.Append(footer);
            code.AppendLine("}");
        }

        // Authored order is kept: an enumeration reads like the list it came from. Tombstones follow the live members.
        private static void WriteEnumeration(StringBuilder code, string enumName, List<Member> current, List<Member> tombstones)
        {
            code.AppendLine("public enum " + enumName + " : int");
            code.AppendLine("{");
            code.AppendLine("    /// <summary>No value.</summary>");
            code.AppendLine("    None = 0,");
            foreach (var member in current.Concat(tombstones))
            {
                if (!string.IsNullOrEmpty(member.Summary))
                    code.AppendLine("    /// <summary>" + Escape(member.Summary) + "</summary>");
                if (tombstones.Contains(member))
                    code.AppendLine("    " + Obsolete);
                code.Append("    ").Append(member.Name).Append(" = ").Append(member.Value).AppendLine(",");
            }
            code.AppendLine("}");
        }

        private const string Obsolete = "[global::System.Obsolete(\"This ID no longer exists in its source.\")]";

        private static Ledger ReadLedger(string ledgerPath)
        {
            var ledger = File.Exists(ledgerPath) ? JsonUtility.FromJson<Ledger>(File.ReadAllText(ledgerPath)) ?? new Ledger() : new Ledger();
            foreach (var member in ledger.Members)
                Upgrade(member);
            return ledger;
        }

        // Vault fields were once keyed by name. A ledger written then records name-based constructors, which no longer
        // compile; its keys are the entries' stable values, which the fields use now.
        private const string VaultFieldType = "global::Threadforge.Threadlink.VaultField";

        private static void Upgrade(Member member)
        {
            if (member.Type == VaultFieldType && member.Value != null && member.Value.Contains("\"") && int.TryParse(member.Key, out int value))
                member.Value = "new " + VaultFieldType + "(" + value + ")";
        }

        /// <summary>
        /// Makes the assembly that compiles <see cref="Folder"/> reference <paramref name="assembly"/>, for generated code
        /// that uses an optional package. Returns whether the assembly definition changed.
        /// </summary>
        public static bool EnsureReference(string assembly)
        {
            string asmdef = ProjectSetup.OwnerOf(Folder);
            if (asmdef == null)
                return false;
            // Reference by GUID ("Use GUIDs"), as every Threadlink assembly definition does, so renaming an assembly
            // never breaks the reference. A name is used only when the assembly has no definition file.
            string target = UnityEditor.Compilation.CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly);
            string guid = string.IsNullOrEmpty(target) ? null : AssetDatabase.AssetPathToGUID(target);
            string reference = string.IsNullOrEmpty(guid) ? assembly : "GUID:" + guid;
            return ProjectSetup.Complete(asmdef, new[] { (reference, assembly) });
        }

        /// <summary>A C# identifier for <paramref name="name"/>: words joined in PascalCase, never starting with a digit.</summary>
        public static string Identifier(string name)
        {
            var text = new StringBuilder();
            bool upper = true;
            foreach (char character in name ?? string.Empty)
            {
                if (char.IsLetterOrDigit(character))
                {
                    text.Append(upper ? char.ToUpperInvariant(character) : character);
                    upper = false;
                }
                else
                    upper = true;
            }
            if (text.Length == 0)
                text.Append("Unnamed");
            if (char.IsDigit(text[0]))
                text.Insert(0, '_');
            return text.ToString();
        }

        /// <summary>A C# string literal.</summary>
        public static string Quote(string value)
        {
            var text = new StringBuilder("\"");
            foreach (char c in value ?? string.Empty)
            {
                switch (c)
                {
                    case '"': text.Append("\\\""); break;
                    case '\\': text.Append("\\\\"); break;
                    case '\r': text.Append("\\r"); break;
                    case '\n': text.Append("\\n"); break;
                    case '\t': text.Append("\\t"); break;
                    default:
                        if (char.IsControl(c) || c == '\u2028' || c == '\u2029')
                            text.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            text.Append(c);
                        break;
                }
            }
            return text.Append('"').ToString();
        }

        /// <summary>Every generator in the project, in title order.</summary>
        public static List<IIdGenerator> Generators() =>
            TypeCache
                .GetTypesDerivedFrom<IIdGenerator>()
                .Where(type => !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) != null)
                .Select(type => (IIdGenerator)Activator.CreateInstance(type))
                .OrderBy(generator => generator.Title, StringComparer.Ordinal)
                .ToList();

        private const string ModeKey = "Threadlink.IdGeneration.Mode";
        private const string DelayKey = "Threadlink.IdGeneration.Delay";
        private const string PendingKey = "Threadlink.IdGeneration.Pending";
        private static double lastChange;
        private static bool scheduled;

        /// <summary>
        /// When IDs regenerate after a source changes. A per-user preference of this project, stored in
        /// <c>UserSettings/EditorUserSettings.asset</c>.
        /// </summary>
        public static IdGenerationMode Mode
        {
            get => EditorUserSettings.GetConfigValue(ModeKey) == nameof(IdGenerationMode.Manual) ? IdGenerationMode.Manual : IdGenerationMode.Automatic;
            set
            {
                EditorUserSettings.SetConfigValue(ModeKey, value.ToString());
                if (value == IdGenerationMode.Automatic && Pending)
                    Schedule();
                Changed?.Invoke();
            }
        }

        /// <summary>Seconds without source changes before automatic generation runs; 2 by default, from 0.5 to 30.</summary>
        public static float Delay
        {
            get => float.TryParse(EditorUserSettings.GetConfigValue(DelayKey), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) ? Mathf.Clamp(seconds, 0.5f, 30) : 2;
            set
            {
                EditorUserSettings.SetConfigValue(DelayKey, Mathf.Clamp(value, 0.5f, 30).ToString(System.Globalization.CultureInfo.InvariantCulture));
                Changed?.Invoke();
            }
        }

        /// <summary>Whether a source changed since IDs were last generated. Kept across script reloads in this Editor session.</summary>
        public static bool Pending
        {
            get => SessionState.GetBool(PendingKey, false);
            private set
            {
                if (Pending == value)
                    return;
                SessionState.SetBool(PendingKey, value);
                Changed?.Invoke();
            }
        }

        /// <summary>Raised when <see cref="Mode"/>, <see cref="Delay"/> or <see cref="Pending"/> changes.</summary>
        public static event Action Changed;

        /// <summary>Runs every generator now, importing the results together so scripts compile once.</summary>
        [MenuItem("Threadlink/Generate IDs", priority = 20)]
        public static void GenerateAll()
        {
            Unschedule();
            Pending = false;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var generator in Generators())
                    Run(generator);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        /// <summary>Runs one generator, logging instead of throwing when its source is invalid.</summary>
        public static bool Run(IIdGenerator generator)
        {
            try
            {
                return generator.Generate();
            }
            catch (Exception error)
            {
                Debug.LogError("Threadlink: " + generator.Title + " could not generate IDs. " + error.Message);
                return false;
            }
        }

        /// <summary>
        /// Notes that a source of generated IDs changed. In <see cref="IdGenerationMode.Automatic"/> mode, generation
        /// runs once edits settle; each further change restarts the wait. In <see cref="IdGenerationMode.Manual"/> mode
        /// the change stays <see cref="Pending"/> until generation is requested.
        /// </summary>
        public static void Request()
        {
            lastChange = EditorApplication.timeSinceStartup;
            Pending = true;
            if (Mode == IdGenerationMode.Automatic)
                Schedule();
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            // A change noted before a script reload still regenerates afterwards.
            if (Pending && Mode == IdGenerationMode.Automatic)
                EditorApplication.delayCall += () =>
                {
                    lastChange = EditorApplication.timeSinceStartup;
                    Schedule();
                };
        }

        /// <summary>Drops a pending change without generating. For tests.</summary>
        internal static void ForgetPending()
        {
            Unschedule();
            Pending = false;
        }

        private static void Schedule()
        {
            if (scheduled)
                return;
            scheduled = true;
            EditorApplication.update += Tick;
        }

        private static void Unschedule()
        {
            if (!scheduled)
                return;
            scheduled = false;
            EditorApplication.update -= Tick;
        }

        private static void Tick()
        {
            if (Mode == IdGenerationMode.Manual || !Pending)
            {
                Unschedule();
                return;
            }
            if (!IsQuiet(EditorApplication.timeSinceStartup))
                return;
            GenerateAll();
        }

        /// <summary>Whether automatic generation may run at <paramref name="now"/>: the delay has passed and nothing is being edited, compiled, imported or played.</summary>
        internal static bool IsQuiet(double now) =>
            now - lastChange >= Delay
            && !EditorApplication.isPlayingOrWillChangePlaymode
            && !EditorApplication.isCompiling
            && !EditorApplication.isUpdating
            && !EditingText();

        // A text field keeps focus while someone types an entry name; generating then would recompile mid-word.
        private static bool EditingText()
        {
            if (EditorGUIUtility.editingTextField)
                return true;
            var focused = EditorWindow.focusedWindow?.rootVisualElement?.panel?.focusController?.focusedElement as UnityEngine.UIElements.VisualElement;
            for (var element = focused; element != null; element = element.parent)
                if (element is UnityEngine.UIElements.TextField)
                    return true;
            return false;
        }

        private static Member Clean(Member member)
        {
            member.Group = member.Group ?? string.Empty;
            member.Name = Identifier(member.Name);
            return member;
        }

        private static string Escape(string text) =>
            (text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Replace('\u0085', ' ').Replace('\u2028', ' ').Replace('\u2029', ' ')
                .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    /// <summary>Regenerates IDs when their sources change: scenes, input actions, Animator Controllers, ID domains, engineering settings and the build scene list.</summary>
    internal sealed class GeneratedIdSources : AssetPostprocessor
    {
        [InitializeOnLoadMethod]
        private static void Watch()
        {
            EditorBuildSettings.sceneListChanged -= GeneratedIds.Request;
            EditorBuildSettings.sceneListChanged += GeneratedIds.Request;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported.Concat(deleted).Concat(moved).Concat(movedFrom))
                if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".inputactions", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)
                    || ThreadlinkSettingsAssets.IsSettingsPath(path)
                    || IdDomain.IsDomainPath(path) && path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                {
                    GeneratedIds.Request();
                    return;
                }
        }
    }
}
