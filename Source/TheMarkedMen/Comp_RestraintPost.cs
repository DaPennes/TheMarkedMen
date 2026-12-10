using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    // A restraint post (crucifix / pole). A nearby pawn can be bound to it: the pawn is
    // held in place at the post (immune to leaving) and takes periodic damage over time
    // until it is released or dies.
    public class Comp_RestraintPost : ThingComp
    {
        // Helper to check if Capture Expansion is enabled, used by Building_RestraintPost
        public static bool IsCEEnabled => CaptureExpansionIntegration.IsCaptureExpansionEnabled();

        public CompProperties_RestraintPost RProps => (CompProperties_RestraintPost)props;

        private Pawn boundPawn;
        private int nextDamageTick;

        private static bool IsRestraintTarget(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.Spawned
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike;
        }

        private bool TargetInReach(Pawn pawn)
        {
            if (pawn == null || parent == null || !parent.Spawned || pawn.Map != parent.Map)
                return false;

            int radius = RProps.bindRadius;
            return pawn.Position.DistanceToSquared(parent.Position) <= radius * radius;
        }

        // Keep the pawn bound: walk to the post and wait there, indefinitely.
        private static void HoldPawn(Pawn pawn, Thing post)
        {
            if (pawn == null || !pawn.Spawned || pawn.jobs == null)
                return;

            Job cur = pawn.jobs.curJob;
            if (cur != null && cur.def == JobDefOf.Wait && cur.expiryInterval < 0)
                return;

            pawn.jobs.StopAll();
            if (pawn.pather != null)
                pawn.pather.StopDead();

            Job wait = JobMaker.MakeJob(JobDefOf.Wait, post);
            wait.expiryInterval = -1;
            pawn.jobs.StartJob(wait, JobCondition.InterruptForced);
        }

        // Public helper for ContainmentUtility.IsContained
        public bool IsBoundTo(Pawn pawn)
        {
            return boundPawn == pawn;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            // If Capture Expansion is enabled, disable restraint functionality.
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                yield break;

            foreach (FloatMenuOption option in base.CompFloatMenuOptions(selPawn))
                yield return option;

            // A pawn is selected and the post is the right-click target: restrain that pawn.
            if (selPawn != null && selPawn != boundPawn && IsRestraintTarget(selPawn) && TargetInReach(selPawn))
            {
                yield return new FloatMenuOption("TheMarkedMen_RestraintPost_Restraint".Translate(selPawn.LabelShort),
                    delegate { Restrain(selPawn); });
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            // If Capture Expansion is enabled, disable restraint gizmos.
            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
                yield break;

            if (boundPawn == null || boundPawn.Dead || !boundPawn.Spawned)
                yield break;

            string label = "TheMarkedMen_RestraintPost_Release".Translate(boundPawn.LabelShort);
            yield return new Command_Action
            {
                defaultLabel = label,
                defaultDesc = "TheMarkedMen_RestraintPost_ReleaseDesc".Translate(),
                action = delegate
                {
                    Release();
                }
            };
        }

        public override void CompTickRare()
        {
            if (boundPawn == null)
                return;

            if (boundPawn.Dead || !boundPawn.Spawned || boundPawn.Map != parent.Map)
            {
                boundPawn = null;
                return;
            }

            // Keep the bound pawn held at the post.
            HoldPawn(boundPawn, parent);

            int tick = Find.TickManager.TicksGame;
            if (tick >= nextDamageTick)
            {
                nextDamageTick = tick + RProps.intervalTicks;
                boundPawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, RProps.damagePerInterval, instigator: parent));
            }
        }

        private void Restrain(Pawn pawn)
        {
            if (!IsRestraintTarget(pawn) || !TargetInReach(pawn))
                return;

            HoldPawn(pawn, parent);
            boundPawn = pawn;
            nextDamageTick = Find.TickManager.TicksGame + RProps.intervalTicks;

            Messages.Message("TheMarkedMen_RestraintPost_Bound".Translate(pawn.LabelShort, parent.LabelShort),
                pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        private void Release()
        {
            if (boundPawn == null)
                return;

            Pawn freed = boundPawn;
            boundPawn = null;

            if (!freed.Dead && freed.Spawned)
            {
                freed.jobs?.StopAll();
                Messages.Message("TheMarkedMen_RestraintPost_Released".Translate(freed.LabelShort),
                    freed, MessageTypeDefOf.PositiveEvent, false);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref boundPawn, "boundPawn");
            Scribe_Values.Look(ref nextDamageTick, "nextDamageTick", 0);
        }
    }
}
