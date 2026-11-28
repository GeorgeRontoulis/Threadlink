namespace Threadforge.Threadlink.Editor
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.UIElements;

    /// <summary>
    /// The Vault Inspector's Play mode panel: each Runtime field's current value in the session beside its authored
    /// value, with changed fields highlighted, and the number of live instances. Read-only; it refreshes while the game
    /// runs and hides in Edit mode.
    /// </summary>
    internal sealed class VaultLiveValues : VisualElement
    {
        private const long RefreshMilliseconds = 250;
        private static readonly Color Changed = new Color(1f, 0.78f, 0.3f);

        private readonly Vault vault;
        private readonly Foldout foldout = new Foldout { text = "Runtime values (this session)", value = true };
        private readonly Label summary = new Label();
        private readonly VisualElement rows = new VisualElement();
        private IVisualElementScheduledItem refresh;

        internal VaultLiveValues(Vault vault)
        {
            this.vault = vault;
            style.marginTop = 6;
            summary.style.unityFontStyleAndWeight = FontStyle.Italic;
            foldout.Add(summary);
            foldout.Add(rows);
            Add(foldout);
            RegisterCallback<AttachToPanelEvent>(_ => refresh = schedule.Execute(Refresh).Every(RefreshMilliseconds));
            RegisterCallback<DetachFromPanelEvent>(_ => refresh?.Pause());
            Refresh();
        }

        /// <summary>One row per Runtime field: its name, current value, authored value and whether it changed. For tests.</summary>
        internal static List<(string field, string current, string authored, bool changed)> Rows(Vault vault)
        {
            var result = new List<(string, string, string, bool)>();
            foreach (var (field, authored, runtime) in vault.AllFields())
            {
                if (!runtime)
                    continue;
                var cell = vault.LiveCell(field);
                string authoredText = VaultValue.Format(authored.BoxedValue);
                result.Add((field.ToString(), cell != null ? VaultValue.Format(cell.BoxedValue) : authoredText, authoredText, cell != null && cell.Modified));
            }
            return result;
        }

        private void Refresh()
        {
            bool live = EditorApplication.isPlaying && vault != null && VaultAPI.TryGetSingleton(out _);
            style.display = live ? DisplayStyle.Flex : DisplayStyle.None;
            if (!live)
                return;
            VaultAPI.TryGetSingleton(out var api);
            var values = Rows(vault);
            int changed = 0;
            foreach (var row in values)
                if (row.changed)
                    changed++;
            int instances = api.InstanceCount(vault);
            summary.text = values.Count == 0
                ? "This Vault has no Runtime fields."
                : changed + " of " + values.Count + " Runtime fields changed" + (instances > 0 ? ", " + instances + (instances == 1 ? " instance" : " instances") + " with their own values." : ".");
            while (rows.childCount > values.Count)
                rows.RemoveAt(rows.childCount - 1);
            for (int i = 0; i < values.Count; i++)
            {
                if (i == rows.childCount)
                    rows.Add(new Label());
                var label = (Label)rows[i];
                var (field, current, authored, isChanged) = values[i];
                label.text = isChanged ? field + ": " + current + "   (authored " + authored + ")" : field + ": " + current;
                label.style.color = isChanged ? new StyleColor(Changed) : new StyleColor(StyleKeyword.Null);
                label.style.unityFontStyleAndWeight = isChanged ? FontStyle.Bold : FontStyle.Normal;
            }
        }
    }
}
