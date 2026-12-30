using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The furniture and the doors of one house, ready to be drawn into the maps of the sun.
    public sealed class HouseFurniture
    {
        // The house as it was when these were gathered.
        public readonly int Revision;
        private readonly List<FurnitureItem> ListFurniture;
        // Where each piece stood when it was last looked at.
        private readonly List<BoxVolume> ListBody;
        private readonly List<LightBlockerPiece> ListPiece;

        public HouseFurniture(LifeSimRenderResources Resources, Structure House)
        {
            Revision = House.Revision;
            ListFurniture = new List<FurnitureItem>();
            ListBody = new List<BoxVolume>();
            ListPiece = new List<LightBlockerPiece>();
            foreach (FurnitureItem ActiveFurniture in House.Furniture)
            {
                if (PlacedBoxDraw.StopsLight(ActiveFurniture))
                {
                    ListFurniture.Add(ActiveFurniture);
                    ListBody.Add(ActiveFurniture.VisibleBody());
                    ListPiece.Add(PlacedBoxDraw.CreateFurnitureBlocker(Resources, ActiveFurniture, Matrix.Identity));
                }
            }
        }

        // A door that swings casts its shadow where it is now.
        public void FollowMovedPieces(LifeSimRenderResources Resources)
        {
            for (int F = 0; F < ListFurniture.Count; F++)
            {
                BoxVolume Body = ListFurniture[F].VisibleBody();
                if (Body.Position != ListBody[F].Position || Body.Angle != ListBody[F].Angle)
                {
                    ListBody[F] = Body;
                    ListPiece[F] = PlacedBoxDraw.CreateFurnitureBlocker(Resources, ListFurniture[F], Matrix.Identity);
                }
            }
        }

        // ViewProjection starts from the frame of the house.
        public void DrawDepth(LifeSimRenderResources Resources, Effect Depth, Matrix ViewProjection)
        {
            BoundingFrustum Sight = new BoundingFrustum(ViewProjection);
            foreach (LightBlockerPiece ActivePiece in ListPiece)
            {
                ActivePiece.DrawDepth(Resources, Depth, ViewProjection, Sight);
            }
        }
    }
}
