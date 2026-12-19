using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TavernLayout
    {
        internal const float HalfWidth = 144f;
        internal const float HalfDepth = 144f;
        internal const float RoadSetback = 200f;
        const float Tile = 32f;
        const float Bay = BuildFloor.Story;
        const float Landing = 48f;
        const float StairX = -96f;
        const string Wall = "Hearthvale Tavern Wall D 3m Plaster";
        const string Window = "Hearthvale Narrow Window";
        const string Doorway = "Hearthvale Single Doorway Plaster";
        const string Floorboards = "Hearthvale Plank Floor";

        internal readonly List<BuildingItem> Buildings;
        internal readonly List<FurnitureItem> Furniture;

        internal TavernLayout()
        {
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
        }

        internal bool Build()
        {
            if (!BuildShell())
            {
                return false;
            }

            BuildingItem Stairs = AddBuilding("Hearthvale Stairs", StairX, 0f, 0);
            if (Stairs == null)
            {
                return false;
            }

            Stairs.Position = new Vector3(StairX, Landing - Stairs.Length * 0.5f, Stairs.Position.Z);
            return AddFloors()
                && AddBuilding("Hearthvale Long Baluster Railing Dark", 0f, Landing, 1) != null
                && AddBuilding("Hearthvale Long Baluster Railing Dark", Bay, Landing, 1) != null
                && Furnish()
                && AddRoof();
        }

        bool BuildShell()
        {
            for (int Floor = 0; Floor <= 1; Floor++)
            {
                for (int B = -1; B <= 1; B++)
                {
                    float Offset = B * Bay;
                    string Front = Wall;
                    if (Floor == 0 && B == 0)
                    {
                        Front = Doorway;
                    }
                    else if (B == 0)
                    {
                        Front = Window;
                    }

                    string Side = Wall;
                    if (B == 0)
                    {
                        Side = Window;
                    }

                    if (!AddBay(Front, new Vector3(Offset, -HalfDepth, 0f), Floor, 0f)
                        || !AddBay(Side, new Vector3(Offset, HalfDepth, 0f), Floor, MathHelper.Pi)
                        || !AddBay(Side, new Vector3(-HalfWidth, Offset, 0f), Floor, -MathHelper.PiOver2)
                        || (Floor == 1 && !AddBay(Side, new Vector3(HalfWidth, Offset, 0f), Floor, MathHelper.PiOver2)))
                    {
                        return false;
                    }
                }
            }

            if (AddBuilding("Hearthvale Tavern Wall D 4.5m", HalfWidth, -Bay * 0.75f, 0, MathHelper.PiOver2) == null
                || AddBuilding("Hearthvale Tavern Wall D 4.5m", HalfWidth, Bay * 0.75f, 0, MathHelper.PiOver2) == null)
            {
                return false;
            }

            return Apply("Hearthvale Single Door B", WallPlan.Commit("Hearthvale Single Door B", new Vector3(0f, -HalfDepth, 0f), Vector3.Zero,
                false, 0, false, Tile, Buildings, Furniture));
        }

        bool AddBay(string Name, Vector3 Center, int Floor, float Angle)
        {
            if (Name == Wall)
            {
                return AddBuilding(Name, Center.X, Center.Y, Floor, Angle) != null;
            }

            SurfaceItem Opening = WallCatalog.Find(Name);
            if (Opening == null)
            {
                return false;
            }

            float HalfSpan = BuildFloor.Story * Opening.Span / Opening.Rise * 0.5f;
            Vector3 Run = new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * HalfSpan;
            BuildingItem BayWall = WallPlan.MakeWall(Center - Run, Center + Run, Floor, Tile, false);
            List<BuildingItem> ListBay = new List<BuildingItem> { BayWall };
            return Apply(Name, WallPlan.Commit(Name, Center, Center, false, Floor, false, Tile, ListBay, Furniture, Angle));
        }

        bool AddFloors()
        {
            for (int Floor = 0; Floor <= 1; Floor++)
            {
                float Front = -HalfDepth;
                if (Floor == 1)
                {
                    Front = Landing;
                }

                for (float Y = Front + Tile * 0.5f; Y < HalfDepth; Y += Tile)
                {
                    for (float X = -HalfWidth + Tile * 0.5f; X < HalfWidth; X += Tile)
                    {
                        BuildingItem Floorboard = AddBuilding(Floorboards, X, Y, Floor);
                        if (Floorboard == null)
                        {
                            return false;
                        }

                        float Top = BuildFloor.Surface(Floor);
                        if (Floor == 0)
                        {
                            Top += 0.35f;
                        }

                        Floorboard.Position = new Vector3(X, Y, Top - Floorboard.Height);
                    }
                }
            }

            return true;
        }

        bool Furnish()
        {
            if (!AddFurniture("Tavern Stone Path", 0f, -(RoadSetback + HalfDepth) * 0.5f, 0))
            {
                return false;
            }

            Furniture[Furniture.Count - 1].Length = RoadSetback - HalfDepth;
            return AddFurniture("Hearthvale Tavern Sign", -112f, -HalfDepth - 8f, 0)
                && AddFurniture("Hearthvale Noticeboard", HalfWidth + 8f, -Bay * 0.75f, 0, 0f, 36f)
                && AddFurniture("Hearthvale Banner B", -53f, -HalfDepth + 8f, 0, 0f, 61f)
                && AddFurniture("Hearthvale Banner O", -80f, HalfDepth - 8f, 1, 0f, BuildFloor.Surface(1) + 62f)
                && AddFurniture("Hearthvale Table with Tablecloth A", 85f, -38f, 0)
                && AddFurniture("Hearthvale Bench with Cover A", 85f, -67f, 0)
                && AddFurniture("Hearthvale Bench", 85f, -9f, 0, MathHelper.Pi)
                && AddFurniture("Hearthvale Candle", 78f, -38f, 0)
                && AddFurniture("Hearthvale Wooden Tankard A", 93f, -41f, 0)
                && AddFurniture("Hearthvale Bar Counter", 0f, 64f, 0, MathHelper.Pi)
                && AddFurniture("Hearthvale Hanging Lantern", 0f, 50f, 0)
                && AddFurniture("Hearthvale Stocked Barrel Rack", -60f, 120f, 0, MathHelper.Pi)
                && AddFurniture("Hearthvale Tapped Cask", -115f, 117f, 0, MathHelper.Pi)
                && AddFurniture("Hearthvale Fireplace", 94f, -107f, 0, MathHelper.Pi)
                && AddFurniture("Hearthvale Table with Tablecloth B", -48f, 89f, 1)
                && AddFurniture("Hearthvale Chair", -88f, 89f, 1, -MathHelper.PiOver2)
                && AddFurniture("Hearthvale Chair", -8f, 89f, 1, MathHelper.PiOver2)
                && AddFurniture("Hearthvale Candle Stand", -48f, 89f, 1)
                && AddFurniture("Hearthvale Wooden Cup B", -60f, 89f, 1)
                && AddFurniture("Hearthvale Table", 68f, 91f, 1)
                && AddFurniture("Hearthvale Chair", 28f, 91f, 1, -MathHelper.PiOver2)
                && AddFurniture("Hearthvale Chair", 108f, 91f, 1, MathHelper.PiOver2)
                && AddFurniture("Hearthvale Candle", 68f, 91f, 1);
        }

        bool AddRoof()
        {
            for (int Y = -1; Y <= 1; Y++)
            {
                for (int X = -1; X <= 1; X++)
                {
                    string Roof = "Hearthvale Flat Roof";
                    if (X == 1 && Y == -1)
                    {
                        Roof = "Hearthvale Flat Roof with Chimney";
                    }

                    if (AddBuilding(Roof, X * Bay, Y * Bay, 2) == null)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        BuildingItem AddBuilding(string Name, float X, float Y, int Level, float Angle = 0f)
        {
            Vector3 At = new Vector3(X, Y, 0f);
            BuildResult Placement = WallPlan.Commit(Name, At, At, false, Level, false, Tile, Buildings, Furniture, Angle);
            if (!Apply(Name, Placement))
            {
                return null;
            }

            return Placement.AddBuilding[0];
        }

        bool AddFurniture(string Name, float X, float Y, int Level, float Angle = 0f, float CursorHeight = 0f)
        {
            Vector3 At = new Vector3(X, Y, CursorHeight);
            return Apply(Name, BuildPlan.Commit(Name, At, At, false, Level, false, Tile, Furniture, Buildings, Angle));
        }

        bool Apply(string Name, BuildResult Placement)
        {
            if (!Placement.Valid)
            {
                Trace.TraceWarning("Roadside Tavern: " + Name + " could not be placed. " + Placement.Reason);
                return false;
            }

            foreach (BuildingItem RemovedBuilding in Placement.RemoveBuilding)
            {
                Buildings.Remove(RemovedBuilding);
            }

            foreach (FurnitureItem RemovedFurniture in Placement.RemoveFurniture)
            {
                Furniture.Remove(RemovedFurniture);
            }

            Buildings.AddRange(Placement.AddBuilding);
            Furniture.AddRange(Placement.AddFurniture);
            return true;
        }
    }
}
