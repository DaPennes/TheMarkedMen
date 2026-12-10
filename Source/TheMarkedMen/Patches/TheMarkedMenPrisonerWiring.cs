using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Wires MarkedPrisonerManager into the map lifecycle so its tick-gated
    // contagion/self-harm/escape/cosmetic loops actually run. Mirrors the Ancient
    // Urban Ruins integration pattern: Harmony postfixes on Map.FinalizeInit and
    // Map.FinalizeLoading lazily add the MapComponent (idempotent via GetForMap).
    // Without this, the manager was dead code — nothing ever instantiated it.
    public static class TheMarkedMenPrisonerWiring
    {
        public static void Apply(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                MethodInfo initTarget = AccessTools.Method(typeof(Map), "FinalizeInit");
                if (initTarget != null)
                {
                    harmony.Patch(initTarget, postfix: new HarmonyMethod(AccessTools.Method(typeof(TheMarkedMenPrisonerWiring), nameof(Postfix_MapFinalizeInit))));
                }

                MethodInfo loadTarget = AccessTools.Method(typeof(Map), "FinalizeLoading");
                if (loadTarget != null)
                {
                    harmony.Patch(loadTarget, postfix: new HarmonyMethod(AccessTools.Method(typeof(TheMarkedMenPrisonerWiring), nameof(Postfix_MapFinalizeLoading))));
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[The Marked Men] Prisoner wiring skipped: " + ex.Message);
            }
        }

        public static void Postfix_MapFinalizeInit(Map map)
        {
            MarkedPrisonerManager.GetForMap(map);
        }

        public static void Postfix_MapFinalizeLoading(Map map)
        {
            MarkedPrisonerManager.GetForMap(map);
        }
    }
}
