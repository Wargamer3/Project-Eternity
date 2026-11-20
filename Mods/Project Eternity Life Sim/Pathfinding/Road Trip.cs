using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class RoadTrip
    {
        public const float Inset = 32f;

        public static bool Try(PlayerCharacter Who, MapInfo Goal, Vector3 Spot, List<AutomatedAction> Steps, IList<NavCut> Cuts, PlacedPiece Ignore)
        {
            TownBook Book = TownLife.Book;
            if (Who == null || Book == null || Book.Towns.Count == 0 || Steps == null || WorldStream.Slot == null)
            {
                return false;
            }

            MapInfo Home;
            if (Who.SharedMapContex == null)
            {
                Home = null;
            }
            else
            {
                Home = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Home == null || Goal == null || Home.MapMapContainer == null || Goal.MapMapContainer == null)
            {
                return false;
            }

            Vector2 Start = WorldOf(Home, Who.Position);
            Vector2 End = WorldOf(Goal, Spot);
            List<Vector2> ListPoints = new List<Vector2>();
            if (!Book.Ride(Start.X, Start.Y, End.X, End.Y, ListPoints))
            {
                return false;
            }

            Steps.Add(new RoadTripAction(Who, ListPoints, Goal, Spot, Cuts, Ignore));
            return true;
        }

        public static bool NextChunk(float X, float Z, float ToX, float ToZ, float Size, out int NextX, out int NextZ)
        {
            float EdgeX;
            float EdgeZ;
            return Leave(X, Z, ToX, ToZ, Size, out EdgeX, out EdgeZ, out NextX, out NextZ);
        }

        public static bool Leave(float X, float Z, float ToX, float ToZ, float Size, out float EdgeX, out float EdgeZ, out int NextX, out int NextZ)
        {
            EdgeX = ToX;
            EdgeZ = ToZ;
            int CellX = (int)Math.Floor(X / Size);
            int CellZ = (int)Math.Floor(Z / Size);
            NextX = CellX;
            NextZ = CellZ;
            float DX = ToX - X;
            float DZ = ToZ - Z;
            if (DX * DX + DZ * DZ < 1f)
            {
                return false;
            }

            int GoalX = (int)Math.Floor(ToX / Size);
            int GoalZ = (int)Math.Floor(ToZ / Size);
            if (GoalX == CellX && GoalZ == CellZ)
            {
                return false;
            }

            float MinX = CellX * Size;
            float MinZ = CellZ * Size;
            float Best = float.MaxValue;
            int StepX = 0;
            int StepZ = 0;
            if (DX > 0.0001f)
            {
                float Hit = (MinX + Size - X) / DX;
                if (Hit >= 0f && Hit < Best)
                {
                    Best = Hit;
                    StepX = 1;
                    StepZ = 0;
                }
            }
            else if (DX < -0.0001f)
            {
                float Hit = (MinX - X) / DX;
                if (Hit >= 0f && Hit < Best)
                {
                    Best = Hit;
                    StepX = -1;
                    StepZ = 0;
                }
            }

            if (DZ > 0.0001f)
            {
                float Hit = (MinZ + Size - Z) / DZ;
                if (Hit >= 0f && Hit < Best)
                {
                    Best = Hit;
                    StepX = 0;
                    StepZ = 1;
                }
            }
            else if (DZ < -0.0001f)
            {
                float Hit = (MinZ - Z) / DZ;
                if (Hit >= 0f && Hit < Best)
                {
                    Best = Hit;
                    StepX = 0;
                    StepZ = -1;
                }
            }

            if (StepX == 0 && StepZ == 0)
            {
                return false;
            }

            EdgeX = X + DX * Best;
            EdgeZ = Z + DZ * Best;
            NextX = CellX + StepX;
            NextZ = CellZ + StepZ;
            return true;
        }

        public static Vector2 WorldOf(MapInfo Chunk, Vector3 Local)
        {
            float OriginX;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = (float)Chunk.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = (float)Chunk.MapMapContainer.OffsetY;
            }
            return new Vector2(OriginX + Local.X, OriginY + Local.Y);
        }
    }

    public class RoadTripAction : AutomatedAction
    {
        const float CloseEnough = 96f;

        readonly List<Vector2> Points;
        readonly MapInfo GoalMap;
        readonly Vector3 GoalSpot;
        readonly IList<NavCut> Cuts;
        readonly PlacedPiece Ignore;
        int Next = 1;
        FollowPath Leg;
        bool Crossing;
        bool Final;
        bool Failed;
        bool Finished;
        int AheadX;
        int AheadZ;
        Vector3 ExitLocal;
        Vector2 EntryWorld;

        MapInfo Stood
        {
            get
            {
                if (Owner == null || Owner.SharedMapContex == null)
                {
                    return null;
                }
                else
                {
                    return Owner.SharedMapContex.CurrentMapInfo;
                }
            }
        }

        public override Pose PoseNeeded
        {
            get
            {
                if (Leg == null)
                {
                    return Pose.Stand;
                }
                else
                {
                    return Leg.PoseNeeded;
                }
            }
        }

        public override Pose PoseLeft
        {
            get
            {
                if (Leg == null)
                {
                    return Pose.Stand;
                }
                else
                {
                    return Leg.PoseLeft;
                }
            }
        }

        public RoadTripAction(PlayerCharacter Owner, List<Vector2> Points, MapInfo Goal, Vector3 Spot, IList<NavCut> Cuts, PlacedPiece Ignore)
            : base("Follow Road", Owner)
        {
            if (Points != null)
            {
                this.Points = Points;
            }
            else
            {
                this.Points = new List<Vector2>();
            }
            GoalMap = Goal;
            GoalSpot = Spot;
            this.Cuts = Cuts;
            this.Ignore = Ignore;
        }

        public override void OnStarted()
        {
            OpenLeg();
        }

        public override void OnCancel()
        {
            if (Leg != null)
            {
                Leg.OnCancel();
            }
        }

        public override bool Update(GameTime gameTime)
        {
            if (Failed || Finished)
            {
                return false;
            }

            if (Leg == null && !OpenLeg())
            {
                return false;
            }

            if (Leg != null && Leg.Update(gameTime))
            {
                return true;
            }

            Leg = null;
            if (Final)
            {
                Finished = true;
                return false;
            }

            if (Crossing && !CrossInto())
            {
                return false;
            }

            return OpenLeg();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override AutomatedAction Copy()
        {
            RoadTripAction Copy = new RoadTripAction(Owner, new List<Vector2>(Points), GoalMap, GoalSpot, Cuts, Ignore);
            Copy.Next = Next;
            return Copy;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }

        bool OpenLeg()
        {
            for (int G = 0; G < 8; G++)
            {
                if (Finished || Failed)
                {
                    return false;
                }

                if (!Plan())
                {
                    return false;
                }

                if (Leg != null)
                {
                    Leg.OnStarted();
                    return true;
                }
            }

            Fail("Could not reach the interaction: no route between chunks.");
            return false;
        }

        bool Plan()
        {
            MapInfo Here = Stood;
            WorldSlot Slot = WorldStream.Slot;
            if (Here == null || Here.MapMapContainer == null || Slot == null || Points.Count < 2)
            {
                Fail("Could not reach the interaction: no route between chunks.");
                return false;
            }

            float Size = Slot.ChunkSize;
            Vector2 At = RoadTrip.WorldOf(Here, Owner.Position);
            while (Next < Points.Count - 1)
            {
                float DX = Points[Next].X - At.X;
                float DZ = Points[Next].Y - At.Y;
                if (DX * DX + DZ * DZ > CloseEnough * CloseEnough)
                {
                    break;
                }

                Next++;
            }

            Vector2 Aim = Points[Math.Min(Next, Points.Count - 1)];
            bool Last = Next >= Points.Count - 1;
            if (Inside(Here, Aim, Size))
            {
                float Selectedz;

                if (Last)
                {
                    Selectedz = GoalSpot.Z;
                }
                else
                {
                    Selectedz = Owner.Position.Z;
                }

                Vector3 Local = new Vector3(Aim.X - (float)Here.MapMapContainer.OffsetX, Aim.Y - (float)Here.MapMapContainer.OffsetY, Selectedz);
                if (Last && Here == GoalMap)
                {
                    Local = GoalSpot;
                }

                return Begin(Here, Local, Last, false);
            }

            float EdgeX;
            float EdgeZ;
            int StepX;
            int StepZ;
            if (!RoadTrip.Leave(At.X, At.Y, Aim.X, Aim.Y, Size, out EdgeX, out EdgeZ, out StepX, out StepZ))
            {
                Fail("Could not reach the interaction: no route between chunks.");
                return false;
            }

            if (!Slot.Holds(StepX, StepZ))
            {
                Fail("Could not reach the interaction: the road ahead has no ground.");
                return false;
            }

            float SpanX = Here.MapMapContainer.SpanX;
            float SpanY = Here.MapMapContainer.SpanY;
            float LocalX = EdgeX - (float)Here.MapMapContainer.OffsetX;
            float LocalY = EdgeZ - (float)Here.MapMapContainer.OffsetY;
            if (StepX > Here.ChunkX)
            {
                LocalX = SpanX - RoadTrip.Inset;
            }
            else if (StepX < Here.ChunkX)
            {
                LocalX = RoadTrip.Inset;
            }

            if (StepZ > Here.ChunkZ)
            {
                LocalY = SpanY - RoadTrip.Inset;
            }
            else if (StepZ < Here.ChunkZ)
            {
                LocalY = RoadTrip.Inset;
            }

            AheadX = StepX;
            AheadZ = StepZ;
            ExitLocal = new Vector3(LocalX, LocalY, Owner.Position.Z);
            float EnterX = EdgeX;
            float EnterZ = EdgeZ;
            if (StepX > Here.ChunkX)
            {
                EnterX = (Here.ChunkX + 1) * Size + RoadTrip.Inset;
            }
            else if (StepX < Here.ChunkX)
            {
                EnterX = Here.ChunkX * Size - RoadTrip.Inset;
            }

            if (StepZ > Here.ChunkZ)
            {
                EnterZ = (Here.ChunkZ + 1) * Size + RoadTrip.Inset;
            }
            else if (StepZ < Here.ChunkZ)
            {
                EnterZ = Here.ChunkZ * Size - RoadTrip.Inset;
            }

            EntryWorld = new Vector2(EnterX, EnterZ);
            return Begin(Here, ExitLocal, false, true);
        }

        bool Begin(MapInfo Here, Vector3 Local, bool Last, bool Cross)
        {
            float DX = Owner.Position.X - Local.X;
            float DY = Owner.Position.Y - Local.Y;
            bool Close = DX * DX + DY * DY <= CloseEnough * CloseEnough;
            List<PathSegment> ListPath;
            if (Close)
            {
                ListPath = new List<PathSegment>();
            }
            else
            {
                IList<NavCut> ListSelectedCuts;

                if (Last)
                {
                    ListSelectedCuts = Cuts;
                }
                else
                {
                    ListSelectedCuts = null;
                }

                PlacedPiece SelectedIgnore;

                if (Last)
                {
                    SelectedIgnore = Ignore;
                }
                else
                {
                    SelectedIgnore = null;
                }

                ListPath = CharacterJourney.FindRoute(Here, Owner.Position, Local, Owner, ListSelectedCuts, SelectedIgnore);
            }
            if (ListPath.Count == 0)
            {
                if (!Close)
                {
                    string SelectedNote;

                    if (Cross)
                    {
                        SelectedNote = "Could not reach the interaction: no route to the chunk border.";
                    }
                    else
                    {
                        SelectedNote = "Could not reach the interaction: no local route.";
                    }

                    Fail(SelectedNote);
                    return false;
                }

                if (Last)
                {
                    Finished = true;
                    return false;
                }

                if (Cross)
                {
                    Crossing = true;
                    Leg = null;
                    return CrossInto();
                }

                Next++;
                return true;
            }

            Crossing = Cross;
            Final = Last;
            Leg = new FollowPath(Owner, ListPath) { Frame = Here };
            return true;
        }

        bool CrossInto()
        {
            if (Enter())
            {
                Crossing = false;
                return true;
            }

            if (!Failed)
            {
                Fail("Could not reach the interaction: no route to the chunk border.");
            }

            return false;
        }

        bool Enter()
        {
            MapInfo Here = Stood;
            if (Here == null)
            {
                return false;
            }

            float DX = Owner.Position.X - ExitLocal.X;
            float DY = Owner.Position.Y - ExitLocal.Y;
            if (DX * DX + DY * DY > CloseEnough * CloseEnough)
            {
                return false;
            }

            MapInfo Ahead = WorldStream.Survey(AheadX, AheadZ);
            if (Ahead == null || Ahead.Heights == null)
            {
                Fail("Could not reach the interaction: the road ahead has no ground.");
                return false;
            }

            float OriginX;
            if (Ahead.MapMapContainer == null)
            {
                OriginX = 0f;
            }
            else
            {
                OriginX = (float)Ahead.MapMapContainer.OffsetX;
            }
            float OriginY;
            if (Ahead.MapMapContainer == null)
            {
                OriginY = 0f;
            }
            else
            {
                OriginY = (float)Ahead.MapMapContainer.OffsetY;
            }
            float Feet = HeightField.Stand(Ahead, EntryWorld.X - OriginX, EntryWorld.Y - OriginY);
            ChunkCross.Settle(Owner, EntryWorld.X, EntryWorld.Y, Feet);
            MapInfo Landed = Stood;
            return Landed != null && Landed.ChunkX == AheadX && Landed.ChunkZ == AheadZ;
        }

        static bool Inside(MapInfo Here, Vector2 World, float Size)
        {
            int X = (int)Math.Floor(World.X / Size);
            int Z = (int)Math.Floor(World.Y / Size);
            return Here.ChunkX == X && Here.ChunkZ == Z;
        }

        void Fail(string Note)
        {
            Failed = true;
            if (Owner != null && Owner.Logs != null)
            {
                Owner.Logs.AddLog(Note);
            }
        }
    }
}
