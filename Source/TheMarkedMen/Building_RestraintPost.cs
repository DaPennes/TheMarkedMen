using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Building class for restraint posts (crucifix / pole).
    // No longer destroys itself when Capture Expansion is enabled.
    public class Building_RestraintPost : Building
    {
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
        }
    }
}