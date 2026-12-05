namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using UnityEngine.UIElements;

    /// <summary>The project's audio cues, grouped by category and edited beside the list, with Aura's settings one click away.</summary>
    public sealed class AudioPage : AssetBrowserPage<AudioCue>
    {
        /// <inheritdoc />
        public override string Title => "Audio";

        /// <inheritdoc />
        public override int Order => 35;

        /// <inheritdoc />
        protected override string Description =>
            "Every audio cue in the project, by category. A cue sets the clips, volume and pitch ranges, space, priority and voice limits of one sound. Categories, their voice limits and mixer groups are Aura's settings.";

        /// <inheritdoc />
        protected override string NewAssetFolder => AssetLocations.DesignFolder + "/Audio";

        /// <inheritdoc />
        protected override string GroupOf(AudioCue cue) => string.IsNullOrWhiteSpace(cue.CategoryName) ? "No category" : cue.CategoryName;

        /// <inheritdoc />
        protected override void AddHeader(VisualElement header, WorkspaceContext context) =>
            header.Add(WorkspaceUI.Buttons(("Aura Settings", () => context.OpenProjectSettings("Project/Threadlink/Aura"))));

        /// <inheritdoc />
        protected override void AddDetails(VisualElement details, AudioCue cue, WorkspaceContext context)
        {
            string problem = AudioValidator.Check(cue);
            details.Add(
                problem == null
                    ? WorkspaceUI.Row("Validation", "Plays as authored.")
                    : WorkspaceUI.Row("Validation", problem, severity: IssueSeverity.Error)
            );
        }
    }

    /// <summary>Reports audio cues that Aura would refuse to play.</summary>
    public sealed class AudioValidator : IWorkspaceValidator
    {
        /// <inheritdoc />
        public string Name => "Audio";

        internal static string Check(AudioCue cue)
        {
            try
            {
                cue.Validate();
                return null;
            }
            catch (Exception error)
            {
                return error.Message + " Check its variations (each needs a clip and a finite, non-negative weight), its volume and pitch ranges (pitch above 0, at most 3), its distances and its voice limit.";
            }
        }

        /// <inheritdoc />
        public void Validate(List<ValidationIssue> issues)
        {
            foreach (var cue in AudioPage.FindAssets())
            {
                string problem = Check(cue);
                if (problem != null)
                    issues.Add(new ValidationIssue(Name, IssueSeverity.Error, cue.name + ": " + problem, cue));
            }
        }
    }
}
