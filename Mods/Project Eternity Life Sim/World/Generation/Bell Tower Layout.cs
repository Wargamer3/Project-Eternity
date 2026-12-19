using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class BellTowerLayout
    {
        internal const string WorkName = "Bell Tower";
        internal const float Front = -1.287f;
        internal const string StoneWall = "Content/Life Sim/Assets/Models/Bell Tower/Bell Tower Wall.glb";
        internal static readonly BoundingBox StoneWallBounds;

        const float Meter = PracticeMath.UnitsPerMeter;
        const float WallSpan = 2.8f;
        const float ShaftHeight = 6f;
        const float BelfryScale = 0.8f;
        const string Belfry = "Content/Life Sim/Assets/Models/Bell Tower/Bell Tower.glb";
        const float DoorWidth = 0.92f;
        const float DoorHeight = 2.28f;

        internal readonly List<BuildingItem> Buildings;

        static BellTowerLayout()
        {
            StoneWallBounds = new BoundingBox(new Vector3(-0.138232f, 0.001451f, -0.000052f), new Vector3(0.103679f, 5.999404f, 2.000073f));
        }

        internal BellTowerLayout()
        {
            Buildings = new List<BuildingItem>();
        }

        internal bool Build()
        {
            AddStoneWall(new Vector2(-1.287f, 0f), 0f);
            AddStoneWall(new Vector2(1.287f, 0f), MathHelper.Pi);
            AddStoneWall(new Vector2(0f, 1.287f), -MathHelper.PiOver2);
            float JambWidth = (WallSpan - DoorWidth) * 0.5f;
            float JambCenter = (DoorWidth + JambWidth) * 0.5f;
            AddStoneWall(new Vector2(-JambCenter, Front), MathHelper.PiOver2, JambWidth);
            AddStoneWall(new Vector2(JambCenter, Front), MathHelper.PiOver2, JambWidth);
            AddStoneWall(new Vector2(0f, Front), MathHelper.PiOver2, DoorWidth, DoorHeight);

            BuildingItem Ground = AddBuilding(SlateHouseLayout.FloorModel, new Vector3(1.5f, -0.075f, 1.5f), new Vector3(-3f, -0.1f, -3f),
                new Vector3(0f, 0.1f, 0f), 0f, BuildingKind.Floor);
            Ground.Width = 2.57f * Meter;
            Ground.Length = 2.57f * Meter;

            // The shaft meets the top of the belfry's original nave-roof cutouts.
            Vector3 Minimum = new Vector3(-1.701936f, 7.945011f, -1.951473f);
            Vector3 Maximum = new Vector3(2.309302f, 21.099352f, 1.998537f);
            Vector3 Pivot = new Vector3(-0.237f, ShaftHeight - 11f * BelfryScale, 0f);
            BuildingItem Tower = AddBuilding(Belfry, Pivot, Minimum * BelfryScale, Maximum * BelfryScale, 0f, BuildingKind.Roof);
            Tower.ModelShift /= BelfryScale;
            Tower.ModelMeters = Maximum.Y - Minimum.Y;
            Tower.Floor = 1;

            string Root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (BuildingItem Building in Buildings)
            {
                if (!File.Exists(Path.Combine(Root, Building.Model)))
                {
                    return false;
                }
            }
            return true;
        }

        void AddStoneWall(Vector2 Center, float Angle, float Span = WallSpan, float Bottom = 0f)
        {
            Vector3 Mid = (StoneWallBounds.Min + StoneWallBounds.Max) * 0.5f;
            float Cos = MathF.Cos(Angle);
            float Sin = MathF.Sin(Angle);
            Vector3 Pivot = new Vector3(Center.X - Mid.X * Cos + Mid.Z * Sin, Bottom - StoneWallBounds.Min.Y, Center.Y - Mid.X * Sin - Mid.Z * Cos);
            BuildingItem Wall = AddBuilding(StoneWall, Pivot, StoneWallBounds.Min, StoneWallBounds.Max, Angle, BuildingKind.Wall);
            Wall.Length = Span * Meter;
            Wall.Height = (ShaftHeight - Bottom) * Meter;
        }

        BuildingItem AddBuilding(string Model, Vector3 Pivot, Vector3 Minimum, Vector3 Maximum, float Angle, BuildingKind Kind)
        {
            BuildingItem Building = new BuildingItem();
            Building.Kind = Kind;
            Building.FitModel(Model, Pivot, Minimum, Maximum, Angle, new Vector3(0.52f, 0.48f, 0.43f));
            Buildings.Add(Building);
            return Building;
        }
    }
}
