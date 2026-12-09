using System;
using UnityEngine;
using Verse;
using RimWorld; // For PawnPosture

namespace TheMarkedMen
{
    /// <summary>
    /// DefModExtension for restraint platform pawn positioning.
    /// Provides detailed pawn positioning offsets and angles per rotation.
    /// Based on Capture Expansion's RestraintExtension concept.
    /// </summary>
    public class RestraintExtension : DefModExtension
    {
        // Pawn posture when held (Standing, Crawling, Laying, etc.)
        public PawnPosture heldPawnPosture = PawnPosture.Standing;

        // Whether the pawn faces the platform's rotation
        public bool faceRotation = true;

        // Whether to use the platform's angle for pawn rotation
        public bool usePlatformAngle = true;

        // Optional fixed rotation for the held pawn
        public Rot4? fixedRotation;

        // Pawn draw offsets per rotation (body center)
        public Vector3? pawnDrawOffsetNorth;
        public Vector3? pawnDrawOffsetEast;
        public Vector3? pawnDrawOffsetSouth;
        public Vector3? pawnDrawOffsetWest;

        // Head draw offsets per rotation
        public Vector3? headDrawOffsetNorth;
        public Vector3? headDrawOffsetEast;
        public Vector3? headDrawOffsetSouth;
        public Vector3? headDrawOffsetWest;

        // Body draw offsets per rotation
        public Vector3? bodyDrawOffsetNorth;
        public Vector3? bodyDrawOffsetEast;
        public Vector3? bodyDrawOffsetSouth;
        public Vector3? bodyDrawOffsetWest;

        // Angle offsets per rotation (degrees)
        public float? angleOffsetNorth;
        public float? angleOffsetEast;
        public float? angleOffsetSouth;
        public float? angleOffsetWest;

        // Crawling head north flag for crawling posture
        public bool crawlingHeadNorth;

        /// <summary>
        /// Gets the pawn draw offset for a given rotation.
        /// </summary>
        public Vector3 PawnDrawOffsetFor(Rot4 rot)
        {
            if (rot == Rot4.North && pawnDrawOffsetNorth != null) return pawnDrawOffsetNorth.Value;
            if (rot == Rot4.East && pawnDrawOffsetEast != null) return pawnDrawOffsetEast.Value;
            if (rot == Rot4.South && pawnDrawOffsetSouth != null) return pawnDrawOffsetSouth.Value;
            if (rot == Rot4.West && pawnDrawOffsetWest != null) return pawnDrawOffsetWest.Value;
            return Vector3.zero;
        }

        /// <summary>
        /// Gets the angle offset for a given rotation.
        /// </summary>
        public float AngleOffsetFor(Rot4 rot)
        {
            if (rot == Rot4.North && angleOffsetNorth != null) return angleOffsetNorth.Value;
            if (rot == Rot4.East && angleOffsetEast != null) return angleOffsetEast.Value;
            if (rot == Rot4.South && angleOffsetSouth != null) return angleOffsetSouth.Value;
            if (rot == Rot4.West && angleOffsetWest != null) return angleOffsetWest.Value;
            return 0f;
        }

        /// <summary>
        /// Gets the head draw offset for a given rotation.
        /// </summary>
        public Vector3 HeadDrawOffsetFor(Rot4 rot)
        {
            if (rot == Rot4.North && headDrawOffsetNorth != null) return headDrawOffsetNorth.Value;
            if (rot == Rot4.East && headDrawOffsetEast != null) return headDrawOffsetEast.Value;
            if (rot == Rot4.South && headDrawOffsetSouth != null) return headDrawOffsetSouth.Value;
            if (rot == Rot4.West && headDrawOffsetWest != null) return headDrawOffsetWest.Value;
            return Vector3.zero;
        }

        /// <summary>
        /// Gets the body draw offset for a given rotation.
        /// </summary>
        public Vector3 BodyDrawOffsetFor(Rot4 rot)
        {
            if (rot == Rot4.North && bodyDrawOffsetNorth != null) return bodyDrawOffsetNorth.Value;
            if (rot == Rot4.East && bodyDrawOffsetEast != null) return bodyDrawOffsetEast.Value;
            if (rot == Rot4.South && bodyDrawOffsetSouth != null) return bodyDrawOffsetSouth.Value;
            if (rot == Rot4.West && bodyDrawOffsetWest != null) return bodyDrawOffsetWest.Value;
            return Vector3.zero;
        }

        /// <summary>
        /// Gets the angle offset for a given rotation.
        /// </summary>
        public float AngleOffsetForDraw(Rot4 rot)
        {
            return AngleOffsetFor(rot);
        }
    }
}