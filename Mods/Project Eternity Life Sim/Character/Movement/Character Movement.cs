using ProjectEternity.Core.Graphics.Importing;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class CharacterMotion
    {
        public const float JumpVelocity = 110f;
        public const float Gravity = 160f;

        public static Vector2 GetAirVelocity(Vector2 CurrentVelocity, Vector2 DesiredVelocity, float BaseSpeed, float Seconds)
        {
            if (DesiredVelocity.LengthSquared() < .0001f)
            {
                return CurrentVelocity * MathF.Exp(-.2f * Seconds);
            }
            Vector2 Change = DesiredVelocity - CurrentVelocity;
            float Distance = Change.Length();
            float MaximumChange = BaseSpeed * 3.5f * Seconds;
            if (Distance > MaximumChange && Distance > 0f)
            {
                Change *= MaximumChange / Distance;
            }
            return CurrentVelocity + Change;
        }
    }

    public sealed class CharacterMovement
    {
        private readonly PlayerCharacter Character;
        // How fast a character without a swim Speed crosses water, as a Speed in feet.
        public const float UsualSwimFeet = 16.25f;
        // How fast a body goes on its belly, as a share of its walk.
        private const double CrawlStrength = .4d;
        // It turns on its elbows, much slower than on its feet.
        private const float CrawlTurnSpeed = 2.5f;

        public bool OnBike;
        public Vector3 MovementSpeed = Vector3.Zero;
        public Vector3 ExternalSpeed = Vector3.Zero;//Wind, etc
        public float BaseMoveSpeed = 30f;
        public float MovePace = 1f;
        public float SwimPace = 1f;
        public readonly BodyWetness Wetness;
        public readonly WindShelter WindShelter;
        public bool WasInWater;
        public readonly SwimMotion Swimming;
        public readonly SeatMotion Seating;
        public readonly BedMotion BedRest;
        public readonly PickupMotion Pickup;
        public readonly SneakMotion Sneak;
        public readonly GroundLocomotion Locomotion;
        public readonly GroundTurnMotion Turning;
        public readonly WallBraceMotion WallBrace;
        public readonly WallClearance WallClearance;
        public readonly WallRunMotion WallRun;
        public readonly JumpMotion Jumping;
        public readonly DashMotion Dash;
        public readonly FlightMotion Flight;
        public readonly GroundMoves GroundMoves;
        public readonly StepFollow StepFollow;
        public readonly WeaponLocomotion OneHandedMovement;
        public readonly ArmedTraversal TraversalEquipment;
        public readonly WeaponLocomotion ShieldMovement;
        public readonly WeaponLocomotion TwoHandedMovement;
        public ItemHandover Handover;
        public float WallRunPace = 1f;
        public float ClimbPace = 1f;
        // Jumps the character can still make in the air before landing again.
        public int AirJumps;
        // How much faster it travels outside a fight, in feet of Speed, as one that knows no weariness on the road.
        public int TravelSpeedBonusFeet;
        // The pace given by what the body stands on, such as an arena speed strip. The match sets it again every update.
        public float ZoneSpeedMultiplier = 1f;
        public TraversalCapabilities Body;
        public ParkourMotion Parkour;
        public Pose CurrentPose;
        // The body crosses the part of its path it slides through, under something low.
        public bool IsSliding;
        public NoisePrint Noise;
        public PlayerCharacter.SurfaceType CurrentSurface = PlayerCharacter.SurfaceType.Normal;
        internal readonly List<Structure> ListRoadStructures;
        internal readonly List<PieceGroup> ListRoadGroups;

        internal PhysicsManager BodyPhysics { get; set; }

        internal MapInfo ResidentChunk { get; set; }

        internal PhysicsManager Physics
        {
            get
            {
                if (BodyPhysics != null)
                {
                    return BodyPhysics;
                }

                return Character.SharedMapContex.Physics;
            }
        }

        public bool PhysicsDriven => Physics != null && Physics.Drives(Character);

        internal float GroundMovementMultiplier
        {
            get
            {
                return MovePace * ZoneSpeedMultiplier * Character.ActiveSpells.GetOverlandPace(RoadTravel.MovementMultiplier(Character)) * Locomotion.StairPace * GetTravelPace();
            }
        }

        public bool HandingItem
        {
            get
            {
                return Handover != null && Handover.Active;
            }
        }

        internal CharacterMovement(PlayerCharacter Character)
        {
            this.Character = Character;
            Wetness = new BodyWetness();
            WindShelter = new WindShelter();
            Swimming = new SwimMotion();
            Seating = new SeatMotion();
            BedRest = new BedMotion();
            Pickup = new PickupMotion();
            Sneak = new SneakMotion();
            Locomotion = new GroundLocomotion();
            Turning = new GroundTurnMotion();
            WallBrace = new WallBraceMotion();
            WallClearance = new WallClearance();
            WallRun = new WallRunMotion();
            Jumping = new JumpMotion();
            Dash = new DashMotion();
            Flight = new FlightMotion();
            GroundMoves = new GroundMoves(Character);
            StepFollow = new StepFollow();
            OneHandedMovement = new WeaponLocomotion(Weapon.HandTypes.OneHand, "One Handed ", CarryArms.Right);
            TraversalEquipment = new ArmedTraversal();
            ShieldMovement = new WeaponLocomotion(Weapon.HandTypes.OneHand, "Shield ", CarryArms.Left);
            TwoHandedMovement = new WeaponLocomotion(Weapon.HandTypes.TwoHands, "Two Handed ", CarryArms.Both);
            ListRoadStructures = new List<Structure>();
            ListRoadGroups = new List<PieceGroup>();
            Body = new TraversalCapabilities();
            CurrentPose = Pose.Stand;
            Body.CanSwim = true;
        }

        public bool IsGroundedForCombat()
        {
            if (CurrentPose == Pose.MidAir || CurrentPose == Pose.Climb || Jumping.Airborne || Swimming.Active)
            {
                return false;
            }

            if (PhysicsDriven)
            {
                return Physics.HasGroundSupport(Character);
            }
            return true;
        }

        internal static bool HasMovementStep(List<AutomatedAction> Steps)
        {
            if (Steps == null || Steps.Count == 0)
            {
                return false;
            }

            return Steps[0] is FollowPath || Steps[0] is DriveLegAction || Steps[0] is EncounterJumpStep || Steps[0] is EncounterWallRunStep
                || Steps[0] is EncounterSurfaceStride || Steps[0] is EncounterFlyStep || Steps[0] is EncounterCarryStep || Steps[0] is EncounterPassageStep;
        }

        // Takes the character out of the physics of the world, for a scene that moves it.
        internal void SuspendTownBody()
        {
            if (Physics != null)
            {
                Physics.Release(Character);
            }
        }

        internal void RestoreTownBody()
        {
            if (!Character.AI.AIControlled)
            {
                if (Physics != null)
                {
                    Physics.Adopt(Character);
                }
            }
        }

        public void Move(Vector3 TargetDirection, double Strength, double DeltaTime)
        {
            Move(TargetDirection, Strength, DeltaTime, null);
        }

        public void Move(Vector3 TargetDirection, double Strength, double DeltaTime, float? FaceYaw, float MaximumDistance = float.PositiveInfinity)
        {
            if (HandingItem)
            {
                if (Strength > 0d)
                {
                    Handover.Cancel();
                }

                return;
            }

            if (Pickup.Active)
            {
                if (Strength > 0d)
                {
                    Pickup.Cancel();
                }

                return;
            }

            if (Seating.Active)
            {
                if (!Seating.Transition && Strength > 0d)
                {
                    Seating.StandFromInput(Character);
                }

                if (Seating.Transition && Seating.FromInput)
                {
                    Seating.Advance(Character, Convert.ToSingle(DeltaTime));
                }

                return;
            }

            if (BedRest.Active)
            {
                if (Strength > 0d)
                {
                    BedRest.Wake(true);
                }

                return;
            }

            if (Parkour != null && Parkour.IsActive)
            {
                return;
            }

            if (float.IsNaN(MaximumDistance) || MaximumDistance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(MaximumDistance));
            }

            float Acceleration = 15;
            TargetDirection.Z = 0f;
            if (TargetDirection.LengthSquared() > 1f)
            {
                TargetDirection.Normalize();
            }

            if (FaceYaw.HasValue && CurrentPose == Pose.Stand && !Sneak.Active && !OnBike && !Swimming.Active)
            {
                Strength = GroundLocomotion.FacingStrength(Convert.ToSingle(Strength), TargetDirection, FaceYaw.Value);
            }

            if ((CurrentPose == Pose.Crouch || Sneak.Active) && !OnBike && !Swimming.Active)
            {
                Strength = Math.Min(Strength, .5d);
            }

            if (CurrentPose == Pose.Crawl)
            {
                Strength = Math.Min(Strength, CrawlStrength);
            }

            float StopSpeed = 18;
            float Friction = 6;
            float TurnSpeed = 12;

            switch (CurrentSurface)
            {
                case PlayerCharacter.SurfaceType.Ice:
                    Acceleration = 3.0f;
                    StopSpeed = 1.2f;
                    Friction = 1.5f;
                    TurnSpeed = 5f;
                    break;

                case PlayerCharacter.SurfaceType.Mud:
                    Acceleration = 6.0f;
                    StopSpeed = 20.0f;
                    Friction = 12.0f;
                    break;
            }

            if (CurrentPose == Pose.Crawl)
            {
                TurnSpeed = CrawlTurnSpeed;
            }

            int BaseSpeedFeet = Math.Max(1, Character.Combat.SpeedFeet);
            float EncumbrancePace = Character.Inventory.AdjustSpeedForEncumbrance(BaseSpeedFeet) / Convert.ToSingle(BaseSpeedFeet);
            float Pace = Character.Inventory.AdjustSpeedForEncumbrance(BaseSpeedFeet + Character.ActiveSpells.GetStatusSpeedBonusFeet()) / Convert.ToSingle(BaseSpeedFeet);
            if (OnBike)
            {
                Pace = RideBike.UnitsPerSecond / Math.Max(BaseMoveSpeed, 1f);
            }
            Vector3 Movement = new Vector3(TargetDirection.X, TargetDirection.Y, 0f) * BaseMoveSpeed * (float)Strength * GroundMovementMultiplier * Pace;
            RideGuide.Follow(Character);
            if (OnBike)
            {
                RideBike.Ahead(Character);
            }

            bool Stepping = Strength > 0 && Movement != Vector3.Zero;
            Swimming.Effort = 0f;
            if (Stepping)
            {
                Swimming.Effort = 1f;
            }

            if (Swimming.Active)
            {
                Movement = new Vector3(TargetDirection.X, TargetDirection.Y, 0f) * BaseMoveSpeed * .65f * SwimPace * EncumbrancePace * Convert.ToSingle(Math.Min(1d, Strength));
                if (!Body.CanSwim)
                {
                    Movement = Vector3.Zero;
                    Swimming.Effort = 0f;
                }
            }

            float? Aim = FaceYaw;
            Turning.MovingRequested = Stepping;
            if (!Aim.HasValue && Stepping)
            {
                Aim = (float)Math.Atan2(Movement.X, Movement.Y);
            }

            if (!Aim.HasValue)
            {
                Turning.CancelTurnaround();
            }

            if (Aim.HasValue && !WallRun.TurningFromWall)
            {
                if (CurrentPose == Pose.Stand && !Sneak.Active && !OnBike && !Swimming.Active)
                {
                    float Speed = new Vector2(MovementSpeed.X, MovementSpeed.Y).Length();
                    if (Physics != null && Physics.Drives(Character))
                    {
                        Speed = Physics.HorizontalSpeed(Character);
                    }

                    Movement *= Turning.Steer(Character, Aim.Value, TargetDirection, Speed, Convert.ToSingle(DeltaTime), TurnSpeed);
                }
                else
                {
                    float CurrentAngle = ThirdPersonRig.YawOf(Character.RotationMatrix);
                    float Delta = MathHelper.WrapAngle(Aim.Value - CurrentAngle);
                    float SmoothedTurn = 1f - MathF.Exp(-TurnSpeed * Convert.ToSingle(DeltaTime));
                    Character.RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, CurrentAngle + Delta * SmoothedTurn);
                }
            }

            Locomotion.DesiredSpeed = Movement.Length();
            if (Physics != null && Physics.Drives(Character))
            {
                float Speed = Movement.Length();
                Vector3 Direction;
                if (Speed > 0.001f)
                {
                    Direction = Movement / Speed;
                }
                else
                {
                    Direction = Vector3.Zero;
                }
                if (DeltaTime > 0d)
                {
                    Speed = Math.Min(Speed, MaximumDistance / (float)DeltaTime);
                }

                Physics.Steer(Character, Direction, Speed);
                float Sliding = Physics.HorizontalSpeed(Character);
                ProjectEternity.GameScreens.LifeSimScreen.Noise.Stamp(Character, Sliding);
                return;
            }

            Vector3 Before = Character.Position;
            if (JumpMotion.UsesGroundBody(Character) && (Jumping.Airborne || CurrentPose == Pose.MidAir))
            {
                Vector2 AirVelocity = CharacterMotion.GetAirVelocity(new Vector2(MovementSpeed.X, MovementSpeed.Y), new Vector2(Movement.X, Movement.Y), BaseMoveSpeed, Convert.ToSingle(DeltaTime));
                MovementSpeed = new Vector3(AirVelocity.X, AirVelocity.Y, 0f);
            }
            else if (Stepping)
            {
                float SmoothedAcceleration = 1.0f - (float)Math.Exp(-Acceleration * DeltaTime);
                MovementSpeed = Vector3.Lerp(MovementSpeed, Movement, SmoothedAcceleration);
            }
            else
            {
                float SmoothedAcceleration = 1.0f - (float)Math.Exp(-StopSpeed * DeltaTime);
                MovementSpeed = Vector3.Lerp(MovementSpeed, Movement, SmoothedAcceleration);
            }

            MovementSpeed.Z = 0f;

            float SmoothedFriction = 1.0f - (float)Math.Exp(-Friction * DeltaTime);
            Vector2 Gust;
            if (Climate.Roof(Character))
            {
                Gust = Vector2.Zero;
            }
            else
            {
                Gust = WindPush.GetSlideVelocity(Climate.Now.Wind);
            }
            ExternalSpeed = Vector3.Lerp(ExternalSpeed, new Vector3(Gust.X, Gust.Y, 0f), SmoothedFriction);

            Vector3 MovementFinal = MovementSpeed + ExternalSpeed;
            Vector3 Displacement = MovementFinal * (float)DeltaTime;
            float Distance = Displacement.Length();
            if (Distance > MaximumDistance && Distance > 0f)
            {
                Displacement *= MaximumDistance / Distance;
            }

            MapInfo PreviousChunk = Character.SharedMapContex.CurrentMapInfo;
            StepOverLand(Displacement);
            MapInfo CurrentChunk = Character.SharedMapContex.CurrentMapInfo;
            if (CurrentChunk != PreviousChunk)
            {
                Before = ChunkOrigin.Rebase(Before, PreviousChunk, CurrentChunk);
            }

            Vector3 Advanced = Character.Position - Before;
            Advanced.Z = 0f;
            float FlatSpeed = 0f;
            if (DeltaTime > 0d)
            {
                FlatSpeed = Advanced.Length() / Convert.ToSingle(DeltaTime);
            }

            ProjectEternity.GameScreens.LifeSimScreen.Noise.Stamp(Character, FlatSpeed);
        }

        // Back to the movement of a character without passive bonuses, before its traits apply theirs.
        // How many times its usual pace the bonus to its Speed on a journey gives it. It counts for nothing in a fight.
        private float GetTravelPace()
        {
            int SpeedFeet = Character.Combat.GetSpeedFeet();
            if (TravelSpeedBonusFeet == 0 || SpeedFeet <= 0 || Character.Combat.CombatEncounter != null)
            {
                return 1f;
            }

            return 1f + TravelSpeedBonusFeet / (float)SpeedFeet;
        }

        public void ResetPassiveMovement()
        {
            SwimPace = 1f;
            WallRunPace = 1f;
            ClimbPace = 1f;
            AirJumps = 0;
            TravelSpeedBonusFeet = 0;
        }

        public bool Jump()
        {
            if (Swimming.Active || Seating.Active || BedRest.Active || Pickup.Active || HandingItem)
            {
                return false;
            }
            if (Parkour != null && Parkour.IsActive)
            {
                return false;
            }
            if (Body == null || !Body.CanJump)
            {
                return false;
            }

            if (Physics != null && Physics.Drives(Character))
            {
                if (!Physics.Jump(Character))
                {
                    return false;
                }

                return true;
            }

            return false;
        }

        // The same step for one who stands on the ground. Only the body of a player is held to it by the physics: the others go up and down with the rolling land of an open floor here.
        // Buildings have floors over their ground, so the rest of the world keeps the height of the step.
        public void StepOverLand(Vector3 Displacement)
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here != null && Here.Landscape != null && !Jumping.Airborne && !Swimming.Active)
            {
                Displacement.Z += WorldStream.DungeonPlaces.GetLandHeight(Here, Character.Position + Displacement) - WorldStream.DungeonPlaces.GetLandHeight(Here, Character.Position);
            }

            StepBody(Displacement);
        }

        public void StepBody(Vector3 Displacement)
        {
            Vector3 Next = Character.Position + Displacement;
            bool FlatMove = Displacement.X * Displacement.X + Displacement.Y * Displacement.Y > 0.0000001f;
            if (BoxBlocks(Character.Position, Next))
            {
                if (FlatMove)
                {
                    Character.Orders.SolidStoppedMove = true;
                }

                Next = new Vector3(Character.Position.X, Character.Position.Y, Character.Position.Z + Displacement.Z);
                if (BoxBlocks(Character.Position, Next))
                {
                    return;
                }
            }

            EnterPoint(new Vector3(Next.X, Next.Y, StairHeight(Next)));
        }

        // Puts the character at a point in the frame of its chunk at once, as a push or a teleport does. It is then in the chunk the point lies in.
        public void PlaceAt(Vector3 Point)
        {
            EnterPoint(Point);
            if (Physics != null)
            {
                Physics.Teleport(Character);
            }
        }

        // The character stands at the point, in the next chunk when it lies past the border of its own.
        private void EnterPoint(Vector3 Point)
        {
            MapInfo Chunk = CombatFrame.FrameOf(Character);
            if (Chunk != null && Chunk.Kind == GroundKind.Heightmap && ChunkCross.Outside(Chunk, Point.X, Point.Y))
            {
                Vector3 Origin = ChunkOrigin.Shift(Chunk);
                ChunkCross.Settle(Character, Origin.X + Point.X, Origin.Z + Point.Y, Point.Z);
            }
            else
            {
                Character.Position = Point;
            }

            Character.WorldMatrix = Character.RotationMatrix * Matrix.CreateTranslation(Character.Position);
        }

        public bool StartParkour()
        {
            if (Physics == null)
            {
                return false;
            }
            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            Vector3 Direction = new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0);
            return Physics.TryParkour(Character, Direction);
        }

        bool BoxBlocks(Vector3 From, Vector3 To)
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return false;
            }

            PiecesNear(Here, Math.Min(From.X, To.X), Math.Min(From.Y, To.Y), Math.Max(From.X, To.X), Math.Max(From.Y, To.Y));
            foreach (PieceGroup ActiveGroup in Character.Orders.ListNearPieces)
            {
                Vector3 GroupFrom = From - ActiveGroup.Shift;
                Vector3 GroupTo = To - ActiveGroup.Shift;
                if (CharacterOrders.PieceHits(ActiveGroup, GroupFrom, GroupTo))
                {
                    return true;
                }

                foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                {
                    BoxVolume Hull;
                    if (ActiveBuilding != null && ActiveBuilding.TryHull(out Hull) && Hull.Hits(GroupFrom, GroupTo))
                    {
                        return true;
                    }
                }
            }

            return ForestScatter.Hits(Here, From, To);
        }

        void PiecesNear(MapInfo Here, float MinX, float MinY, float MaxX, float MaxY)
        {
            const float Pad = 1f;
            Character.Orders.ListNearPieces.Clear();
            StructureWorld.Near(Here, MinX - Pad, MinY - Pad, MaxX + Pad, MaxY + Pad, Character.Orders.ListNearStructure, Character.Orders.ListNearPieces);
        }

        BuildingItem StairsUnder(MapInfo Here, float MapX, float MapY, float Feet, out Vector3 Shift)
        {
            PiecesNear(Here, MapX, MapY, MapX, MapY);
            foreach (PieceGroup ActiveGroup in Character.Orders.ListNearPieces)
            {
                foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                {
                    if (ActiveBuilding == null || ActiveBuilding.Kind != BuildingKind.Stairs || !ActiveBuilding.HasTreadAt(MapX - ActiveGroup.Shift.X, MapY - ActiveGroup.Shift.Y))
                    {
                        continue;
                    }

                    if (Feet < ActiveBuilding.Position.Z - 2f || Feet > ActiveBuilding.Position.Z + ActiveBuilding.Height + 2f)
                    {
                        continue;
                    }

                    // Whoever brushes past the side of the stairs stays on the floor: only a step at most as high as they can climb takes them up.
                    float TreadHeight = ActiveBuilding.Tread(new Vector3(MapX, MapY, Feet) - ActiveGroup.Shift);
                    if (TreadHeight > Feet + PhysicsManager.CharacterStepHeight)
                    {
                        continue;
                    }

                    Shift = ActiveGroup.Shift;
                    return ActiveBuilding;
                }
            }

            Shift = Vector3.Zero;
            return null;
        }

        public GroundContact TownGround(float MapX, float MapY)
        {
            GroundContact PhysicalGround;
            bool Physical = false;
            PhysicalGround = new GroundContact(Character.Position.Z, 0f, 0f);
            if (BodyPhysics != null)
            {
                Physical = BodyPhysics.GetFootGround(Character, MapX, MapY, out PhysicalGround);
            }

            float Height = Character.Position.Z;
            float SlopeX = 0f;
            float SlopeY = 0f;
            if (Physical)
            {
                Height = PhysicalGround.Height;
                SlopeX = PhysicalGround.SlopeX;
                SlopeY = PhysicalGround.SlopeY;
            }

            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (!Physical && Here != null && Here.Heights != null)
            {
                float Ground;
                float GradeX;
                float GradeY;
                if (Here.Heights.SampleGround(MapX, MapY, Character.Position.Z + HeightField.StandClearance, out Ground, out GradeX, out GradeY))
                {
                    Height = Ground;
                    SlopeX = GradeX;
                    SlopeY = GradeY;
                }
            }

            if (Here == null)
            {
                return new GroundContact(Height, SlopeX, SlopeY);
            }

            Vector3 StairShift;
            BuildingItem Box = StairsUnder(Here, MapX, MapY, Character.Position.Z, out StairShift);
            if (Box != null && (!Physical || !Box.HasModelCollision()))
            {
                Height = Box.Tread(new Vector3(MapX, MapY, Character.Position.Z) - StairShift);
                // A stair model's treads are flat; only a stair without a model is a ramp up its long side.
                SlopeX = 0f;
                SlopeY = 0f;
                if (!Box.HasModelCollision())
                {
                    float Span = Box.Length;
                    if (Box.Width >= Box.Length)
                    {
                        Span = Box.Width;
                    }

                    float Grade = 0f;
                    if (Span > .01f)
                    {
                        Grade = Box.Height / Span;
                    }

                    SlopeY = Grade;
                    if (Box.Width >= Box.Length)
                    {
                        SlopeX = Grade;
                        SlopeY = 0f;
                    }
                }
            }

            return new GroundContact(Height, SlopeX, SlopeY);
        }

        internal bool ReachedStairWaypoint(Vector3 Point)
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return false;
            }
            Vector3 Feet = Character.Position;
            BuildingItem Stair = StairsUnder(Here, Feet.X, Feet.Y, Feet.Z, out Vector3 Shift);
            if (Stair == null || !Stair.HasTreadAt(Point.X - Shift.X, Point.Y - Shift.Y))
            {
                return false;
            }
            // The rasterized route can lie above the tread that supports the walker's feet, up to the height of the next tread and a cell more.
            return Math.Abs(Feet.Z - Stair.Tread(Feet - Shift)) <= 1f
                && Math.Abs(Point.Z - Stair.Tread(Point - Shift)) <= NavMeshLimits.AgentMaxClimb;
        }

        float StairHeight(Vector3 Point)
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null)
            {
                return Point.Z;
            }

            Vector3 StairShift;
            BuildingItem Box = StairsUnder(Here, Point.X, Point.Y, Point.Z, out StairShift);
            if (Box == null)
            {
                return Point.Z;
            }
            else
            {
                return Box.Tread(Point - StairShift);
            }
        }

        // Moves the character to the point, through walls no thicker than ThicknessFeet. False, without moving, when a wall is
        // thicker or the point is inside a solid.
        public bool TeleportThroughSolids(Vector3 Destination, float ThicknessFeet)
        {
            if (!PhysicsDriven)
            {
                PlaceAt(Destination);
                return true;
            }

            Vector3 Point;
            if (!Physics.GetTraversalPointThroughSolids(Character, Destination, ThicknessFeet, 1f, out Point))
            {
                return false;
            }

            PlaceAt(Point);
            return true;
        }

        public void SetPosition(Vector3 Position)
        {
            Character.Position = Position;
            if (Physics != null)
            {
                Physics.Teleport(Character);
            }
        }
    }
}
