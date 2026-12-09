using RimWorld;
using Verse;

namespace TheMarkedMen
{
    public class CompProperties_RestraintPost : CompProperties
    {
        public CompProperties_RestraintPost()
        {
            compClass = typeof(Comp_RestraintPost);
            bindRadius = 5;
            damagePerInterval = 0.3f;
            intervalTicks = 300;
        }

        // Maximum distance (cells) a pawn can be from the post to be restrained from the float menu.
        public int bindRadius = 5;

        // Damage dealt to the bound pawn each interval while restrained.
        public float damagePerInterval = 0.3f;

        // Game ticks between damage applications. 300 is the rare tick period.
        public int intervalTicks = 300;
    }
}
