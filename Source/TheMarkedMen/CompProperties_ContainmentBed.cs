using Verse;

namespace TheMarkedMen
{
    public class CompProperties_ContainmentBed : CompProperties
    {
        public CompProperties_ContainmentBed()
        {
            compClass = typeof(Comp_ContainmentBed);
        }
    }

    // Marker comp: identifies a containment bed so the assignment patch and
    // IsContained checks can find it. No behavior of its own.
    public class Comp_ContainmentBed : ThingComp
    {
    }
}
