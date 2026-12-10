using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Harmony patches for Capture Expansion integration.
    // When Capture Expansion is enabled and detected:
    // 1. Prisoner escape behavior is handled by CE (not Marked Men)
    // 2. Recruitment/suppression/conversion of infected prisoners is handled by CE
    // 3. Marked Men prisoner features are disabled via the IsCaptureExpansionEnabled() checks
    public static class TheMarkedMenCaptureExpansionIntegration
    {
        private static bool? _captureExpansionLoaded;

        // Single public source of truth: is Capture Expansion's assembly loaded?
        // "Present/loaded" semantics — a toggled-off CE still counts as present.
        public static bool CaptureExpansionPresent()
        {
            return CaptureExpansionLoaded;
        }

        /// <summary>
        /// Checks if Capture Expansion mod is loaded via Harmony type detection.
        /// Uses cached result for performance.
        /// </summary>
        public static bool CaptureExpansionLoaded
        {
            get
            {
                if (_captureExpansionLoaded.HasValue)
                {
                    return _captureExpansionLoaded.Value;
                }

                try
                {
                    // Check for Capture Expansion's main type
                    var type = AccessTools.TypeByName("CaptureExpansion.PrisonerGrid");
                    _captureExpansionLoaded = type != null;
                    return _captureExpansionLoaded.Value;
                }
                catch
                {
                    _captureExpansionLoaded = false;
                    return false;
                }
            }
        }

        /// <summary>
        /// Applies Harmony patches for Capture Expansion integration.
        /// Called during mod initialization if both mod and setting are enabled.
        /// </summary>
        public static void ApplyPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            // Only apply patches if CE is detected and integration is enabled
            if (!CaptureExpansionLoaded || !CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                return;
            }

            try
            {
                // Block recruitment of Marked Men prisoners when CE is active
                // This allows CE's prisoner system to handle them properly
                PatchRecruitmentInteractions(harmony);
            }
            catch (Exception ex)
            {
                Log.Warning("[The Marked Men] Failed to apply Capture Expansion integration patches: " + ex.Message);
            }
        }

        private static void PatchRecruitmentInteractions(Harmony harmony)
        {
            // Patch RecruitAttempt to block recruiting Marked prisoners if they're not CE prisoners
            var recruitMethod = AccessTools.Method(typeof(InteractionWorker_RecruitAttempt), "Interacted");
            if (recruitMethod != null)
            {
                var prefix = new HarmonyMethod(typeof(TheMarkedMenCaptureExpansionIntegration).GetMethod(nameof(BlockPrisonerRecruitmentPrefix), BindingFlags.Static | BindingFlags.Public));
                harmony.Patch(recruitMethod, prefix: prefix);
            }

            // Patch Suppress to block suppressing Marked prisoners if they're not CE prisoners
            var suppressMethod = AccessTools.Method(typeof(InteractionWorker_Suppress), "Interacted");
            if (suppressMethod != null)
            {
                var prefix = new HarmonyMethod(typeof(TheMarkedMenCaptureExpansionIntegration).GetMethod(nameof(BlockPrisonerSuppressPrefix), BindingFlags.Static | BindingFlags.Public));
                harmony.Patch(suppressMethod, prefix: prefix);
            }

            // Patch Convert to block converting Marked prisoners if they're not CE prisoners
            var convertMethod = AccessTools.Method(typeof(InteractionWorker_ConvertIdeoAttempt), "Interacted");
            if (convertMethod != null)
            {
                var prefix = new HarmonyMethod(typeof(TheMarkedMenCaptureExpansionIntegration).GetMethod(nameof(BlockPrisonerConvertPrefix), BindingFlags.Static | BindingFlags.Public));
                harmony.Patch(convertMethod, prefix: prefix);
            }
        }

        /// <summary>
        /// Prefix patch for RecruitAttempt. Blocked if prisoner is Marked but not a CE prisoner.
        /// </summary>
        public static bool BlockPrisonerRecruitmentPrefix(Pawn initiator, Pawn recipient)
        {
            if (!CaptureExpansionLoaded || !CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                return true; // Allow normal behavior
            }

            // Block recruitment of Marked Men prisoners (they're handled by CE)
            if (MarkedMenPrisonerUtility.IsMarkedPrisoner(recipient))
            {
                return false; // Block the interaction
            }

            return true; // Allow normal behavior
        }

        /// <summary>
        /// Prefix patch for Suppress. Blocked if prisoner is Marked but not a CE prisoner.
        /// </summary>
        public static bool BlockPrisonerSuppressPrefix(Pawn initiator, Pawn recipient)
        {
            if (!CaptureExpansionLoaded || !CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                return true; // Allow normal behavior
            }

            if (MarkedMenPrisonerUtility.IsMarkedPrisoner(recipient))
            {
                return false; // Block the interaction
            }

            return true; // Allow normal behavior
        }

        /// <summary>
        /// Prefix patch for Convert. Blocked if prisoner is Marked but not a CE prisoner.
        /// </summary>
        public static bool BlockPrisonerConvertPrefix(Pawn initiator, Pawn recipient)
        {
            if (!CaptureExpansionLoaded || !CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                return true; // Allow normal behavior
            }

            if (MarkedMenPrisonerUtility.IsMarkedPrisoner(recipient))
            {
                return false; // Block the interaction
            }

            return true; // Allow normal behavior
        }
    }
}