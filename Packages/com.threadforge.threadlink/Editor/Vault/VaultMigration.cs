namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using UnityEditor;
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Upgrades Threadlink 4.1 field sets to Vaults. A field set's asset keeps its data on disk until it is saved again,
    /// so the migration reads the old fields from the file, keys them by their stable values through the project's
    /// Vault field ID domains and ledger, and writes them as Authored fields. Run it with <b>Apply Explicit Authoring
    /// Migration</b> in a Vault's Inspector or <b>Migrate All</b> on the Vault page.
    /// </summary>
    [InitializeOnLoad]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class VaultMigration
    {
        // A 4.1 entry: an item of the fields list that starts with the field's name. Version 2 items start with "key".
        private static readonly Regex LegacyEntry = new Regex(@"^  fields:[ \t]*\r?\n  - field:", RegexOptions.Multiline);
        private static readonly Regex Script = new Regex(@"(m_Script: \{fileID: 11500000, guid: )[0-9a-f]{32}");
        private const string Scratch = "Temp/ThreadlinkVaultMigration.asset";

        /// <summary>Field values by generated name: live ID domain entries and the ledger, removed fields included. Replaceable for tests.</summary>
        internal static Func<Dictionary<string, int>> FieldValues = ProjectFieldValues;

        static VaultMigration() => Vault.ReadVersion1 = ReadVersion1;

        /// <summary>
        /// Migrates every Vault asset and typed definition that needs it, each with Undo, and saves them. Returns how
        /// many migrated and why the others could not.
        /// </summary>
        internal static (int migrated, List<string> problems) MigrateAll()
        {
            int migrated = 0;
            var problems = new List<string>();
            foreach (var definition in VaultValidator.FindDefinitions())
            {
                if (definition.AuthoredVersion == definition.SchemaVersion)
                    continue;
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                Undo.RegisterCompleteObjectUndo(definition, "Migrate " + definition.name);
                try
                {
                    definition.ApplyAuthoringMigration();
                    EditorUtility.SetDirty(definition);
                    AssetDatabase.SaveAssetIfDirty(definition);
                    migrated++;
                }
                catch (Exception error)
                {
                    Undo.RevertAllDownToGroup(group);
                    problems.Add(definition.name + ": " + error.Message);
                }
            }
            return (migrated, problems);
        }

        /// <summary>The 4.1 fields of a Vault's asset file, or null when the file already holds the current layout.</summary>
        internal static List<(VaultField field, object value)> ReadVersion1(Vault vault)
        {
            string path = AssetDatabase.GetAssetPath(vault);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;
            string text = File.ReadAllText(path);
            if (!text.StartsWith("%YAML", StringComparison.Ordinal))
                throw new InvalidOperationException(path + " is stored as binary. Set Project Settings ▸ Editor ▸ Asset Serialization Mode to Force Text, then migrate it.");
            if (!LegacyEntry.IsMatch(text))
                return null;
            var entries = Load(text);
            var values = FieldValues();
            var result = new List<(VaultField, object)>();
            var unknown = new List<string>();
            foreach (var entry in entries)
            {
                if (values.TryGetValue(entry.field ?? string.Empty, out int value) && value != 0)
                    result.Add((new VaultField(value), entry.Value));
                else
                    unknown.Add(string.IsNullOrEmpty(entry.field) ? "(a field without a name)" : entry.field);
            }
            if (unknown.Count > 0)
                throw new InvalidOperationException(
                    $"{vault.name} uses fields that no Vault field ID domain defines: {string.Join(", ", unknown.Distinct())}. Add them to an ID domain that extends Vault fields, then migrate again. The asset is unchanged."
                );
            return result;
        }

        // Unity reads the old layout itself: the file's script points at the 4.1 mirror, so references and text load as
        // they would have in 4.1.
        private static List<VaultFieldSetV1.Entry> Load(string text)
        {
            var probe = ScriptableObject.CreateInstance<VaultFieldSetV1>();
            string guid;
            try
            {
                guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(probe)));
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("The 4.1 field set reader is missing. Reimport the Threadlink package.");
            string mirrored = Script.Replace(text, "${1}" + guid, 1);
            mirrored = Regex.Replace(mirrored, @"^  m_EditorClassIdentifier:.*$", "  m_EditorClassIdentifier: ", RegexOptions.Multiline);
            File.WriteAllText(Scratch, mirrored);
            Object[] loaded = null;
            try
            {
                loaded = UnityEditorInternal.InternalEditorUtility.LoadSerializedFileAndForget(Scratch);
                var mirror = loaded?.OfType<VaultFieldSetV1>().FirstOrDefault() ?? throw new InvalidOperationException("The 4.1 field set could not be read.");
                return mirror.fields ?? new List<VaultFieldSetV1.Entry>();
            }
            finally
            {
                if (loaded != null)
                    foreach (var item in loaded)
                        if (item != null)
                            Object.DestroyImmediate(item);
                File.Delete(Scratch);
            }
        }

        private static Dictionary<string, int> ProjectFieldValues()
        {
            var values = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var member in GeneratedIds.RecordedMembers("VaultFields"))
                if (!string.IsNullOrEmpty(member.Name) && int.TryParse(member.Key, out int key))
                    values[member.Name] = key;
            foreach (var (value, name) in VaultFieldNames.Known())
                values[name] = value;
            return values;
        }
    }
}
