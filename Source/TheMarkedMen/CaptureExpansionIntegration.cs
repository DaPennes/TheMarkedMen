using Verse;

namespace TheMarkedMen
{
    // Detects if Capture Expansion is loaded. Delegates to the single source of truth
    // (type-check on CaptureExpansion.PrisonerGrid in TheMarkedMenCaptureExpansionIntegration).
    // Replaces the old hardcoded workshop-path check, which was machine-specific and broken.
    public static class CaptureExpansionIntegration
    {
        // Returns true if Capture Expansion is present (loaded) and should be used instead of
        // the Marked Men restraint system. "Present/loaded" semantics: a CE that is installed
        // but toggled off still counts as present.
        public static bool IsCaptureExpansionEnabled()
        {
            return TheMarkedMenCaptureExpansionIntegration.CaptureExpansionPresent();
        }
    }
}
