using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The catalog entries that fit the slot of a placed piece, such as the other chairs of a chair or the other plaster of a wall
    // section. Furniture keeps its catalog page, kind and placement rule within a tenth of its size; walls, floors, roofs and beams
    // keep their use, span and rise. Doors, windows and stairs have no variants because their openings and leaves are fitted to them.
    static class MaterialVariants
    {
        const float SizeTolerance = .1f;
        const float SurfaceTolerance = .05f;

        // Fills the list with the furniture variants of the piece, its own entry included. It stays empty when the piece has none.
        public static void AddFurnitureVariants(FurnitureItem Piece, List<string> ListNames)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            if (Card == null || string.IsNullOrEmpty(Card.Model))
            {
                return;
            }
            foreach (CatalogItem Item in BuildCatalog.In(Card.Page))
            {
                if (Item == Card || (!string.IsNullOrEmpty(Item.Model) && Item.Kind == Card.Kind && Item.Rule == Card.Rule && HasSameSize(Item, Card)))
                {
                    ListNames.Add(Item.Name);
                }
            }
            if (ListNames.Count < 2)
            {
                ListNames.Clear();
            }
        }

        // Fills the list with the surface variants of the building piece, its own entry included. It stays empty when it has none.
        public static void AddBuildingVariants(BuildingItem Piece, List<string> ListNames)
        {
            SurfaceItem Card = GetSurface(Piece);
            if (Card == null || !HasVariants(Card.Use))
            {
                return;
            }
            foreach (SurfaceItem Item in WallCatalog.In(Card.Page))
            {
                if (Item == Card || (Item.Use == Card.Use && Item.ModelSize.X > 0f && HasSameSize(Item, Card)))
                {
                    ListNames.Add(Item.Name);
                }
            }
            if (ListNames.Count < 2)
            {
                ListNames.Clear();
            }
        }

        // The look of the furniture variant at the piece's pose, tilt, paint, light and sound.
        public static FurnitureItem MakeFurnitureVariant(FurnitureItem Live, string Name, MapInfo Chunk)
        {
            float Tile = MapCursor.TileOf(Chunk.MapMapContainer.ActiveMap);
            FurnitureItem Shape = BuildPlan.MakeFurniture(Name, Live.Position, Live.Floor, false, Tile);
            Shape.SetTransform(Live.Position, Live.Angle);
            Shape.Pitch = Live.Pitch;
            Shape.Roll = Live.Roll;
            Shape.Paint = Live.Paint;
            Shape.CopyEmitter(Live);
            return Shape;
        }

        // The look of the surface variant over the piece's body and paint.
        public static BuildingItem MakeBuildingVariant(BuildingItem Live, string Name)
        {
            BuildingItem Shape = new BuildingItem();
            CatalogLayout.SetShape(Shape, Live);
            WallPlan.Stamp(Shape, WallCatalog.Find(Name));
            return Shape;
        }

        static SurfaceItem GetSurface(BuildingItem Piece)
        {
            SurfaceItem Card = WallCatalog.Find(Piece.Interaction);
            if (Card != null && Card.Model == Piece.Model)
            {
                return Card;
            }
            return WallCatalog.FittedModel(Piece.Model);
        }

        static bool HasVariants(SurfaceUse Use)
        {
            return Use == SurfaceUse.Wall || Use == SurfaceUse.WallSection || Use == SurfaceUse.Floor || Use == SurfaceUse.Roof || Use == SurfaceUse.Deck
                || Use == SurfaceUse.Railing || Use == SurfaceUse.Beam;
        }

        static bool HasSameSize(CatalogItem Item, CatalogItem Card)
        {
            return IsClose(Item.Span, Card.Span, SizeTolerance) && IsClose(Item.Depth, Card.Depth, SizeTolerance) && IsClose(Item.Rise, Card.Rise, SizeTolerance);
        }

        static bool HasSameSize(SurfaceItem Item, SurfaceItem Card)
        {
            if (!string.IsNullOrEmpty(Card.Model) && string.IsNullOrEmpty(Item.Model))
            {
                return false;
            }
            Vector3 ItemSize = Item.ModelSize;
            Vector3 CardSize = Card.ModelSize;
            return IsClose(Item.Span, Card.Span, SurfaceTolerance) && IsClose(Item.Rise, Card.Rise, SurfaceTolerance) && IsClose(ItemSize.X, CardSize.X, SurfaceTolerance)
                && IsClose(ItemSize.Y, CardSize.Y, SurfaceTolerance);
        }

        // Whether two sizes differ by at most the tolerance as a share of the larger one.
        static bool IsClose(float Left, float Right, float Tolerance)
        {
            float Larger = Math.Max(Math.Abs(Left), Math.Abs(Right));
            if (Larger < .001f)
            {
                return true;
            }
            return Math.Abs(Left - Right) <= Larger * Tolerance;
        }
    }
}
