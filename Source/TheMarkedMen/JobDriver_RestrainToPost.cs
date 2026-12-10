using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Warden escorts a prisoner to an empty restraint post and binds them to it.
    /// Target A = post (Building with Comp_RestraintPost), Target B = prisoner.
    /// </summary>
    public class JobDriver_RestrainToPost : JobDriver
    {
        private const TargetIndex PostIndex = TargetIndex.A;
        private const TargetIndex PrisonerIndex = TargetIndex.B;

        private const int WaitTimeoutTicks = 9000;

        private Building Post => job.GetTarget(PostIndex).Thing as Building;
        private Pawn Prisoner => job.GetTarget(PrisonerIndex).Thing as Pawn;

        private Comp_RestraintPost PostComp => Post?.GetComp<Comp_RestraintPost>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (Post == null || Prisoner == null)
                return true;

            return pawn.Reserve(Prisoner, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(Post, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(PostIndex);
            this.FailOnDespawnedOrNull(PrisonerIndex);
            this.AddFailCondition(() => PostComp == null || !PostComp.IsFree || Prisoner == null || Prisoner.Dead || !Prisoner.Spawned);

            // Walk to the post.
            yield return Toils_Goto.GotoThing(PostIndex, PathEndMode.Touch);

            // Order the prisoner to walk to the post.
            Toil order = Toils_General.Do(delegate
            {
                SendGotoToPost(Prisoner);
            });
            yield return order;

            // Give them time to walk into bind range.
            Toil arrive = Toils_General.Wait(WaitTimeoutTicks, PrisonerIndex);
            arrive.FailOn(() => PostComp == null || !PostComp.IsFree || Prisoner == null || Prisoner.Dead || !Prisoner.Spawned);
            yield return arrive;

            // Bind once they are in range.
            Toil bind = Toils_General.Do(delegate
            {
                if (Prisoner != null && Post != null && Post.Position.DistanceToSquared(Prisoner.Position) <= PostComp.RProps.bindRadius * PostComp.RProps.bindRadius)
                    PostComp.BindPawn(Prisoner);
            });
            yield return bind;
        }

        private void SendGotoToPost(Pawn prisoner)
        {
            if (prisoner == null || !prisoner.Spawned || Post == null)
                return;

            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, Post.Position);
            gotoJob.count = 1;
            gotoJob.locomotionUrgency = LocomotionUrgency.Walk;
            gotoJob.expiryInterval = WaitTimeoutTicks;
            gotoJob.checkOverrideOnExpire = true;
            prisoner.jobs.TryTakeOrderedJob(gotoJob, JobTag.Misc);
        }
    }
}
