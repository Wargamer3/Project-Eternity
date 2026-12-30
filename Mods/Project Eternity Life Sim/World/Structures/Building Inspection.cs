using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Looks around from inside a building, as someone in it would, for daylight coming through its walls or its roof, and for rooms where the ground shows instead of a floor.
    // The constructor takes what it needs from the building. Inspect can then run beside the game.
    public class BuildingInspection
    {
        private const int SightCount = 3000;
        // A few sights out of a thousand slip through the joints of the models.
        private const float LargestHoleShare = 0.004f;
        private const float LargestBareShare = 0.02f;
        private const float LargestRooflessShare = 0.1f;
        // How high above the floor the sights start.
        private const float LowestEye = 0.4f * PracticeMath.UnitsPerMeter;
        private const float HighestEye = 1.9f * PracticeMath.UnitsPerMeter;

        // The share of the sights that leave the building where nothing opens, and the middle of the largest group of them.
        public float HoleShare;
        public Vector3 HolePlace;
        // The share of the rooms on the ground floor where the ground shows, and one such place.
        public float BareShare;
        public Vector3 BarePlace;
        // The share of those rooms without a roof above them. A flat roof made of a floor does not count as one.
        public readonly float RooflessShare;

        private readonly InteriorSurvey Survey;
        private readonly ModelSurfaceShelf Shelf;
        private readonly List<InspectedPiece> ListPiece;
        private readonly List<Doorway> ListDoorway;
        private readonly List<BoxVolume> ListWindow;
        // The middle of every cell indoors, on the floor of its storey.
        private readonly List<Vector3> ListSpot;
        // Those of the ground floor where someone can go.
        private readonly List<Vector3> ListGroundSpot;
        private readonly float Farthest;

        public BuildingInspection(Structure House, InteriorSurvey Survey, ModelSurfaceShelf Shelf)
        {
            this.Survey = Survey;
            this.Shelf = Shelf;
            ListPiece = new List<InspectedPiece>();
            ListDoorway = new List<Doorway>();
            ListWindow = new List<BoxVolume>();
            ListSpot = new List<Vector3>();
            ListGroundSpot = new List<Vector3>();
            Farthest = Vector3.Distance(House.Bounds.Min, House.Bounds.Max);
            foreach (BuildingItem Part in House.Buildings)
            {
                AddPiece(Part, Part.Body, Part.Kind == BuildingKind.OverheadBeam);
                if (Part.Kind == BuildingKind.Door)
                {
                    ListDoorway.AddRange(Doorway.GetDoorways(Part));
                }
                else if (Part.Kind == BuildingKind.Window)
                {
                    ListWindow.Add(Part.Body);
                }
            }

            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                if (Furnishing.Kind == BoxKind.DoorLeaf)
                {
                    AddPiece(Furnishing, Furnishing.Body, false);
                }
            }

            foreach (InteriorRoom ActiveRoom in Survey.ListRooms)
            {
                if (!ActiveRoom.Outside)
                {
                    AddSpots(ActiveRoom, House.Buildings);
                }
                // A shelter without a door is open on purpose.
                else if (ListDoorway.Count > 0)
                {
                    AddOpenedSpots(ActiveRoom, House.Buildings);
                }
            }

            RooflessShare = GetRooflessShare(House.Buildings);
        }

        public bool HasHole()
        {
            return HoleShare > LargestHoleShare;
        }

        public bool LacksFloor()
        {
            return BareShare > LargestBareShare;
        }

        // Whether there is a room to look around in: a shelter on posts has none.
        public bool HasRooms()
        {
            return ListSpot.Count > 0;
        }

        public bool LacksRoof()
        {
            return RooflessShare > LargestRooflessShare;
        }

        // What is wrong with the building, or nothing.
        public string GetFault()
        {
            if (LacksFloor())
            {
                return "the ground shows through the floor";
            }

            if (HasHole())
            {
                return "daylight comes through a gap";
            }

            return string.Empty;
        }

        public int GetHoleStorey()
        {
            return Survey.GetStorey(HolePlace.Z - BuildFloor.Story * 0.5f);
        }

        public void Inspect()
        {
            if (!HasRooms())
            {
                return;
            }

            foreach (InspectedPiece Part in ListPiece)
            {
                Part.TakeSurface(Shelf);
            }

            LookForHoles();
            LookForBareGround();
        }

        private void AddPiece(PlacedPiece Piece, BoxVolume Body, bool Overhead)
        {
            if (!string.IsNullOrEmpty(Piece.Model) && Piece.ModelMeters > 0f)
            {
                ListPiece.Add(new InspectedPiece(Piece.Model, Body, PlacedBoxDraw.ModelPose(Piece.Model, Piece.ModelMeters, Piece.ModelShift, Body, Vector3.Zero, Overhead)));
            }
        }

        // A yard behind a fence is a room of the survey too. Between walls, a floor or a roof makes the difference: a house that lacks one of them still has the other.
        private void AddSpots(InteriorRoom Room, List<BuildingItem> ListBuilding)
        {
            float Surface = Survey.ListStoreys[Room.Storey].Surface;
            foreach (int Cell in Room.ListCells)
            {
                Vector2 Center = Survey.GetCellCenter(Cell);
                if (!IsCovered(Center, Surface, ListBuilding) && !HasFloor(Center, Surface, ListBuilding))
                {
                    continue;
                }

                Vector3 Spot = new Vector3(Center, Surface);
                ListSpot.Add(Spot);
                if (Room.Storey == 0 && Room.Access != InteriorRoom.Accesses.Disconnected)
                {
                    ListGroundSpot.Add(Spot);
                }
            }
        }

        private float GetRooflessShare(List<BuildingItem> ListBuilding)
        {
            if (ListGroundSpot.Count == 0)
            {
                return 0f;
            }

            int RooflessCount = 0;
            foreach (Vector3 Spot in ListGroundSpot)
            {
                if (!HasRoof(new Vector2(Spot.X, Spot.Y), ListBuilding))
                {
                    RooflessCount++;
                }
            }

            return Convert.ToSingle(RooflessCount) / ListGroundSpot.Count;
        }

        private static bool HasRoof(Vector2 Point, List<BuildingItem> ListBuilding)
        {
            foreach (BuildingItem Part in ListBuilding)
            {
                if (Part.Kind == BuildingKind.Roof && Part.FootprintContains(Point.X, Point.Y))
                {
                    return true;
                }
            }

            return false;
        }

        // A room that lost a wall is part of the outside. It still has its floor, its roof, and walls on its other sides, which a porch does not.
        private void AddOpenedSpots(InteriorRoom Outside, List<BuildingItem> ListBuilding)
        {
            float Surface = Survey.ListStoreys[0].Surface;
            foreach (int Cell in Outside.ListCells)
            {
                Vector2 Center = Survey.GetCellCenter(Cell);
                if (HasFloor(Center, Surface, ListBuilding) && IsCovered(Center, Surface, ListBuilding) && IsBetweenWalls(Center))
                {
                    ListSpot.Add(new Vector3(Center, Surface));
                }
            }
        }

        private bool IsBetweenWalls(Vector2 Center)
        {
            const int FewestSides = 3;
            // Along the walls of the building, which stand square to its doors.
            Vector2 Side = ListDoorway[0].Side;
            Vector2 Normal = ListDoorway[0].Normal;
            int SideCount = 0;
            foreach (Vector2 Way in new Vector2[] { Side, -Side, Normal, -Normal })
            {
                if (HasWallToward(Center, Way))
                {
                    SideCount++;
                }
            }

            return SideCount >= FewestSides;
        }

        private bool HasWallToward(Vector2 Center, Vector2 Way)
        {
            float Step = Survey.Tile * 0.5f;
            for (float Distance = Step; Distance < Farthest; Distance += Step)
            {
                Vector2 Point = Center + Way * Distance;
                int Cell = Survey.GetCell(Point.X, Point.Y);
                if (Cell < 0)
                {
                    return false;
                }

                if (Survey.ListStoreys[0].ArrayWall[Cell])
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsCovered(Vector2 Point, float Surface, List<BuildingItem> ListBuilding)
        {
            foreach (BuildingItem Part in ListBuilding)
            {
                bool IsCover = Part.Kind == BuildingKind.Roof || Part.Kind == BuildingKind.Floor || Part.Kind == BuildingKind.FlimsyFloor;
                if (IsCover && Part.Position.Z + Part.Height > Surface + BuildFloor.Story * 0.5f && Part.FootprintContains(Point.X, Point.Y))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasFloor(Vector2 Point, float Surface, List<BuildingItem> ListBuilding)
        {
            foreach (BuildingItem Part in ListBuilding)
            {
                bool IsFloor = Part.Kind == BuildingKind.Floor || Part.Kind == BuildingKind.FlimsyFloor;
                if (IsFloor && Math.Abs(Part.Position.Z + Part.Height - Surface) < BuildFloor.Story * 0.25f && Part.FootprintContains(Point.X, Point.Y))
                {
                    return true;
                }
            }

            return false;
        }

        private void LookForHoles()
        {
            // Always the same sights, so the same building gets the same answer.
            Random Dice = new Random(SightCount);
            List<Vector3> ListExit = new List<Vector3>();
            for (int S = 0; S < SightCount; S++)
            {
                Vector3 Spot = ListSpot[Dice.Next(ListSpot.Count)];
                float X = Spot.X + (GetRoll(Dice) - 0.5f) * Survey.Tile * 0.8f;
                float Y = Spot.Y + (GetRoll(Dice) - 0.5f) * Survey.Tile * 0.8f;
                Vector3 Eye = new Vector3(X, Y, Spot.Z + MathHelper.Lerp(LowestEye, HighestEye, GetRoll(Dice)));
                float Rise = GetRoll(Dice) * 2f - 1f;
                float Turn = GetRoll(Dice) * MathHelper.TwoPi;
                float Flat = MathF.Sqrt(1f - Rise * Rise);
                Vector3 Way = new Vector3(Flat * MathF.Cos(Turn), Flat * MathF.Sin(Turn), Rise);
                if (LeavesByHole(Eye, Way))
                {
                    ListExit.Add(Eye + Way * GetExit(Eye, Way));
                }
            }

            HoleShare = Convert.ToSingle(ListExit.Count) / SightCount;
            HolePlace = GetCrowdedPlace(ListExit);
        }

        private bool LeavesByHole(Vector3 Eye, Vector3 Way)
        {
            float Reach = Farthest;
            if (Way.Z < 0f)
            {
                Reach = Math.Min(Reach, (Eye.Z - Survey.Level) / -Way.Z);
                Vector3 Ground = Eye + Way * Reach;
                // The ground seen inside is a missing floor, not a hole.
                if (Reach < Farthest && IsIndoors(Ground))
                {
                    return false;
                }
            }

            return !IsHidden(Eye, Way, Reach) && !LeavesByOpening(Eye, Way, Reach);
        }

        // Under a wall, the ground still belongs to the building.
        private bool IsIndoors(Vector3 Ground)
        {
            int Cell = Survey.GetCell(Ground.X, Ground.Y);
            if (Cell < 0)
            {
                return false;
            }

            int Room = Survey.ListStoreys[0].ArrayRoomByCell[Cell];
            return Survey.ListStoreys[0].ArrayWall[Cell] || (Room >= 0 && !Survey.ListRooms[Room].Outside);
        }

        private bool IsHidden(Vector3 From, Vector3 Way, float Reach)
        {
            foreach (InspectedPiece Part in ListPiece)
            {
                if (Part.Hides(From, Way, Reach))
                {
                    return true;
                }
            }

            return false;
        }

        private bool LeavesByOpening(Vector3 From, Vector3 Way, float Reach)
        {
            foreach (Doorway ActiveDoorway in ListDoorway)
            {
                if (ActiveDoorway.IsCrossed(From, Way, Reach))
                {
                    return true;
                }
            }

            foreach (BoxVolume WindowBox in ListWindow)
            {
                if (IsBoxCrossed(WindowBox, From, Way, Reach))
                {
                    return true;
                }
            }

            foreach (InspectedPiece Part in ListPiece)
            {
                if (Part.HasOpeningAt(From, Way, Reach))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsBoxCrossed(BoxVolume Box, Vector3 From, Vector3 Way, float Reach)
        {
            Vector3 Side = new Vector3(MathF.Cos(Box.Angle), MathF.Sin(Box.Angle), 0f);
            Vector3 Depth = new Vector3(-Side.Y, Side.X, 0f);
            Vector3 Offset = From - Box.Position;
            Vector3 LocalFrom = new Vector3(Vector3.Dot(Offset, Side), Vector3.Dot(Offset, Depth), Offset.Z);
            Vector3 LocalWay = new Vector3(Vector3.Dot(Way, Side), Vector3.Dot(Way, Depth), Way.Z);
            SurfaceBranch Bounds = new SurfaceBranch(new Vector3(-Box.Width * 0.5f, -Box.Length * 0.5f, 0f), new Vector3(Box.Width * 0.5f, Box.Length * 0.5f, Box.Height), 0, 0);
            return Bounds.IsCrossed(LocalFrom, LocalWay, Reach);
        }

        // How far the sight goes before it passes over the outermost walls or over the highest roof.
        private float GetExit(Vector3 Eye, Vector3 Way)
        {
            float Step = Survey.Tile * 0.5f;
            float LastInside = 0f;
            for (float Distance = 0f; Distance < Farthest; Distance += Step)
            {
                Vector3 Point = Eye + Way * Distance;
                int Cell = Survey.GetCell(Point.X, Point.Y);
                if (Cell < 0 || Point.Z < Survey.Level)
                {
                    break;
                }

                if (IsIndoors(Point))
                {
                    LastInside = Distance;
                }
            }

            return LastInside;
        }

        // The exit with the most others around it.
        private static Vector3 GetCrowdedPlace(List<Vector3> ListExit)
        {
            const float Near = PracticeMath.UnitsPerMeter;
            Vector3 Crowded = Vector3.Zero;
            int LargestCrowd = 0;
            foreach (Vector3 Exit in ListExit)
            {
                int Crowd = 0;
                foreach (Vector3 OtherExit in ListExit)
                {
                    if (Vector3.DistanceSquared(Exit, OtherExit) < Near * Near)
                    {
                        Crowd++;
                    }
                }

                if (Crowd > LargestCrowd)
                {
                    LargestCrowd = Crowd;
                    Crowded = Exit;
                }
            }

            return Crowded;
        }

        private void LookForBareGround()
        {
            if (ListGroundSpot.Count == 0)
            {
                return;
            }

            int BareCount = 0;
            foreach (Vector3 Spot in ListGroundSpot)
            {
                // Furniture is not looked at, so nothing but a floor hides the ground here. A floor under the level of the ground does not show.
                Vector3 Eye = Spot + Vector3.UnitZ * LowestEye;
                if (!IsHidden(Eye, -Vector3.UnitZ, LowestEye))
                {
                    BareCount++;
                    BarePlace = Spot;
                }
            }

            BareShare = Convert.ToSingle(BareCount) / ListGroundSpot.Count;
        }

        private static float GetRoll(Random Dice)
        {
            return Convert.ToSingle(Dice.NextDouble());
        }
    }
}
