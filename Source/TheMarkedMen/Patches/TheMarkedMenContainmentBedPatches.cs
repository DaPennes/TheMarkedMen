using HarmonyLib;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Containment bed (TheMarkedMen_ContainmentBed) accepts only Marked prisoners.
    // The marker comp Comp_ContainmentBed identifies it; the assignment patch below
    // refuses any non-marked pawn. Ordinary beds are untouched (they lack the marker).
    public static class TheMarkedMenContainmentBedPatches
    {
        // 1.6 CompAssignableToPawn has CanAssignTo(Pawn) returning AcceptanceReport.
        [HarmonyPatch(typeof(CompAssignableToPawn), nameof(CompAssignableToPawn.CanAssignTo))]
        public static class Patch_ContainmentBedCanAssignTo
        {
            public static void Postfix(CompAssignableToPawn __instance, Pawn pawn, ref AcceptanceReport __result)
            {
                if (!__result.Accepted)
                {
                    return;
                }

                TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
                if (settings == null || !settings.containmentBedEnabled)
                {
                    return;
                }

                ThingWithComps bed = __instance.parent as ThingWithComps;
                if (bed == null || !bed.Spawned || bed.GetComp<Comp_ContainmentBed>() == null)
                {
                    return;
                }

                if (pawn == null || !MarkedMenPrisonerUtility.IsMarkedPrisoner(pawn))
                {
                    __result = AcceptanceReport.WasRejected;
                }
            }
        }
    }
}
