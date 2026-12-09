using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Job driver for restraining a pawn to a restraint platform.
    /// </summary>
    public class JobDriver_RestrainToPlatform : JobDriver
    {
        private const TargetIndex PlatformIndex = TargetIndex.A;
        private const TargetIndex PawnIndex = TargetIndex.B;

        private Building_RestraintPlatform Platform => job.GetTarget(PlatformIndex).Thing as Building_RestraintPlatform;
        private Pawn TargetPawn => job.GetTarget(PawnIndex).Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetPawn, job, 1, -1, null, errorOnFailed) &&
                   pawn.Reserve(Platform, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PlatformIndex);
            this.FailOnDespawnedOrNull(PawnIndex);
            this.FailOn(() => !Platform.CanAcceptPawn(TargetPawn));

            // Go to the platform
            yield return Toils_Goto.GotoThing(PlatformIndex, PathEndMode.Touch);

            // Restrain the pawn
            Toil restrainToil = ToilMaker.MakeToil("MakeNewToils");
            restrainToil.initAction = delegate
            {
                Platform.TryAcceptPawn(TargetPawn);
            };
            restrainToil.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return restrainToil;
        }
    }
}