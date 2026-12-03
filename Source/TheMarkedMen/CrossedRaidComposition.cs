using RimWorld;
using UnityEngine;
using Verse;
using System.Collections.Generic;
using System;

namespace TheMarkedMen
{
    internal enum CrossedRaidCompositionRole
    {
        Warband,
        Horde,
        Probe,
        Ambush
    }

    internal sealed class CrossedRaidComposition
    {
        
        
        
        private readonly CrossedRaidCompositionRole role;
        private readonly float threat;
        private readonly int maxAlphas;
        private readonly int maxWarlords;
        private readonly int maxMarkedMen;
        private int alphas;
        private int warlords;
        private int markedMen;

        public CrossedRaidComposition(CrossedRaidCompositionRole role, float points)
        {
            this.role = role;
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            float minPoints = settings?.minimumRaidPoints ?? 2000f;
            float maxPoints = settings?.maximumRaidPoints ?? 10000f;
            threat = NormalizeThreat(points, minPoints, maxPoints);
            int configuredAlphas = Mathf.Clamp(settings?.maximumAlphasPerRaid ?? 2, 0, 99);


            maxAlphas = Mathf.Min(configuredAlphas, Mathf.Max(1, Mathf.RoundToInt(points / 1800f)));
            maxWarlords = Mathf.Clamp(Mathf.RoundToInt(points / 5000f), 1, 3);
            maxMarkedMen = role == CrossedRaidCompositionRole.Warband
                ? Mathf.Clamp(Mathf.RoundToInt(points / 3000f), 1, 4)
                : 1;
        }

        public static PawnKindDef PickWarbandLeader()
        {
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            bool randomize = TheMarkedMenSettings.RandomizeInfectedTypes;

            // When randomized, give all leader types equal chance
            if (randomize)
            {
                // Static array of candidate leader kinds; filter nulls inline
                PawnKindDef[] candidates = {
                    CADefOf.MarkedMan,
                    CADefOf.CrossedWarlord,
                    CADefOf.CrossedAlpha,
                    CADefOf.CrossedCivilian,
                    CADefOf.CrossedScout
                };

                // Count valid candidates
                int validCount = 0;
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (candidates[i] != null)
                    {
                        validCount++;
                    }
                }

                if (validCount > 0)
                {
                    // Pick random valid candidate
                    int pick = Rand.Range(0, validCount);
                    int idx = 0;
                    for (int i = 0; i < candidates.Length; i++)
                    {
                        if (candidates[i] != null)
                        {
                            if (idx == pick)
                            {
                                return candidates[i];
                            }
                            idx++;
                        }
                    }
                }
            }

            // Original weighted logic
            if (CADefOf.MarkedMan != null
                && (settings == null || settings.KindWeightMultiplier(CADefOf.MarkedMan) > 0f))
            {
                return CADefOf.MarkedMan;
            }
            if (CADefOf.CrossedWarlord != null
                && settings != null
                && settings.KindWeightMultiplier(CADefOf.CrossedWarlord) > 0f)
            {
                return CADefOf.CrossedWarlord;
            }
            if (CADefOf.CrossedAlpha != null
                && settings != null
                && settings.maximumAlphasPerRaid > 0
                && settings.KindWeightMultiplier(CADefOf.CrossedAlpha) > 0f)
            {
                return CADefOf.CrossedAlpha;
            }
            return CADefOf.CrossedCivilian ?? CADefOf.CrossedScout;
        }

        public void Register(PawnKindDef kind)
        {
            if (kind == CADefOf.CrossedAlpha)
            {
                alphas++;
            }
            else if (kind == CADefOf.CrossedWarlord)
            {
                warlords++;
            }
            else if (kind == CADefOf.MarkedMan)
            {
                markedMen++;
            }
        }

        // Data-driven weight definitions for each role
        // Format: (PawnKindDef kind, float randomizeWeight, float low, float high, Func<bool> capCheck)
        private struct WeightEntry
        {
            public PawnKindDef kind;
            public float randomizeWeight;
            public float low;
            public float high;
            public Func<bool> capCheck;
        }

