using System;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Detects if Capture Expansion is loaded and manages integration.
    // When enabled, Marked Men prisoner features are disabled to allow Capture Expansion to handle prisoners.
    public static class CaptureExpansionIntegration
    {
        private const string CaptureExpansionPackageId = "dapennes.captureexpansion";
        private static bool? _captureExpansionEnabledCache;
        private static bool? _settingOverrideCache;

        /// <summary>
        /// Checks if Capture Expansion is loaded and both:
        /// 1. The mod is installed and enabled
        /// 2. The enableCaptureExpansionIntegration setting is enabled (default: true)
        /// </summary>
        public static bool IsCaptureExpansionEnabled()
        {
            // First check user setting - if explicitly disabled, never use CE integration
            bool? settingOverride = GetSettingOverride();
            if (settingOverride.HasValue && !settingOverride.Value)
            {
                return false;
            }

            // Check if mod is loaded
            if (IsCaptureExpansionDetected())
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the setting value from TheMarkedMenSettings.
        /// Returns true if setting is enabled (default), false if disabled.
        /// Returns null if settings are not available (early load).
        /// </summary>
        private static bool? GetSettingOverride()
        {
            if (_settingOverrideCache.HasValue)
            {
                return _settingOverrideCache;
            }

            try
            {
                var settings = TheMarkedMenMod.Settings;
                if (settings != null)
                {
                    _settingOverrideCache = settings.enableCaptureExpansionIntegration;
                    return _settingOverrideCache;
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[The Marked Men] Error reading Capture Expansion integration setting: " + ex.Message);
            }

            // Default to enabled (true) when settings unavailable
            _settingOverrideCache = true;
            return _settingOverrideCache;
        }

        /// <summary>
        /// Detects if Capture Expansion mod is loaded and enabled in the game.
        /// Uses proper RimWorld mod detection via ModsConfig.
        /// </summary>
        public static bool IsCaptureExpansionDetected()
        {
            if (_captureExpansionEnabledCache.HasValue)
            {
                return _captureExpansionEnabledCache.Value;
            }

            try
            {
                // Check if the mod is in the active mods list
                if (ModsConfig.ActiveModsInLoadOrder != null)
                {
                    foreach (ModMetaData mod in ModsConfig.ActiveModsInLoadOrder)
                    {
                        if (mod != null &&
                            string.Equals(mod.PackageIdPlayerFacing, CaptureExpansionPackageId, StringComparison.OrdinalIgnoreCase))
                        {
                            _captureExpansionEnabledCache = true;
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[The Marked Men] Error detecting Capture Expansion: " + ex.Message);
            }

            _captureExpansionEnabledCache = false;
            return false;
        }

        /// <summary>
        /// Called when the game starts a new game or loads a save.
        /// Clears caches to force re-detection.
        /// </summary>
        public static void OnGameLoad()
        {
            _captureExpansionEnabledCache = null;
            _settingOverrideCache = null;
        }

        /// <summary>
        /// Called when the user changes the integration setting in the mod options.
        /// Clears the setting cache to pick up the new value.
        /// </summary>
        public static void OnSettingChanged()
        {
            _settingOverrideCache = null;
        }
    }
}