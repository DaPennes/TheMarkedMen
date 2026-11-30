using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace TheMarkedMen
{
    public class IncidentWorker_LostSurvivor : IncidentWorker
    {
        private const int MaxSurvivorPawnRetries = 10;
        private const int SpawnCellAttempts = 100;

        private static TheMarkedMenGameComponent Component => CrossedUtility.Component;

        public override float ChanceFactorNow(IIncidentTarget target)
        {
            float baseChance = base.ChanceFactorNow(target);
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            if (settings == null || !settings.lostSurvivorEnabled)
            {
                return 0f;
            }
            float freq = settings.lostSurvivorFrequencyMultiplier;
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
            if (settings == null || !settings.lostSurvivorEnabled)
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

            // Generate as a colonist first - this ensures proper pawn initialization.
            // The pawn will be converted to a guest after spawn.
            Pawn survivor = TryGenerateSurvivor(map);
            if (survivor == null)
            {
                Log.Warning("[TheMarkedMen] Lost survivor: pawn generation failed");
                return false;
            }

            // Find a valid spawn location
            IntVec3 dropSpot;
            if (!TryFindValidSpawnCell(map, out dropSpot))
            {
                Log.Warning("[TheMarkedMen] Lost survivor: Could not find valid spawn spot");
                return false;
            }

            // Apply the dormant mark BEFORE SpawnSetup runs: the spawn-setup patch skips
            // dormant carriers so class hediffs are not re-applied while the
            // pawn still carries the Crossed faction.
            ApplyDormantMark(survivor);

            // Spawn the pawn on the map
            GenSpawn.Spawn(survivor, dropSpot, map, Rot4.Random);

            // Safety check: ensure pawn actually spawned (in case of world generation issues)
            if (!survivor.Spawned)
            {
                Log.Warning("[TheMarkedMen] Lost survivor: Spawn failed at " + dropSpot);
                return false;
            }

            // Convert the pawn to a guest of the player faction.
            // This must happen AFTER spawn to prevent despawn.
            SetGuest(survivor, Faction.OfPlayer);

            Letter choiceLetter = ChoiceLetter_LostSurvivor.Create(def.letterLabel, def.letterText, survivor);
            Find.LetterStack.ReceiveLetter(choiceLetter);

            return true;
        }

        private bool TryFindValidSpawnCell(Map map, out IntVec3 result)
        {
            // Try random interior cells first (up to SpawnCellAttempts)
            for (int i = 0; i < SpawnCellAttempts; i++)
            {
                IntVec3 cell = CellFinder.RandomCell(map);
                if (IsValidSpawnCell(map, cell))
                {
                    result = cell;
                    return true;
                }
            }

            // Fallback: try edge cells with relaxed criteria
            if (CellFinder.TryFindRandomEdgeCellWith(
                (IntVec3 c) => IsValidSpawnCell(map, c),
                map,
                0.3f,
                out IntVec3 edgeResult))
            {
                result = edgeResult;
                return true;
            }

            result = IntVec3.Invalid;
            return false;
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

                // Doors are valid spawn locations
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
            Faction crossed = CrossedUtility.Component?.EnsureCrossedFaction();
            for (int i = 0; i < MaxSurvivorPawnRetries; i++)
            {
                // Generate as crossed faction first, then convert to guest
                Pawn pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, crossed);
                if (pawn == null) continue;
                if (pawn.Dead) continue;
                if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) continue;
                if (pawn.IsQuestLodger()) continue;
                if (pawn.IsMutant) continue;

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

        // Makes the pawn a guest of the specified host faction,
        // so it does not automatically join the colony before the player decides.
        public static void SetGuest(Pawn pawn, Faction hostFaction)
        {
            if (pawn == null) return;

            // Clear faction to make it a true guest (not a colonist)
            // Must pass recruiter pawn to avoid "same faction" warning
            pawn.SetFaction(null, pawn);

            // Set guest status - pawn is now a guest of the specified faction
            // This must happen AFTER SetFaction to ensure proper initialization
            if (pawn.guest != null)
            {
                pawn.guest.SetGuestStatus(hostFaction, GuestStatus.Guest);
            }
        }

        // Attempts to find an eligible neutral or friendly faction from the current game.
        // Returns null if no suitable faction exists (falls back to player guest).
        public static Faction GetEligibleFaction()
        {
            Faction player = Faction.OfPlayer;
            if (player == null) return null;

            foreach (Faction f in Find.FactionManager.AllFactions)
            {
                if (f == null || f == player) continue;

                // Only consider non-hostile factions.
                FactionRelationKind relation = f.RelationKindWith(player);
                if (relation == FactionRelationKind.Hostile) continue;

                // This is a valid neutral/friendly faction - return it.
                return f;
            }

            return null;
        }
    }
}