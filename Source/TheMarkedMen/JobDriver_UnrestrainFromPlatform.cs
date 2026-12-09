using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Job driver for unrestraining a pawn from a restraint platform.
    /// </summary>
    public class JobDriver_UnrestrainFromPlatform : JobDriver
    {
        private const TargetIndex PlatformIndex = TargetIndex.A;

        private Building_RestraintPlatform Platform => job.GetTarget(PlatformIndex).Thing as Building_RestraintPlatform;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Platform, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PlatformIndex);
            this.FailOn(() => Platform.HeldPawn == null);

            yield return Toils_Goto.GotoThing(PlatformIndex, PathEndMode.Touch);

            Toil unrestrainToil = ToilMaker.MakeToil("Unrestrain");
            unrestrainToil.initAction = delegate
            {
                Platform.ReleasePawn();
            };
            unrestrainToil.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return unrestrainToil;
        }
    }
}