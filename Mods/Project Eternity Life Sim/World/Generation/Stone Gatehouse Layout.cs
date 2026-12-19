using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class StoneGatehouseLayout
    {
        internal const string Name = "Stone Gatehouse";
        internal const string Model = Pack + "Structure/Wall Tunnel.glb";
        internal const float Approach = 3.65f * PracticeMath.UnitsPerMeter;
        internal static readonly Vector2 LotHalf;

        const float Meter = PracticeMath.UnitsPerMeter;
        const string Pack = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/";
        const string Portal = Pack + "Structure/Wall Door Round 400x600.glb";
        const string SideWall = Pack + "Structure/Wall 400x200.glb";
        const string Wall = Pack + "Props/Stone Wall 01.glb";
        const string Lantern = ChurchLayout.Models + "Church/Church Lantern.glb";
        const float WallScale = 0.50f;

        static readonly BoundingBox TunnelBounds;
        static readonly BoundingBox PortalBounds;
        static readonly BoundingBox SideBounds;
        static readonly BoundingBox WallBounds;
        static readonly BoundingBox LanternBounds;

        internal readonly List<BuildingItem> ListBuildings;
        internal readonly List<FurnitureItem> ListFurniture;

        static StoneGatehouseLayout()
        {
            LotHalf = new Vector2(4.15f, 2.90f) * Meter;
            TunnelBounds = new BoundingBox(new Vector3(0.2f, 0f, -1.59163f), new Vector3(5f, 3.10545f, 1.59234f));
            PortalBounds = new BoundingBox(new Vector3(0f, 0f, -3f), new Vector3(0.2f, 4f, 3f));
            SideBounds = new BoundingBox(Vector3.Zero, new Vector3(0.2f, 4f, 2f));
            WallBounds = new BoundingBox(new Vector3(-0.27204f, -0.05685f, -0.02511f), new Vector3(0.26890f, 0.98374f, 4.08773f));
            LanternBounds = new BoundingBox(new Vector3(-0.08142f, 0f, -0.08142f), new Vector3(0.08142f, 0.24521f, 0.08142f));
        }

        internal StoneGatehouseLayout()
        {
            ListBuildings = new List<BuildingItem>();
            ListFurniture = new List<FurnitureItem>();
        }

        internal static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            DicFittedModels.Add(Model, TunnelSurface());
            DicFittedModels.Add(SideWall, new SurfaceItem { ModelSize = SideBounds.Max - SideBounds.Min });
            DicFittedModels.Add(Portal, new SurfaceItem
            {
                ModelSize = PortalBounds.Max - PortalBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    new BoundingBox(new Vector3(0f, 0f, -3f), new Vector3(0.2f, 4f, -1.57f)),
                    new BoundingBox(new Vector3(0f, 0f, 1.57f), new Vector3(0.2f, 4f, 3f)),
                    new BoundingBox(new Vector3(0f, 3.11f, -1.57f), new Vector3(0.2f, 4f, 1.57f)),
                },
            });
        }

        static SurfaceItem TunnelSurface()
        {
            return new SurfaceItem
            {
                ModelSize = TunnelBounds.Max - TunnelBounds.Min,
                CollisionBounds = new BoundingBox[]
                {
                    // The jambs run lengthwise along the road. Leave the opening clear at walking height.
                    new BoundingBox(new Vector3(0.2f, 0f, -1.59163f), new Vector3(5f, 2.06f, -1.570f)),
                    new BoundingBox(new Vector3(0.2f, 0f, 1.570f), new Vector3(5f, 2.06f, 1.59234f)),
                    new BoundingBox(new Vector3(0.2f, 3.01f, -0.38f), new Vector3(5f, 3.10545f, 0.38f)),
                },
            };
        }

        internal bool Build()
        {
            string Root = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(Path.Combine(Root, Model)) || !File.Exists(Path.Combine(Root, Wall)) || !File.Exists(Path.Combine(Root, Lantern))
                || !File.Exists(Path.Combine(Root, Portal)) || !File.Exists(Path.Combine(Root, SideWall))
                || !File.Exists(Path.Combine(Root, FarmsteadLayout.WoodRoof)) || !File.Exists(Path.Combine(Root, FarmsteadLayout.TimberGable)))
            {
                return false;
            }

            AddBuilding(Model, TunnelBounds, 0f, 0f, 0f, MathHelper.PiOver2, BuildingKind.Door);
            for (int Z = -1; Z <= 1; Z += 2)
            {
                AddBuilding(Portal, PortalBounds, 0f, Z * 2.48f, 0f, Z * MathHelper.PiOver2, BuildingKind.Door);
                BuildingItem Gable = AddBuilding(FarmsteadLayout.TimberGable, FarmsteadLayout.TimberGableBounds, 0f, Z * 2.48f, 3.96f,
                    Z * MathHelper.PiOver2, BuildingKind.Roof);
                Gable.Width *= 1.20f;
                Gable.Length *= 1.20f;
                Gable.Height *= 1.20f;
            }

            BuildingItem Roof = AddBuilding(FarmsteadLayout.WoodRoof, FarmsteadLayout.WoodRoofBounds, 0f, 0f, 3.96f, MathHelper.PiOver2, BuildingKind.Roof);
            Roof.Width = 5.64f * Meter;
            Roof.Length = 6.55f * Meter;
            Roof.Height = 1.95f * Meter;

            for (int X = -1; X <= 1; X += 2)
            {
                float Face = (X + 1) * MathHelper.PiOver2;
                for (int Z = -1; Z <= 1; Z += 2)
                {
                    BuildingItem Side = AddBuilding(SideWall, SideBounds, X * 2.90f, Z * 1.20f, 0f, Face, BuildingKind.Wall);
                    Side.Length = 2.40f * Meter;
                }

                BuildingItem Wing = AddBuilding(Wall, WallBounds, X * 3.08f, -2.56f, 0f, MathHelper.PiOver2, BuildingKind.Wall);
                Wing.Width *= WallScale;
                Wing.Length *= WallScale;
                Wing.Height *= WallScale;

                FurnitureItem Light = new FurnitureItem();
                Light.Kind = BoxKind.Passable;
                Light.Interaction = "Tavern Lantern";
                Light.FitModel(Lantern, Vector3.Zero, LanternBounds.Min, LanternBounds.Max, 0f, new Vector3(0.59f, 0.45f, 0.32f));
                Light.Position = new Vector3(X * 3.52f * Meter, Wing.Position.Y, Wing.Height - 0.04f * Meter);
                ListFurniture.Add(Light);
            }

            return true;
        }

        BuildingItem AddBuilding(string ModelPath, BoundingBox Bounds, float X, float Z, float Level, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            if (Kind == BuildingKind.Roof)
            {
                Building.Floor = 1;
            }
            Building.FitModel(ModelPath, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, new Vector3(0.48f, 0.47f, 0.43f));
            Building.Position = new Vector3(X, Z, Level) * Meter;
            ListBuildings.Add(Building);
            return Building;
        }
    }
}
