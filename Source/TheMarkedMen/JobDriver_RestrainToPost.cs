using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Warden escorts a marked prisoner to a restraint post and binds them.
    /// Target A = post (Building with Comp_RestraintPost), Target B = prisoner.
    /// The warden walks to the post, orders the prisoner to walk there, waits,
    /// then binds them once they are in bind range.
    /// </summary>
    public class JobDriver_RestrainToPost : JobDriver
    {
        private const TargetIndex PostIndex = TargetIndex.A;
        private const TargetIndex PrisonerIndex = TargetIndex.B;

        // How long the warden waits at the post for the prisoner to walk in.
        private const int WaitTicks = 1800;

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

            // Warden walks to the post to supervise.
            yield return Toils_Goto.GotoThing(PostIndex, PathEndMode.Touch);

            // Order the prisoner to walk to the post.
            yield return Toils_General.Do(delegate { SendGotoToPost(Prisoner); });

            // Wait for the prisoner to arrive.
            Toil wait = Toils_General.Wait(WaitTicks, PrisonerIndex);
            wait.FailOn(() => PostComp == null || !PostComp.IsFree || Prisoner == null || Prisoner.Dead || !Prisoner.Spawned);
            yield return wait;

            // Bind once they are in range.
            yield return Toils_General.Do(delegate
            {
                if (PostComp == null || !PostComp.IsFree || Prisoner == null || Prisoner.Dead || !Prisoner.Spawned || Post == null)
                    return;

                int radius = PostComp.RProps.bindRadius;
                if (Post.Position.DistanceToSquared(Prisoner.Position) <= radius * radius)
                    PostComp.BindPawn(Prisoner);
            });
        }

        private void SendGotoToPost(Pawn prisoner)
        {
            if (prisoner == null || !prisoner.Spawned || Post == null)
                return;

            // Idempotent: don't re-issue if they are already walking to this post.
            Job cur = prisoner.jobs?.curJob;
            if (cur != null && cur.def == JobDefOf.Goto && cur.targetA.Cell == Post.Position)
                return;

            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, Post.Position);
            gotoJob.locomotionUrgency = LocomotionUrgency.Walk;
            gotoJob.checkOverrideOnExpire = true;
            prisoner.jobs.TryTakeOrderedJob(gotoJob, JobTag.Misc);
        }
    }
}
