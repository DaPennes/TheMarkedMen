using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace TheMarkedMen
{
    /// <summary>
    /// Restraint platform building that holds a pawn in place with custom drawing.
    /// Implements IThingHolderWithDrawnPawn for proper pawn rendering (standalone, no Anomaly DLC required).
    /// </summary>
    public class Building_RestraintPlatform : Building, IThingHolder, IThingHolderWithDrawnPawn
    {
        private ThingOwner<Pawn> innerContainer;
        private RestraintExtension cachedRestraintExt;
        private int nextDamageTick;

        public ThingOwner<Pawn> InnerContainer => innerContainer;

        public RestraintExtension RestraintExtension => cachedRestraintExt ??= def.GetModExtension<RestraintExtension>();

        public PawnPosture HeldPawnPosture => RestraintExtension?.heldPawnPosture ?? PawnPosture.Standing;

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

        public Pawn HeldPawn
        {
            get
            {
                if (innerContainer == null || innerContainer.Count == 0) return null;
                return innerContainer.InnerListForReading[0];
            }
        }

        public float HeldPawnDrawPos_Y => DrawPos.y + PawnDrawOffset.y;

        public Vector3 PawnDrawOffset
        {
            get => RestraintExtension?.PawnDrawOffsetFor(Rotation) ?? Vector3.zero;
        }

        public Building_RestraintPlatform()
        {
            innerContainer = new ThingOwner<Pawn>(this, false, LookMode.Deep);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            def.inspectorTabsResolved ??= new List<InspectTabBase>();

            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                if (HeldPawn != null)
                {
                    ReleasePawn();
                }
                return;
            }

            if (HeldPawn != null)
            {
                HeldPawn.Position = Position;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref innerContainer, "innerContainer", this);
            Scribe_Values.Look(ref nextDamageTick, "nextDamageTick", 0);

            if (innerContainer == null)
            {
                innerContainer = new ThingOwner<Pawn>(this, false, LookMode.Deep);
            }
        }

        protected override void Tick()
        {
            base.Tick();

            if (CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                if (HeldPawn != null)
                {
                    ReleasePawn();
                }
                return;
            }

            Pawn heldPawn = HeldPawn;
            if (heldPawn == null)
            {
                return;
            }

            if (heldPawn.Dead)
            {
                EjectContents();
                return;
            }

            CompProperties_RestraintPost props = def.GetCompProperties<CompProperties_RestraintPost>();
            if (props == null)
            {
                return;
            }

            int tick = Find.TickManager.TicksGame;
            if (tick >= nextDamageTick)
            {
                nextDamageTick = tick + props.intervalTicks;
                heldPawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, props.damagePerInterval, instigator: this));
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            EjectContents();
            base.DeSpawn(mode);
        }

        public void EjectContents()
        {
            if (innerContainer == null || innerContainer.Count == 0)
            {
                return;
            }

            if (Spawned && Map != null)
            {
                innerContainer.TryDropAll(Position, Map, ThingPlaceMode.Near);
            }
            else
            {
                innerContainer.Clear();
            }
        }

        public void TryAcceptPawn(Pawn pawn)
        {
            if (pawn == null || HeldPawn != null || CaptureExpansionIntegration.IsCaptureExpansionEnabled())
            {
                return;
            }

            if (pawn.Spawned)
            {
                pawn.DeSpawn(DestroyMode.Vanish);
            }

            if (!innerContainer.TryAddOrTransfer(pawn))
            {
                if (!pawn.Spawned && pawn.MapHeld == null)
                {
                    GenSpawn.Spawn(pawn, Position, Map, WipeMode.Vanish);
                }
                return;
            }

            pawn.Position = Position;
            if (pawn.jobs != null)
            {
                pawn.jobs.StopAll();
            }
            pawn.pather?.StopDead();

            nextDamageTick = Find.TickManager.TicksGame + (def.GetCompProperties<CompProperties_RestraintPost>()?.intervalTicks ?? 300);
        }

        public Pawn ReleasePawn()
        {
            Pawn pawn = HeldPawn;
            if (pawn == null)
            {
                return null;
            }

            innerContainer.Remove(pawn);

            if (Spawned && Map != null)
            {
                GenSpawn.Spawn(pawn, Position, Map, WipeMode.Vanish);
            }

            return pawn;
        }

        public bool CanAcceptPawn(Pawn pawn) =>
            !CaptureExpansionIntegration.IsCaptureExpansionEnabled() && HeldPawn == null && pawn != null;

        public ThingOwner GetDirectlyHeldThings() => innerContainer;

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
            if (heldPawn != null)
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
    }
}
