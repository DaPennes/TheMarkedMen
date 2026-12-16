using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    public static class CrossedGriefUtility
    {
        private const int VictimFinalizedTimeoutTicks = GenDate.TicksPerDay;
        private static readonly Dictionary<int, int> finalizedVictims = new Dictionary<int, int>();

        public static void NotifyDeath(Pawn deceased, Pawn killer)
        {
            if (deceased == null || !TheMarkedMenMod.Settings?.markedGriefEnabled == true)
            {
                return;
            }

            int currentTick = Find.TickManager?.TicksGame ?? 0;
            PruneFinalized(currentTick);

            bool killedByInfected = killer != null && CrossedUtility.IsInfectedPawn(killer);

            foreach (Map map in Find.Maps)
            {
                IReadOnlyList<Pawn> survivors = map.mapPawns?.FreeColonistsSpawned;
                if (survivors == null) continue;

                for (int i = 0; i < survivors.Count; i++)
                {
                    Pawn survivor = survivors[i];
                    if (survivor == null || survivor.Dead || !survivor.Awake())
                    {
                        continue;
                    }

                    if (!HasMeaningfulRelation(survivor, deceased))
                    {
                        continue;
                    }

                    ThoughtDef griefDef = PickGriefDef(survivor, deceased, killedByInfected);
                    if (griefDef == null) continue;

                    var memories = survivor.needs?.mood?.thoughts?.memories;
                    if (memories == null) continue;

                    if (memories.GetFirstMemoryOfDef(griefDef) == null)
                    {
                        memories.TryGainMemoryFast(griefDef);
                    }

                    if (killedByInfected)
                    {
                        ThoughtDef extraDef = CADefOf.MarkedKilledByTheMarked;
                        if (extraDef != null && memories.GetFirstMemoryOfDef(extraDef) == null)
                        {
                            memories.TryGainMemoryFast(extraDef);
                        }
                    }
                }
            }

            finalizedVictims[deceased.thingIDNumber] = currentTick;
        }

        private static bool HasMeaningfulRelation(Pawn survivor, Pawn deceased)
        {
            List<DirectPawnRelation> relations = survivor.relations?.DirectRelations;
            if (relations == null) return false;

            for (int i = 0; i < relations.Count; i++)
            {
                DirectPawnRelation r = relations[i];
                if (r?.otherPawn == deceased)
                {
                    return true;
                }
            }
            return false;
        }

        private static ThoughtDef PickGriefDef(Pawn survivor, Pawn deceased, bool killedByInfected)
        {
            List<DirectPawnRelation> relations = survivor.relations.DirectRelations;
            if (relations == null) return null;

            bool isLoved = false;
            for (int i = 0; i < relations.Count; i++)
            {
                DirectPawnRelation r = relations[i];
                if (r?.otherPawn != deceased) continue;

                if (r.def == PawnRelationDefOf.Spouse
                    || r.def == PawnRelationDefOf.Lover
                    || r.def == PawnRelationDefOf.Parent
                    || r.def == PawnRelationDefOf.Child)
                {
                    isLoved = true;
                    break;
                }
            }

            if (isLoved)
            {
                return CADefOf.MarkedGriefLovedOne;
            }

            return CADefOf.MarkedGriefFellowLost;
        }

        private static void PruneFinalized(int currentTick)
        {
            List<int> stale = null;
            foreach (KeyValuePair<int, int> pair in finalizedVictims)
            {
                if (currentTick - pair.Value >= VictimFinalizedTimeoutTicks)
                {
                    if (stale == null) stale = new List<int>();
                    stale.Add(pair.Key);
                }
            }

            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    finalizedVictims.Remove(stale[i]);
                }
            }
        }
    }
}
