using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct UseSpot
    {
        public Vector3 Point;
        public bool Sitting;
        public FurnitureItem Seat;
    }

    public static class FurnitureUse
    {
        public static float Spacing(MapInfo Area)
        {
            MapInfo Area2 = Area;

            GroundKind? Kind2 = null;

            if (Area2 != null)
            {
                Kind2 = Area2.Kind;
            }

            if (Kind2 == GroundKind.Grid)
            {
                MapContainer MapMapContainer2 = Area.MapMapContainer;
                LifeSimMap ActiveMap2 = null;
                if (MapMapContainer2 != null)
                {
                    ActiveMap2 = MapMapContainer2.ActiveMap;
                }
            
                return MapCursor.TileOf(ActiveMap2);
            }
            else
            {
                return 32f;
            }
        }

        internal static void ReleaseAll(FurnitureItem Furniture)
        {
            for (int R = Furniture.Reservations.Count - 1; R >= 0; R--)
            {
                Furniture.Reservations[R].ReleaseReservation();
            }
        }

        public static int UserCount(FurnitureItem Furniture)
        {
            int Count = 0;
            foreach (LifeSimStep ActiveUse in Furniture.Reservations)
            {
                if (ActiveUse.ReservationCurrent && ActiveUse.UsingFurniture)
                {
                    Count++;
                }
            }

            return Count;
        }

        public static bool Lovers(PlayerCharacter A, PlayerCharacter B)
        {
            return A != null && B != null && ((A.DicRelationshipByCharacter.TryGetValue(B, out CharacterRelationship AB) && (AB.Status == RelationshipStatus.Lover
                || AB.Status == RelationshipStatus.Married)) || (B.DicRelationshipByCharacter.TryGetValue(A, out CharacterRelationship BA) && (BA.Status == RelationshipStatus.Lover
                || BA.Status == RelationshipStatus.Married)));
        }

        public static bool Available(FurnitureItem Furniture, PlayerCharacter Who, Vector3 Position)
        {
            if (Furniture == null)
            {
                return true;
            }

            for (int R = Furniture.Reservations.Count - 1; R >= 0; R--)
            {
                if (!Furniture.Reservations[R].ReservationCurrent)
                {
                    Furniture.Reservations[R].ReleaseReservation();
                }
            }

            int Others = 0;
            foreach (LifeSimStep ActiveReservation in Furniture.Reservations)
            {
                if (ActiveReservation.Owner == Who)
                {
                    continue;
                }

                Others++;
                if (LifeOrder.IsBed(Furniture) && Lovers(Who, ActiveReservation.Owner) && Others < 2)
                {
                    continue;
                }

                CatalogItem Card = BuildCatalog.Find(Furniture.Interaction);
                if ((IsScreen(Furniture) || (Card != null && Card.Seat)) && Vector3.DistanceSquared(Position, ActiveReservation.ReservedPosition) > 1f)
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        public static bool IsScreen(FurnitureItem Box)
        {
            return Box != null && (Box.Interaction == "Television" || Box.Interaction == "Wall Television");
        }

        public static LifeSimStep AtCurrentSeat(LifeSimStep Step, PlayerCharacter Who, IList<FurnitureItem> Room)
        {
            if (Room != null)
            {
                foreach (FurnitureItem ActiveFurniture in Room)
                {
                    CatalogItem Card = BuildCatalog.Find(ActiveFurniture.Interaction);
                    if (Card == null || !Card.Seat)
                    {
                        continue;
                    }

                    if (Who.Seating.Active && Who.Seating.Chair != null && Who.Seating.Chair.Furniture == ActiveFurniture)
                    {
                        return Step.AtSeat(ActiveFurniture, Who.Seating.Chair.Point - LifeOrder.PieceToChunk(Who.Seating.Chair.Map, ActiveFurniture, ActiveFurniture.Position) + ActiveFurniture.Position);
                    }
                    Vector3 Position = LifeOrder.PieceToLocal(Who, ActiveFurniture, Who.Position);
                    foreach (Vector3 ActiveSpot in SeatSpots(ActiveFurniture.Position, ActiveFurniture.Width, ActiveFurniture.Angle, Card.Seats))
                    {
                        if (GroundController.IsAtGroundDestination(Position, ActiveSpot, 1f))
                        {
                            return Step.AtSeat(ActiveFurniture, ActiveSpot);
                        }
                    }
                }
            }

            return Step;
        }

        public static bool CanWatchFrom(FurnitureItem Screen, Vector3 Position, Pose CurrentPose, float Tile)
        {
            return CurrentPose == Pose.Sit && Screen != null && BuildFloor.Index(Position.Z) == Screen.Floor && Covers(Screen, Position, Tile);
        }

        public static bool Covers(FurnitureItem Box, Vector3 Point, float Tile)
        {
            if (Box == null || Tile <= 0f)
            {
                return false;
            }

            CatalogItem Card = BuildCatalog.Find(Box.Interaction);
            if (Card == null || Card.ReachTiles <= 0)
            {
                return false;
            }

            float Along;
            float Across;
            Box.MapToLocal(Point.X, Point.Y, out Along, out Across);
            float HalfW = Box.Width * 0.5f;
            float HalfL = Box.Length * 0.5f;
            float Reach = Card.ReachTiles * Tile;
            if (Card.Approach == ApproachSide.Any)
            {
                if (System.Math.Abs(Along) <= HalfW && System.Math.Abs(Across) <= HalfL)
                {
                    return false;
                }

                return System.Math.Abs(Along) <= HalfW + Reach + 0.01f && System.Math.Abs(Across) <= HalfL + Reach + 0.01f;
            }

            float Spread = Card.SpreadTiles * Tile;
            if (System.Math.Abs(Along) > HalfW + Spread + 0.01f)
            {
                return false;
            }

            if (Across < HalfL - 0.01f)
            {
                return false;
            }

            return Across <= HalfL + Reach + 0.01f;
        }

        public static List<Vector3> Tiles(FurnitureItem Box, float Tile)
        {
            List<Vector3> ListFound = new List<Vector3>();
            if (Box == null || Tile <= 0f)
            {
                return ListFound;
            }

            CatalogItem Card = BuildCatalog.Find(Box.Interaction);
            if (Card == null || Card.ReachTiles <= 0)
            {
                return ListFound;
            }

            float Pad = (Card.ReachTiles + Card.SpreadTiles + 2) * Tile + Box.Width + Box.Length;
            int X0 = (int)System.Math.Floor((Box.Position.X - Pad) / Tile);
            int X1 = (int)System.Math.Floor((Box.Position.X + Pad) / Tile);
            int Y0 = (int)System.Math.Floor((Box.Position.Y - Pad) / Tile);
            int Y1 = (int)System.Math.Floor((Box.Position.Y + Pad) / Tile);
            float Ground = BuildFloor.Surface(Box.Floor);
            for (int X = X0; X <= X1; X++)
            {
                for (int Y = Y0; Y <= Y1; Y++)
                {
                    Vector3 Center = new Vector3((X + 0.5f) * Tile, (Y + 0.5f) * Tile, Ground);
                    if (Box.FootprintContains(Center.X, Center.Y))
                    {
                        continue;
                    }

                    if (Covers(Box, Center, Tile))
                    {
                        ListFound.Add(Center);
                    }
                }
            }

            return ListFound;
        }

        public static List<UseSpot> Choices(FurnitureItem Screen, IList<FurnitureItem> Room, IList<PlayerCharacter> People, PlayerCharacter Who, float Tile)
        {
            List<UseSpot> ListSeats = new List<UseSpot>();
            List<UseSpot> ListStanding = new List<UseSpot>();
            if (Screen == null || Tile <= 0f)
            {
                return ListSeats;
            }

            if (Room != null)
            {
                for (int R = 0; R < Room.Count; R++)
                {
                    FurnitureItem Seat = Room[R];
                    if (Seat == null || Seat == Screen || Seat.Floor != Screen.Floor)
                    {
                        continue;
                    }

                    CatalogItem Card = BuildCatalog.Find(Seat.Interaction);
                    if (Card == null || !Card.Seat)
                    {
                        continue;
                    }

                    List<Vector3> ListCandidateSpots = SeatSpots(Seat.Position, Seat.Width, Seat.Angle, Card.Seats);
                    for (int C = 0; C < ListCandidateSpots.Count; C++)
                    {
                        Vector3 Point = ListCandidateSpots[C];
                        if (!Covers(Screen, Point, Tile) || Taken(Point, People, Who, Tile, Screen) || !Available(Seat, Who, Point))
                        {
                            continue;
                        }

                        UseSpot Open = new UseSpot();
                        Open.Point = Point;
                        Open.Sitting = true;
                        Open.Seat = Seat;
                        ListSeats.Add(Open);
                    }
                }
            }

            List<Vector3> ListMarks = Tiles(Screen, Tile);
            for (int M = 0; M < ListMarks.Count; M++)
            {
                Vector3 Mark = ListMarks[M];
                if (Taken(Mark, People, Who, Tile, Screen) || Blocked(Mark, Room, Screen) || !Available(Screen, Who, Mark))
                {
                    continue;
                }

                UseSpot Open = new UseSpot();
                Open.Point = Mark;
                ListStanding.Add(Open);
            }

            Vector3 From;
            if (Who == null)
            {
                From = Screen.Position;
            }
            else
            {
                From = LifeOrder.PieceToLocal(Who, Screen, Who.Position);
            }
            ClosestFirst(ListSeats, From);
            ClosestFirst(ListStanding, From);
            ListSeats.AddRange(ListStanding);
            return ListSeats;
        }

        public static List<Vector3> SeatSpots(Vector3 Position, float Width, float Angle, int Count)
        {
            List<Vector3> ListSpots = new List<Vector3>();
            if (Count < 1)
            {
                Count = 1;
            }
            float Gap = Width / Count;
            float C = (float)System.Math.Cos(Angle);
            float S = (float)System.Math.Sin(Angle);
            for (int I = 0; I < Count; I++)
            {
                float Along = -Width * 0.5f + Gap * (I + 0.5f);
                ListSpots.Add(new Vector3(Position.X + Along * C, Position.Y + Along * S, Position.Z));
            }

            return ListSpots;
        }

        static bool Blocked(Vector3 Mark, IList<FurnitureItem> Room, FurnitureItem Screen)
        {
            if (Room == null)
            {
                return false;
            }

            for (int R = 0; R < Room.Count; R++)
            {
                FurnitureItem Box = Room[R];
                if (Box == null || Box == Screen || Box.Floor != Screen.Floor)
                {
                    continue;
                }

                if (Box.FootprintContains(Mark.X, Mark.Y))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Taken(Vector3 Spot, IList<PlayerCharacter> People, PlayerCharacter Self, float Tile)
        {
            return Taken(Spot, People, Self, Tile, null);
        }

        public static bool Taken(Vector3 Spot, IList<PlayerCharacter> People, PlayerCharacter Self, float Tile, PlacedPiece Frame)
        {
            if (People == null || Tile <= 0f)
            {
                return false;
            }

            float Limit = Tile * 0.45f;
            float Limit2 = Limit * Limit;
            for (int P = 0; P < People.Count; P++)
            {
                PlayerCharacter Who = People[P];
                if (Who == null || Who == Self)
                {
                    continue;
                }

                if (Who.Seating.Active && Who.Seating.Chair != null && Who.Seating.Chair.Furniture == Frame)
                {
                    Vector3 SeatedSpot = Who.Seating.Chair.Point - LifeOrder.PieceToChunk(Who.Seating.Chair.Map, Who.Seating.Chair.Furniture,
                        Who.Seating.Chair.Furniture.Position) + Who.Seating.Chair.Furniture.Position;
                    if (Vector3.DistanceSquared(Spot, SeatedSpot) < 1f)
                    {
                        return true;
                    }
                }
                Vector3 Position = Who.Position;
                if (Who.Seating.Active && Who.Seating.Chair != null)
                {
                    Position = ChunkOrigin.Rebase(Who.Seating.Chair.Point, Who.Seating.Chair.Map, Who.SharedMapContex.CurrentMapInfo);
                }
                if (Frame != null)
                {
                    Position = LifeOrder.PieceToLocal(Who, Frame, Position);
                }
                if (BuildFloor.Index(Position.Z) != BuildFloor.Index(Spot.Z))
                {
                    continue;
                }

                float DX = Position.X - Spot.X;
                float DY = Position.Y - Spot.Y;
                if (DX * DX + DY * DY <= Limit2)
                {
                    return true;
                }
            }

            return false;
        }

        static void ClosestFirst(List<UseSpot> Spots, Vector3 From)
        {
            for (int S = 0; S < Spots.Count; S++)
            {
                int Best = S;
                float BestDistance = Distance2(Spots[S].Point, From);
                for (int J = S + 1; J < Spots.Count; J++)
                {
                    float Distance = Distance2(Spots[J].Point, From);
                    if (Distance < BestDistance)
                    {
                        Best = J;
                        BestDistance = Distance;
                    }
                }

                if (Best != S)
                {
                    UseSpot Swap = Spots[S];
                    Spots[S] = Spots[Best];
                    Spots[Best] = Swap;
                }
            }
        }

        static float Distance2(Vector3 A, Vector3 B)
        {
            float DX = A.X - B.X;
            float DY = A.Y - B.Y;
            return DX * DX + DY * DY;
        }
    }
}
