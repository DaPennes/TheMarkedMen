using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace TheMarkedMen
{
    // Gradual research accrual: when a warden completes the "study contained
    // marked prisoner" interaction, grant points to TheMarkedMen_CrossContainmentStudies.
    // Targets the vanilla method used to add research progress — identified by
    // compile-time signature match against 1.6 refs.
    public static class TheMarkedMenStudyResearchPatches
    {
        // In 1.6, Find.ResearchManager.AddProgress(project, amount) is the public API.
        // We patch our custom interaction worker's Interacted method to detect study
        // completion and grant points via Find.ResearchManager.

        [HarmonyPatch(typeof(InteractionWorker_StudyMarkedPrisoner), nameof(InteractionWorker_StudyMarkedPrisoner.Interacted))]
        public static class Patch_StudyInteractionResearchGrant
        {
            public static void Postfix(InteractionWorker_StudyMarkedPrisoner __instance, Pawn initiator, Pawn recipient, ref bool __result)
            {
                TheMarkedMenSettings settings = TheMarkedMenMod.Settings;
                if (settings == null || !settings.studyLoopEnabled)
                {
                    return;
                }

                ResearchProjectDef project = CADefOf.CrossContainmentStudies;
                if (project == null || project.IsFinished)
                {
                    return;
                }

                // Verify initiator's current job is our study job
                Job curJob = initiator.jobs?.curJob;
                if (curJob?.def?.defName != "TheMarkedMen_StudyMarkedPrisoner")
                {
                    return;
                }

                // Grant fixed points per study completion
                const int StudyPointsPerCompletion = 40;

                Find.ResearchManager.AddProgress(project, StudyPointsPerCompletion);
            }
        }
    }
}