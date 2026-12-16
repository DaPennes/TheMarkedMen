using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    public static class CrossedTraumaUtility
    {
        private const int NoSightingTimeoutTicks = GenDate.TicksPerDay * 2;
        private static readonly Dictionary<int, TraumaSession> activeSessions = new Dictionary<int, TraumaSession>();

        private sealed class TraumaSession
        {
            public int mapID;
            public int infectedCount;
            public float points;
            public int colonistDeaths;
            public int colonistsDowned;
            public int lastSeenTick;
            public bool traumaGranted;

            public TraumaSession(int id)
            {
                mapID = id;
                lastSeenTick = Find.TickManager?.TicksGame ?? 0;
            }
        }

        public static void NotifyMarkedMenSeen(Map map, int count, float points)
        {
            if (map == null || !TheMarkedMenMod.Settings?.traumaMoodEnabled == true)
            {
                return;
            }

            int id = map.GetHashCode();
            if (!activeSessions.TryGetValue(id, out TraumaSession session))
            {
                session = new TraumaSession(id);
                activeSessions[id] = session;
            }

            session.lastSeenTick = Find.TickManager?.TicksGame ?? 0;
            session.infectedCount = Math.Max(session.infectedCount, count);
            session.points = Math.Max(session.points, points);
        }

        public static void NotifyCasualty(Map map)
        {
            if (map == null || !TheMarkedMenMod.Settings?.traumaMoodEnabled == true)
            {
                return;
            }

            int id = map.GetHashCode();
            if (activeSessions.TryGetValue(id, out TraumaSession session))
            {
                session.colonistDeaths++;
                session.colonistsDowned++;
            }
        }

        public static void NotifyColonistDowned(Map map)
        {
            if (map == null || !TheMarkedMenMod.Settings?.traumaMoodEnabled == true)
            {
                return;
            }

            int id = map.GetHashCode();
            if (activeSessions.TryGetValue(id, out TraumaSession session))
            {
                session.colonistsDowned++;
            }
        }

        public static void NotifyEncounterEnd(Map map)
        {
            if (map == null || !TheMarkedMenMod.Settings?.traumaMoodEnabled == true)
            {
                return;
            }

            int id = map.GetHashCode();
            if (!activeSessions.TryGetValue(id, out TraumaSession session))
            {
                return;
            }

            if (session.traumaGranted)
            {
                activeSessions.Remove(id);
                return;
            }

            ThoughtDef tierDef = PickTier(session);
            if (tierDef != null)
            {
                GrantTraumaToColonists(map, tierDef);
                session.traumaGranted = true;
            }

            activeSessions.Remove(id);
        }

        public static void CheckForStaleSessions(int currentTick)
        {
            if (!TheMarkedMenMod.Settings?.traumaMoodEnabled == true)
            {
                return;
            }

            List<int> stale = null;
            foreach (KeyValuePair<int, TraumaSession> pair in activeSessions)
            {
                if (currentTick - pair.Value.lastSeenTick >= NoSightingTimeoutTicks)
                {
                    if (stale == null) stale = new List<int>();
                    stale.Add(pair.Key);
                }
            }

            if (stale != null)
            {
                foreach (int id in stale)
                {
                    TraumaSession session = activeSessions[id];
                    ThoughtDef tierDef = PickTier(session);
                    if (tierDef != null && !session.traumaGranted)
                    {
                        Map map = Find.Maps.Find(m => m.GetHashCode() == id);
                        if (map != null)
                        {
                            GrantTraumaToColonists(map, tierDef);
                        }
                    }
                    activeSessions.Remove(id);
                }
            }
        }

        private static ThoughtDef PickTier(TraumaSession s)
        {
            if (s == null) return null;

            bool devastating = s.colonistDeaths > 0 || s.points >= 500f;
            if (devastating)
            {
                return CADefOf.MarkedRaidTraumaDevastating;
            }

            bool severe = s.colonistsDowned > 0 || s.infectedCount >= 6 || s.points >= 220f;
            if (severe)
            {
                return CADefOf.MarkedRaidTraumaSevere;
            }

            return CADefOf.MarkedRaidTrauma;
        }

        private static void GrantTraumaToColonists(Map map, ThoughtDef tierDef)
        {
            if (tierDef == null || map == null) return;

            IReadOnlyList<Pawn> colonists = map.mapPawns?.FreeColonistsSpawned;
            if (colonists == null) return;

            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn colonist = colonists[i];
                if (colonist == null || colonist.Dead || colonist.Downed || !colonist.Awake())
                {
                    continue;
                }

                var memories = colonist.needs?.mood?.thoughts?.memories;
                if (memories == null) continue;

                if (memories.GetFirstMemoryOfDef(tierDef) == null)
                {
                    memories.TryGainMemoryFast(tierDef);
                }
            }
        }
    }
}
