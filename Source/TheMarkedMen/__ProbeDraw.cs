using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheMarkedMen
{
    // Compile-probe: each candidate drawing API isolated so the compiler reports which exist.
    public class __ProbeDraw : ThingComp
    {
        private Mote _mote;

        public void P1_MoteMaker_ThrowStaticThing()
        {
            Mote m = MoteMaker.ThrowStaticThing(parent.DrawPos, parent.Map, parent.def);
            _mote = m;
        }

        public void P2_MoteMaker_ThrowStaticMote()
        {
            Mote m = MoteMaker.ThrowStaticMote(parent.DrawPos, parent.Map, 0.6f);
            _mote = m;
        }

        public void P3_MoteMaker_MakeStaticMote()
        {
            Mote m = MoteMaker.MakeStaticMote(parent.DrawPos, parent.Map, 0.6f);
            _mote = m;
        }

        public void P4_Mote_Members()
        {
            Mote m = _mote;
            m.graphic = null;
            m.ticksToLive = 100;
            m.parent = null;
            m.renderAtHeight = 0.6f;
            m.altitudeLayer = 0f;
        }

        public void P5_ThingDrawer_Graphic()
        {
            Building b = parent as Building;
            b.Drawer.graphic = null;
            b.Drawer.graphicClass = 0;
        }

        public void P6_PawnDrawerRenderer()
        {
            Pawn p = null;
            p.Drawer.renderer.SetAllGraphicsDirty();
        }

        public void P7_GraphicDatabase()
        {
            Graphic g = GraphicDatabase.Get<Graphic_Single>("Buildings/Pole_TMM");
        }

        public void P8_Graphic_Single_Ctor()
        {
            Texture2D tex = ContentFinder<Texture2D>.Get("Buildings/Pole_TMM", false);
            Graphic g = new Graphic_Single(tex, 1f, tex, -1, 0.01f);
        }

        public void P9_AccessTools()
        {
            var info = AccessTools.Property(typeof(Mote), "graphic");
            var meth = AccessTools.Method(typeof(MoteMaker), "ThrowStaticThing",
                new[] { typeof(Vector3), typeof(Map), typeof(ThingDef) });
        }
    }
}
