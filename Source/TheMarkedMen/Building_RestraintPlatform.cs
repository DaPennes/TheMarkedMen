using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheMarkedMen
{
    /// <summary>
    /// Restraint platform building that holds a pawn in place with custom drawing.
    /// Based on Capture Expansion's Building_RestraintPlatform but standalone-compatible.
    /// Implements IThingHolderWithDrawnPawn for proper pawn rendering.
    /// </summary>
    public class Building_RestraintPlatform : Building, IThingHolder, IThingHolderWithDrawnPawn
    {
        private ThingOwner<Pawn> heldPawnOwner = new ThingOwner<Pawn>(null, false, LookMode.Deep);
        private RestraintExtension cachedRestraintExt;

        public ThingOwner<Pawn> HeldPawnOwner => heldPawnOwner;

        public RestraintExtension RestraintExtension => cachedRestraintExt ??= def.GetModExtension<RestraintExtension>();

        public PawnPosture HeldPawnPosture => RestraintExtension?.heldPawnPosture ?? PawnPosture.Standing;

        public Pawn HeldPawn
        {
            get
            {
                if (heldPawnOwner?.Count == 0) return null;
                return heldPawnOwner.InnerListForReading[0];
            }
        }

        public float HeldPawnBodyAngle
        {
            get
            {
                var ext = RestraintExtension;
                if (ext == null) return 0f;

                if (Rotation.IsHorizontal && !ext.usePlatformAngle)
                    return 0f;

                if (ext.fixedRotation != null)
                    return ext.fixedRotation.Value.AsAngle;

                return ext.faceRotation ? Rotation.AsAngle : Rotation.Opposite.AsAngle;
            }
        }

        public Rot4 HeldPawnRotation
        {
            get
            {
                var ext = RestraintExtension;
                if (ext == null) return Rotation;

                if (Rotation.IsHorizontal && !ext.usePlatformAngle)
                    return Rotation.Opposite;

                if (ext.fixedRotation != null)
                    return ext.fixedRotation.Value;

                if (!ext.faceRotation)
                    return Rotation.Opposite;

                return Rotation;
            }
        }

        public float HeldPawnDrawPos_Y => DrawPos.y + PawnDrawOffset.y;

        public Vector3 PawnDrawOffset
        {
            get => RestraintExtension?.PawnDrawOffsetFor(Rotation) ?? Vector3.zero;
        }

        public Building_RestraintPlatform()
        {
            heldPawnOwner = new ThingOwner<Pawn>(this, false, LookMode.Deep);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref heldPawnOwner, "heldPawnOwner", this);
        }

        public ThingOwner GetDirectlyHeldThings() => heldPawnOwner;

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            if (phase == DrawPhase.Draw)
            {
                DrawAt(drawLoc, flip);
            }

            Pawn heldPawn = HeldPawn;
            if (heldPawn != null && phase == DrawPhase.Draw)
            {
                try
                {
                    Vector3 vector = DrawPos + PawnDrawOffset;
                    heldPawn.Drawer?.renderer?.DynamicDrawPhaseAt(phase, vector, HeldPawnRotation, true);
                }
                catch
                {
                    // Ignore drawing errors (e.g., missing textures on Vulkan)
                }
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (def.drawerType == DrawerType.RealtimeOnly || !Spawned)
            {
                try
                {
                    Graphic?.Draw(drawLoc, flip ? Rotation.Opposite : Rotation, this, 0f);
                }
                catch
                {
                    // Ignore drawing errors (e.g., missing textures on Vulkan)
                }
            }
            try
            {
                SilhouetteUtility.DrawGraphicSilhouette(this, drawLoc);
            }
            catch
            {
                // Ignore silhouette errors
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            def.inspectorTabsResolved ??= new List<InspectTabBase>();

            if (HeldPawn != null)
            {
                HeldPawn.Position = Position;
            }
        }

        public void TryAcceptPawn(Pawn pawn)
        {
            if (pawn == null || HeldPawn != null) return;

            heldPawnOwner.TryAdd(pawn);
            pawn.Position = Position;
        }

        public Pawn ReleasePawn()
        {
            if (HeldPawn == null) return null;

            Pawn pawn = HeldPawn;
            heldPawnOwner.Remove(pawn);
            return pawn;
        }

        public bool CanAcceptPawn(Pawn pawn) => HeldPawn == null && pawn != null;
    }
}