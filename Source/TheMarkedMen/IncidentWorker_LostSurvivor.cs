using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace TheMarkedMen
{
    public class IncidentWorker_LostSurvivor : IncidentWorker
    {
        private const int MaxSurvivorPawnRetries = 10;
        private const int RandomSpawnMaxAttempts = 200;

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

            // Generate pawn with null faction so it starts as a guest, not colonist.
            Pawn survivor = TryGenerateSurvivor(map);
            if (survivor == null) return false;

            IntVec3 dropSpot;
            if (!TryFindValidSpawnCell(map, out dropSpot))
            {
                return false;
            }

            // Spawn the pawn on the map as a guest, not a colonist, so it
            // does not automatically join the colony — the player decides
            // via the choice letter whether it becomes a colonist or leaves.
            GenSpawn.Spawn(survivor, dropSpot, map, Rot4.Random);

            // Abort if the pawn did not actually appear on the map; a letter with no
            // spawned pawn would only offer a Close button. Guest status and the
            // dormant mark are applied only after a successful spawn so a failed
            // spawn cannot leave a non-spawned pawn holding them.
            if (!survivor.Spawned)
            {
                Log.Warning("[TheMarkedMen] Lost survivor did not spawn at " + dropSpot);
                return false;
            }

            // Make the pawn a guest of the player faction instead of a colonist,
            // so it does not automatically join the colony before the player decides.
            SetGuest(survivor, Faction.OfPlayer);
            ApplyDormantMark(survivor);

            Letter choiceLetter = ChoiceLetter_LostSurvivor.Create(def.letterLabel, def.letterText, survivor);
            Find.LetterStack.ReceiveLetter(choiceLetter);

            return true;
        }

        private bool TryFindValidSpawnCell(Map map, out IntVec3 result)
        {
            // Try to find an edge cell first (density 0.5 allows some surrounding invalid cells)
            if (CellFinder.TryFindRandomEdgeCellWith(
                (IntVec3 c) => IsValidSpawnCell(map, c),
                map,
                0.5f,
                out IntVec3 edgeResult))
            {
                result = edgeResult;
                return true;
            }

            // Fallback: try interior cells with max attempts
            for (int i = 0; i < RandomSpawnMaxAttempts; i++)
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
                // Using null faction ensures pawn never joins automatically.
                Pawn pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, null);
                if (pawn == null) continue;
                if (pawn.Dead) continue;
                if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) continue;
                if (pawn.IsQuestLodger()) continue;
                if (pawn.IsMutant) continue;
                if (CrossedUtility.IsInfectedPawn(pawn)) continue;

                return pawn;
            }
            return null;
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

            // Clear faction ONLY if pawn already has one (e.g., was a colonist)
            // Generated pawns with null faction are already "guest-like" - no need to change
            if (pawn.Faction != null)
            {
                pawn.SetFaction(null);
            }

            // Set guest status - pawn is now a guest of the specified faction
            if (pawn.guest != null)
            {
                pawn.guest.SetGuestStatus(hostFaction, GuestStatus.Guest);
            }
        }

        // Attempts to find an eligible neutral or friendly faction from the current game.
        // Returns null if no suitable faction exists (falls back to player guest).
        // This method scans for factions with non-hostile relations to the player,
        // excluding the player itself, and returns the first valid candidate.
        public static Faction? GetEligibleFaction()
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