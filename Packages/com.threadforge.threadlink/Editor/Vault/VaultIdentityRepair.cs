namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Gives a copied Vault asset its own identity. Duplicating an asset in the Project window (or copying its file)
    /// copies the identity too, and two assets sharing one identity are an error: the copy would be mistaken for the
    /// original. When an imported Vault asset shares its identity with an asset that already existed, the imported one
    /// receives a new identity. Assets imported together that share one are left as they are and reported by the Vault
    /// validator, since there is no way to tell which one is the copy.
    /// </summary>
    internal sealed class VaultIdentityRepair : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            List<string> candidates = null;
            foreach (string path in imported)
                if (
                    path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)
                    && typeof(VaultAuthoring).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(path))
                )
                    (candidates ??= new List<string>()).Add(path);
            if (candidates == null)
                return;
            Repair(candidates);
        }

        /// <summary>Re-identifies each asset at <paramref name="imported"/> whose identity an older asset already has.</summary>
        internal static int Repair(IReadOnlyCollection<string> imported)
        {
            var batch = new HashSet<string>(imported, StringComparer.Ordinal);
            var existing = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(VaultAuthoring)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (batch.Contains(path))
                    continue;
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path).OfType<VaultAuthoring>())
                {
                    string identity = IdentityOf(asset);
                    if (identity != null && !existing.ContainsKey(identity))
                        existing.Add(identity, path);
                }
            }
            int repaired = 0;
            foreach (string path in batch)
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path).OfType<VaultAuthoring>())
                {
                    string identity = IdentityOf(asset);
                    if (identity == null || !existing.TryGetValue(identity, out string original))
                        continue;
                    var data = new SerializedObject(asset);
                    data.FindProperty("identity").stringValue = Guid.NewGuid().ToString("D");
                    data.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssetIfDirty(asset);
                    repaired++;
                    Debug.Log($"[Vault] {path} is a copy of {original}, so it was given its own identity.", asset);
                }
            return repaired;
        }

        private static string IdentityOf(VaultAuthoring asset)
        {
            var identity = new SerializedObject(asset).FindProperty("identity");
            return identity != null && Guid.TryParse(identity.stringValue, out var value) && value != Guid.Empty
                ? value.ToString("D")
                : null;
        }
    }
}
