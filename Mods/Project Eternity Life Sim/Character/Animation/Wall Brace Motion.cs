using System;
using System.Numerics;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A body that runs into a wall stops itself on it, with its free palm, its shield or a forearm (WallSupport), and leans there as long as it goes on.
    public sealed class WallBraceMotion
    {
        public float Blend { get; private set; }
        public bool LeftHand { get; private set; }
        public int ImpactCount { get; private set; }
        public Vector3 ContactPoint { get; private set; }
        public Vector3 ContactNormal { get; private set; }
        public float Age { get; private set; }
        public bool Active
        {
            get
            {
                return Blend > .001f;
            }
        }
        internal float MovementScale
        {
            get
            {
                if (Holding && (Age > Support.BrakeSeconds || WallUnits < Support.StopUnits))
                {
                    return 0f;
                }
        
                return 1f;
            }
        }
        // How far behind the face of the wall the wrist of a forearm that lies against it is, in units of the map.
        private const float ForearmDepth = 2.2f;
        // From an ankle to the tip of its toes, in units of the map.
        private const float FootUnits = 6.5f;
        // The middle of the face of the shield, in its own space (the node Socket_FaceContact of its model).
        private static readonly Vector3 ShieldFace = new Vector3(.074f, -.034f, .2f);

        // How much more it leans as it takes the shock.
        private const float LoadedLean = .8f;

        private WallSupport Support;
        // From the middle of the body to the wall it holds on to.
        private float WallUnits;
        bool Holding;
        float Cooldown;
        ArmRig Rig;
        float ShoulderHeight = 23f;
        float ShoulderSide = 3f;

        public WallBraceMotion()
        {
            Support = WallSupport.GetFree();
        }

        // It goes on against the wall: the arm isn't on its way back.
        public bool IsHolding()
        {
            return Holding;
        }

        // How much closer to the wall it leans now, with what its hands hold. In units of the map.
        public float GetLeanUnits()
        {
            return MathF.Max(0f, Support.LeanUnits + LoadedLean) * Blend;
        }

        public void Reset()
        {
            Blend = 0f;
            Holding = false;
            Age = 0f;
            Cooldown = .25f;
        }

        // Fast enough, and straight enough, to have to stop itself on a wall that faces that way.
        public static bool IsRunningInto(PlayerCharacter Owner, Vector3 Velocity, Vector3 Normal)
        {
            float BaseSpeed = Owner.Movement.BaseMoveSpeed;
            Xna.Vector3 Facing = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Owner.RotationMatrix);
            float FacingWall = -Vector3.Dot(new Vector3(Facing.X, Facing.Y, Facing.Z), Normal);
            return Velocity.Length() >= BaseSpeed * 1.4f && -Vector3.Dot(Velocity, Normal) >= BaseSpeed * 1.1f && FacingWall > .65f;
        }

        bool Allowed(PlayerCharacter Owner)
        {
            if (Rig != null && !Rig.IsReady())
            {
                return false;
            }
        
            CharacterMovement Movement = Owner.Movement;
            bool IsOffItsFeet = Movement.CurrentPose != Pose.Stand || Movement.Jumping.Phase != JumpPhases.Grounded || Movement.Sneak.Active || Movement.Swimming.Active;
            bool IsBusy = Movement.Seating.Active || Movement.BedRest.Active || Movement.Pickup.Active || Movement.HandingItem || Movement.OnBike;
            if (IsOffItsFeet || IsBusy || Owner.Combat.Incapacitated || (Movement.Parkour != null && Movement.Parkour.IsActive))
            {
                return false;
            }

            // The hands of a fighter that dodges into a wall stay on its guard.
            if (Owner.Combat.CombatEncounter != null && Owner.Combat.CombatEncounter.RealTime)
            {
                return false;
            }

            // What the hands hold has changed: the arm on the wall lets go.
            return !Active || (WallSupport.Get(Owner) == Support && (Support.Part != WallSupport.Parts.Palm || WallSupport.GetHeldVisual(Owner, LeftHand) == null));
        }

        bool UseLeft(PlayerCharacter Owner, Vector3 Normal)
        {
            WallSupport.Parts Part = WallSupport.Get(Owner).Part;
            if (Part == WallSupport.Parts.Shield)
            {
                return true;
            }

            // The hand that holds nothing, or the one nearer the wall.
            bool HoldsInRightHand = WallSupport.GetHeldVisual(Owner, false) != null;
            if (Part == WallSupport.Parts.Palm && (HoldsInRightHand || WallSupport.GetHeldVisual(Owner, true) != null))
            {
                return HoldsInRightHand;
            }

            Xna.Vector3 Across = Xna.Vector3.TransformNormal(Xna.Vector3.UnitX, Owner.RotationMatrix);
            return Vector3.Dot(new Vector3(Across.X, Across.Y, Across.Z), Normal) < -.05f;
        }

        internal void ObservePhysics(PhysicsManager Physics, PlayerCharacter Owner, Vector3 Velocity, Vector3 Wish, bool Supported, float Seconds)
        {
            if (!Allowed(Owner) || !Supported)
            {
                Reset();
                return;
            }
        
            Velocity.Y = 0f;
            Wish.Y = 0f;
            Vector3 Direction = Wish;
            if (Direction.LengthSquared() < .01f)
            {
                Direction = Velocity;
            }
        
            bool Found = false;
            Vector3 Point = Vector3.Zero;
            Vector3 Normal = Vector3.Zero;
            if ((Active || Velocity.Length() >= Owner.Movement.BaseMoveSpeed * 1.4f) && Direction.LengthSquared() > .01f)
            {
                Direction = Vector3.Normalize(Direction);
                Vector3 Feet = Physics.GetParkourFeet(Owner);
                WallSupport UsedSupport = WallSupport.Get(Owner);
                float Distance = PhysicsManager.CharacterRadius + UsedSupport.ReachUnits;
                float RenderOffset = Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y - Owner.Position.Z;
                Vector3 Start = Feet + Vector3.UnitY * (ShoulderHeight + UsedSupport.OverShouldersUnits + RenderOffset);
                ParkourHit Hit = Physics.ProbeParkour(Owner, Start, Direction * Distance);
                if (Hit.Hit && !Hit.Overlap && MathF.Abs(Hit.Normal.Y) < .25f)
                {
                    Normal = Vector3.Normalize(new Vector3(Hit.Normal.X, 0f, Hit.Normal.Z));
                    bool Left = UseLeft(Owner, Normal);
                    if (Active)
                    {
                        Left = LeftHand;
                    }
        
                    float Side = -ShoulderSide * UsedSupport.SideShare;
                    if (Left)
                    {
                        Side = ShoulderSide * UsedSupport.SideShare;
                    }
        
                    Xna.Vector3 Across = Xna.Vector3.TransformNormal(Xna.Vector3.UnitX, Owner.RotationMatrix);
                    Start += new Vector3(Across.X, Across.Y, Across.Z) * Side;
                    Hit = Physics.ProbeParkour(Owner, Start, Direction * Distance);
                    if (Hit.Hit && !Hit.Overlap && Vector3.Dot(Hit.Normal, Normal) > .95f)
                    {
                        Vector3 Surface = Start + Direction * Distance * Hit.Fraction - Hit.Normal;
                        Point = new Vector3(Owner.Position.X, Owner.Position.Z, Owner.Position.Y) + Surface - Feet;
                        Found = true;
                    }
                }
            }
        
            Advance(Owner, Velocity, Wish, Found, Point, Normal, Seconds);
        }

        public void Advance(PlayerCharacter Owner, Vector3 Velocity, Vector3 Wish, bool Found, Vector3 Point, Vector3 Normal, float Seconds)
        {
            if (Seconds <= 0f)
            {
                return;
            }
        
            if (!Allowed(Owner))
            {
                Reset();
                return;
            }
        
            Cooldown = MathF.Max(0f, Cooldown - Seconds);
            if (Holding)
            {
                Vector3 Feet = new Vector3(Owner.Position.X, Owner.Position.Z, Owner.Position.Y);
                Vector3 Offset = ContactPoint - Feet;
                Offset.Y = 0f;
                WallUnits = -Vector3.Dot(Offset, ContactNormal);
                if (Offset.Length() > PhysicsManager.CharacterRadius + Support.ReachUnits + 11f)
                {
                    Reset();
                    return;
                }
        
                bool SameWall = Found && Vector3.Dot(Normal, ContactNormal) > .95f && MathF.Abs(Vector3.Dot(Point - ContactPoint, ContactNormal)) < .6f;
                if (!SameWall || Vector3.Dot(Wish, ContactNormal) > -.5f || Offset.Length() > PhysicsManager.CharacterRadius + Support.ReachUnits + 3f)
                {
                    Holding = false;
                    Cooldown = .35f;
                }
            }
        
            if (!Active && !Holding && Cooldown == 0f && Found)
            {
                if (IsRunningInto(Owner, Velocity, Normal))
                {
                    Holding = true;
                    Support = WallSupport.Get(Owner);
                    WallUnits = PhysicsManager.CharacterRadius + Support.ReachUnits;
                    LeftHand = UseLeft(Owner, Normal);
                    ContactPoint = Point;
                    ContactNormal = Normal;
                    Age = 0f;
                    ImpactCount++;
                }
            }
        
            if (Holding)
            {
                Age += Seconds;
                Blend = MathF.Min(1f, Blend + Seconds / .14f);
            }
            else
            {
                Blend = MathF.Max(0f, Blend - Seconds / .22f);
            }
        }

        public void PoseBody(PlayerCharacter Owner)
        {
            if (Owner.Animation.BodyModel == null)
            {
                return;
            }
        
            if (Rig == null || Rig.Armature != Owner.Animation.BodyModel.Armature)
            {
                Reset();
                Rig = new ArmRig(Owner.Animation.BodyModel.Armature);
                if (Rig.IsReady())
                {
                    MeasureShoulders(Owner);
                }
            }

            if (!Rig.IsReady())
            {
                return;
            }

            if (!Active)
            {
                return;
            }
        
            if (!Allowed(Owner))
            {
                Reset();
                return;
            }
        
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero));
            Matrix4x4 Inverse;
            Matrix4x4.Invert(World, out Inverse);
            Vector3 Normal = Vector3.Normalize(Vector3.TransformNormal(ContactNormal, Inverse));
            float Weight = SeatMotion.Smooth(Blend);
            float Compression = MathF.Sin(Math.Clamp((Age - .08f) / .30f, 0f, 1f) * MathF.PI);
            float Scale = Owner.Animation.BodyScale;
            Vector3 WallPoint = Vector3.Transform(ContactPoint, Inverse);
            foreach (ArmRig.Limb Leg in Rig.ListLeg)
            {
                Leg.EndPose = Rig.GetPose(Leg.End);
                // The step that brings it there doesn't put a foot in the wall.
                float ToesDepth = FootUnits / Scale - Vector3.Dot(Leg.EndPose.Translation - WallPoint, Normal);
                Leg.EndPose.Translation += Normal * (MathF.Max(0f, ToesDepth) * Weight);
            }

            Rig.MoveHips((-Normal * (Support.LeanUnits + Compression * LoadedLean) - Vector3.UnitY * (.35f + Compression * .5f)) * Weight / Scale);
            Rig.TurnSpine(Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, -Normal)), (.045f + .045f * Compression) * Weight));
            ArmRig.Hand SupportHand = Rig.ListHand[ArmRig.RightSide];
            float Outward = -1f;
            if (LeftHand)
            {
                SupportHand = Rig.ListHand[ArmRig.LeftSide];
                Outward = 1f;
            }

            WallPlant Plant = GetPlant(Owner, SupportHand, Outward, Inverse, Normal);
            Vector3 Wrist = Vector3.Lerp(Rig.GetPose(SupportHand.Arm.End).Translation, Plant.Wrist, Weight);
            Quaternion Swing = Quaternion.Slerp(Quaternion.Identity, Plant.Swing, Weight);
            if (Support.Part == WallSupport.Parts.Shield)
            {
                Wrist += Normal * GetShieldDepth(Owner, Rig.GetPose(SupportHand.Arm.End).Translation, Wrist, Swing, WallPoint, Normal);
            }

            BringShoulder(SupportHand.Arm, Wrist, Weight, Scale);
            Rig.PlaceArm(SupportHand.Arm, Wrist, Plant.ElbowGuide, Swing, Weight);
            if (Support.Part == WallSupport.Parts.Palm)
            {
                Rig.OpenFingers(SupportHand, Weight);
            }

            foreach (ArmRig.Limb Leg in Rig.ListLeg)
            {
                Rig.PlaceLimb(Leg, Leg.EndPose.Translation, Vector3.Zero, Leg.EndPose, Quaternion.Identity);
            }
        }

        // A body with shorter arms leans closer, for its hand to get to the wall.
        private void BringShoulder(ArmRig.Limb Arm, Vector3 Wrist, float Weight, float Scale)
        {
            Vector3 Offset = Wrist - Rig.GetPose(Arm.Upper).Translation;
            float Distance = Offset.Length();
            float Reach = Rig.GetReach(Arm) * .94f;
            if (Distance > Reach)
            {
                Rig.MoveHips(Offset / Distance * MathF.Min(Distance - Reach, 2.5f / Scale) * Weight);
            }
        }

        // Outward: 1 for the left arm, -1 for the right one. ToBody: from the world to the space of the body. Normal: that of the wall, there.
        private WallPlant GetPlant(PlayerCharacter Owner, ArmRig.Hand SupportHand, float Outward, Matrix4x4 ToBody, Vector3 Normal)
        {
            Matrix4x4 HandPose = Rig.GetPose(SupportHand.Arm.End);
            switch (Support.Part)
            {
                case WallSupport.Parts.Shield:
                    return GetShieldPlant(Owner, HandPose, ToBody, Normal);

                case WallSupport.Parts.Forearm:
                    return GetForearmPlant(Owner, HandPose, SupportHand, Outward, ToBody, Normal);

                default:
                    return GetPalmPlant(HandPose, SupportHand, Outward, ToBody, Normal);
            }
        }

        // The palm is flat on the wall with its fingers up.
        private WallPlant GetPalmPlant(Matrix4x4 HandPose, ArmRig.Hand SupportHand, float Outward, Matrix4x4 ToBody, Vector3 Normal)
        {
            Quaternion Rotation = ArmRig.GetRotation(HandPose);
            Quaternion Align = FootPlant.FromTo(Vector3.Transform(SupportHand.Palm, Rotation), -Normal);
            Vector3 Forward = Vector3.Transform(Vector3.Transform(SupportHand.Forward, Rotation), Align);
            Vector3 Up = GetUp(Normal);
            float Roll = MathF.Atan2(Vector3.Dot(-Normal, Vector3.Cross(Forward, Up)), Vector3.Dot(Forward, Up));
            Quaternion Swing = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(-Normal, Roll) * Align);
            Vector3 Pad = Vector3.Transform(SupportHand.Pad, Quaternion.Normalize(Swing * Rotation));
            return new WallPlant(Swing, Vector3.Transform(ContactPoint + ContactNormal * .12f, ToBody) - Pad, new Vector3(Outward * .8f, -.85f, -.15f));
        }

        // The face of the shield is flat on the wall, upright, and the forearm lies behind it.
        private WallPlant GetShieldPlant(PlayerCharacter Owner, Matrix4x4 HandPose, Matrix4x4 ToBody, Vector3 Normal)
        {
            Matrix4x4 Shield = Owner.Combat.CarriedShieldVisual().AttachmentWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity).ToNumerics();
            Vector3 Up = GetUp(Normal);
            Vector3 Along = Vector3.Cross(Up, -Normal);
            Quaternion Swing = ArmRig.GetTurn(Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, Shield)), Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, Shield)), Along, Up);
            Vector3 FaceOffset = Vector3.Transform(Vector3.Transform(ShieldFace, Shield) - HandPose.Translation, Swing);
            Vector3 Wrist = Vector3.Transform(ContactPoint + ContactNormal * .12f, ToBody) - FaceOffset;
            return new WallPlant(Swing, Wrist, Along - Vector3.UnitY * .5f);
        }

        // How far an edge of the shield would go into the wall while it turns to lie flat on it.
        private static float GetShieldDepth(PlayerCharacter Owner, Vector3 HeldWrist, Vector3 Wrist, Quaternion Swing, Vector3 WallPoint, Vector3 Normal)
        {
            Matrix4x4 Shield = Owner.Combat.CarriedShieldVisual().AttachmentWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity).ToNumerics();
            float Depth = 0f;
            foreach (Xna.Vector3 Corner in WallSupport.ShieldBounds.GetCorners())
            {
                Vector3 Place = Wrist + Vector3.Transform(Vector3.Transform(new Vector3(Corner.X, Corner.Y, Corner.Z), Shield) - HeldWrist, Swing);
                Depth = MathF.Max(Depth, Vector3.Dot(WallPoint - Place, Normal));
            }

            return Depth;
        }

        // The forearm lies on the wall, from the elbow up to the fist in front of the shoulder, and its weapon leans out beside the head.
        private WallPlant GetForearmPlant(PlayerCharacter Owner, Matrix4x4 HandPose, ArmRig.Hand SupportHand, float Outward, Matrix4x4 ToBody, Vector3 Normal)
        {
            Xna.Vector3 Shaft = WallSupport.GetHeldVisual(Owner, LeftHand).AttachmentWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity).Up;
            Vector3 Up = Vector3.Normalize(GetUp(Normal) + Normal * .12f);
            Vector3 Inward = Vector3.Normalize(Vector3.Cross(-Normal, Up)) * Outward;
            Vector3 Blade = Vector3.Normalize(Up - Inward * .5f);
            Vector3 Along = Vector3.Normalize(Inward + Up * .5f);
            Vector3 Forward = Vector3.Normalize(Vector3.Transform(SupportHand.Forward, ArmRig.GetRotation(HandPose)));
            Quaternion Swing = ArmRig.GetTurn(Vector3.Normalize(new Vector3(Shaft.X, Shaft.Y, Shaft.Z)), Forward, Blade, Along);
            Vector3 Wrist = Vector3.Transform(ContactPoint + ContactNormal * ForearmDepth, ToBody);
            return new WallPlant(Swing, Wrist, -Along);
        }

        private static Vector3 GetUp(Vector3 Normal)
        {
            return Vector3.Normalize(Vector3.UnitY - Normal * Normal.Y);
        }

        private void MeasureShoulders(PlayerCharacter Owner)
        {
            Vector3 Shoulder = Rig.GetPose(Rig.ListHand[ArmRig.LeftSide].Arm.Upper).Translation;
            ShoulderHeight = Shoulder.Y * Owner.Animation.BodyScale + .6f;
            ShoulderSide = MathF.Abs(Shoulder.X * Owner.Animation.BodyScale) + .6f;
        }
    }
}
