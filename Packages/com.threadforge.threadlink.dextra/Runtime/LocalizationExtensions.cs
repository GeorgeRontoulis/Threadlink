namespace Threadforge.Threadlink
{
    using UnityEngine.Localization;

    /// <summary>Helpers for <see cref="LocalizedString"/>.</summary>
    public static class LocalizationExtensions
    {
        /// <summary>
        /// The string in the current locale, or <paramref name="fallback"/> when the reference names no table entry, so an
        /// unassigned field shows something readable instead of throwing.
        /// </summary>
        public static string GetSafeLocalizedString(this LocalizedString reference, string fallback = "")
        {
            if (reference == null || reference.IsEmpty)
                return fallback ?? string.Empty;
            return reference.GetLocalizedString();
        }
    }
}
