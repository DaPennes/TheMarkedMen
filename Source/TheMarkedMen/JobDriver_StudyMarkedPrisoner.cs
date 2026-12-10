using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    public class JobDriver_StudyMarkedPrisoner : JobDriver
    {
        private const TargetIndex PrisonerIndex = TargetIndex.A;

        private Pawn Prisoner => job.GetTarget(PrisonerIndex).Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Prisoner, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PrisonerIndex);
            this.FailOn(() => !MarkedMenPrisonerUtility.IsMarkedPrisoner(Prisoner));
            this.FailOn(() => !ContainmentUtility.IsContained(Prisoner));

            // Go to the prisoner
            yield return Toils_Goto.GotoThing(PrisonerIndex, PathEndMode.InteractionCell);

            // Perform study interaction
            Toil studyToil = ToilMaker.MakeToil("StudyMarkedPrisoner");
            studyToil.initAction = delegate
            {
                InteractionWorker worker = CADefOf.StudyMarkedPrisoner?.Worker;
                if (worker != null)
                {
                    worker.Interacted(pawn, Prisoner, new List<RulePackDef>(), out _, out _, out _, out _);
                }
            };
            studyToil.defaultCompleteMode = ToilCompleteMode.Instant;
            studyToil.socialMode = RandomSocialMode.Off;
            yield return studyToil;
        }
    }
}