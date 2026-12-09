using RimWorld;
using Verse;

namespace TheMarkedMen
{
    // Building class for restraint posts that destroys itself
    // when Capture Expansion is enabled.
    public class Building_RestraintPost : Building
    {
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            // If CE is enabled and this is a fresh spawn (not loading), destroy this building
            // to prevent it from existing in the world when CE is active.
            if (!respawningAfterLoad && Comp_RestraintPost.IsCEEnabled)
            {
                Log.Message("[The Marked Men] Capture Expansion detected. Destroying restraint post on spawn.");
                this.Destroy(DestroyMode.Vanish);
            }
        }
    }
}