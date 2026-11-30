using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace TheMarkedMen
{
    public class IncidentWorker_UrbanSurvivor : IncidentWorker
    {
        private const int MaxSurvivorPawnRetries = 10;

        public override float ChanceFactorNow(IIncidentTarget target)
        {
            float baseChance = base.ChanceFactorNow(target);
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            if (settings == null || !settings.survivorEncountersEnabled)
            {
                return 0f;
            }
            float freq = settings.survivorEncounterChance;
            if (freq <= 0f)
            {
                return 0f;
            }
            return baseChance * freq * GetStorytellerFactor();
        }

        private static float GetStorytellerFactor()
        {
            string storyteller = Find.Storyteller?.def?.defName;
            if (storyteller == "CA_TheMarkedMan") return 2.5f;
            if (storyteller == "RandyRandom") return 1.5f;
            if (storyteller == "CassandraClassic") return 0.8f;
            if (storyteller == "PhoebeFriendly") return 0.5f;
            return 1f;
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            if (settings == null || !settings.survivorEncountersEnabled)
            {
                return false;
            }
            if (!(parms.target is Map map) || map.IsPlayerHome == false)
            {
                return false;
            }
            if (map.mapPawns.FreeColonistsSpawnedCount <= 0)
            {
                return false;
            }
            if (CrossedUtility.Component?.EnsureCrossedFaction() == null)
            {
                return false;
            }
            return true;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null) return false;

            if (CrossedUtility.Component?.EnsureCrossedFaction() == null) return false;

            // Find an eligible neutral/friendly faction before spawning.
            Faction neutralFaction = IncidentWorker_LostSurvivor.GetEligibleFaction();

            Pawn survivor = TryGenerateSurvivor(map);
            if (survivor == null) return false;

            IntVec3 dropSpot;
            if (!TryFindValidSpawnCell(map, out dropSpot))
            {
                return false;
            }

            // Apply the dormant mark BEFORE SpawnSetup runs: the spawn-setup patch skips
            // dormant carriers so class hediffs are not re-applied while the
            // pawn still carries the Crossed faction.
            ApplyDormantMark(survivor);

            // Spawn the pawn on the map as a guest, not a colonist, so it
            // does not automatically join the colony — the player decides
            // via the choice letter whether it becomes a colonist or leaves.
            GenSpawn.Spawn(survivor, dropSpot, map, Rot4.Random);

            if (!survivor.Spawned)
            {
                Log.Warning("[TheMarkedMen] Urban survivor did not spawn at " + dropSpot);
                return false;
            }

            // Set guest status after spawning so the pawn is a guest from the moment
            // it is observable on the map.
            // If an eligible neutral faction was found, register the pawn as a guest
            // of that faction. Otherwise, fall back to being a guest of the player.
            IncidentWorker_LostSurvivor.SetGuest(survivor, neutralFaction ?? Faction.OfPlayer);

            Letter choiceLetter = ChoiceLetter_LostSurvivor.Create(def.letterLabel, def.letterText, survivor);
            Find.LetterStack.ReceiveLetter(choiceLetter);

            return true;
        }

        private static bool IsValidSpawnCell(Map map, IntVec3 cell)
        {
            if (!cell.IsValid || !cell.InBounds(map))
            {
                return false;
            }

            if (cell.Fogged(map))
            {
                return false;
            }

            if (!cell.Standable(map))
            {
                return false;
            }

            if (!cell.Walkable(map))
            {
                return false;
            }

            if (cell.Impassable(map))
            {
                return false;
            }

            Building building = cell.GetEdifice(map);
            if (building != null)
            {
                // Don't spawn on player-owned buildings (interior)
                if (building.Faction == Faction.OfPlayer)
                {
                    return false;
                }

                // Trap is not a valid spawn location
                if (building is Building_Trap)
                {
                    return false;
                }

                // Doors are valid spawn locations - a pawn can spawn at a door and walk through it
            }

            TerrainDef terrain = cell.GetTerrain(map);
            if (terrain != null && terrain.passability == Traversability.Impassable)
            {
                return false;
            }

            return true;
        }

        private Pawn TryGenerateSurvivor(Map map)
        {
            for (int i = 0; i < MaxSurvivorPawnRetries; i++)
            {
                // Generate with no faction: the pawn is a guest until the player
                // accepts, never a colonist before the decision is made.
                Pawn pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, null);
                if (pawn == null) continue;
                if (pawn.Dead) continue;
                if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) continue;
                if (pawn.IsQuestLodger()) continue;
                if (pawn.IsMutant) continue;
                if (CrossedUtility.IsInfectedPawn(pawn)) continue;

                // Clean up any Marked hediffs from generation (CrossedStrength, MarkedTurned, etc.)
                // Keep only the dormant mark which we'll apply fresh
                CleanupMarkedHediffsOnSpawn(pawn);

                return pawn;
            }
            return null;
        }

        // Removes all Marked hediffs that may have been added during pawn generation
        // Called right after pawn generation, before applying fresh dormant mark
        private static void CleanupMarkedHediffsOnSpawn(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;

            var hediffsToRemove = new List<HediffDef>
            {
                CADefOf.CrossedStrength,
                CADefOf.MarkedTurned,
                CADefOf.ElitePainResistance,
                CADefOf.WarlordTier,
                CADefOf.AlphaTier,
                CADefOf.MarkedTier,
                CADefOf.CrossedRampage,
                CADefOf.TemporaryMarkedAlly,
                CADefOf.CrossVirus
            };

            foreach (var hediffDef in hediffsToRemove)
            {
                if (hediffDef != null)
                {
                    var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
                    if (hediff != null)
                    {
                        pawn.health.RemoveHediff(hediff);
                    }
                }
            }

            // Remove fearless tag and infected tattoo visuals
            CrossedUtility.RestoreFleeStateIfRecovered(pawn);
            CrossedUtility.RemoveCrossedRashVisualsIfNotSuccumbed(pawn);
        }

        private void ApplyDormantMark(Pawn pawn)
        {
            if (pawn == null || pawn.health == null)
            {
                return;
            }
            if (pawn.health.hediffSet.HasHediff(CADefOf.CA_DormantMark))
            {
                return;
            }
            Hediff dormantMark = HediffMaker.MakeHediff(CADefOf.CA_DormantMark, pawn);
            pawn.health.AddHediff(dormantMark);
        }

        private bool TryFindValidSpawnCell(Map map, out IntVec3 result)
        {
            if (CellFinder.TryFindRandomEdgeCellWith(
                (IntVec3 c) => IsValidSpawnCell(map, c),
                map,
                0f,
                out IntVec3 edgeResult))
            {
                result = edgeResult;
                return true;
            }

            for (int i = 0; i < 200; i++)
            {
                IntVec3 cell = CellFinder.RandomCell(map);
                if (IsValidSpawnCell(map, cell))
                {
                    result = cell;
                    return true;
                }
            }

            result = IntVec3.Invalid;
            return false;
        }
    }
}