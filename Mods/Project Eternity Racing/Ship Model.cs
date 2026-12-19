using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A ship's model built from its layout in the hull box of its physics, so that it is as long, wide and high as what collides.
    /// Each part's shares of the hull become simulation units here; a mirrored part is placed again with its side negated.
    /// Each nozzle part has a nozzle at the center of its back, for the engine flame. When the paint has a decal, each decal part has its decal mesh.
    /// </summary>
    public class ShipModel
    {
        public readonly List<ShipModelPart> ListPart;
        /// <summary>
        /// The decal meshes of the decal parts, placed as their parts.
        /// </summary>
        public readonly List<ShipModelPart> ListDecalPart;
        /// <summary>
        /// The back of each nozzle part in the hull's frame, in simulation units.
        /// </summary>
        public readonly List<Vector3> ListNozzle;
        /// <summary>
        /// In simulation units.
        /// </summary>
        public readonly float NozzleRadius;
        public readonly float HullLength;

        public ShipModel(PhysicsConstants Physics, ShipModelLayout Layout, ShipPaint Paint)
        {
            HullLength = Physics.HullLength;
            Vector3 HullSize = new Vector3(Physics.HullLength, Physics.HullWidth, Physics.HullHeight);
            ShapeMesh Cylinder = ShapeMesh.CreateUnitCylinder();
            ShapeMesh Cone = ShapeMesh.CreateUnitCone();
            ShapeMesh Box = ShapeMesh.CreateUnitBox();
            ShapeMesh Sphere = ShapeMesh.CreateUnitSphere();

            ListPart = new List<ShipModelPart>();
            ListDecalPart = new List<ShipModelPart>();
            ListNozzle = new List<Vector3>();
            NozzleRadius = Layout.NozzleRadius * Physics.HullWidth;

            foreach (ShipPartLayout ActivePartLayout in Layout.ListPart)
            {
                ShapeMesh PartShape = GetShape(ActivePartLayout.Shape, Cylinder, Cone, Box, Sphere);
                Vector3 Center = new Vector3(ActivePartLayout.CenterForward, ActivePartLayout.CenterSide, ActivePartLayout.CenterUp) * HullSize;
                Vector3 HalfSize = new Vector3(ActivePartLayout.HalfLength, ActivePartLayout.HalfWidth, ActivePartLayout.HalfHeight) * HullSize;

                ShapeMesh DecalShape = null;
                if (ActivePartLayout.HasDecal && Paint.HasDecal())
                {
                    DecalShape = PartShape.CreateDecalMesh(Paint.GetDecalScale(), Paint.GetDecalOffset());
                }

                AddPart(PartShape, DecalShape, Center, HalfSize, ActivePartLayout);
                if (ActivePartLayout.IsMirrored)
                {
                    AddPart(PartShape, DecalShape, new Vector3(Center.X, -Center.Y, Center.Z), HalfSize, ActivePartLayout);
                }
            }
        }

        /// <summary>
        /// Places a flame cone pointing back out of the nozzle, its length the given share of the hull's length.
        /// </summary>
        public Matrix GetFlamePlacement(Vector3 Nozzle, float FlameShare)
        {
            float FlameHalfLength = FlameShare * HullLength * 0.5f;
            return Matrix.CreateScale(FlameHalfLength, NozzleRadius, NozzleRadius) * Matrix.CreateRotationZ(MathHelper.Pi) * Matrix.CreateTranslation(Nozzle - Vector3.UnitX * FlameHalfLength);
        }

        /// <summary>
        /// A part without a decal has no decal shape.
        /// </summary>
        private void AddPart(ShapeMesh PartShape, ShapeMesh DecalShape, Vector3 Center, Vector3 HalfSize, ShipPartLayout PartLayout)
        {
            Matrix HullPlacement = Matrix.CreateScale(HalfSize) * Matrix.CreateTranslation(Center);
            ListPart.Add(new ShipModelPart(PartShape, HullPlacement, PartLayout.Paint));
            if (DecalShape != null)
            {
                ListDecalPart.Add(new ShipModelPart(DecalShape, HullPlacement, PartLayout.Paint));
            }

            if (PartLayout.HasNozzle)
            {
                ListNozzle.Add(Center - Vector3.UnitX * HalfSize.X);
            }
        }

        private static ShapeMesh GetShape(ShipPartLayout.Shapes Shape, ShapeMesh Cylinder, ShapeMesh Cone, ShapeMesh Box, ShapeMesh Sphere)
        {
            switch (Shape)
            {
                case ShipPartLayout.Shapes.Cylinder:
                    return Cylinder;

                case ShipPartLayout.Shapes.Cone:
                    return Cone;

                case ShipPartLayout.Shapes.Sphere:
                    return Sphere;

                default:
                    return Box;
            }
        }
    }
}
