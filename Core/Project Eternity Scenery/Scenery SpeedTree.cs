using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A placement of a SpeedTree, named as its node. Its placement in Unreal's Z-up space is split as the original splits it: RotationOnly is
    /// the inverse of its rotation, which the shaders turn the tree's vertices by as Q.v, and PlacementToWorld is RotationOnly times the placement,
    /// the scale and translation left, which places them; the shaders then take them to the scenery's axes. TreeToScenery is the node's placement
    /// in the scenery. The level of detail comes from the camera's distance between LodNearDistance and LodFarDistance, or from LodLevelOverride
    /// kept between 0 and 1 when it is not -1. WindMatrixOffset shifts which wind matrices the tree's vertices follow. A part it does not draw is null.
    /// It is not drawn in a view whose camera is further than MaxDrawDistance from BoundsOrigin, the placed center of its model's box; 0 always draws it.
    /// </summary>
    public sealed class ScenerySpeedTree
    {
        /// <summary>
        /// The LodLevelOverride that lets the distance pick the level.
        /// </summary>
        private const float DistanceLevel = -1f;

        public readonly string Name;
        public readonly ScenerySpeedTreeModel Model;
        public readonly Matrix RotationOnly;
        public readonly Matrix PlacementToWorld;
        public readonly Matrix TreeToScenery;
        public readonly float LodNearDistance;
        public readonly float LodFarDistance;
        public readonly float LodLevelOverride;
        public readonly int WindMatrixOffset;
        public readonly Vector3 BoundsOrigin;
        public readonly float MaxDrawDistance;
        public ScenerySpeedTreePart Branches;
        public ScenerySpeedTreePart Fronds;
        public ScenerySpeedTreePart LeafCards;
        public ScenerySpeedTreePart MeshLeaves;
        public ScenerySpeedTreePart Billboards;

        public ScenerySpeedTree(string Name, ScenerySpeedTreeModel Model, Matrix RotationOnly, Matrix PlacementToWorld, Matrix TreeToScenery, float LodNearDistance,
            float LodFarDistance, float LodLevelOverride, int WindMatrixOffset, Vector3 BoundsOrigin, float MaxDrawDistance)
        {
            this.Name = Name;
            this.Model = Model;
            this.RotationOnly = RotationOnly;
            this.PlacementToWorld = PlacementToWorld;
            this.TreeToScenery = TreeToScenery;
            this.LodNearDistance = LodNearDistance;
            this.LodFarDistance = LodFarDistance;
            this.LodLevelOverride = LodLevelOverride;
            this.WindMatrixOffset = WindMatrixOffset;
            this.BoundsOrigin = BoundsOrigin;
            this.MaxDrawDistance = MaxDrawDistance;
        }

        /// <summary>
        /// Whether a camera at that place in the scenery's space is too far to draw the tree.
        /// </summary>
        public bool IsCulledFrom(Vector3 SceneryCameraPosition)
        {
            return MaxDrawDistance > 0f && Vector3.DistanceSquared(BoundsOrigin, SceneryCameraPosition) > MaxDrawDistance * MaxDrawDistance;
        }

        /// <summary>
        /// What the tree draws seen from a camera in Unreal's space: the level the distance from PlacementToWorld's translation gives, or the override.
        /// </summary>
        public SpeedTreeLodValues GetLodValues(Vector3 CameraPosition)
        {
            float Level = SpeedTreeLod.GetClampedLevel(LodLevelOverride);
            if (LodLevelOverride == DistanceLevel)
            {
                Vector3 TreePosition = PlacementToWorld.Translation;
                Level = SpeedTreeLod.GetLevel(ToNumerics(TreePosition), ToNumerics(CameraPosition), LodNearDistance, LodFarDistance);
            }

            return Model.GetLodValues(Level);
        }

        /// <summary>
        /// The billboard images seen along a camera's direction in Unreal's space, turned into the tree's own space as a row times RotationOnly.
        /// </summary>
        public List<SpeedTreeBillboardImage> GetBillboardImages(Vector3 CameraDirection)
        {
            return Model.GetBillboardImages(ToNumerics(Vector3.TransformNormal(CameraDirection, RotationOnly)));
        }

        private static System.Numerics.Vector3 ToNumerics(Vector3 Source)
        {
            return new System.Numerics.Vector3(Source.X, Source.Y, Source.Z);
        }
    }
}
