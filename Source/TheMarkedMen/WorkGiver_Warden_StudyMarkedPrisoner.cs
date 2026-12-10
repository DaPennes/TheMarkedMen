using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    // Warden workgiver: offer the "study contained marked prisoner" job only when:
    // - studyLoopEnabled
    // - CE not present
    // - research not yet complete
    // - target is a marked prisoner
    // - target is properly contained (IsContained)
    public class WorkGiver_Warden_StudyMarkedPrisoner : WorkGiver_Warden
    {
        public override Job JobOnThing(Pawn warden, Thing thing, bool forced = false)
        {
            if (!CanStudy(warden, thing))
            {
                return null;
            }

            Pawn prisoner = (Pawn)thing;
            return JobMaker.MakeJob(CADefOf.StudyMarkedPrisonerJob, prisoner);
        }

        private bool CanStudy(Pawn warden, Thing thing)
        {
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            if (settings == null || !settings.studyLoopEnabled)
            {
                return false;
            }

            // CE present: CE owns containment interactions
            if (TheMarkedMenCaptureExpansionIntegration.CaptureExpansionPresent())
            {
                return false;
            }

            // Research not yet complete
            ResearchProjectDef project = CADefOf.CrossContainmentStudies;
            if (project != null && project.IsFinished)
            {
                return false;
            }

            // Must be a marked prisoner
            Pawn prisoner = thing as Pawn;
            if (prisoner == null || !MarkedMenPrisonerUtility.IsMarkedPrisoner(prisoner))
            {
                return false;
            }

            // Must be properly contained
            if (!ContainmentUtility.IsContained(prisoner))
            {
                return false;
            }

            // Warden must be able to reach prisoner
            if (!warden.CanReach(prisoner, PathEndMode.InteractionCell, Danger.Some))
            {
                return false;
            }

            return true;
        }
    }
}
