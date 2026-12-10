using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Warden work: escort a marked prisoner to a free restraint post and bind them.
    /// </summary>
    public class WorkGiver_Warden_RestrainToPost : WorkGiver_Warden
    {
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return false;

            Comp_RestraintPost comp = RestraintComp(t);
            if (comp == null || !comp.IsFree)
                return false;

            return FindPrisonerForPost(pawn, comp) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced)
        {
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                return null;

            Comp_RestraintPost comp = RestraintComp(t);
            if (comp == null || !comp.IsFree)
                return null;

            Pawn prisoner = FindPrisonerForPost(pawn, comp);
            if (prisoner == null)
                return null;

            if (!pawn.CanReserve(prisoner) || !pawn.CanReserve(t))
                return null;

            JobDef jobDef = CADefOf.RestrainToPostJob;
            if (jobDef == null)
                return null;

            Job job = JobMaker.MakeJob(jobDef, t, prisoner);
            job.count = 1;
            return job;
        }

        private static Comp_RestraintPost RestraintComp(Thing t)
        {
            Building post = t as Building;
            return post?.GetComp<Comp_RestraintPost>();
        }

        private static Pawn FindPrisonerForPost(Pawn warden, Comp_RestraintPost comp)
        {
            if (warden.Map == null || warden.Map.mapPawns == null)
                return null;

            for (int i = 0; i < warden.Map.mapPawns.PrisonersOfColonySpawned.Count; i++)
            {
                Pawn prisoner = warden.Map.mapPawns.PrisonersOfColonySpawned[i];
                if (prisoner.Dead || prisoner.Downed || prisoner.IsQuestLodger())
                    continue;

                if (MarkedPrisonerManager.IsRestrained(prisoner))
                    continue;

                // Only marked/infected prisoners are restrained here.
                if (!CrossedUtility.IsCrossedPawn(prisoner))
                    continue;

                if (!warden.CanReach(prisoner, PathEndMode.OnCell, Danger.Deadly)
                    || !warden.CanReach(comp.parent, PathEndMode.Touch, Danger.Deadly))
                    continue;

                return prisoner;
            }

            return null;
        }
    }
}