        private static readonly WeightEntry[] ProbeWeights = {
            new() { kind = CADefOf.CrossedScout,      randomizeWeight = 5f, low = 5f,  high = 6f,   capCheck = () => true },
            new() { kind = CADefOf.CrossedHunter,     randomizeWeight = 4f, low = 3f,  high = 5f,   capCheck = () => true },
            new() { kind = CADefOf.CrossedShooter,    randomizeWeight = 4f, low = 2f,  high = 4f,   capCheck = () => true },
            new() { kind = CADefOf.CrossedCivilian,   randomizeWeight = 4f, low = 3f,  high = 2.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedPyromaniac, randomizeWeight = 2f, low = 0.5f, high = 1.75f, capCheck = () => true },
            new() { kind = CADefOf.CrossedRaider,     randomizeWeight = 2f, low = 0.5f, high = 1.5f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedSoldier,    randomizeWeight = 2f, low = 0.25f, high = 1f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedBrute,      randomizeWeight = 2f, low = 0.35f, high = 1.25f, capCheck = () => true },
            new() { kind = CADefOf.CrossedAlpha,      randomizeWeight = 1f, low = 0.05f, high = 0.3f, capCheck = () => false },
            new() { kind = CADefOf.CrossedWarlord,    randomizeWeight = 0.5f, low = 0.01f, high = 0.08f, capCheck = () => false },
            new() { kind = CADefOf.MarkedMan,         randomizeWeight = 0.5f, low = 0.01f, high = 0.03f, capCheck = () => false },
        };

        private static readonly WeightEntry[] HordeWeights = {
            new() { kind = CADefOf.CrossedCivilian,   randomizeWeight = 6f, low = 14f, high = 7f,   capCheck = () => true },
            new() { kind = CADefOf.CrossedScout,      randomizeWeight = 5f, low = 2f,  high = 5f,   capCheck = () => true },
            new() { kind = CADefOf.CrossedHunter,     randomizeWeight = 5f, low = 3f,  high = 7f,   capCheck = () => true },
            new() { kind = CADefOf.CrossedShooter,    randomizeWeight = 5f, low = 2f,  high = 5.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedRaider,     randomizeWeight = 5f, low = 1.5f, high = 5f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedSoldier,    randomizeWeight = 5f, low = 0.5f, high = 3.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedBrute,      randomizeWeight = 5f, low = 1.5f, high = 5f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedPyromaniac, randomizeWeight = 5f, low = 2f,  high = 4f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedAlpha,      randomizeWeight = 2f, low = 0.2f, high = 1.2f, capCheck = () => false },
            new() { kind = CADefOf.CrossedWarlord,    randomizeWeight = 1f, low = 0.05f, high = 0.5f, capCheck = () => false },
            new() { kind = CADefOf.MarkedMan,         randomizeWeight = 1f, low = 0.02f, high = 0.25f, capCheck = () => false },
        };

        private static readonly WeightEntry[] AmbushWeights = {
            new() { kind = CADefOf.CrossedCivilian,   randomizeWeight = 5f, low = 8f,  high = 4f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedHunter,     randomizeWeight = 5f, low = 4f,  high = 8f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedScout,      randomizeWeight = 5f, low = 3f,  high = 5f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedShooter,    randomizeWeight = 5f, low = 2f,  high = 4.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedRaider,     randomizeWeight = 5f, low = 2f,  high = 4.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedSoldier,    randomizeWeight = 5f, low = 1f,  high = 3f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedPyromaniac, randomizeWeight = 5f, low = 1.5f, high = 3.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedBrute,      randomizeWeight = 5f, low = 0.8f, high = 3f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedAlpha,      randomizeWeight = 2f, low = 0.1f, high = 0.7f, capCheck = () => false },
            new() { kind = CADefOf.CrossedWarlord,    randomizeWeight = 1f, low = 0.02f, high = 0.25f, capCheck = () => false },
            new() { kind = CADefOf.MarkedMan,         randomizeWeight = 1f, low = 0.01f, high = 0.1f, capCheck = () => false },
        };

