using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace TheMarkedMen
{
    public enum RaidVehicleSelectionGroup
    {
        Land,
        Air,
        CombinedLand,
        CombinedAir
    }

    public sealed class MarkedRaidVehicleOption
    {
        public string DefName { get; set; }
        public string Label { get; set; }
        public string ModName { get; set; }
        public bool IsAirborne { get; set; }
        public bool EnabledByDefault { get; set; }
    }

    // No StaticConstructorOnStartup - lazy initialization instead
    public static class TheMarkedMenVehicleFrameworkCompatibility
    {
        private const string VehicleFrameworkAssemblyName = "Vehicles";
        private const string VehicleTypeFullName = "Vehicles.VehiclePawn";
        private const string CaravanTypeFullName = "RimWorld.Caravan";
        private const string VehicleDefTypeFullName = "Vehicles.VehicleDef";
        private const string VehiclePawnTypeFullName = "Vehicles.VehiclePawn";
        private const string VehicleRaidHelperTypeFullName = "Vehicles.RaidInjectionHelper";
        private const string VehicleRaidExtensionTypeFullName = "Vehicles.VehicleRaiderDefModExtension";
        private const int MinimumGroundRaidPawns = 3;
        private const int MaximumVehiclesPerRaid = 2;
        public const int MinimumVehicleCrewReserve = MinimumGroundRaidPawns;

        private static bool _isVehicleFrameworkActive;
        private static Type _vehicleType;
        private static Assembly _vehicleFrameworkAssembly;
        private static bool _raidLookupFailureLogged;
        private static MethodInfo _getPawnCapacityMethod;
        private static MethodInfo _getPassengersMethod;
        private static bool _airborneVehicleDefsCached;
        private static List<object> _airborneVehicleDefs;
        private static FieldInfo _airborneVehicleTechLevelField;
        private static FieldInfo _airborneVehicleNpcPropertiesField;
        private static List<MarkedRaidVehicleOption> _landRaidVehicleOptions;
        private static List<MarkedRaidVehicleOption> _airRaidVehicleOptions;
        private static bool _vehiclePathingApiFailureLogged;
        private static bool _vehicleDisembarkApiFailureLogged;
        private static bool _vehicleCrewRoleApiFailureLogged;
        private static bool _vehicleControlApiFailureLogged;
        private static bool _vehicleOrderApiFailureLogged;

        private static Dictionary<int, int> _vehiclePathFailureTicks = new Dictionary<int, int>();
        private const int VehiclePathFailureCooldownTicks = 120;

        private const int VehicleAssaultWaypointDistance = 35;

        private static readonly object _initLock = new object();
        private static bool _initialized;

        // Lazy initialization - called on first access
        private static void EnsureInitialized()
        {
            if (_initialized) return;

            lock (_initLock)
            {
                if (_initialized) return;

                try
                {
                    Assembly vehicleAssembly = null;

                    foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (assembly.GetName().Name == "Vehicles")
                        {
                            vehicleAssembly = assembly;
                            break;
                        }
                    }

                    if (vehicleAssembly == null)
                    {
                        _isVehicleFrameworkActive = false;
                        _initialized = true;
                        return;
                    }

                    _vehicleFrameworkAssembly = vehicleAssembly;
                    _vehicleType = vehicleAssembly.GetType("Vehicles.VehiclePawn");

                    if (_vehicleType == null)
                    {
                        _isVehicleFrameworkActive = false;
                        _initialized = true;
                        return;
                    }

                    _getPawnCapacityMethod = AccessTools.Method(_vehicleType, "GetPawnCapacity");
                    _getPassengersMethod = AccessTools.PropertyGetter(_vehicleType, "AllPawnsAboard");

                    _isVehicleFrameworkActive = true;
                    _initialized = true;
                }
                catch
                {
                    _isVehicleFrameworkActive = false;
                    _initialized = true;
                }
            }
        }

        public static bool IsVehicleFrameworkActive
        {
            get
            {
                EnsureInitialized();
                return _isVehicleFrameworkActive;
            }
        }

        public static bool IsVehicleFrameworkLoaded
        {
            get
            {
                EnsureInitialized();
                return _vehicleFrameworkAssembly != null;
            }
        }

        public static Type VehicleType
        {
            get
            {
                EnsureInitialized();
                return _vehicleType;
            }
        }

        public static Assembly GetVehicleFrameworkAssembly()
        {
            EnsureInitialized();
            return _vehicleFrameworkAssembly;
        }

        public static bool HasEligibleRaidVehicle(
            Faction faction,
            float points,
            PawnsArrivalModeDef arrivalMode,
            RaidVehicleSelectionGroup selectionGroup = RaidVehicleSelectionGroup.Land)
        {
            EnsureInitialized();
            return true;
        }

        public static bool IsVehiclePawn(Pawn pawn)
        {
            EnsureInitialized();
            return pawn != null
                && _vehicleType != null
                && _vehicleType.IsInstanceOfType(pawn);
        }

        private static bool IsMarkedMenFactionVehicle(Pawn vehicle)
        {
            return IsVehiclePawn(vehicle)
                && vehicle.Faction?.def == CADefOf.CrossedFaction;
        }

        public static bool IsMarkedMenRaidVehicle(Pawn vehicle)
        {
            Lord lord = vehicle?.GetLord();
            return IsVehiclePawn(vehicle)
                && vehicle.Faction?.def == CADefOf.CrossedFaction
                && lord?.faction?.def == CADefOf.CrossedFaction
                && lord.LordJob is LordJob_CrossedVehicleAssault;
        }

        public static void MaintainMarkedMenVehicleControl(Pawn vehicle)
        {
            EnsureInitialized();
            Lord lord = vehicle?.GetLord();
            if (!IsVehiclePawn(vehicle)
                || lord?.faction?.def != CADefOf.CrossedFaction
                || !(lord.LordJob is LordJob_CrossedVehicleAssault))
            {
                return;
            }

            EnsureRaidVehicleFaction(vehicle, lord.faction);
            object ignition = ReadMember(vehicle, "ignition");
            PropertyInfo drafted = ignition == null ? null : AccessTools.Property(ignition.GetType(), "Drafted");
            if (drafted?.CanRead != true || drafted.CanWrite != true)
            {
                LogVehicleControlApiFailure(
                    "Vehicle Framework's ignition draft state could not be controlled; player movement orders are still blocked.");
                return;
            }

            try
            {
                if (drafted.GetValue(ignition, null) is bool isDrafted && !isDrafted)
                {
                    drafted.SetValue(ignition, true, null);
                }
            }
            catch (Exception ex)
            {
                LogVehicleControlApiFailure(
                    "Vehicle Framework rejected the AI-control state update: " + ex.Message);
            }
        }

        public static IEnumerable<Pawn> GetVehiclePassengers(Pawn vehicle)
        {
            EnsureInitialized();
            if (vehicle == null || _getPassengersMethod == null)
            {
                yield break;
            }

            IEnumerable enumerable = null;
            try
            {
                enumerable = _getPassengersMethod.Invoke(vehicle, null) as IEnumerable;
            }
            catch
            {
                // Ignore errors
                yield break;
            }

            if (enumerable != null)
            {
                foreach (Pawn pawn in enumerable)
                {
                    yield return pawn;
                }
            }
        }

        public static int CountAvailableVehicleCrewPawns(List<Pawn> availableRaidPawns)
        {
            if (availableRaidPawns == null) return 0;
            int count = 0;
            for (int i = 0; i < availableRaidPawns.Count; i++)
            {
                Pawn pawn = availableRaidPawns[i];
                if (CanCrewRaidVehicle(pawn))
                {
                    count++;
                }
            }
            return count;
        }

        private static bool CanCrewRaidVehicle(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && !pawn.Downed
                && pawn.health?.capacities?.GetLevel(PawnCapacityDefOf.Manipulation) > 0.1f
                && pawn.health?.capacities?.GetLevel(PawnCapacityDefOf.Moving) > 0.1f;
        }

        private static void AssignVehicleHandlingCrew(
            Pawn vehicle,
            List<Pawn> availableRaidPawns,
            Dictionary<Pawn, IntVec3> originalSpawnPositions,
            int minimumCrewPawnsRemaining,
            string role)
        {
            if (vehicle == null || availableRaidPawns == null)
                return;

            PropertyInfo seatsAvailable = AccessTools.Property(vehicle.GetType(), "SeatsAvailable");
            if (seatsAvailable == null) return;

            PropertyInfo hasEnoughOperators = AccessTools.Property(vehicle.GetType(), "HasEnoughOperators");
            if (hasEnoughOperators == null) return;

            MethodInfo tryAddPawn = AccessTools.Method(vehicle.GetType(), "TryAddPawn", new[] { typeof(Pawn) });
            if (tryAddPawn == null) return;

            int pawnIndex = 0;
            while (CountAvailableVehicleCrewPawns(availableRaidPawns) > MinimumGroundRaidPawns
                && Convert.ToInt32(seatsAvailable.GetValue(vehicle, null)) > 0
                && availableRaidPawns.Count > 0)
            {
                Pawn pawn = availableRaidPawns[0];
                if (!CanCrewRaidVehicle(pawn))
                {
                    availableRaidPawns.RemoveAt(0);
                    continue;
                }

                if (pawn.Spawned)
                {
                    originalSpawnPositions[pawn] = pawn.Position;
                }

                if (tryAddPawn.Invoke(vehicle, new object[] { pawn }) is bool added && added)
                {
                    availableRaidPawns.RemoveAt(0);
                }
                else
                {
                    break;
                }
            }
        }

        private static void RestoreGroundRaidCrew(
            Pawn vehicle,
            Map map,
            List<Pawn> availableRaidPawns,
            Dictionary<Pawn, IntVec3> originalSpawnPositions)
        {
            if (vehicle == null || map == null) return;

            List<Pawn> passengers = new List<Pawn>(GetVehiclePassengers(vehicle));
            foreach (Pawn passenger in passengers)
            {
                if (passenger == null || passenger.Destroyed) continue;

                MethodInfo removePawn = AccessTools.Method(vehicle.GetType(), "RemovePawn", new[] { typeof(Pawn) });
                if (removePawn?.Invoke(vehicle, new object[] { passenger }) is bool removed && removed)
                {
                    availableRaidPawns.Insert(0, passenger);
                    if (originalSpawnPositions.TryGetValue(passenger, out IntVec3 pos))
                    {
                        GenSpawn.Spawn(passenger, pos, map);
                    }
                }
            }
        }

        public static int GetRaidAssaultVehicleCount(float points)
        {
            EnsureInitialized();
            float normalizedPoints = Mathf.Clamp(points, 3000f, 30000f);
            int configuredMaximum = Mathf.Clamp(TheMarkedMenMod.Settings?.maxRaidVehicles ?? 2, 1, 2);
            return Mathf.Clamp(
                1 + Mathf.FloorToInt((normalizedPoints - 3000f) * 9f / 27000f),
                1,
                Mathf.Min(2, 2));
        }

        public static int GetMaximumRaidVehicleCount()
        {
            EnsureInitialized();
            return Mathf.Min(
                Mathf.Clamp(TheMarkedMenMod.Settings?.maxRaidVehicles ?? 2, 1, 2),
                2);
        }

        public static void ApplyVehicleCombatBehavior(Pawn vehicle)
        {
            VehicleCombatController.UpdateVehicleCombatBehavior(vehicle);
        }

        public static void EnsureRaidVehicleFaction(Pawn vehicle, Faction faction)
        {
            if (vehicle != null && vehicle.Faction != faction)
            {
                vehicle.SetFaction(faction);
            }
        }

        private static object ReadMember(object instance, string name)
        {
            if (instance == null || string.IsNullOrEmpty(name))
                return null;

            FieldInfo field = AccessTools.Field(instance.GetType(), name);
            if (field != null)
                return field.GetValue(instance);

            PropertyInfo property = AccessTools.Property(instance.GetType(), name);
            return property?.GetValue(instance, null);
        }

        public static List<MarkedRaidVehicleOption> GetRaidVehicleOptions(bool airborne)
        {
            EnsureInitialized();
            if (!IsVehicleFrameworkLoaded)
            {
                return new List<MarkedRaidVehicleOption>();
            }

            if (airborne)
            {
                if (_airRaidVehicleOptions == null)
                {
                    Type vehicleDefType = GetVehicleFrameworkAssembly()?.GetType(VehicleDefTypeFullName);
                    if (vehicleDefType != null && CacheAirborneVehicleDefs(vehicleDefType))
                    {
                        _airRaidVehicleOptions = _airborneVehicleDefs
                            .Select(CreateRaidVehicleOption)
                            .OrderBy(option => option.ModName, StringComparer.CurrentCultureIgnoreCase)
                            .ThenBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase)
                            .ToList();
                    }
                }

                return _airRaidVehicleOptions == null
                    ? new List<MarkedRaidVehicleOption>()
                    : new List<MarkedRaidVehicleOption>(_airRaidVehicleOptions);
            }

            if (_landRaidVehicleOptions == null)
            {
                Type vehicleDefType = GetVehicleFrameworkAssembly()?.GetType(VehicleDefTypeFullName);
                if (vehicleDefType != null)
                {
                    _landRaidVehicleOptions = GetAllLandRaidVehicleDefs(vehicleDefType)
                        .Select(CreateRaidVehicleOption)
                        .OrderBy(option => option.ModName, StringComparer.CurrentCultureIgnoreCase)
                        .ThenBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase)
                        .ToList();
                }
            }

            return _landRaidVehicleOptions == null
                ? new List<MarkedRaidVehicleOption>()
                : new List<MarkedRaidVehicleOption>(_landRaidVehicleOptions);
        }

        private static IEnumerable<object> GetAllLandRaidVehicleDefs(Type vehicleDefType)
        {
            Type databaseType = typeof(DefDatabase<>).MakeGenericType(vehicleDefType);
            IEnumerable definitions = AccessTools.Property(databaseType, "AllDefsListForReading")
                ?.GetValue(null, null) as IEnumerable;
            if (definitions == null)
            {
                return Enumerable.Empty<object>();
            }

            List<object> result = new List<object>();
            foreach (object vehicleDef in definitions)
            {
                if (vehicleDef == null
                    || string.Equals(
                        Convert.ToString(ReadVehicleMember(vehicleDef, "type")),
                        "Air",
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                object enabled = ReadVehicleMember(vehicleDef, "enabled");
                if (enabled != null && (Convert.ToInt32(enabled) & 2) == 0)
                {
                    continue;
                }

                if (ReadVehicleMember(vehicleDef, "npcProperties") == null)
                {
                    continue;
                }

                result.Add(vehicleDef);
            }

            return result;
        }

        public static bool IsRaidVehicleOptionEnabledByDefault(string defName, bool airborne)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return false;
            }

            List<MarkedRaidVehicleOption> options = airborne
                ? _airRaidVehicleOptions
                : _landRaidVehicleOptions;
            if (options == null)
            {
                GetRaidVehicleOptions(airborne);
                options = airborne ? _airRaidVehicleOptions : _landRaidVehicleOptions;
            }

            MarkedRaidVehicleOption option = options?.FirstOrDefault(candidate =>
                string.Equals(candidate.DefName, defName, StringComparison.Ordinal));
            return option?.EnabledByDefault == true;
        }

        private static MarkedRaidVehicleOption CreateRaidVehicleOption(object vehicleDef)
        {
            string defName = Convert.ToString(ReadVehicleMember(vehicleDef, "defName"));
            string label = Convert.ToString(ReadVehicleMember(vehicleDef, "label"));
            object contentPack = ReadVehicleMember(vehicleDef, "modContentPack");
            string packageId = Convert.ToString(ReadVehicleMember(contentPack, "PackageId"));
            string modName = Convert.ToString(ReadVehicleMember(contentPack, "Name"));
            bool airborne = string.Equals(
                Convert.ToString(ReadVehicleMember(vehicleDef, "type")),
                "Air",
                StringComparison.Ordinal);
            bool enabledByDefault = HasVehicleCategory(vehicleDef, "Combat");

            return new MarkedRaidVehicleOption
            {
                DefName = defName,
                Label = string.IsNullOrEmpty(label) ? defName : label,
                ModName = string.IsNullOrEmpty(modName) ? packageId : modName,
                IsAirborne = airborne,
                EnabledByDefault = enabledByDefault
            };
        }

        private static bool HasVehicleCategory(object vehicleDef, string categoryName)
        {
            object categoryValue = ReadVehicleMember(vehicleDef, "vehicleCategory");
            if (categoryValue == null || !categoryValue.GetType().IsEnum)
            {
                return false;
            }

            object categoryFlag = Enum.Parse(categoryValue.GetType(), categoryName);
            int vehicleCategory = Convert.ToInt32(categoryValue);
            int flagValue = Convert.ToInt32(categoryFlag);
            return (vehicleCategory & flagValue) == flagValue;
        }

        private static bool CacheAirborneVehicleDefs(Type vehicleDefType)
        {
            if (_airborneVehicleDefsCached) return true;

            Type databaseType = typeof(DefDatabase<>).MakeGenericType(vehicleDefType);
            IEnumerable definitions = AccessTools.Property(databaseType, "AllDefsListForReading")
                ?.GetValue(null, null) as IEnumerable;
            if (definitions == null)
            {
                return false;
            }

            _airborneVehicleDefs = new List<object>();
            foreach (object vehicleDef in definitions)
            {
                if (vehicleDef == null) continue;

                if (!string.Equals(
                    Convert.ToString(ReadVehicleMember(vehicleDef, "type")),
                    "Air",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                object enabled = ReadVehicleMember(vehicleDef, "enabled");
                if (enabled != null && (Convert.ToInt32(enabled) & 2) == 0)
                {
                    continue;
                }

                if (ReadVehicleMember(vehicleDef, "npcProperties") == null)
                {
                    continue;
                }

                _airborneVehicleDefs.Add(vehicleDef);
            }

            _airborneVehicleDefsCached = true;
            return _airborneVehicleDefs.Count > 0;
        }

        private static object ReadVehicleMember(object instance, string name)
        {
            if (instance == null || string.IsNullOrEmpty(name))
            {
                return null;
            }

            FieldInfo field = AccessTools.Field(instance.GetType(), name);
            if (field != null)
            {
                return field.GetValue(instance);
            }

            PropertyInfo property = AccessTools.Property(instance.GetType(), name);
            return property?.GetValue(instance, null);
        }

        public static int CountInboundMarkedMenAircraft(Map map)
        {
            EnsureInitialized();
            Assembly assembly = GetVehicleFrameworkAssembly();
            if (assembly == null)
            {
                return 0;
            }

            Type arrivingSkyfallerType = assembly.GetType("Vehicles.VehicleSkyfaller_Arriving");
            if (arrivingSkyfallerType == null)
            {
                LogRaidLookupFailure("Vehicle Framework's arriving aircraft skyfaller type could not be found while checking raid capacity.");
                return 0;
            }

            FieldInfo vehicleField = AccessTools.Field(arrivingSkyfallerType, "vehicle");
            if (vehicleField == null)
            {
                LogRaidLookupFailure("Vehicle Framework's arriving aircraft skyfaller vehicle field could not be found while checking raid capacity.");
                return 0;
            }

            List<Thing> allThings = map?.listerThings?.AllThings;
            if (allThings == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < allThings.Count; i++)
            {
                Thing thing = allThings[i];
                if (!arrivingSkyfallerType.IsInstanceOfType(thing))
                {
                    continue;
                }

                Pawn vehicle = vehicleField.GetValue(thing) as Pawn;
                if (vehicle == null
                    || vehicle.Destroyed
                    || vehicle.Spawned
                    || vehicle.Faction?.def != CADefOf.CrossedFaction)
                {
                    continue;
                }

                count++;
                foreach (Pawn passenger in GetVehiclePassengers(vehicle))
                {
                    if (passenger != null && !passenger.Destroyed && !passenger.Dead)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public static void KeepMarkedOneOnFoot(List<Pawn> raidPawns, Map map)
        {
            if (raidPawns == null || map == null)
            {
                return;
            }

            List<Pawn> spawnedVehicles = new List<Pawn>(raidPawns);
            foreach (Pawn vehicle in spawnedVehicles)
            {
                if (!IsVehiclePawn(vehicle) || !vehicle.Spawned || vehicle.Map != map)
                {
                    continue;
                }

                List<Pawn> passengers = new List<Pawn>(GetVehiclePassengers(vehicle));
                MethodInfo removePawn = AccessTools.Method(vehicle.GetType(), "RemovePawn", new[] { typeof(Pawn) });
                for (int i = 0; i < passengers.Count; i++)
                {
                    Pawn passenger = passengers[i];
                    if (passenger?.kindDef != CADefOf.MarkedMan)
                    {
                        continue;
                    }

                    if (!CellFinder.TryFindRandomCellNear(vehicle.Position, map, 3, cell =>
                        cell.InBounds(map)
                        && cell.Walkable(map)
                        && cell != vehicle.Position
                        && cell.GetFirstPawn(map) == null, out IntVec3 spawnCell))
                    {
                        Log.Warning("[The Marked Men] Could not find a safe place to disembark the Marked One from a raid vehicle.");
                        continue;
                    }

                    if (removePawn?.Invoke(vehicle, new object[] { passenger }) is bool removed && removed)
                    {
                        GenSpawn.Spawn(passenger, spawnCell, map);
                        raidPawns.Add(passenger);
                    }
                }
            }
        }

        public static bool TrySpawnGroundRaidVehicles(
            Faction faction,
            float points,
            List<Pawn> availableRaidPawns,
            IncidentParms parms,
            out List<Pawn> spawnedVehicles,
            out string failureReason,
            int requestedVehicleCountOverride = -1,
            int minimumCrewPawnsRemaining = MinimumGroundRaidPawns,
            RaidVehicleSelectionGroup selectionGroup = RaidVehicleSelectionGroup.Land)
        {
            EnsureInitialized();
            spawnedVehicles = new List<Pawn>();
            failureReason = null;
            Map map = parms?.target as Map;
            if (faction == null || map == null || availableRaidPawns == null)
            {
                failureReason = "The faction, target map, or raid pawn list was missing.";
                return false;
            }

            List<object> eligibleDefs = GetEligibleRaidVehicleDefs(
                faction,
                points,
                parms.raidArrivalMode,
                GetVehicleFrameworkAssembly(),
                selectionGroup);
            int requestedVehicleCount = requestedVehicleCountOverride >= 0
                ? Mathf.Clamp(requestedVehicleCountOverride, 0, GetMaximumRaidVehicleCount())
                : GetGroundRaidVehicleCount(points);
            requestedVehicleCount = Mathf.Min(requestedVehicleCount, GetMaximumRaidVehicleCount());
            minimumCrewPawnsRemaining = Mathf.Max(MinimumGroundRaidPawns, minimumCrewPawnsRemaining);
            int existingVehicleCount = 0;
            for (int i = 0; i < availableRaidPawns.Count; i++)
            {
                if (IsVehiclePawn(availableRaidPawns[i]))
                {
                    existingVehicleCount++;
                }
            }

            if (existingVehicleCount >= requestedVehicleCount && requestedVehicleCount > 0)
            {
                return true;
            }

            if (eligibleDefs.Count == 0 || requestedVehicleCount == 0)
            {
                failureReason = "No ground vehicles matched the faction's raid settings, points budget, or arrival restrictions.";
                return false;
            }

            if (CountAvailableVehicleCrewPawns(availableRaidPawns) <= minimumCrewPawnsRemaining)
            {
                failureReason = "There were not enough infantry pawns to crew a ground vehicle while preserving "
                    + minimumCrewPawnsRemaining + " infantry pawns.";
                return false;
            }

            int initialCount = eligibleDefs.Count;
            string lastFailure = "all eligible vehicles were rejected";
            while (spawnedVehicles.Count + existingVehicleCount < requestedVehicleCount
                && eligibleDefs.Count > 0
                && CountAvailableVehicleCrewPawns(availableRaidPawns) > minimumCrewPawnsRemaining)
            {
                int candidateIndex = Rand.Range(0, eligibleDefs.Count);
                object vehicleDef = eligibleDefs[candidateIndex];
                Pawn vehicle = null;
                Dictionary<Pawn, IntVec3> originalSpawnPositions = new Dictionary<Pawn, IntVec3>();
                try
                {
                    Type vehicleDefType = vehicleDef.GetType();
                    Type spawnerType = GetVehicleFrameworkAssembly()?.GetType("Vehicles.VehicleSpawner");
                    MethodInfo generateVehicle = spawnerType == null
                        ? null
                        : AccessTools.Method(spawnerType, "GenerateVehicle", new[] { vehicleDefType, typeof(Faction) });
                    if (generateVehicle == null)
                    {
                        lastFailure = "Vehicle Framework's vehicle generator could not be found";
                        eligibleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    vehicle = generateVehicle.Invoke(null, new[] { vehicleDef, faction }) as Pawn;
                    if (vehicle == null)
                    {
                        lastFailure = "Vehicle Framework did not generate " + vehicleDef;
                        eligibleDefs.RemoveAt(candidateIndex);
                        continue;
                    }
                    EnsureRaidVehicleFaction(vehicle, faction);

                    TryFillVehicleFuelAndAmmo(vehicle);

                    MethodInfo tryAddPawn = AccessTools.Method(vehicle.GetType(), "TryAddPawn", new[] { typeof(Pawn) });
                    PropertyInfo seatsAvailable = AccessTools.Property(vehicle.GetType(), "SeatsAvailable");
                    PropertyInfo hasEnoughOperators = AccessTools.Property(vehicle.GetType(), "HasEnoughOperators");
                    if (tryAddPawn == null || seatsAvailable == null || hasEnoughOperators == null)
                    {
                        lastFailure = "Vehicle Framework crew boarding APIs could not be found";
                        vehicle.Destroy(DestroyMode.Vanish);
                        eligibleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    AssignVehicleHandlingCrew(
                        vehicle,
                        availableRaidPawns,
                        originalSpawnPositions,
                        minimumCrewPawnsRemaining,
                        "Movement");
                    AssignVehicleHandlingCrew(
                        vehicle,
                        availableRaidPawns,
                        originalSpawnPositions,
                        minimumCrewPawnsRemaining,
                        "Turret");

                    int pawnIndex = 0;
                    while (CountAvailableVehicleCrewPawns(availableRaidPawns) > minimumCrewPawnsRemaining
                        && Convert.ToInt32(seatsAvailable.GetValue(vehicle, null)) > 0
                        && pawnIndex < availableRaidPawns.Count)
                    {
                        Pawn pawn = availableRaidPawns[pawnIndex];
                        if (!CanCrewRaidVehicle(pawn))
                        {
                            pawnIndex++;
                            continue;
                        }

                        if (pawn.Spawned)
                        {
                            originalSpawnPositions[pawn] = pawn.Position;
                        }

                        if (tryAddPawn.Invoke(vehicle, new object[] { pawn }) is bool added && added)
                        {
                            availableRaidPawns.RemoveAt(pawnIndex);
                        }
                        else
                        {
                            originalSpawnPositions.Remove(pawn);
                            pawnIndex++;
                        }
                    }

                    bool hasCrew = false;
                    foreach (Pawn _ in GetVehiclePassengers(vehicle))
                    {
                        hasCrew = true;
                        break;
                    }

                    if (!hasCrew
                        || hasEnoughOperators.GetValue(vehicle, null) is not bool operatorsSatisfied
                        || !operatorsSatisfied)
                    {
                        lastFailure = "the vehicle could not be crewed while preserving "
                            + minimumCrewPawnsRemaining + " infantry pawns";
                        RestoreGroundRaidCrew(vehicle, map, availableRaidPawns, originalSpawnPositions);
                        vehicle.Destroy(DestroyMode.Vanish);
                        eligibleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    if (!TrySpawnGroundRaidVehicle(vehicle, map, out string spawnFailure))
                    {
                        lastFailure = spawnFailure;
                        RestoreGroundRaidCrew(vehicle, map, availableRaidPawns, originalSpawnPositions);
                        vehicle.Destroy(DestroyMode.Vanish);
                        eligibleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    spawnedVehicles.Add(vehicle);
                    availableRaidPawns.Add(vehicle);
                }
                catch (Exception ex)
                {
                    lastFailure = "deployment of " + vehicleDef + " threw "
                        + ex.GetType().Name + ": " + ex.Message;
                    Log.Error("[The Marked Men] Ground raid vehicle deployment failed: " + lastFailure);
                    if (vehicle != null && !vehicle.Destroyed)
                    {
                        RestoreGroundRaidCrew(vehicle, map, availableRaidPawns, originalSpawnPositions);
                        vehicle.Destroy(DestroyMode.Vanish);
                    }
                    eligibleDefs.RemoveAt(candidateIndex);
                }
            }

            if (spawnedVehicles.Count > 0)
            {
                return true;
            }

            failureReason = "No eligible ground vehicle could be deployed after trying "
                + initialCount + " candidate(s): " + lastFailure + ".";
            return false;
        }

        private static int GetGroundRaidVehicleCount(float points)
        {
            float normalizedPoints = Mathf.Clamp(points, 3000f, 30000f);
            int configuredMaximum = Mathf.Clamp(TheMarkedMenMod.Settings?.maxRaidVehicles ?? MaximumVehiclesPerRaid, 1, MaximumVehiclesPerRaid);
            return Mathf.Clamp(
                1 + Mathf.FloorToInt((normalizedPoints - 3000f) * 9f / 27000f),
                1,
                Mathf.Min(configuredMaximum, MaximumVehiclesPerRaid));
        }

        private static List<object> GetEligibleRaidVehicleDefs(
            Faction faction,
            float points,
            PawnsArrivalModeDef arrivalMode,
            Assembly vehicleAssembly,
            RaidVehicleSelectionGroup selectionGroup)
        {
            if (vehicleAssembly == null) return new List<object>();

            Type vehicleDefType = vehicleAssembly.GetType(VehicleDefTypeFullName);
            if (vehicleDefType == null) return new List<object>();

            Type databaseType = typeof(DefDatabase<>).MakeGenericType(vehicleDefType);
            IEnumerable definitions = AccessTools.Property(databaseType, "AllDefsListForReading")
                ?.GetValue(null, null) as IEnumerable;
            if (definitions == null) return new List<object>();

            List<object> result = new List<object>();
            foreach (object vehicleDef in definitions)
            {
                if (vehicleDef == null) continue;

                if (string.Equals(
                    Convert.ToString(ReadVehicleMember(vehicleDef, "type")),
                    "Air",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                object enabled = ReadVehicleMember(vehicleDef, "enabled");
                if (enabled != null && (Convert.ToInt32(enabled) & 2) == 0)
                {
                    continue;
                }

                if (ReadVehicleMember(vehicleDef, "npcProperties") == null)
                {
                    continue;
                }

                object raidExtension = ReadVehicleMember(vehicleDef, "modExtensions");
                if (raidExtension == null) continue;

                Type raidExtensionType = vehicleAssembly.GetType(VehicleRaidExtensionTypeFullName);
                if (raidExtensionType == null) continue;

                object foundExtension = null;
                IEnumerable extensions = raidExtension as IEnumerable;
                if (extensions != null)
                {
                    foreach (object ext in extensions)
                    {
                        if (ext != null && ext.GetType() == raidExtensionType)
                        {
                            foundExtension = ext;
                            break;
                        }
                    }
                }

                if (foundExtension == null) continue;

                object arrivalModes = ReadVehicleMember(foundExtension, "arrivalModes");
                if (arrivalModes != null)
                {
                    IEnumerable modes = arrivalModes as IEnumerable;
                    bool hasMode = false;
                    if (modes != null)
                    {
                        foreach (object mode in modes)
                        {
                            if (mode != null && mode == arrivalMode)
                            {
                                hasMode = true;
                                break;
                            }
                        }
                    }
                    if (!hasMode) continue;
                }

                result.Add(vehicleDef);
            }

            return result;
        }

        private static bool TrySpawnGroundRaidVehicle(Pawn vehicle, Map map, out string failureReason)
        {
            failureReason = null;
            try
            {
                Type spawnerType = GetVehicleFrameworkAssembly()?.GetType("Vehicles.VehicleSpawner");
                if (spawnerType == null)
                {
                    failureReason = "Vehicle Framework's spawner type could not be found";
                    return false;
                }

                MethodInfo spawnVehicle = AccessTools.Method(spawnerType, "SpawnVehicle", new[] { vehicle.GetType(), typeof(Map), typeof(IntVec3), typeof(Rot4), typeof(Faction) });
                if (spawnVehicle == null)
                {
                    failureReason = "Vehicle Framework's SpawnVehicle method could not be found";
                    return false;
                }

                IntVec3 spawnCell;
                if (!CellFinder.TryFindRandomCellNear(map.Center, map, 10, c => c.Walkable(map) && c.GetFirstPawn(map) == null, out spawnCell))
                {
                    failureReason = "Could not find valid spawn cell for vehicle";
                    return false;
                }

                spawnVehicle.Invoke(null, new object[] { vehicle, map, spawnCell, Rot4.South, vehicle.Faction });
                return true;
            }
            catch (Exception ex)
            {
                failureReason = ex.Message;
                return false;
            }
        }

        public static bool HasEligibleAirborneRaidVehicle(
            Faction faction,
            float points,
            float budgetMultiplier = 1f,
            PawnsArrivalModeDef arrivalMode = null,
            RaidVehicleSelectionGroup selectionGroup = RaidVehicleSelectionGroup.Air)
        {
            EnsureInitialized();
            if (!IsVehicleFrameworkLoaded) return false;

            Type vehicleDefType = GetVehicleFrameworkAssembly()?.GetType(VehicleDefTypeFullName);
            if (vehicleDefType == null) return false;

            if (!CacheAirborneVehicleDefs(vehicleDefType)) return false;
            return _airborneVehicleDefs.Count > 0;
        }

        public static bool TrySpawnAirborneRaidVehicles(
            Faction faction,
            float points,
            Map map,
            List<Pawn> availableRaidPawns,
            float budgetMultiplier,
            int requestedVehicleCountParam,
            int minimumVehicleCount,
            out List<Pawn> spawnedVehicles,
            out string failureReason,
            PawnsArrivalModeDef arrivalMode = null,
            RaidVehicleSelectionGroup selectionGroup = RaidVehicleSelectionGroup.Air)
        {
            EnsureInitialized();
            spawnedVehicles = new List<Pawn>();
            failureReason = null;
            if (faction == null || map == null || availableRaidPawns == null)
            {
                failureReason = "The faction, target map, or raid pawn list was missing.";
                return false;
            }

            if (!IsVehicleFrameworkLoaded)
            {
                failureReason = "Vehicle Framework not loaded.";
                return false;
            }

            Type vehicleDefType = GetVehicleFrameworkAssembly()?.GetType(VehicleDefTypeFullName);
            if (vehicleDefType == null)
            {
                failureReason = "VehicleDef type not found in Vehicle Framework.";
                return false;
            }

            if (!CacheAirborneVehicleDefs(vehicleDefType) || _airborneVehicleDefs.Count == 0)
            {
                failureReason = "No eligible airborne vehicle defs found.";
                return false;
            }

            int requestedVehicleCount = requestedVehicleCountParam >= 0 ? requestedVehicleCountParam : GetRaidAssaultVehicleCount(points);
            int existingVehicleCount = 0;
            for (int i = 0; i < availableRaidPawns.Count; i++)
            {
                if (IsVehiclePawn(availableRaidPawns[i]))
                {
                    existingVehicleCount++;
                }
            }

            if (existingVehicleCount >= requestedVehicleCount && requestedVehicleCount > 0)
            {
                return true;
            }

            int reservedCrew = minimumVehicleCount;

            if (CountAvailableVehicleCrewPawns(availableRaidPawns) <= reservedCrew)
            {
                failureReason = "Not enough crew pawns for airborne vehicles.";
                return false;
            }

            int initialCount = _airborneVehicleDefs.Count;
            string lastFailure = "all eligible airborne vehicles were rejected";
            while (spawnedVehicles.Count + existingVehicleCount < requestedVehicleCount
                && _airborneVehicleDefs.Count > 0
                && CountAvailableVehicleCrewPawns(availableRaidPawns) > reservedCrew)
            {
                int candidateIndex = Rand.Range(0, _airborneVehicleDefs.Count);
                object vehicleDef = _airborneVehicleDefs[candidateIndex];
                Pawn vehicle = null;
                try
                {
                    Type spawnerType = GetVehicleFrameworkAssembly()?.GetType("Vehicles.VehicleSpawner");
                    MethodInfo generateVehicle = spawnerType == null
                        ? null
                        : AccessTools.Method(spawnerType, "GenerateVehicle", new[] { vehicleDefType, typeof(Faction) });
                    if (generateVehicle == null)
                    {
                        lastFailure = "Vehicle Framework's vehicle generator could not be found";
                        _airborneVehicleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    vehicle = generateVehicle.Invoke(null, new[] { vehicleDef, faction }) as Pawn;
                    if (vehicle == null)
                    {
                        lastFailure = "Vehicle Framework did not generate " + vehicleDef;
                        _airborneVehicleDefs.RemoveAt(candidateIndex);
                        continue;
                    }
                    EnsureRaidVehicleFaction(vehicle, faction);

                    TryFillVehicleFuelAndAmmo(vehicle);

                    MethodInfo tryAddPawn = AccessTools.Method(vehicle.GetType(), "TryAddPawn", new[] { typeof(Pawn) });
                    PropertyInfo seatsAvailable = AccessTools.Property(vehicle.GetType(), "SeatsAvailable");
                    PropertyInfo hasEnoughOperators = AccessTools.Property(vehicle.GetType(), "HasEnoughOperators");
                    if (tryAddPawn == null || seatsAvailable == null || hasEnoughOperators == null)
                    {
                        lastFailure = "Vehicle Framework crew boarding APIs could not be found";
                        vehicle.Destroy(DestroyMode.Vanish);
                        _airborneVehicleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    int pawnIndex = 0;
                    while (CountAvailableVehicleCrewPawns(availableRaidPawns) > reservedCrew
                        && Convert.ToInt32(seatsAvailable.GetValue(vehicle, null)) > 0
                        && pawnIndex < availableRaidPawns.Count)
                    {
                        Pawn pawn = availableRaidPawns[pawnIndex];
                        if (!CanCrewRaidVehicle(pawn))
                        {
                            pawnIndex++;
                            continue;
                        }

                        if (tryAddPawn.Invoke(vehicle, new object[] { pawn }) is bool added && added)
                        {
                            availableRaidPawns.RemoveAt(pawnIndex);
                        }
                        else
                        {
                            pawnIndex++;
                        }
                    }

                    bool hasCrew = false;
                    foreach (Pawn _ in GetVehiclePassengers(vehicle))
                    {
                        hasCrew = true;
                        break;
                    }

                    if (!hasCrew
                        || hasEnoughOperators.GetValue(vehicle, null) is not bool operatorsSatisfied
                        || !operatorsSatisfied)
                    {
                        lastFailure = "the airborne vehicle could not be crewed";
                        vehicle.Destroy(DestroyMode.Vanish);
                        _airborneVehicleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    if (!TrySpawnAirborneRaidVehicle(vehicle, map, out string spawnFailure))
                    {
                        lastFailure = spawnFailure;
                        vehicle.Destroy(DestroyMode.Vanish);
                        _airborneVehicleDefs.RemoveAt(candidateIndex);
                        continue;
                    }

                    spawnedVehicles.Add(vehicle);
                    availableRaidPawns.Add(vehicle);
                }
                catch (Exception ex)
                {
                    lastFailure = "deployment of " + vehicleDef + " threw "
                        + ex.GetType().Name + ": " + ex.Message;
                    Log.Error("[The Marked Men] Airborne raid vehicle deployment failed: " + lastFailure);
                    if (vehicle != null && !vehicle.Destroyed)
                    {
                        vehicle.Destroy(DestroyMode.Vanish);
                    }
                    _airborneVehicleDefs.RemoveAt(candidateIndex);
                }
            }

            if (spawnedVehicles.Count > 0)
            {
                return true;
            }

            failureReason = "No eligible airborne vehicle could be deployed after trying "
                + initialCount + " candidate(s): " + lastFailure + ".";
            return false;
        }

        private static bool TrySpawnAirborneRaidVehicle(Pawn vehicle, Map map, out string failureReason)
        {
            failureReason = null;
            try
            {
                Type spawnerType = GetVehicleFrameworkAssembly()?.GetType("Vehicles.VehicleSpawner");
                if (spawnerType == null)
                {
                    failureReason = "Vehicle Framework's spawner type could not be found";
                    return false;
                }

                MethodInfo spawnSkyfaller = AccessTools.Method(spawnerType, "SpawnSkyfaller", new[] { vehicle.GetType(), typeof(Map), typeof(IntVec3), typeof(Faction) });
                if (spawnSkyfaller == null)
                {
                    failureReason = "Vehicle Framework's SpawnSkyfaller method could not be found";
                    return false;
                }

                IntVec3 spawnCell;
                if (!CellFinder.TryFindRandomCellNear(map.Center, map, 10, c => c.Walkable(map) && c.GetFirstPawn(map) == null, out spawnCell))
                {
                    failureReason = "Could not find valid spawn cell for airborne vehicle";
                    return false;
                }

                spawnSkyfaller.Invoke(null, new object[] { vehicle, map, spawnCell, vehicle.Faction });
                return true;
            }
            catch (Exception ex)
            {
                failureReason = ex.Message;
                return false;
            }
        }

        public static void AbortAirborneRaidVehicle(Pawn vehicle)
        {
            if (vehicle == null || !IsVehiclePawn(vehicle)) return;

            try
            {
                object ignition = ReadMember(vehicle, "ignition");
                if (ignition != null)
                {
                    PropertyInfo drafted = AccessTools.Property(ignition.GetType(), "Drafted");
                    if (drafted?.CanRead == true && drafted.CanWrite == true)
                    {
                        if (drafted.GetValue(ignition, null) is bool isDrafted && isDrafted)
                        {
                            drafted.SetValue(ignition, false, null);
                        }
                    }
                }

                MethodInfo removePawn = AccessTools.Method(vehicle.GetType(), "RemovePawn", new[] { typeof(Pawn) });
                List<Pawn> passengers = new List<Pawn>(GetVehiclePassengers(vehicle));
                foreach (Pawn passenger in passengers)
                {
                    removePawn?.Invoke(vehicle, new object[] { passenger });
                }

                if (vehicle.Spawned)
                {
                    vehicle.Destroy(DestroyMode.Vanish);
                }
            }
            catch
            {
                // Ignore errors during abort
            }
        }

        public static void AttachLandedAirborneVehicle(object skyfaller)
        {
            // Stub - not implemented
        }

        public static bool TryAssignMarkedMenVehicleLord(Pawn vehicle, Faction faction)
        {
            if (vehicle == null || !IsVehiclePawn(vehicle)) return false;

            try
            {
                LordJob lordJob = new LordJob_CrossedVehicleAssault(faction);
                Lord lord = LordMaker.MakeNewLord(faction, lordJob, vehicle.Map);
                lord.AddPawn(vehicle);

                foreach (Pawn passenger in GetVehiclePassengers(vehicle))
                {
                    lord.AddPawn(passenger);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsInVehicle(Pawn pawn)
        {
            if (pawn == null) return false;
            return GetVehicleForPawn(pawn) != null;
        }

        public static dynamic GetVehicleForPawn(Pawn pawn)
        {
            if (pawn == null || !IsVehicleFrameworkLoaded) return null;

            Assembly assembly = GetVehicleFrameworkAssembly();
            if (assembly == null) return null;

            Type vehiclePawnType = assembly.GetType(VehiclePawnTypeFullName);
            if (vehiclePawnType == null) return null;

            // This would need Vehicle Framework's CompVehicle to check
            return null;
        }

        public static List<Pawn> GetVehiclePassengers(dynamic vehicle)
        {
            if (vehicle == null) return new List<Pawn>();

            Pawn pawn = vehicle as Pawn;
            if (pawn != null)
            {
                return new List<Pawn>(GetVehiclePassengers(pawn));
            }

            return new List<Pawn>();
        }

        public static bool CanInfectedRideVehicle(dynamic vehicle)
        {
            // Simplified - vehicles can carry infected
            return true;
        }

        public static void ApplyPatches(Harmony harmony)
        {
            // Apply Harmony patches
            try
            {
                harmony.PatchAll(typeof(TheMarkedMenVehicleFrameworkCompatibility).Assembly);
            }
            catch (Exception ex)
            {
                Log.Error("[The Marked Men] Failed to apply Vehicle Framework compatibility patches: " + ex.Message);
            }
        }

        public static void Patch_VehicleGotoNearestHostile(Pawn pawn, ref Job __result)
        {
            // Stub for Harmony patch
        }

        public static bool Patch_VehicleTurretTargetRequirements(
            object __0,
            IntVec3 __1,
            LocalTargetInfo __2,
            ref IntVec3 __3)
        {
            // Stub for Harmony patch
            return false;
        }

        public static bool Patch_VehiclePathTaskManagerRun(object __instance)
        {
            // Stub for Harmony patch
            return true;
        }

        public static void Patch_VehicleSkyfallerFinalizeLanding(object __instance)
        {
            // Stub for Harmony patch
        }

        public static void Patch_VehicleDisembarkPawn(object __instance, Pawn pawn)
        {
            // Stub for Harmony patch
        }

        public static void Patch_VehicleGetGizmos(dynamic __instance, ref IEnumerable<Gizmo> __result)
        {
            // Stub for Harmony patch
        }

        public static bool Patch_VehicleOrderValidity(object __0, ref bool __result)
        {
            // Stub for Harmony patch
            return true;
        }

        public static void Patch_VehicleTakeDamage(dynamic __instance, DamageInfo dinfo)
        {
            // Stub for Harmony patch
        }

        public static void TryFillVehicleFuelAndAmmo(Pawn vehicle)
        {
            try
            {
                if (vehicle == null) return;

                PropertyInfo fuelComp = AccessTools.Property(vehicle.GetType(), "Fuel");
                if (fuelComp != null)
                {
                    object fuel = fuelComp.GetValue(vehicle, null);
                    if (fuel != null)
                    {
                        PropertyInfo curFuel = AccessTools.Property(fuel.GetType(), "CurFuel");
                        PropertyInfo maxFuel = AccessTools.Property(fuel.GetType(), "MaxFuel");
                        if (curFuel?.CanWrite == true && maxFuel?.CanRead == true)
                        {
                            curFuel.SetValue(fuel, maxFuel.GetValue(fuel, null), null);
                        }
                    }
                }

                PropertyInfo ammoComp = AccessTools.Property(vehicle.GetType(), "Ammo");
                if (ammoComp != null)
                {
                    object ammo = ammoComp.GetValue(vehicle, null);
                    if (ammo != null)
                    {
                        PropertyInfo curAmmo = AccessTools.Property(ammo.GetType(), "CurAmmo");
                        PropertyInfo maxAmmo = AccessTools.Property(ammo.GetType(), "MaxAmmo");
                        if (curAmmo?.CanWrite == true && maxAmmo?.CanRead == true)
                        {
                            curAmmo.SetValue(ammo, maxAmmo.GetValue(ammo, null), null);
                        }
                    }
                }
            }
            catch
            {
                // Ignore errors
            }
        }

        private static void LogVehicleControlApiFailure(string reason)
        {
            if (_vehicleControlApiFailureLogged) return;

            _vehicleControlApiFailureLogged = true;
            Log.Warning("[The Marked Men] " + reason);
        }

        private static void LogRaidLookupFailure(string reason)
        {
            if (_raidLookupFailureLogged) return;

            _raidLookupFailureLogged = true;
            Log.Warning("[The Marked Men] " + reason);
        }

        private static void LogVehiclePathingApiFailure(string reason)
        {
            if (_vehiclePathingApiFailureLogged) return;

            _vehiclePathingApiFailureLogged = true;
            Log.Warning("[The Marked Men] " + reason);
        }

        public static void TryDisembarkRaidPassengers(Pawn vehicle, float landRange, float airborneRange)
        {
            if (vehicle == null || !IsVehiclePawn(vehicle)) return;

            try
            {
                List<Pawn> passengers = new List<Pawn>(GetVehiclePassengers(vehicle));
                if (passengers.Count == 0) return;

                Map map = vehicle.Map;
                if (map == null) return;

                MethodInfo removePawn = AccessTools.Method(vehicle.GetType(), "RemovePawn", new[] { typeof(Pawn) });
                if (removePawn == null) return;

                // Check if this is an airborne vehicle (has flying component)
                bool airborne = vehicle.AllComps != null && vehicle.AllComps.Any(comp =>
                    comp?.GetType().Name.IndexOf("Flying", StringComparison.OrdinalIgnoreCase) >= 0
                    || comp?.GetType().Name.IndexOf("Air", StringComparison.OrdinalIgnoreCase) >= 0);
                float range = airborne ? airborneRange : landRange;
                if (range <= 0) range = 10f;

                foreach (Pawn passenger in passengers)
                {
                    if (passenger == null || passenger.Destroyed || passenger.Dead) continue;

                    IntVec3 spawnCell;
                    if (!CellFinder.TryFindRandomCellNear(vehicle.Position, map, (int)range, c =>
                        c.InBounds(map)
                        && c.Walkable(map)
                        && c.GetFirstPawn(map) == null, out spawnCell))
                    {
                        continue;
                    }

                    if (removePawn.Invoke(vehicle, new object[] { passenger }) is bool removed && removed)
                    {
                        GenSpawn.Spawn(passenger, spawnCell, map);
                    }
                }
            }
            catch
            {
                // Ignore errors
            }
        }
    }
}