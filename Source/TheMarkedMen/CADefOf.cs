using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TheMarkedMen
{
    public static class CADefOf
    {
        private static HediffDef crossVirus;
        private static HediffDef crossVirusImmunity;
        private static HediffDef crossedRash;
        private static HediffDef bloodRush;
        private static HediffDef commandAura;
        private static HediffDef panic;
        private static HediffDef psychicAura;
        private static ThoughtDef crossedSocialTerror;
        private static FactionDef crossedFaction;
        private static FactionDef butchersFaction;
        private static FactionDef brotherhoodFaction;
        private static FactionDef outcastFaction;
        private static InteractionDef crossedPredatoryTaunt;
        private static InteractionDef crossedFalseMercy;
        private static InteractionDef crossedPackLaughter;
        private static InteractionDef crossedInfectionGloat;
        private static InteractionDef crossedPrisonerHarassment;
        private static InteractionDef crossedWoundedMockery;
        private static InteractionDef crossedEscapeTaunt;
        private static InteractionDef crossedGroupCoordination;
        private static InteractionDef crossedCompanionMockery;
        private static InteractionDef crossedPackAnnouncement;
        private static PawnKindDef crossedCivilian;
        private static PawnKindDef crossedScout;

        
        public static InteractionDef CA_GeneralHostileStandoff;
        public static InteractionDef CA_GeneralThreateningTaunt;
        public static InteractionDef CA_GeneralDefiantInsult;
        public static InteractionDef CA_GeneralPrisonerSolidarity;
        public static InteractionDef CA_GeneralPrisonerSmallTalk;
        public static InteractionDef CA_GeneralPrisonerDefiance;
        public static InteractionDef CA_GeneralPrisonerResignation;
        public static InteractionDef CA_GeneralGuardEncouragement;
        public static InteractionDef CA_GeneralGuardIntimidation;
        public static InteractionDef CA_GeneralFriendlyGreeting;
        public static InteractionDef CA_GeneralCasualChat;
        public static InteractionDef CA_GeneralTenseStandoff;
        public static InteractionDef CA_GeneralColdShoulder;
        public static InteractionDef CA_GeneralNervousAvoidance;
        public static InteractionDef CA_GeneralAwkwardSilence;
        private static PawnKindDef crossedHunter;
        private static PawnKindDef crossedShooter;
        private static PawnKindDef crossedRaider;
        private static PawnKindDef crossedSoldier;
        private static PawnKindDef crossedBrute;
        private static PawnKindDef crossedPyromaniac;
        private static PawnKindDef crossedAlpha;
        private static PawnKindDef crossedWarlord;
        private static PawnKindDef markedMan;
        private static TattooDef crossedFaceTattoo;
        private static TattooDef crossedFaceTattooStage1;
        private static TattooDef crossedFaceTattooStage2;
        private static TattooDef crossedFaceTattooStage3;
        private static TattooDef crossedFaceTattooStage4;
        private static IncidentDef crossedRaid;
        private static IncidentDef crossedLandAssault;
        private static IncidentDef crossedAirborneAssault;
        private static IncidentDef crossedCombinedArmsAssault;
        private static IncidentDef crossedHorde;
        private static IncidentDef crossedProbe;
        private static IncidentDef crossedCaravanAmbush;
        private static ThinkTreeDef hunterThinkTree;
        private static ThinkTreeDef friendlyInfectedThinkTree;
        private static IncidentDef urbanAmbush;
        private static IncidentDef urbanSurvivor;
        private static XenotypeDef markedOne;
        private static StatDef markedVirusResistance;
        private static HediffDef killAnticipation;
        private static NeedDef markedBloodlustNeed;
        private static GeneDef markedBloodlustGene;
        private static GeneDef markedVirusResistanceGene;
        private static GeneDef markedVirusImmunityGene;
        private static ThoughtDef freshKillSatisfaction;
        private static ThoughtDef bloodthirstyCraving;
        private static ThoughtDef overwhelmingBloodlust;
        private static ThoughtDef predatorPatience;
        private static ThoughtDef witnessedCrossedTransformation;
        private static HediffDef restrained;
        private static HediffDef dormantMark;
        private static HediffDef crossedRampage;
        private static HediffDef crossedStrength;
        private static HediffDef warlordTier;
        private static HediffDef alphaTier;
        private static HediffDef markedTier;
        private static HediffDef elitePainResistance;
        private static IncidentDef lostSurvivor;
        private static ThoughtDef betrayedByColonist;
        private static ThoughtDef betrayedByColonistSocial;
        private static ThoughtDef lovedOneTurned;
        private static ThoughtDef suspiciousOfColonists;
        private static ThoughtDef mercifulKill;
        private static HediffDef markedTurned;
        private static HediffDef temporaryMarkedAlly;
        private static HediffDef scoutAdrenaline;
        private static HediffDef hunterFocus;
        private static HediffDef shooterRush;
        private static HediffDef raiderFury;
        private static HediffDef soldierDiscipline;
        private static HediffDef fireHunger;
        private static HediffDef warlordPresence;
        private static HediffDef victimRemorse;
        private static ThoughtDef rememberEverything;
        private static ResearchProjectDef markedVirusResearch;
        private static JobDef drawBloodJob;
        private static JobDef injectCureJob;
        private static JobDef restrainToPostJob;
        private static ThingDef syringe;
        private static ThingDef cureSyringe;
        private static HediffDef curePending;
        private static RulePackDef crossedSpeechPredatory;
        private static RulePackDef crossedSpeechFalseMercy;
        private static RulePackDef crossedSpeechPackLaughter;
        private static RulePackDef crossedSpeechInfection;
        private static RulePackDef crossedSpeechCombatTauntGeneral;
        private static RulePackDef crossedSpeechCombatTauntShooter;
        private static RulePackDef crossedSpeechCombatTauntBrute;
        private static RulePackDef crossedSpeechPrisonerHarassment;
        private static RulePackDef crossedSpeechWoundedMockery;
        private static RulePackDef crossedSpeechEscapeTaunt;
        private static RulePackDef crossedSpeechGroupCoordination;
        private static RulePackDef crossedSpeechInfectionCelebration;
        private static RulePackDef crossedSpeechCompanionMockery;
        private static RulePackDef crossedSpeechPackAnnouncement;

        public static HediffDef CrossVirus => crossVirus ?? (crossVirus = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CrossVirus"));

        public static RulePackDef CA_CrossedSpeechPredatory => crossedSpeechPredatory ?? (crossedSpeechPredatory = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechPredatory"));
        public static RulePackDef CA_CrossedSpeechFalseMercy => crossedSpeechFalseMercy ?? (crossedSpeechFalseMercy = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechFalseMercy"));
        public static RulePackDef CA_CrossedSpeechPackLaughter => crossedSpeechPackLaughter ?? (crossedSpeechPackLaughter = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechPackLaughter"));
        public static RulePackDef CA_CrossedSpeechInfection => crossedSpeechInfection ?? (crossedSpeechInfection = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechInfection"));
        public static RulePackDef CA_CrossedSpeechCombatTauntGeneral => crossedSpeechCombatTauntGeneral ?? (crossedSpeechCombatTauntGeneral = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechCombatTaunt_General"));
        public static RulePackDef CA_CrossedSpeechCombatTauntShooter => crossedSpeechCombatTauntShooter ?? (crossedSpeechCombatTauntShooter = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechCombatTaunt_Shooter"));
        public static RulePackDef CA_CrossedSpeechCombatTauntBrute => crossedSpeechCombatTauntBrute ?? (crossedSpeechCombatTauntBrute = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechCombatTaunt_Brute"));
        public static RulePackDef CA_CrossedSpeechPrisonerHarassment => crossedSpeechPrisonerHarassment ?? (crossedSpeechPrisonerHarassment = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechPrisonerHarassment"));
        public static RulePackDef CA_CrossedSpeechWoundedMockery => crossedSpeechWoundedMockery ?? (crossedSpeechWoundedMockery = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechWoundedMockery"));
        public static RulePackDef CA_CrossedSpeechEscapeTaunt => crossedSpeechEscapeTaunt ?? (crossedSpeechEscapeTaunt = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechEscapeTaunt"));
        public static RulePackDef CA_CrossedSpeechGroupCoordination => crossedSpeechGroupCoordination ?? (crossedSpeechGroupCoordination = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechGroupCoordination"));
        public static RulePackDef CA_CrossedSpeechInfectionCelebration => crossedSpeechInfectionCelebration ?? (crossedSpeechInfectionCelebration = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechInfectionCelebration"));
        public static RulePackDef CA_CrossedSpeechCompanionMockery => crossedSpeechCompanionMockery ?? (crossedSpeechCompanionMockery = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechCompanionMockery"));
        public static RulePackDef CA_CrossedSpeechPackAnnouncement => crossedSpeechPackAnnouncement ?? (crossedSpeechPackAnnouncement = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechPackAnnouncement"));
        public static HediffDef CrossVirusImmunity => crossVirusImmunity ?? (crossVirusImmunity = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CrossVirusImmunity"));
        public static HediffDef CrossedRash => crossedRash ?? (crossedRash = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CrossedRash"));
        public static HediffDef BloodRush => bloodRush ?? (bloodRush = DefDatabase<HediffDef>.GetNamedSilentFail("CA_BloodRush"));
        public static HediffDef CommandAura => commandAura ?? (commandAura = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CommandAura"));
        public static HediffDef Panic => panic ?? (panic = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CrossedPanic"));
        public static HediffDef PsychicAura => psychicAura ?? (psychicAura = DefDatabase<HediffDef>.GetNamedSilentFail("CA_PsychicAura"));
        public static ThoughtDef CrossedSocialTerror => crossedSocialTerror ?? (crossedSocialTerror = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_CrossedSocialTerror"));
        private static RulePackDef crossedSpeechCorpseDefilement;
        private static InteractionDef crossedCorpseDefilement;
        private static ThoughtDef markedRaidTrauma;
        private static ThoughtDef markedRaidTraumaSevere;
        private static ThoughtDef markedRaidTraumaDevastating;
        private static ThoughtDef markedGriefLovedOne;
        private static ThoughtDef markedGriefFellowLost;
        private static ThoughtDef markedKilledByTheMarked;
        private static ThoughtDef markedWitnessedDefilement;

        public static ThoughtDef CA_WitnessedCrossedTransformation => witnessedCrossedTransformation ?? (witnessedCrossedTransformation = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_WitnessedCrossedTransformation"));
        public static FactionDef CrossedFaction => crossedFaction ?? (crossedFaction = DefDatabase<FactionDef>.GetNamedSilentFail("CA_CrossedFaction"));
        public static FactionDef ButchersFaction => butchersFaction ?? (butchersFaction = DefDatabase<FactionDef>.GetNamedSilentFail("TheButchersFaction"));
        public static FactionDef BrotherhoodFaction => brotherhoodFaction ?? (brotherhoodFaction = DefDatabase<FactionDef>.GetNamedSilentFail("TheBrotherhoodFaction"));
        public static FactionDef OutcastFaction => outcastFaction ?? (outcastFaction = DefDatabase<FactionDef>.GetNamedSilentFail("TheOutcastFaction"));

        public static bool IsMarkedFactionDef(FactionDef def)
        {
            return def != null
                && (def == CrossedFaction
                    || def == ButchersFaction
                    || def == BrotherhoodFaction
                    || def == OutcastFaction);
        }

        public static bool IsHostileMarkedFactionDef(FactionDef def)
        {
            return def == CrossedFaction || def == ButchersFaction;
        }
        public static InteractionDef CrossedPredatoryTaunt => crossedPredatoryTaunt ?? (crossedPredatoryTaunt = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedPredatoryTaunt"));
        public static InteractionDef CrossedFalseMercy => crossedFalseMercy ?? (crossedFalseMercy = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedFalseMercy"));
        public static InteractionDef CrossedPackLaughter => crossedPackLaughter ?? (crossedPackLaughter = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedPackLaughter"));
        public static InteractionDef CrossedInfectionGloat => crossedInfectionGloat ?? (crossedInfectionGloat = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedInfectionGloat"));
        public static InteractionDef CrossedPrisonerHarassment => crossedPrisonerHarassment ?? (crossedPrisonerHarassment = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedPrisonerHarassment"));
        public static InteractionDef CrossedWoundedMockery => crossedWoundedMockery ?? (crossedWoundedMockery = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedWoundedMockery"));
        public static InteractionDef CrossedEscapeTaunt => crossedEscapeTaunt ?? (crossedEscapeTaunt = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedEscapeTaunt"));
        public static InteractionDef CrossedGroupCoordination => crossedGroupCoordination ?? (crossedGroupCoordination = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedGroupCoordination"));
        public static InteractionDef CrossedCompanionMockery => crossedCompanionMockery ?? (crossedCompanionMockery = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedCompanionMockery"));
        public static InteractionDef CrossedPackAnnouncement => crossedPackAnnouncement ?? (crossedPackAnnouncement = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedPackAnnouncement"));
        public static InteractionDef CrossedCorpseDefilement => crossedCorpseDefilement ?? (crossedCorpseDefilement = DefDatabase<InteractionDef>.GetNamedSilentFail("CA_CrossedCorpseDefilement"));
        public static PawnKindDef CrossedCivilian => crossedCivilian ?? (crossedCivilian = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedCivilian"));
        public static PawnKindDef CrossedScout => crossedScout ?? (crossedScout = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedScout"));
        public static PawnKindDef CrossedHunter => crossedHunter ?? (crossedHunter = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedHunter"));
        public static PawnKindDef CrossedShooter => crossedShooter ?? (crossedShooter = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedShooter"));
        public static PawnKindDef CrossedRaider => crossedRaider ?? (crossedRaider = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedRaider"));
        public static PawnKindDef CrossedSoldier => crossedSoldier ?? (crossedSoldier = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedSoldier"));
        public static PawnKindDef CrossedBrute => crossedBrute ?? (crossedBrute = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedBrute"));
        public static PawnKindDef CrossedPyromaniac => crossedPyromaniac ?? (crossedPyromaniac = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedPyromaniac"));
        public static PawnKindDef CrossedAlpha => crossedAlpha ?? (crossedAlpha = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedAlpha"));
        public static PawnKindDef CrossedWarlord => crossedWarlord ?? (crossedWarlord = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_CrossedWarlord"));
        public static PawnKindDef MarkedMan => markedMan ?? (markedMan = DefDatabase<PawnKindDef>.GetNamedSilentFail("CA_MarkedMan"));
        public static TattooDef CrossedFaceTattoo => crossedFaceTattoo ?? (crossedFaceTattoo = DefDatabase<TattooDef>.GetNamedSilentFail("CA_Face_CrossedRash"));
        public static TattooDef CrossedFaceTattooStage1 => crossedFaceTattooStage1 ?? (crossedFaceTattooStage1 = DefDatabase<TattooDef>.GetNamedSilentFail("CA_Face_CrossedRashStage1"));
        public static TattooDef CrossedFaceTattooStage2 => crossedFaceTattooStage2 ?? (crossedFaceTattooStage2 = DefDatabase<TattooDef>.GetNamedSilentFail("CA_Face_CrossedRashStage2"));
        public static TattooDef CrossedFaceTattooStage3 => crossedFaceTattooStage3 ?? (crossedFaceTattooStage3 = DefDatabase<TattooDef>.GetNamedSilentFail("CA_Face_CrossedRashStage3"));
        public static TattooDef CrossedFaceTattooStage4 => crossedFaceTattooStage4 ?? (crossedFaceTattooStage4 = DefDatabase<TattooDef>.GetNamedSilentFail("CA_Face_CrossedRashStage4"));
        public static IncidentDef CrossedRaid => crossedRaid ?? (crossedRaid = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedRaid"));
        public static IncidentDef CrossedLandAssault => crossedLandAssault ?? (crossedLandAssault = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedLandAssault"));
        public static IncidentDef CrossedAirborneAssault => crossedAirborneAssault ?? (crossedAirborneAssault = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedAirborneAssault"));
        public static IncidentDef CrossedCombinedArmsAssault => crossedCombinedArmsAssault ?? (crossedCombinedArmsAssault = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedCombinedArmsAssault"));
        public static IncidentDef CrossedHorde => crossedHorde ?? (crossedHorde = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedHorde"));
        public static IncidentDef CrossedProbe => crossedProbe ?? (crossedProbe = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedProbe"));
        public static IncidentDef CrossedCaravanAmbush => crossedCaravanAmbush ?? (crossedCaravanAmbush = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_CrossedCaravanAmbush"));
        public static IncidentDef UrbanAmbush => urbanAmbush ?? (urbanAmbush = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_UrbanAmbush"));
        public static IncidentDef UrbanSurvivor => urbanSurvivor ?? (urbanSurvivor = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_UrbanSurvivor"));
        public static XenotypeDef MarkedOne => markedOne ?? (markedOne = DefDatabase<XenotypeDef>.GetNamedSilentFail("CA_MarkedOne"));
        public static StatDef MarkedVirusResistance => markedVirusResistance ?? (markedVirusResistance = DefDatabase<StatDef>.GetNamedSilentFail("CA_MarkedVirusResistance"));
        public static GeneDef MarkedVirusResistanceGene => markedVirusResistanceGene ?? (markedVirusResistanceGene = DefDatabase<GeneDef>.GetNamedSilentFail("CA_MarkedVirusResistanceGene"));
        public static GeneDef MarkedVirusImmunityGene => markedVirusImmunityGene ?? (markedVirusImmunityGene = DefDatabase<GeneDef>.GetNamedSilentFail("CA_CrossVirusResistance"));
        public static HediffDef KillAnticipation => killAnticipation ?? (killAnticipation = DefDatabase<HediffDef>.GetNamedSilentFail("CA_KillAnticipation"));
        public static NeedDef MarkedBloodlustNeed => markedBloodlustNeed ?? (markedBloodlustNeed = DefDatabase<NeedDef>.GetNamedSilentFail("CA_MarkedBloodlustNeed"));
        public static GeneDef MarkedBloodlustGene => markedBloodlustGene ?? (markedBloodlustGene = DefDatabase<GeneDef>.GetNamedSilentFail("CA_MarkedBloodlustNeed"));
        public static ThoughtDef FreshKillSatisfaction => freshKillSatisfaction ?? (freshKillSatisfaction = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_FreshKillSatisfaction"));
        public static ThoughtDef BloodthirstyCraving => bloodthirstyCraving ?? (bloodthirstyCraving = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_BloodthirstyCraving"));
        public static ThoughtDef OverwhelmingBloodlust => overwhelmingBloodlust ?? (overwhelmingBloodlust = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_OverwhelmingBloodlust"));
        public static ThoughtDef PredatorPatience => predatorPatience ?? (predatorPatience = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_PredatorPatience"));
        public static HediffDef CA_Restrained => restrained ?? (restrained = DefDatabase<HediffDef>.GetNamedSilentFail("CA_Restrained"));
        public static HediffDef CA_DormantMark => dormantMark ?? (dormantMark = DefDatabase<HediffDef>.GetNamedSilentFail("CA_DormantMark"));
        public static HediffDef CrossedRampage => crossedRampage ?? (crossedRampage = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CrossedRampage"));
        public static HediffDef CrossedStrength => crossedStrength ?? (crossedStrength = DefDatabase<HediffDef>.GetNamedSilentFail("CA_CrossedStrength"));
        public static HediffDef WarlordTier => warlordTier ?? (warlordTier = DefDatabase<HediffDef>.GetNamedSilentFail("CA_WarlordTier"));
        public static HediffDef AlphaTier => alphaTier ?? (alphaTier = DefDatabase<HediffDef>.GetNamedSilentFail("CA_AlphaTier"));
        public static HediffDef MarkedTier => markedTier ?? (markedTier = DefDatabase<HediffDef>.GetNamedSilentFail("CA_MarkedTier"));
        public static HediffDef ElitePainResistance => elitePainResistance ?? (elitePainResistance = DefDatabase<HediffDef>.GetNamedSilentFail("CA_ElitePainResistance"));
        public static HediffDef MarkedTurned => markedTurned ?? (markedTurned = DefDatabase<HediffDef>.GetNamedSilentFail("CA_MarkedTurned"));
        public static HediffDef TemporaryMarkedAlly => temporaryMarkedAlly ?? (temporaryMarkedAlly = DefDatabase<HediffDef>.GetNamedSilentFail("CA_TemporaryMarkedAlly"));
        public static HediffDef ScoutAdrenaline => scoutAdrenaline ?? (scoutAdrenaline = DefDatabase<HediffDef>.GetNamedSilentFail("CA_ScoutAdrenaline"));
        public static HediffDef HunterFocus => hunterFocus ?? (hunterFocus = DefDatabase<HediffDef>.GetNamedSilentFail("CA_HunterFocus"));
        public static HediffDef ShooterRush => shooterRush ?? (shooterRush = DefDatabase<HediffDef>.GetNamedSilentFail("CA_ShooterRush"));
        public static HediffDef RaiderFury => raiderFury ?? (raiderFury = DefDatabase<HediffDef>.GetNamedSilentFail("CA_RaiderFury"));
        public static HediffDef SoldierDiscipline => soldierDiscipline ?? (soldierDiscipline = DefDatabase<HediffDef>.GetNamedSilentFail("CA_SoldierDiscipline"));
        public static HediffDef FireHunger => fireHunger ?? (fireHunger = DefDatabase<HediffDef>.GetNamedSilentFail("CA_FireHunger"));
        public static HediffDef WarlordPresence => warlordPresence ?? (warlordPresence = DefDatabase<HediffDef>.GetNamedSilentFail("CA_WarlordPresence"));
        public static HediffDef VictimRemorse => victimRemorse ?? (victimRemorse = DefDatabase<HediffDef>.GetNamedSilentFail("TheMarkedMen_VictimRemorse"));
        public static ThoughtDef RememberEverything => rememberEverything ?? (rememberEverything = DefDatabase<ThoughtDef>.GetNamedSilentFail("TheMarkedMen_IRememberEverything"));
        public static IncidentDef CA_LostSurvivor => lostSurvivor ?? (lostSurvivor = DefDatabase<IncidentDef>.GetNamedSilentFail("CA_LostSurvivor"));
        public static ThoughtDef CA_BetrayedByColonist => betrayedByColonist ?? (betrayedByColonist = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_BetrayedByColonist"));
        public static ThoughtDef CA_BetrayedByColonistSocial => betrayedByColonistSocial ?? (betrayedByColonistSocial = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_BetrayedByColonistSocial"));
        public static ThoughtDef CA_LovedOneTurned => lovedOneTurned ?? (lovedOneTurned = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_LovedOneTurned"));
        public static ThoughtDef CA_SuspiciousOfColonists => suspiciousOfColonists ?? (suspiciousOfColonists = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_SuspiciousOfColonists"));
        public static ThoughtDef CA_MercifulKill => mercifulKill ?? (mercifulKill = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MercifulKill"));
        public static ThoughtDef MarkedRaidTrauma => markedRaidTrauma ?? (markedRaidTrauma = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedRaidTrauma"));
        public static ThoughtDef MarkedRaidTraumaSevere => markedRaidTraumaSevere ?? (markedRaidTraumaSevere = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedRaidTraumaSevere"));
        public static ThoughtDef MarkedRaidTraumaDevastating => markedRaidTraumaDevastating ?? (markedRaidTraumaDevastating = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedRaidTraumaDevastating"));
        public static ThoughtDef MarkedGriefLovedOne => markedGriefLovedOne ?? (markedGriefLovedOne = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedGriefLovedOne"));
        public static ThoughtDef MarkedGriefFellowLost => markedGriefFellowLost ?? (markedGriefFellowLost = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedGriefFellowLost"));
        public static ThoughtDef MarkedKilledByTheMarked => markedKilledByTheMarked ?? (markedKilledByTheMarked = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedKilledByTheMarked"));
        public static ThoughtDef MarkedWitnessedDefilement => markedWitnessedDefilement ?? (markedWitnessedDefilement = DefDatabase<ThoughtDef>.GetNamedSilentFail("CA_MarkedWitnessedDefilement"));
        public static RulePackDef CA_CrossedSpeechCorpseDefilement => crossedSpeechCorpseDefilement ?? (crossedSpeechCorpseDefilement = DefDatabase<RulePackDef>.GetNamedSilentFail("CA_CrossedSpeechCorpseDefilement"));
        public static ThinkTreeDef HunterThinkTree => hunterThinkTree ?? (hunterThinkTree = DefDatabase<ThinkTreeDef>.GetNamedSilentFail("CA_HunterThinkTree"));

        public static ThinkTreeDef FriendlyInfectedThinkTree => friendlyInfectedThinkTree ?? (friendlyInfectedThinkTree = DefDatabase<ThinkTreeDef>.GetNamedSilentFail("CA_FriendlyInfectedThinkTree"));
        public static ResearchProjectDef MarkedVirusResearch => markedVirusResearch ?? (markedVirusResearch = DefDatabase<ResearchProjectDef>.GetNamedSilentFail("TheMarkedMen_MarkedVirusResearch"));
        public static JobDef DrawBloodJob => drawBloodJob ?? (drawBloodJob = DefDatabase<JobDef>.GetNamedSilentFail("TheMarkedMen_DrawBlood"));
        public static JobDef InjectCureJob => injectCureJob ?? (injectCureJob = DefDatabase<JobDef>.GetNamedSilentFail("TheMarkedMen_InjectCure"));
        public static JobDef RestrainToPostJob => restrainToPostJob ?? (restrainToPostJob = DefDatabase<JobDef>.GetNamedSilentFail("TheMarkedMen_RestrainToPost"));
        public static ThingDef Syringe => syringe ?? (syringe = DefDatabase<ThingDef>.GetNamedSilentFail("TheMarkedMen_Syringe"));
        public static ThingDef CureSyringe => cureSyringe ?? (cureSyringe = DefDatabase<ThingDef>.GetNamedSilentFail("TheMarkedMen_Cure_Syringe"));
        public static HediffDef CurePending => curePending ?? (curePending = DefDatabase<HediffDef>.GetNamedSilentFail("TheMarkedMen_CurePending"));

        public static bool IsCrossedFaceTattoo(TattooDef tattoo)
        {
            return tattoo != null
                && (tattoo == CrossedFaceTattoo
                    || tattoo == CrossedFaceTattooStage1
                    || tattoo == CrossedFaceTattooStage2
                    || tattoo == CrossedFaceTattooStage3
                    || tattoo == CrossedFaceTattooStage4);
        }
    }
}