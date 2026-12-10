using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    // Central containment state queries + post-research exposure perk multiplier.
    // Pure static methods — no state, no ticks, no scans. All callsites are
    // existing job/exposure hooks (exposure chance, warden attack).
    public static class ContainmentUtility
    {
        // Is this pawn a properly contained Marked prisoner?
        // "Contained" = marked prisoner, in a locked cell (or on a restraint post),
        // AND physically restrained (CA_Restrained hediff OR bound to a post).
        public static bool IsContained(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned)
            {
                return false;
            }

            if (!MarkedMenPrisonerUtility.IsMarkedPrisoner(pawn))
            {
                return false;
            }

            // Restrained via the non-lethal bed hediff
            if (MarkedPrisonerManager.IsRestrained(pawn))
            {
                return true;
            }

            // Restrained via a lethal restraint post (Comp_RestraintPost.boundPawn)
            if (IsBoundToRestraintPost(pawn))
            {
                return true;
            }

            return false;
        }

        // Is the post-research containment perk active on this map?
        // Active only when TheMarkedMen_CrossContainmentStudies is complete
        // AND studyLoopEnabled is true AND at least one marked prisoner is IsContained.
        public static bool IsPerkActive(Map map)
        {
            if (map == null)
            {
                return false;
            }

            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            if (settings == null || !settings.studyLoopEnabled)
            {
                return false;
            }

            ResearchProjectDef project = CADefOf.CrossContainmentStudies;
            if (project == null || !project.IsFinished)
            {
                return false;
            }

            // Quick scan — rare-tick cheap, only when perk might apply.
            // We can short-circuit: if no marked prisoners at all, false.
            IReadOnlyList<Pawn> allPawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn p = allPawns[i];
                if (MarkedMenPrisonerUtility.IsMarkedPrisoner(p) && IsContained(p))
                {
                    return true;
                }
            }

            return false;
        }

        // Apply the containment exposure multiplier to a base exposure chance.
        // Returns baseExposure if perk inactive or no contained prisoner;
        // baseExposure * containmentPerkExposureMultiplier when active.
        public static float ApplyPerkMultiplier(Map map, float baseExposure)
        {
            if (!IsPerkActive(map))
            {
                return baseExposure;
            }

            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            if (settings == null)
            {
                return baseExposure;
            }

            float mult = settings.containmentPerkExposureMultiplier;
            if (mult <= 0f || mult >= 1f)
            {
                return baseExposure;
            }

            return baseExposure * mult;
        }

        // Is the pawn bound to a restraint post?
        // Checks Comp_RestraintPost.IsBoundTo(Pawn).
        private static bool IsBoundToRestraintPost(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map == null)
            {
                return false;
            }

            List<Building> allBuildings = pawn.Map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < allBuildings.Count; i++)
            {
                var post = allBuildings[i].GetComp<Comp_RestraintPost>();
                if (post != null && post.IsBoundTo(pawn))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
