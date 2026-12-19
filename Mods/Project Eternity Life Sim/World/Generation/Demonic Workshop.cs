using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal static class DemonicWorkshop
    {
        const float Meter = PracticeMath.UnitsPerMeter;
        const float HalfWidth = 2.5f;
        const float Eaves = 3f;
        const float RoofHeightScale = 0.68f;
        const float RoofWidthScale = 0.82f;

        internal static void Build(List<BuildingItem> Buildings, bool Enclosed)
        {
            BoundingBox Wall = DemonicCottageLayout.WallBounds;
            Add(Buildings, DemonicCottageLayout.Wall, Wall, new Vector3(0f, HalfWidth, 0f), MathHelper.PiOver2, HalfWidth * 2f, BuildingKind.Wall);
            if (Enclosed)
            {
                BoundingBox Door = DemonicCottageLayout.DoorwayBounds;
                float DoorSpan = Door.Max.Z - Door.Min.Z;
                float FrontWall = HalfWidth - DoorSpan * 0.5f;
                Add(Buildings, DemonicCottageLayout.Doorway, Door, new Vector3(0f, -HalfWidth, 0f), MathHelper.PiOver2, DoorSpan, BuildingKind.Door);
                for (int Side = -1; Side <= 1; Side += 2)
                {
                    Add(Buildings, DemonicCottageLayout.Wall, Wall, new Vector3(Side * (HalfWidth - FrontWall * 0.5f), -HalfWidth, 0f),
                        MathHelper.PiOver2, FrontWall, BuildingKind.Wall);
                    Add(Buildings, DemonicCottageLayout.Wall, Wall, new Vector3(Side * HalfWidth, 0f, 0f), 0f, HalfWidth * 2f, BuildingKind.Wall);
                }
            }
            else
            {
                // Corner timber panels support the roof and leave the loading bay open.
                for (int X = -1; X <= 1; X += 2)
                {
                    for (int Z = -1; Z <= 1; Z += 2)
                    {
                        Add(Buildings, DemonicCottageLayout.Wall, Wall, new Vector3(X * 2.36f, Z * 2.23f, 0f), 0f, 0.54f, BuildingKind.Wall);
                    }
                }
            }

            BoundingBox Roof = DemonicCottageLayout.RoofBounds;
            BoundingBox Gable = DemonicCottageLayout.GableBounds;
            BuildingItem RoofPiece = Add(Buildings, DemonicCottageLayout.Roof, Roof, new Vector3(0f, -0.34f, Eaves + Roof.Min.Y * RoofHeightScale),
                MathHelper.PiOver2, (Roof.Max.Z - Roof.Min.Z) * RoofWidthScale, BuildingKind.Roof);
            RoofPiece.Width = 6.25f * Meter;
            RoofPiece.Height *= RoofHeightScale;
            for (int Z = -1; Z <= 1; Z += 2)
            {
                BuildingItem End = Add(Buildings, DemonicCottageLayout.Gable, Gable, new Vector3(0f, Z * HalfWidth, Eaves + Gable.Min.Y * RoofHeightScale),
                    Z * MathHelper.PiOver2, (Gable.Max.Z - Gable.Min.Z) * RoofWidthScale, BuildingKind.Roof);
                End.Height *= RoofHeightScale;
                for (int X = -1; X <= 1; X += 2)
                {
                    BuildingItem Floor = Add(Buildings, SlateHouseLayout.FloorModel, FarmsteadLayout.PlankFloorBounds, new Vector3(X * 1.25f, Z * 1.25f, -0.17f),
                        0f, HalfWidth, BuildingKind.Floor);
                    Floor.Width = HalfWidth * Meter;
                }
            }
        }

        static BuildingItem Add(List<BuildingItem> Buildings, string Model, BoundingBox Bounds, Vector3 Position, float Angle, float Span, BuildingKind Kind)
        {
            BuildingItem Piece = new BuildingItem();
            Piece.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Piece.Floor = 1;
            }

            Piece.FitModel(Model, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.57f, 0.5f, 0.43f));
            Piece.Position = Position * Meter;
            Piece.Length = Span * Meter;
            Buildings.Add(Piece);
            return Piece;
        }
    }
}
