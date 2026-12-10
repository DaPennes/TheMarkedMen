using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    public class WorkGiver_Warden_RestrainToPlatform : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return null;

            Building_RestraintPlatform platform = t as Building_RestraintPlatform;
            if (platform == null || platform.HeldPawn != null)
                return null;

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

            foreach (Pawn prisoner in warden.Map.mapPawns.PrisonersOfColonySpawned)
            {
                if (prisoner.Dead || prisoner.Downed || prisoner.IsQuestLodger())
                    continue;

                if (IsPrisonerRestrained(prisoner))
                    continue;

                if (!warden.CanReach(prisoner, PathEndMode.OnCell, Danger.Deadly) ||
                    !warden.CanReach(platform, PathEndMode.Touch, Danger.Deadly))
                    continue;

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