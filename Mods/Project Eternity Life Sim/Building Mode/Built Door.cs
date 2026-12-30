using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharpGLTF.Runtime;
using Numerics = System.Numerics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class BuiltDoor
    {
        public const string FrameName = "Medieval Tavern Doorway";
        private const float LeafClearance = .16f;

        internal static FurnitureItem Fit(BuildingItem Frame, SurfaceItem Card)
        {
            SurfaceItem Surround = WallCatalog.FittedModel(Frame.Model);
            if (Surround == null || Surround.CollisionBounds == null)
            {
                return null;
            }

            float Left = float.NegativeInfinity;
            float Right = float.PositiveInfinity;
            float Head = float.PositiveInfinity;
            float Depth = 0f;
            if (Surround.DoorOpeningEnd.X > Surround.DoorOpeningStart.X)
            {
                Left = Surround.DoorOpeningStart.X;
                Right = Surround.DoorOpeningEnd.X;
                Head = Surround.DoorOpeningEnd.Z;
                Depth = Surround.DoorOpeningStart.Y;
            }
            else
            {
                foreach (BoundingBox SurroundBounds in Surround.CollisionBounds)
                {
                    if (SurroundBounds.Max.X < 0f)
                    {
                        Left = Math.Max(Left, SurroundBounds.Max.X);
                    }
                    else if (SurroundBounds.Min.X > 0f)
                    {
                        Right = Math.Min(Right, SurroundBounds.Min.X);
                    }
                    else if (SurroundBounds.Min.Y > 0f)
                    {
                        Head = Math.Min(Head, SurroundBounds.Min.Y);
                    }
                }
            }

            if (!float.IsFinite(Left) || !float.IsFinite(Right) || !float.IsFinite(Head) || Right <= Left)
            {
                return null;
            }

            Vector3 Scale = Surround.ModelScale(Frame.Body);
            float Span = (Right - Left) * Scale.X;
            float Middle = ((Left + Right) * .5f + Frame.ModelShift.X) * Scale.X;
            if (Card.DoorSide != 0)
            {
                Span *= .5f;
                Middle += Card.DoorSide * Span * .5f;
            }
            Vector3 Offset = new Vector3(Middle, (Depth + Frame.ModelShift.Z) * Scale.Z, Frame.ModelShift.Y * Scale.Y);
            FurnitureItem Leaf = new FurnitureItem();
            Leaf.Kind = BoxKind.DoorLeaf;
            Leaf.Interaction = Card.Name;
            Leaf.Floor = Frame.Floor;
            Leaf.Angle = Frame.Angle;
            Leaf.Position = Frame.Position + Rotate(Offset, Frame.Angle);
            Leaf.Width = Span - 2f * LeafClearance;
            Leaf.Height = Head * Scale.Y - .45f;
            Leaf.Length = Card.ModelSize.Z * Scale.Z;
            Leaf.Model = Card.Model;
            Leaf.ModelMeters = Card.Rise;
            Leaf.ModelShift = Card.ModelShift;
            Leaf.Swatch = Card.Swatch;
            Leaf.Price = Card.Price;
            return Leaf;
        }

        internal static FurnitureItem InFrame(BuildingItem Frame, int Side, IList<FurnitureItem> Furniture)
        {
            if (Furniture == null)
            {
                return null;
            }

            foreach (FurnitureItem Leaf in Furniture)
            {
                if (BelongsToFrame(Leaf, Frame) && WallCatalog.FittedModel(Leaf.Model).DoorSide == Side)
                {
                    return Leaf;
                }
            }
            return null;
        }

        internal static bool BelongsToFrame(FurnitureItem Leaf, BuildingItem Frame)
        {
            if (Leaf == null || Leaf.Kind != BoxKind.DoorLeaf || Leaf.Floor != Frame.Floor || Leaf.Angle != Frame.Angle || !Frame.FootprintContains(Leaf.Position.X, Leaf.Position.Y))
            {
                return false;
            }

            SurfaceItem Card = WallCatalog.FittedModel(Leaf.Model);
            return Card != null && Card.FitsDoorFrame(Frame.Interaction);
        }

        internal static bool SharesOpening(PlacedPiece Leaf, FurnitureItem Other)
        {
            if (Leaf == null || Other == null || Leaf == Other || Other.Kind != BoxKind.DoorLeaf || Leaf.Structure != Other.Structure || Leaf.Floor != Other.Floor || Leaf.Angle != Other.Angle)
            {
                return false;
            }

            SurfaceItem Card = WallCatalog.FittedModel(Leaf.Model);
            SurfaceItem OtherCard = WallCatalog.FittedModel(Other.Model);
            if (Card == null || OtherCard == null || Card.DoorSide == 0 || Card.DoorSide != -OtherCard.DoorSide || Card.DoorFrame != OtherCard.DoorFrame)
            {
                return false;
            }

            float Separation = (Leaf.Width + Other.Width) * .5f + 2f * LeafClearance;
            Vector3 OtherCenter = Leaf.Position - Rotate(Vector3.UnitX * (Card.DoorSide * Separation), Leaf.Angle);
            return Vector3.DistanceSquared(Other.Position, OtherCenter) < .01f;
        }

        static FurnitureItem Partner(FurnitureItem Leaf, IList<FurnitureItem> Furniture)
        {
            foreach (FurnitureItem OtherLeaf in Furniture)
            {
                if (SharesOpening(Leaf, OtherLeaf))
                {
                    return OtherLeaf;
                }
            }
            return null;
        }

        internal static BoxVolume Solid(FurnitureItem Leaf)
        {
            if (Leaf.Open)
            {
                return Swung(Leaf, 1f);
            }
            return Leaf.Body;
        }

        internal static BoxVolume Visible(FurnitureItem Leaf)
        {
            if (Leaf.DoorSwing >= 0f)
            {
                return Swung(Leaf, Leaf.DoorSwing);
            }
            return Solid(Leaf);
        }

        internal static BoxVolume Swung(FurnitureItem Leaf, float Progress)
        {
            BoxVolume Volume = Leaf.Body;
            SurfaceItem Card = WallCatalog.FittedModel(Leaf.Model);
            if (Card == null || Progress <= 0f)
            {
                return Volume;
            }

            Vector3 Scale = Card.ModelScale(Volume);
            Vector3 ToCenter = new Vector3(-Leaf.ModelShift.X * Scale.X, -Leaf.ModelShift.Z * Scale.Z, 0f);
            float Direction = 1f;
            if (Card.DoorSide > 0)
            {
                Direction = -1f;
            }
            Volume.Angle += Direction * MathHelper.PiOver2 * Progress;
            Volume.Position += Rotate(ToCenter, Volume.Angle) - Rotate(ToCenter, Leaf.Angle);
            return Volume;
        }

        internal static Vector3 Grip(FurnitureItem Leaf, MapInfo Map, bool Front, float Swing)
        {
            BoxVolume Volume = Swung(Leaf, Swing);
            SurfaceItem Card = WallCatalog.FittedModel(Leaf.Model);
            if (Card == null || Card.FrontGrip == Vector3.Zero)
            {
                float Face = -Volume.Length * .5f;
                if (Front)
                {
                    Face = -Face;
                }
                Vector3 Latch = new Vector3(Volume.Width * .38f, Face, Volume.Height * .5f);
                return ChunkOrigin.PieceToChunk(Map, Leaf, Volume.Position) + Rotate(Latch, Volume.Angle);
            }
            Vector3 Handle = Card.BackGrip;
            if (Front)
            {
                Handle = Card.FrontGrip;
            }
            Vector3 Offset = (Handle + Leaf.ModelShift) * Card.ModelScale(Volume);
            return ChunkOrigin.PieceToChunk(Map, Leaf, Volume.Position) + Rotate(new Vector3(Offset.X, Offset.Z, Offset.Y), Volume.Angle);
        }

        static bool OnFront(BoxVolume Volume, FurnitureItem Leaf, MapInfo Map, Vector3 From)
        {
            Vector3 Center = ChunkOrigin.PieceToChunk(Map, Leaf, Volume.Position);
            return Vector3.Dot(From - Center, Rotate(Vector3.UnitY, Volume.Angle)) > 0f;
        }

        internal static bool OnFront(FurnitureItem Leaf, MapInfo Map, Vector3 From)
        {
            return OnFront(Solid(Leaf), Leaf, Map, From);
        }

        public static bool Separates(FurnitureItem Leaf, MapInfo Map, Vector3 From, Vector3 Destination)
        {
            return OnFront(Leaf.Body, Leaf, Map, From) != OnFront(Leaf.Body, Leaf, Map, Destination);
        }

        internal static Vector3 Approach(FurnitureItem Leaf, MapInfo Map, Vector3 From, FurnitureItem OtherLeaf = null)
        {
            return HandleApproach(Leaf, Map, OnFront(Leaf, Map, From), OtherLeaf);
        }

        static Vector3 HandleApproach(FurnitureItem Leaf, MapInfo Map, bool Front, FurnitureItem OtherLeaf)
        {
            if (OtherLeaf != null)
            {
                Vector3 Middle = ChunkOrigin.PieceToChunk(Map, Leaf, (Leaf.Position + OtherLeaf.Position) * .5f);
                Vector3 Normal = Rotate(Vector3.UnitY, Leaf.Angle);
                float StandOff = Math.Max(Leaf.Length, OtherLeaf.Length) * .5f + PhysicsManager.CharacterRadius + 3f;
                if (Front)
                {
                    // Keep the character outside both arcs while the leaves swing toward this side.
                    return Middle + Normal * (Math.Max(Leaf.Width, OtherLeaf.Width) + StandOff * .5f);
                }
                return Middle - Normal * StandOff;
            }

            BoxVolume Volume = Solid(Leaf);
            Vector3 Center = ChunkOrigin.PieceToChunk(Map, Leaf, Volume.Position);
            float Reach = Leaf.Length * .5f + PhysicsManager.CharacterRadius + 3f;
            float Side = -1f;
            if (Front)
            {
                Side = 1f;
            }
            float Along = Leaf.Width * .36f;
            if (Leaf.Open || Front)
            {
                // Approach the latch beyond the sweep, including when the leaf starts open.
                Along = Leaf.Width * .5f + PhysicsManager.CharacterRadius + 3f;
            }
            SurfaceItem Card = WallCatalog.FittedModel(Leaf.Model);
            if (Card != null && Card.DoorSide > 0)
            {
                Along = -Along;
            }
            return Center + Rotate(new Vector3(Along, Side * Reach, 0f), Volume.Angle);
        }

        // The other leaf of a double door, from the house or the chunk's loose furniture, or null.
        public static FurnitureItem FindPartner(MapInfo Map, FurnitureItem Leaf)
        {
            IList<FurnitureItem> Pieces = Map.LooseFurniture;
            if (Leaf.Structure != null)
            {
                Pieces = Leaf.Structure.Furniture;
            }
            return Partner(Leaf, Pieces);
        }

        // Whether people cannot open the leaf: it is shut and locked.
        public static bool IsLockedShut(FurnitureItem Leaf)
        {
            return (Leaf.Locked || Leaf.SpellLock != null) && !Leaf.Open;
        }

        internal static bool CanResetClosed(MapInfo Map, FurnitureItem Leaf, out FurnitureItem Other)
        {
            Other = FindPartner(Map, Leaf);
            if (Leaf.DoorSwing >= 0f || (Other != null && Other.DoorSwing >= 0f))
            {
                return false;
            }
            for (int I = 0; I <= 12; I++)
            {
                float Swing = I / 12f;
                if ((Leaf.Open && Obstructed(Map, Leaf, Swing)) || (Other != null && Other.Open && Obstructed(Map, Other, Swing)))
                {
                    return false;
                }
            }
            return true;
        }

        internal static bool Obstructed(MapInfo Map, FurnitureItem Leaf, float Swing)
        {
            BoxVolume Space = Swung(Leaf, Swing);
            Space.Position = ChunkOrigin.PieceToChunk(Map, Leaf, Space.Position);
            Space.Width += 2f * PhysicsManager.CharacterRadius;
            Space.Length += 2f * PhysicsManager.CharacterRadius;
            if (PeopleInSwing(Map, Map, Space))
            {
                return true;
            }
            if (Map.Kind == GroundKind.Heightmap && ChunkCross.Maps != null && ChunkCross.Maps.Contains(Map))
            {
                foreach (MapInfo Neighbor in ChunkCross.Maps)
                {
                    if (Neighbor != Map && Math.Abs(Neighbor.ChunkX - Map.ChunkX) <= 1 && Math.Abs(Neighbor.ChunkZ - Map.ChunkZ) <= 1 && PeopleInSwing(Neighbor, Map, Space))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        static bool PeopleInSwing(MapInfo Home, MapInfo Map, BoxVolume Space)
        {
            foreach (PlayerCharacter Person in Home.People)
            {
                Vector3 Feet = ChunkOrigin.Rebase(Person.Position, Home, Map);
                if (Feet.Z >= Space.Position.Z - 2f && Feet.Z < Space.Position.Z + Space.Height && Space.FootprintContains(Feet.X, Feet.Y))
                {
                    return true;
                }
            }
            return false;
        }

        internal static MapInfo HandleChunk(MapInfo Map, Vector3 Spot)
        {
            if (Map.Kind == GroundKind.Heightmap && ChunkCross.Outside(Map, Spot.X, Spot.Y))
            {
                Vector3 Corner = ChunkOrigin.Shift(Map);
                MapInfo Next = ChunkCross.At(Spot.X + Corner.X, Spot.Y + Corner.Z);
                if (Next != null)
                {
                    return Next;
                }
            }
            return Map;
        }

        public static bool Queue(PlayerCharacter Person, MapInfo Map, FurnitureItem Leaf)
        {
            if (Person == null || Map == null || Leaf.DoorSwing >= 0f)
            {
                return false;
            }
            bool IsOwnLock = Leaf.SpellLock != null && Leaf.SpellLock.SpellUser == Person && !Leaf.Locked;
            if (IsLockedShut(Leaf) && !IsOwnLock)
            {
                Person.Logs.AddLog("The door is locked.");
                return false;
            }

            IList<FurnitureItem> Furniture = Map.LooseFurniture;
            if (Leaf.Structure != null)
            {
                Furniture = Leaf.Structure.Furniture;
            }
            FurnitureItem OtherLeaf = Partner(Leaf, Furniture);
            if (OtherLeaf != null && OtherLeaf.DoorSwing >= 0f)
            {
                return false;
            }

            Vector3 From = ChunkOrigin.Rebase(Person.Position, Person.SharedMapContex.CurrentMapInfo, Map);
            Vector3 Spot = Approach(Leaf, Map, From, OtherLeaf);
            MapInfo StandMap = HandleChunk(Map, Spot);
            Vector3 Stand = ChunkOrigin.Rebase(Spot, Map, StandMap);
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Person, StandMap, Stand, ListSteps))
            {
                return false;
            }

            ListSteps.Add(new SwingBuiltDoorAction(Person, Map, Leaf, Spot, !Leaf.Open, OtherLeaf));
            Person.Orders.GiveOrder("Door", StanceSequence.Splice(Person.Movement.CurrentPose, ListSteps));
            return true;
        }

        public static bool AppendEntranceWalk(PlayerCharacter Resident, FurnitureItem Leaf, MapInfo Room, Vector3 From, Vector3 Destination, IList<NavCut> ListCuts, List<AutomatedAction> ListSteps)
        {
            if (IsLockedShut(Leaf))
            {
                return false;
            }
            Vector3 Landing = ChunkOrigin.PieceToChunk(Room, Leaf, Leaf.Structure.Lot.Door);
            Vector3 ApproachPoint = Landing;
            if (!Leaf.Open)
            {
                ApproachPoint = Approach(Leaf, Room, From);
            }
            MapInfo Entrance = ChunkCross.At(Room.MapMapContainer.OffsetX + ApproachPoint.X, Room.MapMapContainer.OffsetY + ApproachPoint.Y);
            if (Entrance == null)
            {
                return false;
            }
            Vector3 Handle = ChunkOrigin.Rebase(ApproachPoint, Room, Entrance);
            List<PathSegment> ListInside = LocalPathQuery.Find(Room, ApproachPoint, Destination, Resident.Movement.Body, RouteStyle.Direct, false, ListCuts, null, Leaf);
            if (!Reaches(ListInside, Destination) || !CharacterJourney.AppendTravelSteps(Resident, Entrance, Handle, ListSteps))
            {
                ListSteps.Clear();
                return false;
            }
            if (!Leaf.Open)
            {
                ListSteps.Add(new SwingBuiltDoorAction(Resident, Entrance, Leaf, Handle, true));
            }
            ListSteps.Add(new FollowPath(Resident, ListInside, Room));
            return true;
        }

        internal static bool AppendPassage(PlayerCharacter Person, MapInfo Map, Vector3 Destination, IList<NavCut> ListCuts, List<AutomatedAction> ListSteps)
        {
            Vector3 Start = ChunkOrigin.Rebase(Person.Position, Person.SharedMapContex.CurrentMapInfo, Map);
            List<Structure> ListStructures = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            StructureWorld.Near(Map, 0f, ListStructures, ListGroups);
            foreach (PieceGroup Group in ListGroups)
            {
                foreach (FurnitureItem Leaf in Group.Furniture)
                {
                    if (Leaf == null || Leaf.Kind != BoxKind.DoorLeaf || Leaf.Open || Leaf.Locked || Leaf.DoorSwing >= 0f)
                    {
                        continue;
                    }

                    FurnitureItem OtherLeaf = Partner(Leaf, Group.Furniture);
                    if (OtherLeaf != null && OtherLeaf.DoorSwing >= 0f)
                    {
                        continue;
                    }

                    // The route to the handle can go around the house from either side wall.
                    bool EnterFromFront = !OnFront(Leaf, Map, Destination);
                    Vector3 Spot = HandleApproach(Leaf, Map, EnterFromFront, OtherLeaf);
                    List<PathSegment> ListAfter = CharacterJourney.FindRoute(Map, Spot, Destination, Person, ListCuts, Leaf, Leaf);
                    BoxVolume Open = Swung(Leaf, 1f);
                    Open.Position = ChunkOrigin.PieceToChunk(Map, Leaf, Open.Position);
                    Open.Width += 2f * NavMeshLimits.AgentRadius;
                    Open.Length += 2f * NavMeshLimits.AgentRadius;
                    if (!Reaches(ListAfter, Destination) || CrossesLeaf(ListAfter, Open))
                    {
                        continue;
                    }

                    if (!GroundController.IsAtGroundDestination(Start, Spot, 1f))
                    {
                        List<PathSegment> ListBefore = CharacterJourney.FindRoute(Map, Start, Spot, Person, ListCuts);
                        if (!Reaches(ListBefore, Spot))
                        {
                            continue;
                        }
                        ListSteps.Add(new FollowPath(Person, ListBefore) { Frame = Map });
                    }

                    MapInfo HandleMap = HandleChunk(Map, Spot);
                    Vector3 HandlePoint = ChunkOrigin.Rebase(Spot, Map, HandleMap);
                    ListSteps.Add(new SwingBuiltDoorAction(Person, HandleMap, Leaf, HandlePoint, true, OtherLeaf));
                    ListSteps.Add(new FollowPath(Person, ListAfter) { Frame = Map });
                    return true;
                }
            }
            return false;
        }

        internal static void AddSwungSolid(FurnitureItem Door, MapInfo Map, List<BoxVolume> ListSolids)
        {
            if (Door != null)
            {
                BoxVolume Solid = Swung(Door, 1f);
                Solid.Position = ChunkOrigin.PieceToChunk(Map, Door, Solid.Position);
                ListSolids.Add(Solid);
            }
        }

        static bool CrossesLeaf(List<PathSegment> ListPath, BoxVolume Leaf)
        {
            foreach (PathSegment Segment in ListPath)
            {
                for (int P = 1; P < Segment.Polyline.Count; P++)
                {
                    if (Leaf.Hits(Segment.Polyline[P - 1], Segment.Polyline[P]))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        static bool Reaches(List<PathSegment> ListPath, Vector3 Goal)
        {
            if (ListPath.Count == 0)
            {
                return false;
            }
            PathSegment Last = ListPath[ListPath.Count - 1];
            return Last.Polyline.Count > 0 && GroundController.IsPathEndAtDestination(Last.Polyline[Last.Polyline.Count - 1], Goal, 4f);
        }

        static Vector3 Rotate(Vector3 Offset, float Angle)
        {
            float C = MathF.Cos(Angle);
            float S = MathF.Sin(Angle);
            return new Vector3(Offset.X * C - Offset.Y * S, Offset.X * S + Offset.Y * C, Offset.Z);
        }
    }

    internal sealed class SwingBuiltDoorAction : LifeSimStep
    {
        private readonly MapInfo Map;
        private readonly FurnitureItem Leaf;
        private readonly FurnitureItem OtherLeaf;
        private readonly Vector3 Approach;
        private readonly MapInfo StandMap;
        private readonly bool Open;
        private string Motion;
        private double Duration;
        private double Time;
        private bool Front;
        private float Phase;
        private int Arm;
        private int Forearm;
        private int Hand;
        private int Middle;
        private int Index;
        private int Pinky;
        private int Hips;
        private int LeftFoot;
        private int RightFoot;
        private ArmatureInstance DoorRig;
        private bool Anchored;
        private Numerics.Vector3 FootOrigin;
        private bool[] ArrayPosed;
        private bool Started;
        private bool ReachedEnd;
        private bool MoveOtherLeaf;

        public SwingBuiltDoorAction(PlayerCharacter Owner, MapInfo Map, FurnitureItem Leaf, Vector3 Approach, bool Open, FurnitureItem OtherLeaf = null)
            : base("Swing Door", Owner, 0)
        {
            this.Map = Map;
            this.Leaf = Leaf;
            this.OtherLeaf = OtherLeaf;
            this.Approach = Approach;
            StandMap = BuiltDoor.HandleChunk(Map, Approach);
            this.Open = Open;
            AtFurniture(Leaf, Map, Approach);
        }

        public override bool Update(GameTime Tick)
        {
            bool Continue = base.Update(Tick);
            if (!Continue)
            {
                EndMotion();
            }
            return Continue;
        }

        internal override void PrepareClips()
        {
            Owner.Animation.BodyModel.PrepareAnimation(CharacterAnimation.FindClip(Owner.Animation.BodyModel, GetDoorClip()));
        }

        // Closing, pushing open or pulling open, after the side of the leaf the hand reaches from.
        string GetDoorClip()
        {
            if (!Open)
            {
                return "Close Door";
            }

            if (BuiltDoor.OnFront(Leaf, Map, Approach))
            {
                return "Pull Door";
            }

            return "Open Door";
        }

        protected override bool WithinUseReach(MapInfo FurnitureMap, Vector3 Spot)
        {
            return base.WithinUseReach(StandMap, ChunkOrigin.Rebase(Spot, FurnitureMap, StandMap));
        }

        private Vector3 GripInCharacterChunk(float Swing)
        {
            return ChunkOrigin.Rebase(BuiltDoor.Grip(Leaf, Map, Front, Swing), Map, Owner.SharedMapContex.CurrentMapInfo);
        }

        protected override bool AdvanceUse(GameTime Tick)
        {
            if (Leaf.Open == Open)
            {
                return false;
            }

            if (!Started)
            {
                if (Leaf.DoorSwing >= 0f || (OtherLeaf != null && OtherLeaf.DoorSwing >= 0f))
                {
                    return false;
                }
                // The door was locked while the person walked to it.
                if (Open && Leaf.Locked)
                {
                    Owner.Logs.AddLog("The door is locked.");
                    Owner.Orders.PassageAttemptFailed = true;
                    return false;
                }
                MoveOtherLeaf = OtherLeaf != null && OtherLeaf.Open != Open;
                Front = BuiltDoor.OnFront(Leaf, Map, Approach);
                float StartSwing = 0f;
                if (!Open)
                {
                    StartSwing = 1f;
                }
                Vector3 Facing = GripInCharacterChunk(StartSwing) - Owner.Position;
                Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Facing.X, Facing.Y));
                Motion = GetDoorClip();

                Duration = DoorOpening.Seconds(DoorOpenManner.Normally, false);
                string Clip = CharacterAnimation.FindClip(Owner.Animation.BodyModel, Motion);
                if (Clip != null)
                {
                    double ClipDuration = Owner.Animation.BodyModel.AnimationDuration(Clip);
                    if (ClipDuration > 0d && double.IsFinite(ClipDuration))
                    {
                        Duration = ClipDuration;
                    }
                }

                Started = true;
                Owner.Animation.DoorMotion = this;
                if (Owner.Animation.BodyModel != null && Owner.Animation.BodyModel.Armature != null)
                {
                    DoorRig = Owner.Animation.BodyModel.Armature;
                    IReadOnlyList<NodeInstance> ListBones = DoorRig.LogicalNodes;
                    Arm = SeatMotion.Find(ListBones, "RightArm");
                    Forearm = SeatMotion.Find(ListBones, "RightForeArm");
                    Hand = SeatMotion.Find(ListBones, "RightHand");
                    Middle = SeatMotion.Find(ListBones, "RightHandMiddle1");
                    Index = SeatMotion.Find(ListBones, "RightHandIndex1");
                    Pinky = SeatMotion.Find(ListBones, "RightHandPinky1");
                    Hips = SeatMotion.Find(ListBones, "Hips");
                    LeftFoot = SeatMotion.Find(ListBones, "LeftFoot");
                    RightFoot = SeatMotion.Find(ListBones, "RightFoot");
                    ArrayPosed = new bool[ListBones.Count];
                }
                Owner.Animation.BeginGesture(Motion);
            }

            Time += Tick.ElapsedGameTime.TotalSeconds;
            Phase = Math.Clamp(Convert.ToSingle(Time / Duration), 0f, 1f);
            float Swing = MathHelper.SmoothStep(0f, 1f, Math.Clamp((Phase - .32f) / .64f, 0f, 1f));
            if (!Open)
            {
                Swing = 1f - MathHelper.SmoothStep(0f, 1f, Math.Clamp((Phase - .28f) / .70f, 0f, 1f));
            }

            if (BuiltDoor.Obstructed(Map, Leaf, Swing) || (MoveOtherLeaf && BuiltDoor.Obstructed(Map, OtherLeaf, Swing)))
            {
                Owner.Logs.AddLog("Someone is in the door's way.");
                Owner.Orders.PassageAttemptFailed = true;
                return false;
            }

            Leaf.DoorSwing = Swing;
            if (MoveOtherLeaf)
            {
                OtherLeaf.DoorSwing = Swing;
            }
            ReachedEnd = Phase >= 1f;
            return !ReachedEnd;
        }

        internal void PoseGrip()
        {
            float Release = .50f;
            if (!Open)
            {
                Release = .56f;
            }
            float Weight = SeatMotion.Smooth(Phase / .22f) * (1f - SeatMotion.Smooth((Phase - Release) / .18f));
            if (DoorRig == null || DoorRig != Owner.Animation.BodyModel.Armature || Owner.Animation.BodyModel.ActiveAnimationName != Motion)
            {
                return;
            }
            if (Arm < 0 || Forearm < 0 || Hand < 0 || Middle < 0 || Index < 0 || Pinky < 0 || Hips < 0 || LeftFoot < 0 || RightFoot < 0)
            {
                return;
            }

            ArmatureInstance Rig = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListBones = Rig.LogicalNodes;
            Numerics.Vector3 Feet = (ListBones[LeftFoot].ModelMatrix.Translation + ListBones[RightFoot].ModelMatrix.Translation) * .5f;
            Feet.Y = 0f;
            if (!Anchored)
            {
                FootOrigin = Feet;
                Anchored = true;
            }
            // The clip starts at its reference door and ends a step away. Return its feet to the
            // gameplay stance over the recovery steps so switching back to idle has no root jump.
            float Recovery = SeatMotion.Smooth((Phase - Release) / (1f - Release));
            MoveHips(Rig, ListBones, -Numerics.Vector3.Lerp(FootOrigin, Feet, Recovery));
            if (Weight <= 0f)
            {
                return;
            }

            Numerics.Matrix4x4 Wrist = ListBones[Hand].ModelMatrix;
            Numerics.Vector3 Finger = ListBones[Middle].ModelMatrix.Translation - Wrist.Translation;
            Numerics.Vector3 AcrossPalm = ListBones[Index].ModelMatrix.Translation - ListBones[Pinky].ModelMatrix.Translation;
            Numerics.Vector3 Normal = Numerics.Vector3.Cross(AcrossPalm, Finger);
            if (Normal.LengthSquared() < .000001f)
            {
                return;
            }
            // Locate the grip inside the curled fingers using the proportions of the authored door clips.
            Numerics.Vector3 Palm = Finger * (.120f / .10987182f) + Numerics.Vector3.Normalize(Normal) * (Finger.Length() * .026f / .10987182f);
            Vector3 Contact = ChunkOrigin.ModelWorld(GripInCharacterChunk(Leaf.DoorSwing), Vector3.Zero);
            Vector3 Local = Vector3.Transform(Contact, Matrix.Invert(Owner.Rendering.GetBodyWorld(Vector3.Zero)));
            Numerics.Vector3 Target = new Numerics.Vector3(Local.X, Local.Y, Local.Z) - Palm;
            Numerics.Matrix4x4.Decompose(Wrist, out _, out Numerics.Quaternion Orientation, out _);
            Target = Numerics.Vector3.Lerp(Wrist.Translation, Target, Weight);
            Numerics.Vector3 Shoulder = ListBones[Arm].ModelMatrix.Translation;
            Numerics.Vector3 Elbow = ListBones[Forearm].ModelMatrix.Translation;
            float Reach = Numerics.Vector3.Distance(Shoulder, Elbow) + Numerics.Vector3.Distance(Elbow, Wrist.Translation);
            Numerics.Vector3 Extension = Target - Shoulder;
            float Distance = Extension.Length();
            if (Distance > Reach * .96f)
            {
                // Flex at the hips to reach low fittings while keeping the clip's steps on the ground.
                Numerics.Matrix4x4 Left = ListBones[LeftFoot].ModelMatrix;
                Numerics.Matrix4x4 Right = ListBones[RightFoot].ModelMatrix;
                MoveHips(Rig, ListBones, Extension * ((Distance - Reach * .96f) / Distance) * Weight);
                PlantFoot(Rig, ListBones, "Left", Left);
                PlantFoot(Rig, ListBones, "Right", Right);
            }
            FootPlant.PlaceLimb(Rig, ListBones, Arm, Forearm, Hand, Target, Orientation, Numerics.Vector3.Zero);
        }

        void MoveHips(ArmatureInstance Rig, IReadOnlyList<NodeInstance> ListBones, Numerics.Vector3 Shift)
        {
            SeatMotion.Move(Rig, ListBones[Hips], Numerics.Quaternion.Identity, ListBones[Hips].ModelMatrix.Translation + Shift);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Rig, ListBones, ArrayPosed);
        }

        static void PlantFoot(ArmatureInstance Rig, IReadOnlyList<NodeInstance> ListBones, string Side, Numerics.Matrix4x4 Foot)
        {
            Numerics.Matrix4x4.Decompose(Foot, out _, out Numerics.Quaternion Orientation, out _);
            SeatMotion.PlaceLimb(Rig, ListBones, Side + "UpLeg", Side + "Leg", Side + "Foot", Foot.Translation, Orientation);
        }

        protected override void OnFinished()
        {
            if (ReachedEnd)
            {
                Leaf.Open = Open;
                Leaf.Moved();
                FurnitureItem MovedOtherLeaf = null;
                if (MoveOtherLeaf)
                {
                    OtherLeaf.Open = Open;
                    OtherLeaf.Moved();
                    MovedOtherLeaf = OtherLeaf;
                }
                if (WorldStream.Slot != null)
                {
                    WorldStream.Slot.Logic.QueueDoorChange(Owner, Map, Leaf, MovedOtherLeaf, Open);
                }
            }
        }

        public override void OnCancel()
        {
            EndMotion();
            base.OnCancel();
        }

        private void EndMotion()
        {
            if (!Started)
            {
                return;
            }

            Started = false;
            Leaf.DoorSwing = -1f;
            if (MoveOtherLeaf)
            {
                OtherLeaf.DoorSwing = -1f;
            }
            Owner.Animation.DoorMotion = null;
            Owner.Animation.EndGesture(Motion);
        }

        protected override AutomatedAction Copy()
        {
            return new SwingBuiltDoorAction(Owner, Map, Leaf, Approach, Open, OtherLeaf);
        }
    }
}

