using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws each checkpoint gate of the track as a thin see-through panel, for the editor.
    /// </summary>
    public class CheckpointRenderer
    {
        private const float GateOpacity = 0.15f;
        /// <summary>
        /// Half the thickness the panels are drawn with, in simulation units.
        /// </summary>
        private const float DrawnHalfThickness = 50f;

        private readonly ShapeMesh BoxShape;
        private readonly TranslucentShapeDrawer GateDrawer;
        private readonly List<TriggerBox> ListGateBox;

        public CheckpointRenderer(GraphicsDevice GateGraphicsDevice, List<TrackCheckpoint> ListCheckpoint)
        {
            BoxShape = ShapeMesh.CreateUnitBox();
            GateDrawer = new TranslucentShapeDrawer(GateGraphicsDevice);
            ListGateBox = new List<TriggerBox>();

            foreach (TrackCheckpoint DrawnCheckpoint in ListCheckpoint)
            {
                System.Numerics.Vector3 HalfSize = new System.Numerics.Vector3(DrawnCheckpoint.HalfWidth, DrawnHalfThickness, DrawnCheckpoint.HalfHeight);
                ListGateBox.Add(new TriggerBox(DrawnCheckpoint.Center, DrawnCheckpoint.Across, DrawnCheckpoint.Direction, DrawnCheckpoint.Up, HalfSize));
            }
        }

        public void Draw(Matrix View, Matrix Projection)
        {
            GateDrawer.Begin(View, Projection);
            foreach (TriggerBox GateBox in ListGateBox)
            {
                GateDrawer.Draw(BoxShape, GateBox.WorldMatrix, Color.Gold, GateOpacity);
            }

            GateDrawer.End();
        }
    }
}
