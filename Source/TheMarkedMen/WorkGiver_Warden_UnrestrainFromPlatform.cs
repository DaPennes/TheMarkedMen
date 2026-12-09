using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// WorkGiver for wardens to unrestrain prisoners from restraint platforms.
    /// </summary>
    public class WorkGiver_Warden_UnrestrainFromPlatform : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return null;

            Building_RestraintPlatform platform = t as Building_RestraintPlatform;
            if (platform == null || platform.HeldPawn == null)
                return null;

            if (!pawn.CanReserve(platform))
                return null;

            Job job = JobMaker.MakeJob(CADefOf.UnrestrainFromPlatformJob, platform);
            job.count = 1;
            return job;
        }
    }
}