using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    /// <summary>
    /// Target selection for friendly/neutral Marked Men.
    /// Respects faction relations: only attacks hostile factions, defends when attacked.
    /// </summary>
    public class JobGiver_MarkedMenFriendlyTargeting : ThinkNode_JobGiver
    {
        private const int TargetCacheIntervalTicks = 250;
        private static readonly Dictionary<int, (Pawn target, IntVec3 lastSeenPos, int lastSeenTick)> targetMemory
            = new Dictionary<int, (Pawn, IntVec3, int)>();

        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Faction == null)
                return null;

            // Only engage if we have a hostile target
            Pawn hostileTarget = FindHostileTarget(pawn);
            if (hostileTarget == null)
                return null;

            // Verify the target is actually hostile to our faction
            if (!IsHostileTo(pawn.Faction, hostileTarget.Faction))
                return null;

            // Issue attack job
            return new Job(JobDefOf.AttackMelee, hostileTarget) { checkOverrideOnExpire = true };
        }

        /// <summary>
        /// Find a hostile target that our faction is hostile towards.
        /// </summary>
        private Pawn FindHostileTarget(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null || pawn.Faction == null)
                return null;

            int pawnId = pawn.thingIDNumber;
            int currentTick = Find.TickManager.TicksGame;

            // Check memory cache first
            if (targetMemory.TryGetValue(pawnId, out var memory))
            {
                if (memory.target != null && !memory.target.Dead)
                {
                    // Verify target is still hostile
                    if (memory.target.Faction != null && IsHostileTo(pawn.Faction, memory.target.Faction))
                    {
                        if (GenSight.LineOfSight(pawn.Position, memory.target.Position, pawn.Map))
                        {
                            return memory.target;
                        }
                    }
                }

                if (currentTick - memory.lastSeenTick < 500)
                {
                    return null;
                }

                targetMemory.Remove(pawnId);
            }

            if (!pawn.IsHashIntervalTick(TargetCacheIntervalTicks))
                return null;

            IReadOnlyList<Pawn> candidates = pawn.Map.mapPawns.AllPawnsSpawned;
            Pawn bestTarget = null;
            float bestScore = 0f;

            foreach (Pawn candidate in candidates)
            {
                if (candidate == null || candidate.Dead || candidate == pawn || candidate.Faction == null)
                    continue;

                // Skip if same faction or allied
                if (candidate.Faction == pawn.Faction)
                    continue;

                // Must be hostile to our faction
                if (!IsHostileTo(pawn.Faction, candidate.Faction))
                    continue;

                // Skip our own infected types
                if (CrossedUtility.IsInfectedPawn(candidate))
                    continue;

                if (!pawn.CanReach(candidate, PathEndMode.Touch, Danger.Deadly))
                    continue;

                // Score based on threat level
                float score = 1f;
                if (candidate.Downed)
                    score += 100f;
                else if (candidate.health?.hediffSet != null)
                {
                    List<Hediff_Injury> injuries = new List<Hediff_Injury>();
                    candidate.health.hediffSet.GetHediffs(ref injuries, null);
                    if (injuries.Count > 0)
                        score += 50f;
                }

                float distance = pawn.Position.DistanceTo(candidate.Position);
                score += Mathf.Max(0f, 30f - distance);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = candidate;
                }
            }

            if (bestTarget != null)
            {
                targetMemory[pawn.thingIDNumber] = (bestTarget, bestTarget.Position, Find.TickManager.TicksGame);
            }

            return bestTarget;
        }

        /// <summary>
        /// Check if two factions are hostile to each other.
        /// </summary>
        private bool IsHostileTo(Faction ourFaction, Faction theirFaction)
        {
            if (ourFaction == null || theirFaction == null || ourFaction == theirFaction)
                return false;

            // Check faction relation kind
            var relation = ourFaction.RelationKindWith(theirFaction);
            return relation == FactionRelationKind.Hostile;
        }

        public static void NotifyTargetLost(Pawn pawn, Pawn lostTarget)
        {
            if (targetMemory.TryGetValue(pawn.thingIDNumber, out var memory) && memory.target == lostTarget)
            {
                targetMemory[pawn.thingIDNumber] = (null, lostTarget.Position, Find.TickManager.TicksGame);
            }
        }

        public static void ClearMemory(Pawn pawn)
        {
            targetMemory.Remove(pawn.thingIDNumber);
        }
    }
}