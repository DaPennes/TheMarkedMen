using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// WorkGiver for wardens to take prisoners to restraint platforms (like TakeToBed for beds).
    /// </summary>
    public class WorkGiver_Warden_TakeToPlatform : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return null;

            Building_RestraintPlatform platform = t as Building_RestraintPlatform;
            if (platform == null || platform.HeldPawn != null)
                return null;

            // Find a prisoner that needs to be taken to this platform
            Pawn prisoner = FindPrisonerForPlatform(pawn, platform);
            if (prisoner == null)
                return null;

            if (!pawn.CanReserve(prisoner) || !pawn.CanReserve(platform))
                return null;

            Job job = JobMaker.MakeJob(CADefOf.RestrainToPlatformJob, platform, prisoner);
            job.count = 1;
            return job;
        }

        private Pawn FindPrisonerForPlatform(Pawn warden, Building_RestraintPlatform platform)
        {
            if (warden.Map == null) return null;

            // Find prisoners that need to be restrained and aren't already on a platform
            foreach (Pawn prisoner in warden.Map.mapPawns.PrisonersOfColonySpawned)
            {
                if (prisoner.Dead || prisoner.Downed || prisoner.IsQuestLodger())
                    continue;

                // Skip if already restrained
                if (IsPrisonerRestrained(prisoner))
                    continue;

                // Check if prisoner can be taken to platform
                if (!warden.CanReach(prisoner, PathEndMode.OnCell, Danger.Deadly) ||
                    !warden.CanReach(platform, PathEndMode.Touch, Danger.Deadly))
                    continue;

                // Prefer Marked/infected prisoners
                if (CrossedUtility.IsCrossedPawn(prisoner))
                    return prisoner;
            }

            return null;
        }

        private bool IsPrisonerRestrained(Pawn pawn)
        {
            return MarkedPrisonerManager.IsRestrained(pawn);
        }
    }
}