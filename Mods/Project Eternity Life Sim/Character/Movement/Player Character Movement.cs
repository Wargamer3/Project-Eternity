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

    public partial class PlayerCharacter
    {

        public bool OnBike;

        internal float GroundMovementMultiplier
        {
            get
            {
                if (DungeonPose)
                {
                    return MovePace;
                }
                else
                {
                    return MovePace * SpeedStripBoost() * RoadTravel.MovementMultiplier(this);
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
                    Seating.StandFromInput(this);
                }
        
                if (Seating.Transition && Seating.FromInput)
                {
                    Seating.Advance(this, Convert.ToSingle(DeltaTime));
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
        
            if (FaceYaw.HasValue && CurrentPose == Pose.Stand && !Sneak.Active && (!OnBike || DungeonPose) && !Swimming.Active)
            {
                Strength = GroundLocomotion.FacingStrength(Convert.ToSingle(Strength), TargetDirection, FaceYaw.Value);
            }
        
            if ((CurrentPose == Pose.Crouch || Sneak.Active) && !OnBike && !Swimming.Active)
            {
                Strength = Math.Min(Strength, .5d);
            }
        
            float StopSpeed = 18;
            float Friction = 6;
            float TurnSpeed = 12;
        
            SurfaceType Normal2;

            if (DungeonPose)
            {
                Normal2 = SurfaceType.Normal;
            }
            else
            {
                Normal2 = CurrentSurface;
            }

            switch (Normal2)
            {
                case SurfaceType.Ice:
                    Acceleration = 3.0f;
                    StopSpeed = 1.2f;
                    Friction = 1.5f;
                    TurnSpeed = 5f;
                    break;

                case SurfaceType.Mud:
                    Acceleration = 6.0f;
                    StopSpeed = 20.0f;
                    Friction = 12.0f;
                    break;
            }
        
        
            float Pace;
            if (OnBike && !DungeonPose)
            {
                Pace = RideBike.UnitsPerSecond / Math.Max(BaseMoveSpeed, 1f);
            }
            else
            {
                Pace = 1f;
            }
            Vector3 Movement = new Vector3(TargetDirection.X, TargetDirection.Y, 0f) * BaseMoveSpeed * (float)Strength * GroundMovementMultiplier * Pace;
            if (!DungeonPose)
            {
                RideGuide.Follow(this);
            }
        
            if (OnBike && !DungeonPose)
            {
                RideBike.Ahead(this);
            }
        
            bool Stepping = Strength > 0 && Movement != Vector3.Zero;
            Swimming.Effort = 0f;
            if (Stepping)
            {
                Swimming.Effort = 1f;
            }
        
            if (Swimming.Active)
            {
                Movement = new Vector3(TargetDirection.X, TargetDirection.Y, 0f) * BaseMoveSpeed * .65f * SwimPace * Convert.ToSingle(Math.Min(1d, Strength));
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
        
        
            if (Aim.HasValue)
            {
                if (CurrentPose == Pose.Stand && !Sneak.Active && (!OnBike || DungeonPose) && !Swimming.Active)
                {
                    float Speed = new Vector2(MovementSpeed.X, MovementSpeed.Y).Length();
                    if (!IgnoreTownSolids && Physics != null && Physics.Drives(this))
                    {
                        Speed = Physics.HorizontalSpeed(this);
                    }
        
                    Movement *= Turning.Steer(this, Aim.Value, TargetDirection, Speed, Convert.ToSingle(DeltaTime), TurnSpeed);
                }
                else
                {
                    float CurrentAngle = ThirdPersonRig.YawOf(RotationMatrix);
                    float Delta = MathHelper.WrapAngle(Aim.Value - CurrentAngle);
                    float SmoothedTurn = 1f - MathF.Exp(-TurnSpeed * Convert.ToSingle(DeltaTime));
                    RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, CurrentAngle + Delta * SmoothedTurn);
                }
            }
        
        
            Locomotion.DesiredSpeed = Movement.Length();
            if (!IgnoreTownSolids && Physics != null && Physics.Drives(this))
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
        
                Physics.Steer(this, Direction, Speed);
                float Sliding = Physics.HorizontalSpeed(this);
                PlayPace(Sliding > .5f, Sliding / MathF.Max(1f, BaseMoveSpeed * GroundMovementMultiplier));
                ProjectEternity.GameScreens.LifeSimScreen.Noise.Stamp(this, Sliding);
                return;
            }
        
        
            Vector3 Before = Position;
            if (JumpMotion.UsesGroundBody(this) && (Jumping.Airborne || CurrentPose == Pose.MidAir))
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
            // A dungeon floor is indoors. The overworld wind would slide her for as long as she stands still.
            Vector2 Gust;
            if (DungeonPose || Climate.Roof(this))
            {
                Gust = Vector2.Zero;
            }
            else
            {
                Gust = Climate.Now.Wind * 0.12f;
            }
            ExternalSpeed = Vector3.Lerp(ExternalSpeed, new Vector3(Gust.X, Gust.Y, 0f), SmoothedFriction);
        
            Vector3 MovementFinal = MovementSpeed + ExternalSpeed;
            Vector3 Displacement = MovementFinal * (float)DeltaTime;
            float Distance = Displacement.Length();
            if (Distance > MaximumDistance && Distance > 0f)
            {
                Displacement *= MaximumDistance / Distance;
            }
        
        
            StepBody(Displacement);
            Vector3 Advanced = Position - Before;
            Advanced.Z = 0f;
            float FlatSpeed = 0f;
            if (DeltaTime > 0d)
            {
                FlatSpeed = Advanced.Length() / Convert.ToSingle(DeltaTime);
            }
        
            PlayPace(FlatSpeed > .5f, FlatSpeed / MathF.Max(1f, BaseMoveSpeed * GroundMovementMultiplier));
            ProjectEternity.GameScreens.LifeSimScreen.Noise.Stamp(this, FlatSpeed);
        }

        float SpeedStripBoost()
        {
            if (Belief == null)
            {
                return 1f;
            }

            foreach (BelievedObject Object in Belief.ListObject)
            {
                if (Object.Tag != "Speed Strip")
                {
                    continue;
                }

                float DX = Position.X - Object.LocalPosition.X;
                float DY = Position.Y - Object.LocalPosition.Y;
                if (DX * DX + DY * DY <= 16f * 16f)
                {
                    return 1.5f;
                }
            }

            return 1f;
        }

        public bool TryJump()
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

            if (Physics != null && Physics.Drives(this))
            {
                if (!Physics.Jump(this))
                {
                    return false;
                }

                return true;
            }

            return false;
        }

        public void StepBody(Vector3 Displacement)
        {
            Vector3 Next = Position + Displacement;
            bool FlatMove = Displacement.X * Displacement.X + Displacement.Y * Displacement.Y > 0.0000001f;
            if (BoxBlocks(Position, Next))
            {
                if (FlatMove)
                {
                    SolidStoppedMove = true;
                }

                Next = new Vector3(Position.X, Position.Y, Position.Z + Displacement.Z);
                if (BoxBlocks(Position, Next))
                {
                    return;
                }
            }

            Next = new Vector3(Next.X, Next.Y, StairHeight(Next));
            Position = Next;
            WorldMatrix = RotationMatrix * Matrix.CreateTranslation(Position);
        }

        public bool TryParkour()
        {
            if (Physics == null)
            {
                return false;
            }
            float Yaw = ThirdPersonRig.YawOf(RotationMatrix);
            Vector3 Direction = new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0);
            return Physics.TryParkour(this, Direction);
        }

        bool BoxBlocks(Vector3 From, Vector3 To)
        {
            if (IgnoreTownSolids)
            {
                return false;
            }

            MapInfo Here;
            if (SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = SharedMapContex.CurrentMapInfo;
            }
            if (Here == null)
            {
                return false;
            }

            PiecesNear(Here, Math.Min(From.X, To.X), Math.Min(From.Y, To.Y), Math.Max(From.X, To.X), Math.Max(From.Y, To.Y));
            foreach (PieceGroup ActiveGroup in ListNearPieces)
            {
                Vector3 GroupFrom = From + ActiveGroup.Shift;
                Vector3 GroupTo = To + ActiveGroup.Shift;
                if (PieceHits(ActiveGroup, GroupFrom, GroupTo))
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
            ListNearPieces.Clear();
            StructureWorld.Near(Here, MinX - Pad, MinY - Pad, MaxX + Pad, MaxY + Pad, ListNearStructure, ListNearPieces);
        }

        BuildingItem StairsUnder(MapInfo Here, float MapX, float MapY, float Feet, out Vector3 Shift)
        {
            PiecesNear(Here, MapX, MapY, MapX, MapY);
            foreach (PieceGroup ActiveGroup in ListNearPieces)
            {
                foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                {
                    if (ActiveBuilding == null || ActiveBuilding.Kind != BuildingKind.Stairs || !ActiveBuilding.FootprintContains(MapX + ActiveGroup.Shift.X, MapY + ActiveGroup.Shift.Y))
                    {
                        continue;
                    }

                    if (Feet < ActiveBuilding.Position.Z - 2f || Feet > ActiveBuilding.Position.Z + ActiveBuilding.Height + 2f)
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
            PhysicalGround = new GroundContact(Position.Z, 0f, 0f);
            if (!DungeonPose && BodyPhysics != null)
            {
                Physical = BodyPhysics.GetFootGround(this, MapX, MapY, out PhysicalGround);
            }
        
            float Height = Position.Z;
            float SlopeX = 0f;
            float SlopeY = 0f;
            if (Physical)
            {
                Height = PhysicalGround.Height;
                SlopeX = PhysicalGround.SlopeX;
                SlopeY = PhysicalGround.SlopeY;
            }
        
            MapInfo Here;
            if (SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = SharedMapContex.CurrentMapInfo;
            }
            if (!Physical && Here != null && Here.Heights != null)
            {
                float Ground;
                float GradeX;
                float GradeY;
                if (Here.Heights.SampleGround(MapX, MapY, Position.Z + HeightField.StandClearance, out Ground, out GradeX, out GradeY))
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
            BuildingItem Box = StairsUnder(Here, MapX, MapY, Position.Z, out StairShift);
            if (Box != null)
            {
                Height = Box.Tread(new Vector3(MapX, MapY, Position.Z) + StairShift);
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
        
                SlopeX = 0f;
                SlopeY = Grade;
                if (Box.Width >= Box.Length)
                {
                    SlopeX = Grade;
                    SlopeY = 0f;
                }
            }
        
        
            return new GroundContact(Height, SlopeX, SlopeY);
        }

        float StairHeight(Vector3 Point)
        {
            if (IgnoreTownSolids)
            {
                return Point.Z;
            }

            MapInfo Here;
            if (SharedMapContex == null)
            {
                Here = null;
            }
            else
            {
                Here = SharedMapContex.CurrentMapInfo;
            }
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
                return Box.Tread(Point + StairShift);
            }
        }

        public void SetPosition(Vector3 Position)
        {
            this.Position = Position;
            if (Physics != null)
            {
                Physics.Teleport(this);
            }
        }

    }
}
