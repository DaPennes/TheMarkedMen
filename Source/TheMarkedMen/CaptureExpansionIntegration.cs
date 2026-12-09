using System;
using System.IO;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Detects if Capture Expansion is loaded and manages integration.
    // This class runs on mod load and checks mod state using safe methods
    // that don't rely on ModsConfig being fully initialized.
    public static class CaptureExpansionIntegration
    {
        // Cached check: is Capture Expansion loaded and enabled?
        private static bool _captureExpansionEnabled;

        // Called once at mod initialization.
        public static void Init()
        {
            // Check if Capture Expansion is loaded using a conservative,
            // initialization-safe method that doesn't rely on ModsConfig.
            try
            {
                // Check the workshop folder existence as a proxy for mod presence.
                // This avoids accessing ModsConfig which may not be fully initialized.
                string workshopPath = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\3787736781";
                bool directoryExists = System.IO.Directory.Exists(workshopPath);

                // Also check for the main DLL file
                string dllPath = System.IO.Path.Combine(workshopPath, "CaptureExpansion.dll");
                bool dllExists = System.IO.File.Exists(dllPath);

                _captureExpansionEnabled = directoryExists && dllExists;
                Log.Message("[The Marked Men] Capture Expansion check: directory=" + directoryExists + ", dll=" + dllExists + ", enabled=" + _captureExpansionEnabled);
            }
            catch (Exception ex)
            {
                Log.Error("[The Marked Men] Error checking Capture Expansion: " + ex.Message);
                _captureExpansionEnabled = false;
            }
        }

        // Returns true if Capture Expansion is enabled and should be used instead of
        // the Marked Men restraint system.
        public static bool IsCaptureExpansionEnabled()
        {
            return _captureExpansionEnabled;
        }

        // Called when the game starts a new game or loads a save.
        public static void OnGameLoad()
        {
            // Reset the flag so it can be re-checked if needed
            _captureExpansionEnabled = false;
            Init();
        }
    }
}