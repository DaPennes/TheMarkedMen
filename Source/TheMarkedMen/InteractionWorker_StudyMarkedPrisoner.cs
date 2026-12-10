using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Custom interaction worker for the study interaction so we can patch it
    // and access the interaction def via .def (available on derived classes).
    public class InteractionWorker_StudyMarkedPrisoner : InteractionWorker
    {
        // No custom behavior needed - base Interacted handles the social log and XP.
        // The derived class gives us a patch target with .def.
    }
}