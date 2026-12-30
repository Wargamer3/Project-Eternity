using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Origin subtracted while one player is drawn. Push that player's chunk, or null in a dungeon.
    /// Gameplay keeps chunk-local coordinates plus the chunk's absolute offset.
    /// </summary>
    public static class WorldAnchor
    {
        public static double X { get; private set; }
        public static double Z { get; private set; }
        public static MapInfo View { get; private set; }

        static readonly double[] StackX;
        static readonly double[] StackZ;
        static readonly MapInfo[] StackView;
        static int Depth;

        static WorldAnchor()
        {
            StackX = new double[8];
            StackZ = new double[8];
            StackView = new MapInfo[8];
        }


        public static Vector3 Render(Vector3 Absolute)
        {
            return new Vector3((float)(Absolute.X - X), Absolute.Y, (float)(Absolute.Z - Z));
        }

        public static Vector3 Absolute(Vector3 Rendered)
        {
            return new Vector3((float)(Rendered.X + X), Rendered.Y, (float)(Rendered.Z + Z));
        }

        public static void Look(Camera3D Camera)
        {
            if (Camera == null)
            {
                return;
            }

            Camera.View = Matrix.CreateLookAt(Render(Camera.CameraPosition3D), Render(Camera.LookAtTarget), Vector3.Up);
        }

        public static void Push(MapInfo Chunk)
        {
            if (Depth < StackX.Length)
            {
                StackX[Depth] = X;
                StackZ[Depth] = Z;
                StackView[Depth] = View;
            }

            Depth++;
            View = Chunk;
            if (Chunk != null && Chunk.MapMapContainer != null)
            {
                X = Chunk.MapMapContainer.OffsetX;
                Z = Chunk.MapMapContainer.OffsetY;
            }
            else
            {
                X = 0d;
                Z = 0d;
            }
        }

        public static void Pop()
        {
            if (Depth <= 0)
            {
                return;
            }

            Depth--;
            if (Depth < StackX.Length)
            {
                X = StackX[Depth];
                Z = StackZ[Depth];
                View = StackView[Depth];
            }
        }
    }

    /// <summary>
    /// Physics frame for players who can meet. Distant players park on separate islands so contacts stay precise.
    /// </summary>
    public static class SimOrigin
    {
        public const float ParkStride = 16384f;
        public const float MergeDistance = NavMapGameManager.SimChunkRadius * 2f;

        public struct Frame
        {
            public double X;
            public double Z;
            public float Park;

            public bool Same(Frame Other)
            {
                return X == Other.X && Z == Other.Z && Park == Other.Park;
            }
        }

        struct Seat
        {
            public MapInfo Chunk;
            public double X;
            public double Z;
            public int Home;
        }

        struct Home
        {
            public double X;
            public double Z;
            public float Park;
        }

        static readonly Seat[] Seats;
        static readonly Home[] Homes;
        static readonly int[] Parent;
        static int SeatCount;
        static int HomeCount;

        static SimOrigin()
        {
            Seats = new Seat[4];
            Homes = new Home[4];
            Parent = new int[4];
        }


        public static void Rebuild(IList<PlayerOverseer> Players)
        {
            SeatCount = 0;
            HomeCount = 0;
            if (Players == null)
            {
                return;
            }

            for (int P = 0; P < Players.Count && SeatCount < Seats.Length; P++)
            {
                PlayerOverseer Player = Players[P];
                if (Player == null || Player.Session == null)
                {
                    continue;
                }

                PlayerCharacter Who;

                if (Player.Session.Controlled != null)
                {
                    Who = Player.Session.Controlled;
                }
                else
                {
                    Who = Player.Session.LifeSelection;
                }
                MapInfo Chunk;
                if (Who == null || Who.SharedMapContex == null)
                {
                    Chunk = null;
                }
                else
                {
                    Chunk = Who.SharedMapContex.CurrentMapInfo;
                }
                if (Chunk == null && Player.Cursor != null)
                {
                    Chunk = Player.Cursor.CurrentMapInfo;
                }

                if (Chunk == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                double LocalX;
                double LocalZ;
                if (Who != null)
                {
                    LocalX = Who.Position.X;
                    LocalZ = Who.Position.Y;
                }
                else
                {
                    LocalX = Player.Cursor.LocalPosition.X;
                    LocalZ = Player.Cursor.LocalPosition.Z;
                }

                Seats[SeatCount] = new Seat
                {
                    Chunk = Chunk,
                    X = Chunk.MapMapContainer.OffsetX + LocalX,
                    Z = Chunk.MapMapContainer.OffsetY + LocalZ
                };
                SeatCount++;
            }

            for (int P = 0; P < SeatCount; P++)
            {
                Parent[P] = P;
            }

            double Merge = MergeDistance * (double)MergeDistance;
            for (int S = 0; S < SeatCount; S++)
            {
                for (int J = S + 1; J < SeatCount; J++)
                {
                    bool Together = Seats[S].Chunk == Seats[J].Chunk;
                    if (!Together)
                    {
                        double DX = Seats[S].X - Seats[J].X;
                        double DZ = Seats[S].Z - Seats[J].Z;
                        Together = DX * DX + DZ * DZ <= Merge;
                    }

                    if (!Together)
                    {
                        continue;
                    }

                    int RootI = Find(S);
                    int RootJ = Find(J);
                    if (RootI != RootJ)
                    {
                        Parent[RootJ] = RootI;
                    }
                }
            }

            for (int S = 0; S < SeatCount; S++)
            {
                if (Find(S) != S)
                {
                    continue;
                }

                Homes[HomeCount] = new Home
                {
                    X = Seats[S].Chunk.MapMapContainer.OffsetX,
                    Z = Seats[S].Chunk.MapMapContainer.OffsetY,
                    Park = HomeCount * ParkStride
                };
                for (int I = 0; I < SeatCount; I++)
                {
                    if (Find(I) != S)
                    {
                        continue;
                    }

                    Seat Member = Seats[I];
                    Member.Home = HomeCount;
                    Seats[I] = Member;
                }

                HomeCount++;
            }
        }

        public static Frame Of(MapInfo Map)
        {
            if (SeatCount == 0 || Map == null)
            {
                return new Frame();
            }

            int Home = HomeOf(Map);
            return new Frame { X = Homes[Home].X, Z = Homes[Home].Z, Park = Homes[Home].Park };
        }

        public static Frame Of(double WorldX, double WorldY)
        {
            if (SeatCount == 0)
            {
                return new Frame();
            }

            int Home = Nearest(WorldX, WorldY);
            return new Frame { X = Homes[Home].X, Z = Homes[Home].Z, Park = Homes[Home].Park };
        }

        public static Vector3 Shift(MapInfo Map)
        {
            if (Map == null || Map.MapMapContainer == null)
            {
                return Vector3.Zero;
            }

            if (SeatCount == 0)
            {
                return ChunkOrigin.Shift(Map);
            }

            return Place(Of(Map), ChunkOrigin.Shift(Map));
        }

        public static Vector3 Shift(double WorldX, double WorldY)
        {
            if (SeatCount == 0)
            {
                return ChunkOrigin.Shift(WorldX, WorldY);
            }

            return Place(Of(WorldX, WorldY), ChunkOrigin.Shift(WorldX, WorldY));
        }

        public static Vector3 Move(Frame From, Frame To)
        {
            return new Vector3((float)(From.X - To.X) + (To.Park - From.Park), 0f, (float)(From.Z - To.Z));
        }

        public static Vector3 ToRender(Vector3 Sim)
        {
            Frame Home = Of(WorldAnchor.View);
            return new Vector3(Sim.X - Home.Park + (float)(Home.X - WorldAnchor.X), Sim.Y, Sim.Z + (float)(Home.Z - WorldAnchor.Z));
        }

        static Vector3 Place(Frame Home, Vector3 Absolute)
        {
            return new Vector3((float)(Absolute.X - Home.X) + Home.Park, Absolute.Y, (float)(Absolute.Z - Home.Z));
        }

        static int Find(int Index)
        {
            while (Parent[Index] != Index)
            {
                Parent[Index] = Parent[Parent[Index]];
                Index = Parent[Index];
            }

            return Index;
        }

        static int HomeOf(MapInfo Map)
        {
            for (int S = 0; S < SeatCount; S++)
            {
                if (Seats[S].Chunk == Map)
                {
                    return Seats[S].Home;
                }
            }

            if (Map.MapMapContainer == null)
            {
                return 0;
            }

            double CenterX = Map.MapMapContainer.OffsetX + Map.MapMapContainer.SpanX * 0.5d;
            double CenterZ = Map.MapMapContainer.OffsetY + Map.MapMapContainer.SpanY * 0.5d;
            return Nearest(CenterX, CenterZ);
        }

        static int Nearest(double WorldX, double WorldZ)
        {
            int Best = 0;
            double BestDist = double.MaxValue;
            for (int S = 0; S < SeatCount; S++)
            {
                double DX = Seats[S].X - WorldX;
                double DZ = Seats[S].Z - WorldZ;
                double Dist = DX * DX + DZ * DZ;
                if (Dist < BestDist)
                {
                    BestDist = Dist;
                    Best = Seats[S].Home;
                }
            }

            return Best;
        }
    }

    public static class ChunkOrigin
    {
        public static Vector3 Shift(MapInfo Map)
        {
            if (Map == null || Map.MapMapContainer == null)
            {
                return Vector3.Zero;
            }

            return new Vector3(Map.MapMapContainer.OffsetX, 0f, Map.MapMapContainer.OffsetY);
        }

        public static Vector3 Shift(double WorldX, double WorldY)
        {
            return new Vector3((float)WorldX, 0f, (float)WorldY);
        }

        // Draw offset: the absolute chunk corner, minus the anchor pushed for this pane.
        public static Vector3 Near(MapInfo Map)
        {
            return WorldAnchor.Render(Shift(Map));
        }

        public static Vector3 Near(double WorldX, double WorldY)
        {
            return WorldAnchor.Render(Shift(WorldX, WorldY));
        }

        public static Vector3 Shift(PlacedPiece Piece, Vector3 Fallback)
        {
            if ((Piece == null || Piece.Structure == null))
            {
                return Fallback;
            }
            else
            {
                return Near(Piece.Structure.OriginX, Piece.Structure.OriginY);
            }
        }

        public static Vector3 Camera(MapInfo Map, Vector3 RenderPosition)
        {
            return RenderPosition + Shift(Map);
        }

        public static Vector3 ModelWorld(Vector3 Position, Vector3 Shift)
        {
            return new Vector3(Position.X + Shift.X, Position.Z + Shift.Y, Position.Y + Shift.Z);
        }

        // Moves a chunk-local simulation point (X, Y ground, Z height) into another chunk's local frame.
        public static Vector3 Rebase(Vector3 Position, MapInfo From, MapInfo To)
        {
            double OriginX;
            if (From == null || From.MapMapContainer == null)
            {
                OriginX = 0d;
            }
            else
            {
                OriginX = From.MapMapContainer.OffsetX;
            }
            double OriginY;
            if (From == null || From.MapMapContainer == null)
            {
                OriginY = 0d;
            }
            else
            {
                OriginY = From.MapMapContainer.OffsetY;
            }
            return Rebase(Position, OriginX, OriginY, To);
        }

        public static Vector3 Rebase(Vector3 Position, double OriginX, double OriginY, MapInfo To)
        {
            double OffsetX;
            if (To == null || To.MapMapContainer == null)
            {
                OffsetX = 0d;
            }
            else
            {
                OffsetX = To.MapMapContainer.OffsetX;
            }
            double OffsetY;
            if (To == null || To.MapMapContainer == null)
            {
                OffsetY = 0d;
            }
            else
            {
                OffsetY = To.MapMapContainer.OffsetY;
            }
            return new Vector3((float)(OriginX + Position.X - OffsetX), (float)(OriginY + Position.Y - OffsetY), Position.Z);
        }

        public static Vector3 PieceToChunk(MapInfo Area, PlacedPiece Piece, Vector3 Position)
        {
            if (Piece == null || Piece.Structure == null)
            {
                return Position;
            }

            return ChunkOrigin.Rebase(Position, Piece.Structure.OriginX, Piece.Structure.OriginY, Area);
        }

        public static Vector3 ChunkToPiece(PlayerCharacter Character, PlacedPiece Piece, Vector3 Position)
        {
            if (Piece == null || Piece.Structure == null)
            {
                return Position;
            }

            MapInfo Here;
            if (Character == null || Character.SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = Character.SharedMapContex.CurrentMapInfo;
            }
            double OffsetX;
            if (Here == null || Here.MapMapContainer == null)
            {
                OffsetX = 0d;
            }
            else
            {
                OffsetX = Here.MapMapContainer.OffsetX;
            }
            double OffsetY;
            if (Here == null || Here.MapMapContainer == null)
            {
                OffsetY = 0d;
            }
            else
            {
                OffsetY = Here.MapMapContainer.OffsetY;
            }
            Position.X -= (float)(Piece.Structure.OriginX - OffsetX);
            Position.Y -= (float)(Piece.Structure.OriginY - OffsetY);
            return Position;
        }
    }

    public static class ChunkCross
    {
        public static List<MapInfo> Maps;
        // Where in its list the last chunk was found: the next place asked for is most often in the same one.
        private static int LastFoundIndex;

        public static MapInfo At(float WorldX, float WorldY)
        {
            return At(Maps, WorldX, WorldY);
        }

        internal static MapInfo At(List<MapInfo> ListMaps, double WorldX, double WorldY)
        {
            if (ListMaps == null)
            {
                return null;
            }

            int LastIndex = LastFoundIndex;
            if (LastIndex < ListMaps.Count && Covers(ListMaps[LastIndex], WorldX, WorldY))
            {
                return ListMaps[LastIndex];
            }

            for (int M = 0; M < ListMaps.Count; M++)
            {
                if (Covers(ListMaps[M], WorldX, WorldY))
                {
                    LastFoundIndex = M;
                    return ListMaps[M];
                }
            }

            return null;
        }

        private static bool Covers(MapInfo Map, double WorldX, double WorldY)
        {
            if (Map == null || Map.MapMapContainer == null || Map.MapMapContainer.SpanX <= 0f || Map.MapMapContainer.SpanY <= 0f)
            {
                return false;
            }

            float X = Map.MapMapContainer.OffsetX;
            float Y = Map.MapMapContainer.OffsetY;
            return WorldX >= X && WorldY >= Y && WorldX < X + Map.MapMapContainer.SpanX && WorldY < Y + Map.MapMapContainer.SpanY;
        }

        public static bool Outside(MapInfo Here, float LocalX, float LocalY)
        {
            if (Here == null || Here.MapMapContainer == null || Here.MapMapContainer.SpanX <= 0f)
            {
                return false;
            }

            return LocalX < 0f || LocalY < 0f || LocalX >= Here.MapMapContainer.SpanX || LocalY >= Here.MapMapContainer.SpanY;
        }

        public static bool Settle(PlayerCharacter Who, float WorldX, float WorldY, float Height)
        {
            if (Who == null || Who.SharedMapContex == null)
            {
                return false;
            }

            MapInfo Here = Who.SharedMapContex.CurrentMapInfo;
            MapInfo Next = At(WorldX, WorldY);
            if (Next == null)
            {
                Next = Here;
            }

            if (Next != null && Next != Here && Next.Kind == GroundKind.Grid && (Next.MapMapContainer == null || Next.MapMapContainer.ActiveMap == null))
            {
                Next = Here;
            }

            if (Next != Here && Next != null)
            {
                Next.Adopt(Who);
            }

            MapInfo Landed = Who.SharedMapContex.CurrentMapInfo;
            if (Here != null && Landed != Here && Landed == Next)
            {
                Who.Movement.Locomotion.RebaseStride(Here, Landed);
            }
            float OriginX;
            if (Landed == null || Landed.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = Landed.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Landed == null || Landed.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = Landed.MapMapContainer.OffsetY;
            }
            Who.Position = new Vector3(WorldX - OriginX, WorldY - OriginY, Height);
            return Next != Here && Who.SharedMapContex.CurrentMapInfo == Next;
        }

        // The two chunks and the world chunks the segment between them crosses or passes within the margin of. The points are in the world model space.
        // A chunk outside the world, such as a dungeon floor, has no neighbours.
        public static List<MapInfo> ChunksAlong(MapInfo From, MapInfo To, Vector3 Start, Vector3 End, float Margin)
        {
            List<MapInfo> ListCrossedChunk = new List<MapInfo>();
            ListCrossedChunk.Add(From);
            if (To != null && To != From)
            {
                ListCrossedChunk.Add(To);
            }

            if (Maps == null || !Maps.Contains(From))
            {
                return ListCrossedChunk;
            }

            foreach (MapInfo CrossedChunk in Maps)
            {
                if (CrossedChunk == null || CrossedChunk == From || CrossedChunk == To || CrossedChunk.MapMapContainer == null || CrossedChunk.MapMapContainer.SpanX <= 0f)
                {
                    continue;
                }

                float Left = CrossedChunk.MapMapContainer.OffsetX - Margin;
                float Back = CrossedChunk.MapMapContainer.OffsetY - Margin;
                float Right = CrossedChunk.MapMapContainer.OffsetX + CrossedChunk.MapMapContainer.SpanX + Margin;
                float Front = CrossedChunk.MapMapContainer.OffsetY + CrossedChunk.MapMapContainer.SpanY + Margin;
                float Entry = 0f;
                float Exit = 1f;
                if (ClipSegment(Start.X, End.X, Left, Right, ref Entry, ref Exit) && ClipSegment(Start.Z, End.Z, Back, Front, ref Entry, ref Exit))
                {
                    ListCrossedChunk.Add(CrossedChunk);
                }
            }

            return ListCrossedChunk;
        }

        // Keeps the part of the segment that is between the two sides on one axis. False when none of it is.
        private static bool ClipSegment(float Start, float End, float LowSide, float HighSide, ref float Entry, ref float Exit)
        {
            float Way = End - Start;
            if (Math.Abs(Way) < .001f)
            {
                return Start >= LowSide && Start <= HighSide;
            }

            float LowCrossing = (LowSide - Start) / Way;
            float HighCrossing = (HighSide - Start) / Way;
            Entry = Math.Max(Entry, Math.Min(LowCrossing, HighCrossing));
            Exit = Math.Min(Exit, Math.Max(LowCrossing, HighCrossing));
            return Entry <= Exit;
        }

        // The chunk and the world chunks whose ground comes within the radius of the position, in the chunk's frame, the chunk first.
        // A chunk outside the world, such as a dungeon floor, has no neighbours.
        public static List<MapInfo> ChunksNear(MapInfo Here, Vector3 Position, float Radius)
        {
            List<MapInfo> ListNearChunk = new List<MapInfo>();
            ListNearChunk.Add(Here);
            if (Maps == null || Here.MapMapContainer == null || !Maps.Contains(Here))
            {
                return ListNearChunk;
            }

            double WorldX = Here.MapMapContainer.OffsetX + Position.X;
            double WorldY = Here.MapMapContainer.OffsetY + Position.Y;
            foreach (MapInfo Neighbor in Maps)
            {
                if (Neighbor == null || Neighbor == Here || Neighbor.MapMapContainer == null || Neighbor.MapMapContainer.SpanX <= 0f || Neighbor.MapMapContainer.SpanY <= 0f)
                {
                    continue;
                }

                double Left = Neighbor.MapMapContainer.OffsetX;
                double Back = Neighbor.MapMapContainer.OffsetY;
                double NearestX = Math.Max(Left, Math.Min(WorldX, Left + Neighbor.MapMapContainer.SpanX));
                double NearestY = Math.Max(Back, Math.Min(WorldY, Back + Neighbor.MapMapContainer.SpanY));
                double DistanceX = WorldX - NearestX;
                double DistanceY = WorldY - NearestY;
                if (DistanceX * DistanceX + DistanceY * DistanceY <= Radius * Radius)
                {
                    ListNearChunk.Add(Neighbor);
                }
            }

            return ListNearChunk;
        }
    }

    public static class ChunkRing
    {
        public static void Around(MapInfo Center, float SpanX, float SpanY, out List<MapInfo> All, out MapInfo Far)
        {
            All = new List<MapInfo>();
            if (Center == null || Center.MapMapContainer == null)
            {
                Far = null;
                return;
            }

            Center.MapMapContainer.OffsetX = 0;
            Center.MapMapContainer.OffsetY = 0;
            Center.MapMapContainer.SpanX = SpanX;
            Center.MapMapContainer.SpanY = SpanY;
            MapInfo[,] ArrayGrid = new MapInfo[3, 3];
            ArrayGrid[1, 1] = Center;
            All.Add(Center);
            for (int Y = -1; Y <= 1; Y++)
            {
                for (int X = -1; X <= 1; X++)
                {
                    if (X == 0 && Y == 0)
                    {
                        continue;
                    }

                    MapInfo Shell = ShellAt("Grass " + (X + 1) + " " + (Y + 1), X * SpanX, Y * SpanY, SpanX, SpanY);
                    ArrayGrid[X + 1, Y + 1] = Shell;
                    All.Add(Shell);
                }
            }

            for (int Y = 0; Y < 3; Y++)
            {
                for (int X = 0; X < 3; X++)
                {
                    if (X + 1 < 3)
                    {
                        Join(ArrayGrid[X, Y], ArrayGrid[X + 1, Y], new Vector3(SpanX, SpanY * 0.5f, 0f), new Vector3(0f, SpanY * 0.5f, 0f));
                    }

                    if (Y + 1 < 3)
                    {
                        Join(ArrayGrid[X, Y], ArrayGrid[X, Y + 1], new Vector3(SpanX * 0.5f, SpanY, 0f), new Vector3(SpanX * 0.5f, 0f, 0f));
                    }
                }
            }

            Far = ShellAt("Grass Far", 10000f, 0f, SpanX, SpanY);
            All.Add(Far);
        }

        static MapInfo ShellAt(string Name, float X, float Y, float SpanX, float SpanY)
        {
            MapInfo Shell = new MapInfo(new MapContainer(Name, null), null, null);
            Shell.MapMapContainer.OffsetX = (long)Math.Round(X);
            Shell.MapMapContainer.OffsetY = (long)Math.Round(Y);
            Shell.MapMapContainer.SpanX = SpanX;
            Shell.MapMapContainer.SpanY = SpanY;
            return Shell;
        }

        public static void Border(MapInfo A, MapInfo B)
        {
            if (A == null || B == null || A == B || A.MapMapContainer == null || B.MapMapContainer == null)
            {
                return;
            }

            int DX = B.ChunkX - A.ChunkX;
            int DZ = B.ChunkZ - A.ChunkZ;
            if (Math.Abs(DX) + Math.Abs(DZ) != 1)
            {
                return;
            }

            if (A.ListLink != null)
            {
                for (int L = 0; L < A.ListLink.Count; L++)
                {
                    ChunkHop Link = A.ListLink[L];
                    if (Link != null && Link.Joins(A, B))
                    {
                        return;
                    }
                }
            }

            float SpanX = A.MapMapContainer.SpanX;
            float SpanY = A.MapMapContainer.SpanY;
            float OtherX = B.MapMapContainer.SpanX;
            float OtherY = B.MapMapContainer.SpanY;
            if (SpanX <= 1f || SpanY <= 1f || OtherX <= 1f || OtherY <= 1f)
            {
                return;
            }

            if (DX == 1)
            {
                Join(A, B, new Vector3(SpanX, SpanY * 0.5f, 0f), new Vector3(0f, OtherY * 0.5f, 0f));
            }
            else if (DX == -1)
            {
                Join(B, A, new Vector3(OtherX, OtherY * 0.5f, 0f), new Vector3(0f, SpanY * 0.5f, 0f));
            }
            else if (DZ == 1)
            {
                Join(A, B, new Vector3(SpanX * 0.5f, SpanY, 0f), new Vector3(OtherX * 0.5f, 0f, 0f));
            }
            else
            {
                Join(B, A, new Vector3(OtherX * 0.5f, OtherY, 0f), new Vector3(SpanX * 0.5f, 0f, 0f));
            }
        }

        static void Join(MapInfo A, MapInfo B, Vector3 From, Vector3 To)
        {
            if (A == null || B == null)
            {
                return;
            }

            ChunkHop Hop = new ChunkHop();
            Hop.Name = "Border";
            Hop.FromChunk = A;
            Hop.ToChunk = B;
            Hop.FromPosition = From;
            Hop.ToPosition = To;
            Hop.IsOpen = true;
            A.ListLink.Add(Hop);
            B.ListLink.Add(Hop.Reversed());
            A.AddNeighbour(B);
            B.AddNeighbour(A);
        }
    }
}
