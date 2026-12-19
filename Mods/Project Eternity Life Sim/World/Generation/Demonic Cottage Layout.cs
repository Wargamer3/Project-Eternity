using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DemonicCottageLayout
    {
        internal const string Doorway = Modules + "Wall Doorway 03.glb";
        internal const float EntranceX = -0.9f;
        internal const float EntranceZ = -3.08f;
        internal static readonly Vector2 PadCenter;
        internal static readonly Vector2 PadHalf;

        const string Modules = "Content/Life Sim/Assets/Models/Imported/Demonic Village/Modular Kit/Buildings/";
        internal const string Wall = Modules + "Wall 01.glb";
        const string WindowWall = Modules + "Wall Window Large 01.glb";
        internal const string Roof = Modules + "Roof Clean 01.glb";
        internal const string Gable = Modules + "Roof End 01.glb";
        const float Meter = PracticeMath.UnitsPerMeter;
        const float HalfWidth = 2.4f;
        const float HalfDepth = 2.4f;
        const float WallHeight = 3f;
        const float RoofRiseScale = 0.69f;
        const float RoofWidthScale = 0.80f;
        internal static readonly BoundingBox DoorwayBounds;
        internal static readonly BoundingBox WallBounds;
        static readonly BoundingBox WindowBounds;
        internal static readonly BoundingBox RoofBounds;
        internal static readonly BoundingBox GableBounds;
        static readonly BoundingBox FloorBounds;

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        static DemonicCottageLayout()
        {
            PadCenter = Vector2.Zero;
            PadHalf = new Vector2(3.13f, 3.47f);
            DoorwayBounds = new BoundingBox(new Vector3(-0.167790f, -0.000691f, -0.150001f), new Vector3(0.167800f, 3.001226f, 3.001826f));
            WallBounds = new BoundingBox(new Vector3(-0.149999f, -0.010536f, -0.15f), new Vector3(0.150001f, 3.002649f, 3.003943f));
            WindowBounds = new BoundingBox(new Vector3(-0.230802f, -0.010536f, -0.15f), new Vector3(0.155152f, 3.013177f, 3.002027f));
            RoofBounds = new BoundingBox(new Vector3(-1.054719f, -0.01021f, -0.683599f), new Vector3(4.507891f, 3.546624f, 6.683601f));
            GableBounds = new BoundingBox(new Vector3(-0.233779f, -0.143663f, -6.341367f), new Vector3(0.233784f, 3.289762f, 0.341367f));
            FloorBounds = new BoundingBox(new Vector3(-3f, -0.1f, -3f), new Vector3(0f, 0.1f, 0f));
        }

        internal DemonicCottageLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> Cards)
        {
            Cards.TryAdd(Wall, new SurfaceItem { ModelSize = WallBounds.Max - WallBounds.Min });
            Cards.TryAdd(WindowWall, new SurfaceItem { ModelSize = WindowBounds.Max - WindowBounds.Min });
            Cards.TryAdd(Roof, new SurfaceItem { ModelSize = RoofBounds.Max - RoofBounds.Min });
            Cards.TryAdd(Gable, new SurfaceItem { ModelSize = GableBounds.Max - GableBounds.Min });
            Cards.TryAdd(Doorway, new SurfaceItem
            {
                ModelSize = DoorwayBounds.Max - DoorwayBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    new BoundingBox(DoorwayBounds.Min, new Vector3(DoorwayBounds.Max.X, DoorwayBounds.Max.Y, 0.965f)),
                    new BoundingBox(new Vector3(DoorwayBounds.Min.X, DoorwayBounds.Min.Y, 2.035f), DoorwayBounds.Max),
                    new BoundingBox(new Vector3(DoorwayBounds.Min.X, 2.31f, 0.965f), new Vector3(DoorwayBounds.Max.X, DoorwayBounds.Max.Y, 2.035f)),
                },
            });
        }

        internal bool Build()
        {
            float DoorLength = DoorwayBounds.Max.Z - DoorwayBounds.Min.Z;
            float Remainder = HalfWidth * 2f - DoorLength;
            AddPart(Doorway, DoorwayBounds, BuildingKind.Door, -HalfWidth + DoorLength * 0.5f, -HalfDepth, 0f, MathHelper.PiOver2, DoorLength);
            AddPart(WindowWall, WindowBounds, BuildingKind.Wall, HalfWidth - Remainder * 0.5f, -HalfDepth, 0f, MathHelper.PiOver2, Remainder);
            for (int P = -1; P <= 1; P += 2)
            {
                float Offset = P * HalfWidth * 0.5f;
                AddPart(Wall, WallBounds, BuildingKind.Wall, Offset, HalfDepth, 0f, -MathHelper.PiOver2, HalfWidth);
                AddPart(Wall, WallBounds, BuildingKind.Wall, -HalfWidth, Offset, 0f, 0f, HalfDepth);
                AddPart(Wall, WallBounds, BuildingKind.Wall, HalfWidth, Offset, 0f, MathHelper.Pi, HalfDepth);
                AddPart(Gable, GableBounds, BuildingKind.Roof, 0f, P * HalfDepth, WallHeight + 0.055f + GableBounds.Min.Y * RoofRiseScale, P * MathHelper.PiOver2,
                    (GableBounds.Max.Z - GableBounds.Min.Z) * RoofWidthScale).Height *= RoofRiseScale;
                for (int F = -1; F <= 1; F += 2)
                {
                    BuildingItem Floor = AddPart(SlateHouseLayout.FloorModel, FloorBounds, BuildingKind.Floor, Offset, F * HalfDepth * 0.5f, -0.17f, 0f, HalfDepth);
                    Floor.Width = HalfWidth * Meter;
                }
            }

            BuildingItem RoofPiece = AddPart(Roof, RoofBounds, BuildingKind.Roof, 0f, -0.37f, WallHeight + RoofBounds.Min.Y * RoofRiseScale, MathHelper.PiOver2,
                (RoofBounds.Max.Z - RoofBounds.Min.Z) * RoofWidthScale);
            RoofPiece.Width = (HalfDepth * 2f + 1.19f) * Meter;
            RoofPiece.Height *= RoofRiseScale;

            SlateHouseLayout.AddFurniture(Furniture, new Vector2(-1.26f, 0.73f), new Vector2(-1.26f, 1.55f), new Vector2(1.52f, 0.67f), false);

            string Root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(Root, Building.Model)))
                {
                    return false;
                }
            }
            foreach (FurnitureItem Fixture in Furniture)
            {
                if (!File.Exists(Path.Combine(Root, Fixture.Model)))
                {
                    return false;
                }
            }
            return true;
        }

        BuildingItem AddPart(string ModelPath, BoundingBox Bounds, BuildingKind Kind, float X, float Z, float Y, float Angle, float Span)
        {
            BuildingItem Part = new BuildingItem();
            Part.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Part.Floor = 1;
            }
            Part.FitModel(ModelPath, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.55f, 0.49f, 0.43f));
            Part.Position = new Vector3(X, Z, Y) * Meter;
            Part.Length = Span * Meter;
            Buildings.Add(Part);
            return Part;
        }
    }
}
