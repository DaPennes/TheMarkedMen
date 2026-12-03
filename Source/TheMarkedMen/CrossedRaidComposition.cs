using RimWorld;
using UnityEngine;
using Verse;
using System.Collections.Generic;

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
            threat = NormalizeThreat(points);
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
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
                List<PawnKindDef> candidates = new List<PawnKindDef>();
                if (CADefOf.MarkedMan != null) candidates.Add(CADefOf.MarkedMan);
                if (CADefOf.CrossedWarlord != null) candidates.Add(CADefOf.CrossedWarlord);
                if (CADefOf.CrossedAlpha != null && settings?.maximumAlphasPerRaid > 0) candidates.Add(CADefOf.CrossedAlpha);
                if (CADefOf.CrossedCivilian != null) candidates.Add(CADefOf.CrossedCivilian);
                if (CADefOf.CrossedScout != null) candidates.Add(CADefOf.CrossedScout);

                if (candidates.Count > 0)
                {
                    return candidates.RandomElement();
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

            if (role == CrossedRaidCompositionRole.Probe)
            {
                Add(ref selected, ref totalWeight, CADefOf.CrossedScout, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedScout, 5f) : W(5f, 6f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedHunter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedHunter, 4f) : W(3f, 5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedShooter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedShooter, 4f) : W(2f, 4f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedCivilian, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedCivilian, 4f) : W(3f, 2.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedPyromaniac, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedPyromaniac, 2f) : W(0.5f, 1.75f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedRaider, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedRaider, 2f) : W(0.5f, 1.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedSoldier, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedSoldier, 2f) : W(0.25f, 1f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedBrute, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedBrute, 2f) : W(0.35f, 1.25f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedAlpha, alphaAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedAlpha, 1f) : W(0.05f, 0.3f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.CrossedWarlord, warlordAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedWarlord, 0.5f) : W(0.01f, 0.08f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.MarkedMan, markedManAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.MarkedMan, 0.5f) : W(0.01f, 0.03f)) : 0f);
            }
            else if (role == CrossedRaidCompositionRole.Horde)
            {
                Add(ref selected, ref totalWeight, CADefOf.CrossedCivilian, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedCivilian, 6f) : W(14f, 7f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedScout, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedScout, 5f) : W(2f, 5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedHunter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedHunter, 5f) : W(3f, 7f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedShooter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedShooter, 5f) : W(2f, 5.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedRaider, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedRaider, 5f) : W(1.5f, 5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedSoldier, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedSoldier, 5f) : W(0.5f, 3.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedBrute, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedBrute, 5f) : W(1.5f, 5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedPyromaniac, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedPyromaniac, 5f) : W(2f, 4f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedAlpha, alphaAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedAlpha, 2f) : W(0.2f, 1.2f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.CrossedWarlord, warlordAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedWarlord, 1f) : W(0.05f, 0.5f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.MarkedMan, markedManAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.MarkedMan, 1f) : W(0.02f, 0.25f)) : 0f);
            }
            else if (role == CrossedRaidCompositionRole.Ambush)
            {
                Add(ref selected, ref totalWeight, CADefOf.CrossedCivilian, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedCivilian, 5f) : W(8f, 4f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedHunter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedHunter, 5f) : W(4f, 8f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedScout, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedScout, 5f) : W(3f, 5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedShooter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedShooter, 5f) : W(2f, 4.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedRaider, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedRaider, 5f) : W(2f, 4.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedSoldier, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedSoldier, 5f) : W(1f, 3f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedPyromaniac, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedPyromaniac, 5f) : W(1.5f, 3.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedBrute, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedBrute, 5f) : W(0.8f, 3f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedAlpha, alphaAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedAlpha, 2f) : W(0.1f, 0.7f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.CrossedWarlord, warlordAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedWarlord, 1f) : W(0.02f, 0.25f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.MarkedMan, markedManAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.MarkedMan, 1f) : W(0.01f, 0.1f)) : 0f);
            }
            else
            {
                Add(ref selected, ref totalWeight, CADefOf.CrossedCivilian, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedCivilian, 6f) : W(16f, 6f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedScout, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedScout, 5f) : W(3f, 6f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedHunter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedHunter, 5f) : W(3f, 6.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedShooter, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedShooter, 5f) : W(2.5f, 7f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedRaider, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedRaider, 5f) : W(2f, 6f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedSoldier, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedSoldier, 5f) : W(1f, 5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedBrute, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedBrute, 5f) : W(0.8f, 3.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedPyromaniac, randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedPyromaniac, 5f) : W(1f, 2.5f));
                Add(ref selected, ref totalWeight, CADefOf.CrossedAlpha, alphaAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedAlpha, 2f) : W(0.15f, 1.1f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.CrossedWarlord, warlordAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.CrossedWarlord, 1f) : W(0.03f, 0.45f)) : 0f);
                Add(ref selected, ref totalWeight, CADefOf.MarkedMan, markedManAllowed ? (randomize ? TheMarkedMenSettings.AdjustKindWeight(CADefOf.MarkedMan, 1f) : W(0.01f, 0.2f)) : 0f);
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

        private static float NormalizeThreat(float points)
        {
            TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
            float minimum = Mathf.Max(120f, settings?.minimumRaidPoints ?? 2000f);
            float maximum = Mathf.Max(minimum + 1f, settings?.maximumRaidPoints ?? 10000f);
            return Mathf.Clamp01((points - minimum) / (maximum - minimum));
        }
    }
}
