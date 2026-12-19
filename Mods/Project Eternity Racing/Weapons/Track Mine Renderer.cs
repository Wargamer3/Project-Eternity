using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws each unexploded mine filling its box, a proxy mine as a sphere and an impact mine as a tank along the box's X axis,
    /// then each mine's blast as a see-through lit sphere over its radius that fades with the blast.
    /// </summary>
    public class TrackMineRenderer
    {
        /// <summary>
        /// Opacity of a blast's sphere when the blast is at full strength.
        /// </summary>
        private const float FullBlastOpacity = 0.4f;

        private readonly ShapeMesh SphereShape;
        private readonly ShapeMesh TankShape;
        private readonly SolidShapeDrawer MineDrawer;
        private readonly TranslucentShapeDrawer BlastDrawer;

        public TrackMineRenderer(GraphicsDevice MineGraphicsDevice)
        {
            SphereShape = ShapeMesh.CreateUnitSphere();
            TankShape = ShapeMesh.CreateUnitCylinder();
            MineDrawer = new SolidShapeDrawer(MineGraphicsDevice);
            BlastDrawer = new TranslucentShapeDrawer(MineGraphicsDevice);
        }

        public void Draw(List<RaceTrackMine> ListMine, Matrix View, Matrix Projection)
        {
            MineDrawer.Begin(View, Projection);
            foreach (RaceTrackMine DrawnMine in ListMine)
            {
                if (DrawnMine.IsExploded)
                {
                    continue;
                }

                if (DrawnMine.Settings.MineType == TrackMine.MineTypes.Proxy)
                {
                    MineDrawer.Draw(SphereShape, DrawnMine.Settings.WorldMatrix, Color.DarkSlateGray);
                }
                else
                {
                    MineDrawer.Draw(TankShape, DrawnMine.Settings.WorldMatrix, Color.DarkRed);
                }
            }

            MineDrawer.End();

            BlastDrawer.Begin(View, Projection);
            foreach (RaceTrackMine DrawnMine in ListMine)
            {
                if (DrawnMine.State == RaceTrackMine.MineStates.Exploding)
                {
                    System.Numerics.Vector3 WorldCenter = ShipSimulationSpace.ToWorldUnits(DrawnMine.BlastCenter);
                    float WorldRadius = DrawnMine.BlastRadius / ShipSimulationSpace.UnitsPerWorldUnit;
                    Matrix SphereWorld = Matrix.CreateScale(WorldRadius) * Matrix.CreateTranslation(WorldCenter.X, WorldCenter.Y, WorldCenter.Z);
                    BlastDrawer.Draw(SphereShape, SphereWorld, Color.Orange, DrawnMine.Opacity * FullBlastOpacity);
                }
            }

            BlastDrawer.End();
        }
    }
}
