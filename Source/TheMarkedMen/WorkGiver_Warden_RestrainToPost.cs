using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Warden work: escort a marked prisoner to a free restraint post and bind them.
    /// Follows the Capture Expansion pattern: warden work targets the PRISONER,
    /// the post building is derived from it (the warden base scanner only
    /// hands prisoner/slave pawns to JobOnThing).
    /// </summary>
    public class WorkGiver_Warden_RestrainToPost : WorkGiver_Warden
    {
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return false;

            Pawn prisoner = t as Pawn;
            if (!IsEligiblePrisoner(prisoner))
                return false;

            if (!base.ShouldTakeCareOfPrisoner(pawn, t, forced))
                return false;

            return FindNearestFreePost(pawn, prisoner) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return null;

            Pawn prisoner = t as Pawn;
            if (!IsEligiblePrisoner(prisoner))
                return null;

            if (!base.ShouldTakeCareOfPrisoner(pawn, t, forced))
                return null;

            Comp_RestraintPost post = FindNearestFreePost(pawn, prisoner);
            if (post == null)
                return null;

            if (!pawn.CanReserve(prisoner) || !pawn.CanReserve(post.parent))
                return null;

            JobDef jobDef = CADefOf.RestrainToPostJob;
            if (jobDef == null)
                return null;

            Job job = JobMaker.MakeJob(jobDef, post.parent, prisoner);
            job.count = 1;
            return job;
        }

        private static bool IsEligiblePrisoner(Pawn prisoner)
        {
            return prisoner != null
                && prisoner.Spawned
                && !prisoner.Dead
                && !prisoner.IsQuestLodger()
                && !prisoner.Downed
                && prisoner.IsPrisonerOfColony
                && CrossedUtility.IsCrossedPawn(prisoner)
                && !MarkedPrisonerManager.IsRestrained(prisoner);
        }

        // Nearest free post to the prisoner that the warden can reach; the prisoner
        // walks itself there. Reachability is checked only on the winner (1 CanReach,
        // not one per building).
        private static Comp_RestraintPost FindNearestFreePost(Pawn warden, Pawn prisoner)
        {
            if (warden.Map == null || warden.Map.listerBuildings == null)
                return null;

            Comp_RestraintPost best = null;
            float bestDist = float.MaxValue;
            foreach (Building b in warden.Map.listerBuildings.allBuildingsColonist)
            {
                Comp_RestraintPost comp = b.GetComp<Comp_RestraintPost>();
                if (comp == null || !comp.IsFree)
                    continue;

                float dist = prisoner.Position.DistanceToSquared(b.Position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = comp;
                }
            }

            if (best == null || !warden.CanReach(best.parent, PathEndMode.Touch, Danger.Deadly))
                return null;

            return best;
        }
    }
}