        private static readonly WeightEntry[] WarbandWeights = {
            new() { kind = CADefOf.CrossedCivilian,   randomizeWeight = 6f, low = 16f, high = 6f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedScout,      randomizeWeight = 5f, low = 3f,  high = 6f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedHunter,     randomizeWeight = 5f, low = 3f,  high = 6.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedShooter,    randomizeWeight = 5f, low = 2.5f, high = 7f, capCheck = () => true },
            new() { kind = CADefOf.CrossedRaider,     randomizeWeight = 5f, low = 2f,  high = 6f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedSoldier,    randomizeWeight = 5f, low = 1f,  high = 5f,  capCheck = () => true },
            new() { kind = CADefOf.CrossedBrute,      randomizeWeight = 5f, low = 0.8f, high = 3.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedPyromaniac, randomizeWeight = 5f, low = 1f,  high = 2.5f, capCheck = () => true },
            new() { kind = CADefOf.CrossedAlpha,      randomizeWeight = 2f, low = 0.15f, high = 1.1f, capCheck = () => false },
            new() { kind = CADefOf.CrossedWarlord,    randomizeWeight = 1f, low = 0.03f, high = 0.45f, capCheck = () => false },
            new() { kind = CADefOf.MarkedMan,         randomizeWeight = 1f, low = 0.01f, high = 0.2f, capCheck = () => false },
        };

        public PawnKindDef Pick()
        {
            PawnKindDef selected = null;
            float totalWeight = 0f;
            bool alphaAllowed = alphas < maxAlphas;
            bool warlordAllowed = warlords < maxWarlords;
            bool markedManAllowed = markedMen < maxMarkedMen;

            // When randomization is enabled, flatten the weight curve so all eligible types
            // have a more even chance instead of being heavily skewed by threat level.
            bool randomize = TheMarkedMenSettings.RandomizeInfectedTypes;

            // Select the appropriate weight array for this role
            WeightEntry[] weights = role switch
            {
                CrossedRaidCompositionRole.Probe => ProbeWeights,
                CrossedRaidCompositionRole.Horde => HordeWeights,
                CrossedRaidCompositionRole.Ambush => AmbushWeights,
                _ => WarbandWeights
            };

            // Apply caps dynamically for elite types
            bool alphaCap = alphaAllowed;
            bool warlordCap = warlordAllowed;
            bool markedManCap = markedManAllowed;

            foreach (var entry in weights)
            {
                if (entry.kind == null)
                    continue;

                bool capPass = entry.capCheck();
                if (!capPass)
                {
                    // For elite types, check dynamic caps
                    if (entry.kind == CADefOf.CrossedAlpha) capPass = alphaAllowed;
                    else if (entry.kind == CADefOf.CrossedWarlord) capPass = warlordAllowed;
                    else if (entry.kind == CADefOf.MarkedMan) capPass = markedManAllowed;
                }

                if (!capPass)
                    continue;

                float weight = randomize
                    ? TheMarkedMenSettings.AdjustKindWeight(entry.kind, entry.randomizeWeight)
                    : Mathf.Lerp(entry.low, entry.high, threat);

                if (weight > 0f)
                {
                    Add(ref selected, ref totalWeight, entry.kind, weight);
                }
            }

            if (selected == null)
            {
                selected = role == CrossedRaidCompositionRole.Probe
                    ? CADefOf.CrossedScout ?? CADefOf.CrossedCivilian
                    : CADefOf.CrossedCivilian ?? CADefOf.CrossedScout;
            }

            Register(selected);
            return selected;
        }

        private float W(float low, float high)
        {
            return Mathf.Lerp(low, high, threat);
        }

        private static void Add(ref PawnKindDef selected, ref float totalWeight, PawnKindDef kind, float weight)
        {
            TheMarkedMenSettings.AddWeightedKind(ref selected, ref totalWeight, kind, weight);
        }

        private float NormalizeThreat(float points, float minPoints, float maxPoints)
        {
            float minimum = Mathf.Max(120f, minPoints);
            float maximum = Mathf.Max(minimum + 1f, maxPoints);
            return Mathf.Clamp01((points - minimum) / (maximum - minimum));
        }
    }
}
