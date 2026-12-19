using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws each water volume as its see-through lit pieces, so that the ships stay visible under the surface. A piece's mesh is made the first time it is drawn.
    /// </summary>
    public class WaterRenderer
    {
        private const float WaterOpacity = 0.45f;

        private readonly Dictionary<TriggerHull, ShapeMesh> DicMeshByHull;
        private readonly TranslucentShapeDrawer WaterDrawer;

        public WaterRenderer(GraphicsDevice WaterGraphicsDevice)
        {
            DicMeshByHull = new Dictionary<TriggerHull, ShapeMesh>();
            WaterDrawer = new TranslucentShapeDrawer(WaterGraphicsDevice);
        }

        public void Draw(List<WaterVolume> ListWaterVolume, Matrix View, Matrix Projection)
        {
            WaterDrawer.Begin(View, Projection);
            foreach (WaterVolume DrawnWaterVolume in ListWaterVolume)
            {
                foreach (TriggerHull DrawnHull in DrawnWaterVolume.ListHull)
                {
                    if (!DicMeshByHull.ContainsKey(DrawnHull))
                    {
                        DicMeshByHull.Add(DrawnHull, ShapeMesh.CreateConvexPiece(DrawnHull.ListWorldPoint, DrawnHull.ListFaceNormal, DrawnHull.ListFaceDistance));
                    }

                    WaterDrawer.Draw(DicMeshByHull[DrawnHull], Matrix.Identity, Color.SteelBlue, WaterOpacity);
                }
            }

            WaterDrawer.End();
        }
    }
}
