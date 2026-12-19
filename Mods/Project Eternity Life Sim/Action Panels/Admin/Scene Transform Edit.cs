using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ScenePointSnap
    {
        internal readonly SceneTransformEdit Edit;
        readonly SceneGroup Group;
        internal readonly Vector3[] Points;
        readonly PlacedPiece[] Owners;
        readonly MapInfo[] Chunks;
        readonly BoxVolume[] Bounds;
        internal int Count, FloorOffset;
        internal bool Orienting, Hovering;
        internal Vector3 Hover, Offset;
        // What the hovered point snapped to, such as a corner or a socket.
        public string HoverLabel = string.Empty;
        internal float Turn;
        internal string Message;

        internal ScenePointSnap(SceneGroup Group, MapInfo Chunk, PlaySession Session)
        {
            this.Group = Group;
            Edit = new SceneTransformEdit(Group, Chunk, Session, "point-to-point snap");
            Points = new Vector3[4];
            Owners = new PlacedPiece[4];
            Chunks = new MapInfo[4];
            Bounds = new BoxVolume[4];
            Message = "Pick a point on the selection.";
        }

        internal static Vector3 MoveFromAnchor(Vector3 Center, Vector3 Source, Vector3 Target, float Turn)
        {
            Vector3 Rotated = Center + Vector3.Transform(Source - Center, Matrix.CreateRotationY(-Turn));
            return CursorGround.From(Target - Rotated);
        }

        internal bool Choosing { get { return Count < 2 || Orienting && Count < 4; } }

        internal void Aim(ChunkSurfaceHit Hit, bool Click)
        {
            PlacedPiece Piece = Hit.Furniture;
            if (Piece == null)
            {
                Piece = Hit.Building;
            }
            bool Source = Count == 0 || Count == 2;
            Hovering = Choosing && Hit.Chunk != null && Source == (Piece != null && Group.DicSelected.ContainsKey(Piece));
            if (!Hovering)
            {
                return;
            }
            SceneSnapPoints Snap = new SceneSnapPoints(Hit);
            Hover = Snap.Point;
            HoverLabel = Snap.GetLabel();
            if (!Click)
            {
                return;
            }
            if (Count >= 2)
            {
                Vector3 Delta = Hover - Points[Count - 2];
                if (Delta.X * Delta.X + Delta.Z * Delta.Z < .01f)
                {
                    Message = "Choose a second point farther away horizontally to set the heading.";
                    return;
                }
            }
            Points[Count] = Hover;
            Owners[Count] = Piece;
            Chunks[Count] = Hit.Chunk;
            if (Piece != null)
            {
                Bounds[Count] = Piece.Body;
            }
            Count++;
            if (Count == 1 || Count == 3)
            {
                Message = "Pick the corresponding destination point.";
                return;
            }
            if (Count == 2)
            {
                FloorOffset = -Owners[0].Floor;
                if (Piece != null)
                {
                    FloorOffset += Piece.Floor;
                }
            }
            if (Count == 4)
            {
                Vector3 From = Points[2] - Points[0];
                Vector3 To = Points[3] - Points[1];
                Turn = MathHelper.WrapAngle(MathF.Atan2(To.Z, To.X) - MathF.Atan2(From.Z, From.X));
            }
            Offset = MoveFromAnchor(Edit.CenterWorld, Points[0], Points[1], Turn);
            Edit.SetDestination(Offset, Turn);
            Edit.SetFloorOffset(FloorOffset);
            Message = "Review the placement, then apply or cancel.";
        }

        internal bool Apply()
        {
            if (Choosing)
            {
                return false;
            }
            for (int P = 0; P < Count; P++)
            {
                if (Owners[P] != null && (!PieceTransformEdit.Present(Chunks[P], Owners[P]) || !Owners[P].Body.Equals(Bounds[P])))
                {
                    return false;
                }
            }
            return Edit.Switch();
        }
    }

    internal sealed class SceneTransformEdit : WorldEdit
    {
        sealed class Member : IComparable<Member>
        {
            internal readonly PlacedPiece Piece;
            internal readonly Structure StartHouse;
            internal Structure EndHouse;
            internal bool Mounting;
            readonly Guid CatalogId;
            internal readonly FurnitureItem Furniture;
            internal readonly BuildingItem Building;
            readonly RoomHeader Room;
            internal readonly Vector3 Arm;
            internal readonly Vector3 Start;
            internal readonly MapInfo StartChunk;
            internal readonly float StartAngle;
            internal readonly int StartFloor;
            internal int EndFloor;
            readonly Vector3 StartSize;
            Vector3 EndSize;
            internal Vector3 End;
            internal MapInfo EndChunk;
            internal float EndAngle;
            internal float Middle;
            internal float HalfSpan;
            readonly int Order;
            public readonly float StartPitch;
            public readonly float StartRoll;
            public float EndPitch;
            public float EndRoll;

            internal Member(PlacedPiece Piece, MapInfo Chunk, Vector3 Arm, int Order)
            {
                this.Order = Order;
                this.Piece = Piece;
                this.Arm = Arm;
                StartHouse = EndHouse = Piece.Structure;
                CatalogId = Piece.CatalogMemberId;
                Start = End = Piece.Position;
                StartAngle = EndAngle = Piece.Angle;
                StartFloor = EndFloor = Piece.Floor;
                StartChunk = EndChunk = Chunk;
                StartSize = EndSize = new Vector3(Piece.Width, Piece.Length, Piece.Height);
                StartPitch = Piece.Pitch;
                StartRoll = Piece.Roll;
                EndPitch = StartPitch;
                EndRoll = StartRoll;
                IList<FurnitureItem> ListFurniture = Chunk.LooseFurniture;
                if (StartHouse != null)
                {
                    ListFurniture = StartHouse.Furniture;
                }
                foreach (FurnitureItem Furnishing in ListFurniture)
                {
                    if (Furnishing == Piece)
                    {
                        Furniture = Furnishing;
                        if (Furnishing.RoomProp && StartHouse == null && Chunk.Landmarks != null)
                        {
                            foreach (LandmarkHeader Landmark in Chunk.Landmarks)
                            {
                                if (Landmark.Rooms == null)
                                {
                                    continue;
                                }
                                foreach (RoomHeader StoredRoom in Landmark.Rooms)
                                {
                                    if (StoredRoom.Props != null && StoredRoom.Props.Contains(Furnishing))
                                    {
                                        Room = StoredRoom;
                                        return;
                                    }
                                }
                            }
                        }
                        return;
                    }
                }
                IList<BuildingItem> ListBuildings = Chunk.LooseBuildings;
                if (StartHouse != null)
                {
                    ListBuildings = StartHouse.Buildings;
                }
                foreach (BuildingItem Part in ListBuildings)
                {
                    if (Part == Piece)
                    {
                        Building = Part;
                        break;
                    }
                }
            }

            internal void ProjectFootprint(Vector2 Axis)
            {
                bool HasBrushes = Furniture != null && Furniture.Brushes != null && Furniture.Brushes.Count > 0;
                BoxVolume Bounds = HasBrushes ? Furniture.Body : Piece.Reach();
                Vector2 Center = new Vector2(Arm.X + (Bounds.Position.X - Start.X), Arm.Y + (Bounds.Position.Y - Start.Y));
                Middle = Vector2.Dot(Center, Axis);
                HalfSpan = BoxVolume.ReachOn(Bounds, Axis.X, Axis.Y);
                if (!HasBrushes)
                {
                    return;
                }
                float Minimum = Middle - HalfSpan;
                float Maximum = Middle + HalfSpan;
                foreach (ConvexBrush Brush in Furniture.Brushes)
                {
                    if (Brush != null)
                    {
                        foreach (Vector3 Point in Brush.SolidPoints())
                        {
                            Vector2 Local = new Vector2(Arm.X + (Point.X - Start.X), Arm.Y + (Point.Z - Start.Y));
                            float At = Vector2.Dot(Local, Axis);
                            Minimum = Math.Min(Minimum, At);
                            Maximum = Math.Max(Maximum, At);
                        }
                    }
                }
                Middle = (Minimum + Maximum) * .5f;
                HalfSpan = (Maximum - Minimum) * .5f;
            }

            public int CompareTo(Member Other)
            {
                int ByCenter = Middle.CompareTo(Other.Middle);
                if (ByCenter != 0)
                {
                    return ByCenter;
                }
                return Order.CompareTo(Other.Order);
            }

            internal void SetDestination(Vector3 Offset, float Turn, MapInfo MountChunk = null, Structure MountHouse = null)
            {
                Vector3 Position = Start + Offset;
                float Angle = StartAngle;
                if (Turn != 0f)
                {
                    Position += Vector3.Transform(Arm, Matrix.CreateRotationZ(Turn)) - Arm;
                    Angle = MathHelper.WrapAngle(StartAngle + Turn);
                }
                SetDestinationPosition(Position.X, Position.Y, Position.Z, Angle, MountChunk, MountHouse);
            }

            internal bool SetNumericDestination(double OffsetX, double OffsetY, double Height, double Turn)
            {
                double Cos = Math.Cos(Turn);
                double Sin = Math.Sin(Turn);
                double X = Start.X + OffsetX + Arm.X * (Cos - 1d) - Arm.Y * Sin;
                double Y = Start.Y + OffsetY + Arm.X * Sin + Arm.Y * (Cos - 1d);
                float Angle = StartAngle;
                if (Turn != 0d)
                {
                    Angle = MathHelper.WrapAngle(Convert.ToSingle(StartAngle + Turn));
                }
                SetDestinationPosition(X, Y, Start.Z + Height, Angle);
                return End != Start || EndAngle != StartAngle || EndChunk != StartChunk;
            }

            void SetDestinationPosition(double X, double Y, double Height, float Angle, MapInfo MountChunk = null, Structure MountHouse = null)
            {
                Mounting = MountChunk != null && Furniture != null;
                EndHouse = StartHouse;
                EndChunk = StartChunk;
                if (Mounting)
                {
                    EndHouse = MountHouse;
                    EndChunk = MountChunk;
                }
                End = new Vector3(Convert.ToSingle(X), Convert.ToSingle(Y), Convert.ToSingle(Height));
                EndAngle = Angle;
                if (!Mounting && End == Start && EndAngle == StartAngle)
                {
                    return;
                }
                if (!float.IsFinite(End.X) || !float.IsFinite(End.Y) || !float.IsFinite(End.Z))
                {
                    EndChunk = null;
                    return;
                }
                if (StartChunk.MapMapContainer == null || EndChunk.MapMapContainer == null || EndChunk.MapMapContainer.SpanX <= 0f)
                {
                    return;
                }
                double WorldX = X + StartChunk.MapMapContainer.OffsetX;
                double WorldY = Y + StartChunk.MapMapContainer.OffsetY;
                if (StartHouse != null)
                {
                    WorldX = X + StartHouse.OriginX;
                    WorldY = Y + StartHouse.OriginY;
                }
                double LocalX = WorldX - EndChunk.MapMapContainer.OffsetX;
                double LocalY = WorldY - EndChunk.MapMapContainer.OffsetY;
                if (LocalX < 0d || LocalY < 0d || LocalX >= EndChunk.MapMapContainer.SpanX || LocalY >= EndChunk.MapMapContainer.SpanY)
                {
                    EndChunk = ChunkCross.At(ChunkCross.Maps, WorldX, WorldY);
                }
                if (EndHouse != null && EndHouse != StartHouse)
                {
                    End.X = Convert.ToSingle(WorldX - EndHouse.OriginX);
                    End.Y = Convert.ToSingle(WorldY - EndHouse.OriginY);
                }
                else if (EndHouse == null && EndChunk != null && (EndChunk != StartChunk || StartHouse != null))
                {
                    End.X = Convert.ToSingle(WorldX - EndChunk.MapMapContainer.OffsetX);
                    End.Y = Convert.ToSingle(WorldY - EndChunk.MapMapContainer.OffsetY);
                }
            }

            bool OwnerChanges()
            {
                return StartHouse != EndHouse || StartHouse == null && StartChunk != EndChunk;
            }

            internal bool CanResize()
            {
                return ModelBlocks.Name(Furniture, Building).Length > 0;
            }

            static bool ValidDimension(float Value, float StartValue)
            {
                return float.IsFinite(Value) && (Value >= 1f || Value == StartValue);
            }

            internal bool SetDimensions(Vector3 Size)
            {
                if (!CanResize() || !ValidDimension(Size.X, StartSize.X) || !ValidDimension(Size.Y, StartSize.Y) || !ValidDimension(Size.Z, StartSize.Z))
                {
                    return false;
                }
                EndSize = Size;
                return true;
            }

            public bool SupportsFullRotation()
            {
                return Furniture != null && Furniture.SupportsFullRotation();
            }

            public bool StartsTilted()
            {
                return StartPitch != 0f || StartRoll != 0f;
            }

            // Sets the model tilt of a decorative piece. Pieces without full rotation keep their tilt.
            public void SetTilt(float Pitch, float Roll)
            {
                if (SupportsFullRotation())
                {
                    EndPitch = Pitch;
                    EndRoll = Roll;
                }
            }

            public void AddTilt(float PitchOffset, float RollOffset)
            {
                SetTilt(MathHelper.WrapAngle(StartPitch + PitchOffset), MathHelper.WrapAngle(StartRoll + RollOffset));
            }

            internal bool Changed()
            {
                if (StartPitch != EndPitch || StartRoll != EndRoll)
                {
                    return true;
                }

                return OwnerChanges() || Start != End || StartAngle != EndAngle || StartChunk != EndChunk || StartFloor != EndFloor || StartSize != EndSize;
            }

            internal bool Ready(bool Applied, HashSet<Structure> SetEmptiedHouses)
            {
                MapInfo From = StartChunk;
                MapInfo To = EndChunk;
                Vector3 Position = Start;
                float Angle = StartAngle;
                int Floor = StartFloor;
                Vector3 Size = StartSize;
                float ExpectedPitch = StartPitch;
                float ExpectedRoll = StartRoll;
                Structure FromHouse = StartHouse;
                Structure ToHouse = EndHouse;
                if (Applied)
                {
                    From = EndChunk;
                    To = StartChunk;
                    Position = End;
                    Angle = EndAngle;
                    Floor = EndFloor;
                    Size = EndSize;
                    ExpectedPitch = EndPitch;
                    ExpectedRoll = EndRoll;
                    FromHouse = EndHouse;
                    ToHouse = StartHouse;
                }
                if (To == null || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(To.ChunkX, To.ChunkZ), out MapInfo Loaded) || To != Loaded)
                {
                    return false;
                }
                if (!Applied && EndFloor != StartFloor && (EndFloor < 0 || EndFloor > BuildFloor.Highest))
                {
                    return false;
                }
                if (Piece.Structure != FromHouse || Piece.Position != Position || Piece.Angle != Angle || Piece.Floor != Floor || !PieceTransformEdit.Present(From, Piece))
                {
                    return false;
                }
                if (StartSize != EndSize && (!CanResize() || Piece.Width != Size.X || Piece.Length != Size.Y || Piece.Height != Size.Z))
                {
                    return false;
                }
                if (Piece.Pitch != ExpectedPitch || Piece.Roll != ExpectedRoll)
                {
                    return false;
                }
                if (FromHouse != null && (Furniture == null || !FromHouse.Furniture.Contains(Furniture)) && (Building == null || !FromHouse.Buildings.Contains(Building)))
                {
                    return false;
                }
                if (ToHouse != null && ToHouse != FromHouse)
                {
                    if (ToHouse.World != WorldStream.Structures || !ToHouse.PiecesLoaded)
                    {
                        return false;
                    }
                    Structure Registered = ToHouse.World.Find(ToHouse.Id);
                    if (ToHouse.Alive)
                    {
                        if (Registered != ToHouse)
                        {
                            return false;
                        }
                    }
                    else if (!SetEmptiedHouses.Contains(ToHouse) || Registered != null || ToHouse.Count != 0
                        || ToHouse.Lot != null && (ToHouse.Lot.Structure != null || ToHouse.Lot.StructureId != 0))
                    {
                        return false;
                    }
                }
                if (Furniture != null && OwnerChanges())
                {
                    bool InRoom = Room != null && From == StartChunk && FromHouse == null;
                    if (Room != null && (!Room.PropsOpen || Room.Props == null || Room.Props.Contains(Furniture) != InRoom))
                    {
                        return false;
                    }
                    if (Mounting)
                    {
                        Guid ExpectedCatalogId = CatalogId;
                        if (Applied)
                        {
                            ExpectedCatalogId = Guid.Empty;
                        }
                        if (Furniture.RoomProp != InRoom || Furniture.CatalogMemberId != ExpectedCatalogId)
                        {
                            return false;
                        }
                    }
                }
                return true;
            }

            internal void Move(bool Applied, PlaySession Session, WorldSlot Slot)
            {
                MapInfo From = StartChunk;
                MapInfo To = EndChunk;
                Vector3 Position = End;
                float Angle = EndAngle;
                Structure FromHouse = StartHouse;
                Structure ToHouse = EndHouse;
                int Floor = EndFloor;
                Vector3 Size = EndSize;
                float Pitch = EndPitch;
                float Roll = EndRoll;
                if (Applied)
                {
                    From = EndChunk;
                    To = StartChunk;
                    Position = Start;
                    Angle = StartAngle;
                    FromHouse = EndHouse;
                    ToHouse = StartHouse;
                    Floor = StartFloor;
                    Size = StartSize;
                    Pitch = StartPitch;
                    Roll = StartRoll;
                }
                Vector3 Old = ChunkOrigin.PieceToChunk(From, Piece, Piece.Position);
                if (OwnerChanges())
                {
                    if (Furniture != null)
                    {
                        MoveFurniture(From, To, FromHouse, ToHouse, Applied);
                    }
                    else
                    {
                        From.LooseBuildings.Remove(Building);
                        To.LooseBuildings.Add(Building);
                    }
                }
                Piece.Floor = Floor;
                if (Piece.Position != Position || Piece.Angle != Angle)
                {
                    Piece.SetTransform(Position, Angle);
                }
                if (StartSize != EndSize)
                {
                    Piece.Width = Size.X;
                    Piece.Length = Size.Y;
                    Piece.Height = Size.Z;
                }
                Piece.Pitch = Pitch;
                Piece.Roll = Roll;
                if (Furniture != null)
                {
                    PlayerCharacter FurnitureMover = null;
                    if (Session != null)
                    {
                        FurnitureMover = Session.Controlled;
                    }
                    LifeKnowledge.ShareMovedFurniture(FurnitureMover, From, Old, To, Furniture, Session);
                    if (Mounting && Slot != null && Furniture.PlaytestId != Guid.Empty)
                    {
                        foreach (SavedNpcPlaytest Playtest in Slot.Playtests)
                        {
                            Playtest.MoveFurniture(Furniture, To);
                        }
                    }
                }
            }

            void MoveFurniture(MapInfo From, MapInfo To, Structure FromHouse, Structure ToHouse, bool Applied)
            {
                if (Mounting)
                {
                    FurnitureUse.ReleaseAll(Furniture);
                    Furniture.CatalogMemberId = Guid.Empty;
                    if (Applied)
                    {
                        Furniture.CatalogMemberId = CatalogId;
                    }
                }
                if (Room != null)
                {
                    if (Furniture.RoomProp)
                    {
                        Room.Props.Remove(Furniture);
                    }
                    Furniture.RoomProp = To == StartChunk && ToHouse == null;
                    if (Furniture.RoomProp)
                    {
                        Room.Props.Add(Furniture);
                    }
                }
                if (FromHouse == null)
                {
                    From.LooseFurniture.Remove(Furniture);
                }
                else
                {
                    FromHouse.Release(Furniture);
                    FromHouse.Stale();
                }
                if (ToHouse == null)
                {
                    To.LooseFurniture.Add(Furniture);
                }
                else
                {
                    ToHouse.Take(Furniture);
                    ToHouse.Stale();
                }
            }
        }

        sealed class CatalogLink
        {
            internal readonly CatalogPlacement Placement;
            internal readonly int Index;

            internal CatalogLink(CatalogPlacement Placement, int Index)
            {
                this.Placement = Placement;
                this.Index = Index;
            }
        }

        readonly List<Member> ListMembers;
        // The lot entrances that stand at a moved door frame and move with it, gathered when the edit is first applied.
        readonly List<LotEntranceFollow> ListEntrances;
        bool HasGatheredEntrances;
        readonly SceneGroup Group;
        readonly PlaySession Session;
        readonly WorldSlot Slot;
        readonly HashSet<Structure> SetEmptiedHouses;
        readonly List<CatalogLink> ListRemovedLinks;
        internal readonly Vector3 CenterWorld;
        bool Applied;

        internal SceneTransformEdit(SceneGroup Group, MapInfo Origin, PlaySession Session, string Label = "group transform", PlacedPiece Pivot = null)
            : base(Label)
        {
            this.Group = Group;
            this.Session = Session;
            Slot = WorldStream.Slot;
            ListMembers = new List<Member>();
            ListEntrances = new List<LotEntranceFollow>();
            SetEmptiedHouses = new HashSet<Structure>();
            ListRemovedLinks = new List<CatalogLink>();
            Vector3 Center = Group.TransformPivot(Origin, Pivot);
            CenterWorld = ChunkOrigin.ModelWorld(Center, ChunkOrigin.Shift(Origin));
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                Vector3 Position = ChunkOrigin.PieceToChunk(Entry.Value, Entry.Key, Entry.Key.Position);
                Vector3 Arm = ChunkOrigin.Rebase(Position, Entry.Value, Origin) - Center;
                Arm.Z = 0f;
                ListMembers.Add(new Member(Entry.Key, Entry.Value, Arm, ListMembers.Count));
            }
            // A door frame carries the leaves hung in it, or they would stay behind across the opening and stop belonging to it.
            foreach (KeyValuePair<FurnitureItem, MapInfo> Entry in DoorFrameLeaves.GetUnselectedLeaves(Group))
            {
                Vector3 Position = ChunkOrigin.PieceToChunk(Entry.Value, Entry.Key, Entry.Key.Position);
                Vector3 Arm = ChunkOrigin.Rebase(Position, Entry.Value, Origin) - Center;
                Arm.Z = 0f;
                ListMembers.Add(new Member(Entry.Key, Entry.Value, Arm, ListMembers.Count));
            }
            // A wall, beam or floor carries the lanterns, fixtures and chains mounted on it, or they would stay behind with their light.
            foreach (KeyValuePair<FurnitureItem, MapInfo> Entry in MountedProps.GetUnselectedProps(Group))
            {
                Vector3 Position = ChunkOrigin.PieceToChunk(Entry.Value, Entry.Key, Entry.Key.Position);
                Vector3 Arm = ChunkOrigin.Rebase(Position, Entry.Value, Origin) - Center;
                Arm.Z = 0f;
                ListMembers.Add(new Member(Entry.Key, Entry.Value, Arm, ListMembers.Count));
            }
        }

        // The entrance of each lot whose door frame moves within its building, taken from the frame nearest to the entrance.
        void GatherEntrances()
        {
            HasGatheredEntrances = true;
            List<BuildingZone> ListLots = new List<BuildingZone>();
            foreach (Member Selected in ListMembers)
            {
                Structure House = Selected.StartHouse;
                if (Selected.Building == null || Selected.Building.Kind != BuildingKind.Door || House == null || House != Selected.EndHouse || House.Lot == null)
                {
                    continue;
                }
                if (!Selected.Changed() || ListLots.Contains(House.Lot) || !LotEntranceFollow.StandsAt(House.Lot, House, Selected.Building, Selected.Start))
                {
                    continue;
                }
                ListLots.Add(House.Lot);
                ListEntrances.Add(new LotEntranceFollow(House.Lot, House, Selected.Start, Selected.StartAngle, Selected.End, Selected.EndAngle));
            }
        }

        internal void SetDestination(Vector3 Offset, float Turn)
        {
            foreach (Member Selected in ListMembers)
            {
                Selected.SetDestination(Offset, Turn);
            }
        }

        internal bool SetMountDestination(Vector3 Offset, float Turn, int FloorOffset, MapInfo Chunk, Structure House)
        {
            foreach (Member Selected in ListMembers)
            {
                Selected.SetDestination(Offset, Turn, Chunk, House);
            }
            SetFloorOffset(FloorOffset);
            return Ready();
        }

        internal bool SetNumericDestination(double OffsetX, double OffsetY, double Height, double Turn)
        {
            bool Changed = false;
            foreach (Member Selected in ListMembers)
            {
                if (Selected.SetNumericDestination(OffsetX, OffsetY, Height, Turn))
                {
                    Changed = true;
                }
            }
            return Changed;
        }

        internal bool CanResize()
        {
            return ListMembers.Count == 1 && ListMembers[0].CanResize();
        }

        internal bool SetDimensions(Vector3 Size)
        {
            return ListMembers.Count == 1 && ListMembers[0].SetDimensions(Size);
        }

        // Whether every selected piece is decorative and may tilt in pitch and roll.
        public bool SupportsFullRotation()
        {
            foreach (Member Selected in ListMembers)
            {
                if (!Selected.SupportsFullRotation())
                {
                    return false;
                }
            }
            return true;
        }

        public bool HasTiltedPiece()
        {
            foreach (Member Selected in ListMembers)
            {
                if (Selected.StartsTilted())
                {
                    return true;
                }
            }
            return false;
        }

        public void SetTilt(float Pitch, float Roll)
        {
            foreach (Member Selected in ListMembers)
            {
                Selected.SetTilt(Pitch, Roll);
            }
        }

        public void AddTilt(float PitchOffset, float RollOffset)
        {
            foreach (Member Selected in ListMembers)
            {
                Selected.AddTilt(PitchOffset, RollOffset);
            }
        }

        internal bool HasChanges()
        {
            foreach (Member Selected in ListMembers)
            {
                if (Selected.Changed())
                {
                    return true;
                }
            }
            return false;
        }

        internal void SetFloorOffset(int Offset)
        {
            foreach (Member Selected in ListMembers)
            {
                Selected.EndFloor = Selected.StartFloor + Offset;
            }
        }

        internal bool Arrange(SceneGroup.Arrangements Command, PlacedPiece Reference, out string Result)
        {
            Vector2 Axis = new Vector2(MathF.Cos(Reference.Angle), MathF.Sin(Reference.Angle));
            if (Command == SceneGroup.Arrangements.Front || Command == SceneGroup.Arrangements.Back || Command == SceneGroup.Arrangements.DepthCenter || Command == SceneGroup.Arrangements.AlongDepth)
            {
                Axis = new Vector2(-Axis.Y, Axis.X);
            }
            float Edge = 0f;
            if (Command == SceneGroup.Arrangements.Left || Command == SceneGroup.Arrangements.Back)
            {
                Edge = -1f;
            }
            else if (Command == SceneGroup.Arrangements.Right || Command == SceneGroup.Arrangements.Front)
            {
                Edge = 1f;
            }
            float Line = 0f;
            foreach (Member Selected in ListMembers)
            {
                Selected.ProjectFootprint(Axis);
                if (Selected.Piece == Reference)
                {
                    Line = Selected.Middle + Edge * Selected.HalfSpan;
                }
            }

            bool Distribute = Command == SceneGroup.Arrangements.Across || Command == SceneGroup.Arrangements.AlongDepth;
            float Gap = 0f;
            float Cursor = 0f;
            Result = "Selection aligned to the reference.";
            if (Distribute)
            {
                if (ListMembers.Count < 3)
                {
                    Result = "Select at least three pieces to distribute.";
                    return false;
                }
                ListMembers.Sort();
                Member First = ListMembers[0];
                Member Last = ListMembers[ListMembers.Count - 1];
                Cursor = First.Middle + First.HalfSpan;
                float Free = Last.Middle - Last.HalfSpan - Cursor;
                for (int M = 1; M < ListMembers.Count - 1; M++)
                {
                    Free -= 2f * ListMembers[M].HalfSpan;
                }
                if (Free < -.001f)
                {
                    Result = "Move the end pieces farther apart to fit the selection.";
                    return false;
                }
                Gap = Math.Max(0f, Free) / (ListMembers.Count - 1);
                Result = "Equal edge gaps: " + Gap.ToString("0.##") + " world units.";
            }

            bool Changed = false;
            for (int M = 0; M < ListMembers.Count; M++)
            {
                Member Selected = ListMembers[M];
                float Delta = Line - (Selected.Middle + Edge * Selected.HalfSpan);
                if (Distribute)
                {
                    Delta = 0f;
                    if (M > 0 && M < ListMembers.Count - 1)
                    {
                        float Next = Cursor + Gap + Selected.HalfSpan;
                        Delta = Next - Selected.Middle;
                        Cursor = Next + Selected.HalfSpan;
                    }
                }
                if (Math.Abs(Delta) <= .001f)
                {
                    Delta = 0f;
                }
                else
                {
                    Changed = true;
                }
                Selected.SetDestination(new Vector3(Axis * Delta, 0f), 0f);
            }
            if (!Changed)
            {
                Result = "The selection is already arranged.";
            }
            return Changed;
        }

        internal void DrawPreview(GraphicsDevice Device, Vector3 Offset, Matrix View, Matrix Projection)
        {
            DrawPreview(Device, Offset, 0f, true, View, Projection);
        }

        internal void DrawPreview(GraphicsDevice Device, Vector3 Offset, float Turn, bool Valid, Matrix View, Matrix Projection)
        {
            Vector3 Center = WorldAnchor.Render(CenterWorld);
            Matrix PreviewView = Matrix.CreateTranslation(-Center) * Matrix.CreateRotationY(-Turn) * Matrix.CreateTranslation(Center + new Vector3(Offset.X, Offset.Z, Offset.Y)) * View;
            foreach (Member Selected in ListMembers)
            {
                Vector3 Shift = ChunkOrigin.Near(Selected.StartChunk);
                if (Selected.Furniture != null)
                {
                    PlacedBoxDraw.Ghost(Device, Selected.Furniture, Valid, PreviewView, Projection, Shift);
                }
                else
                {
                    PlacedBoxDraw.Ghost(Device, Selected.Building, Valid, PreviewView, Projection, Shift);
                }
            }
        }

        bool Ready()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }
            foreach (Member Selected in ListMembers)
            {
                if (!Selected.Ready(Applied, SetEmptiedHouses))
                {
                    return false;
                }
            }
            foreach (CatalogLink Link in ListRemovedLinks)
            {
                if (Slot.CatalogPlacements.Contains(Link.Placement))
                {
                    return false;
                }
            }
            return true;
        }

        internal override bool Switch()
        {
            if (!Ready())
            {
                return false;
            }
            foreach (Structure House in SetEmptiedHouses)
            {
                House.World.ReturnStructure(House);
            }
            SetEmptiedHouses.Clear();
            foreach (CatalogLink Link in ListRemovedLinks)
            {
                Slot.CatalogPlacements.Insert(Math.Min(Link.Index, Slot.CatalogPlacements.Count), Link.Placement);
            }
            ListRemovedLinks.Clear();

            HashSet<MapInfo> SetTouchedChunks = new HashSet<MapInfo>();
            HashSet<Structure> SetTouchedHouses = new HashSet<Structure>();
            foreach (Member Selected in ListMembers)
            {
                if (!Selected.Changed())
                {
                    continue;
                }
                Selected.Move(Applied, Session, Slot);
                if ((Selected.Mounting || Selected.StartChunk != Selected.EndChunk) && Group.DicSelected.ContainsKey(Selected.Piece))
                {
                    MapInfo Chunk = Selected.EndChunk;
                    if (Applied)
                    {
                        Chunk = Selected.StartChunk;
                    }
                    Group.DicSelected[Selected.Piece] = Chunk;
                }
                SetTouchedChunks.Add(Selected.StartChunk);
                SetTouchedChunks.Add(Selected.EndChunk);
                if (Selected.StartHouse != null)
                {
                    SetTouchedHouses.Add(Selected.StartHouse);
                }
                if (Selected.EndHouse != null)
                {
                    SetTouchedHouses.Add(Selected.EndHouse);
                }
            }
            if (!HasGatheredEntrances)
            {
                GatherEntrances();
            }
            foreach (LotEntranceFollow Entrance in ListEntrances)
            {
                Entrance.Switch();
            }
            foreach (Structure House in SetTouchedHouses)
            {
                WorldStream.QueueWildStructureSave(House);
                if (House.Count == 0)
                {
                    House.World.RemoveEmptyStructure(House);
                    SetEmptiedHouses.Add(House);
                }
            }
            if (Slot != null && SetEmptiedHouses.Count > 0)
            {
                for (int C = 0; C < Slot.CatalogPlacements.Count; C++)
                {
                    CatalogPlacement Placement = Slot.CatalogPlacements[C];
                    foreach (Structure House in SetEmptiedHouses)
                    {
                        if (Placement.HouseId == House.Id)
                        {
                            ListRemovedLinks.Add(new CatalogLink(Placement, C));
                            break;
                        }
                    }
                }
                foreach (CatalogLink Link in ListRemovedLinks)
                {
                    Slot.CatalogPlacements.Remove(Link.Placement);
                }
            }
            foreach (MapInfo Chunk in SetTouchedChunks)
            {
                WorldStream.QueueChunkSave(Chunk);
                BuildingZones.Refresh(Chunk);
            }
            Applied = !Applied;
            return true;
        }
    }
}
