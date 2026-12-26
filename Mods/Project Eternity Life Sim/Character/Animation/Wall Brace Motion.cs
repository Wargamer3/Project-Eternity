using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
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
                if (Holding && Age > .12f)
                {
                    return 0f;
                }
        
                return 1f;
            }
        }
        bool Holding;
        float Cooldown;
        ArmatureInstance Rig;
        bool Ready;
        readonly List<Matrix4x4> ListSaved;
        readonly List<Chain> ListLegs;
        readonly List<Hand> ListHands;
        bool[] ArrayPosed;
        int Hips;
        int Spine;
        float ShoulderHeight = 23f;
        float ShoulderSide = 3f;

        sealed class Chain
        {
            public int Upper;
            public int Lower;
            public int End;
            public Matrix4x4 EndPose;
        }

        sealed class Finger
        {
            public int Node;
            public Matrix4x4 Rest;
        }

        sealed class Hand
        {
            public Chain Arm;
            public Vector3 Forward;
            public Vector3 Palm;
            public Vector3 Pad;
            public readonly List<Finger> ListFingers;

            public Hand()
            {
                ListFingers = new List<Finger>();
            }

        }

        public WallBraceMotion()
        {
            ListSaved = new List<Matrix4x4>();
            ListLegs = new List<Chain>();
            ListHands = new List<Hand>();
        }


        public void Reset()
        {
            Blend = 0f;
            Holding = false;
            Age = 0f;
            Cooldown = .25f;
        }

        bool Allowed(PlayerCharacter Owner)
        {
            if (Rig != null && !Ready)
            {
                return false;
            }
        
            if (Owner.Movement.CurrentPose != Pose.Stand || Owner.Movement.Jumping.Phase != JumpPhases.Grounded || Owner.Movement.Sneak.Active || Owner.Movement.Swimming.Active
                || Owner.Movement.Seating.Active || Owner.Movement.BedRest.Active
                || Owner.Movement.Pickup.Active || Owner.Movement.HandingItem || Owner.Combat.Incapacitated || Owner.Movement.OnBike && !Owner.Movement.DungeonPose || Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive)
            {
                return false;
            }
        
            // The hands of a fighter that dodges into a wall stay on its guard.
            if (Owner.Combat.CombatEncounter != null && Owner.Combat.CombatEncounter.RealTime)
            {
                return false;
            }

            if (Owner.Combat.CarriedShieldVisual() != null || Owner.Animation.SecondWeapon.HoldsWeapon())
            {
                return false;
            }
        
            Weapon Held = Owner.Combat.CurrentWeapon();
            if (Held != null && Held.HandType == Weapon.HandTypes.TwoHands)
            {
                return false;
            }
        
            if (Held != null && Active && !LeftHand)
            {
                return false;
            }
        
            return true;
        }

        bool UseLeft(PlayerCharacter Owner, Vector3 Normal)
        {
            if (Owner.Combat.CurrentWeapon() != null)
            {
                return true;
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
                float Distance = PhysicsManager.CharacterRadius + 6f;
                float RenderOffset = Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y - Owner.Position.Z;
                Vector3 Start = Feet + Vector3.UnitY * (ShoulderHeight + RenderOffset);
                ParkourHit Hit = Physics.ProbeParkour(Owner, Start, Direction * Distance);
                if (Hit.Hit && !Hit.Overlap && MathF.Abs(Hit.Normal.Y) < .25f)
                {
                    Normal = Vector3.Normalize(new Vector3(Hit.Normal.X, 0f, Hit.Normal.Z));
                    bool Left = UseLeft(Owner, Normal);
                    if (Active)
                    {
                        Left = LeftHand;
                    }
        
                    float Side = -ShoulderSide;
                    if (Left)
                    {
                        Side = ShoulderSide;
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

        internal void ObserveDungeon(DungeonFloor Floor, PlayerCharacter Owner, Vector3 Velocity, Vector3 Wish, float Seconds)
        {
            if (!Allowed(Owner))
            {
                Reset();
                return;
            }
        
            Vector3 Direction = Wish;
            bool Found = false;
            Vector3 Point = Vector3.Zero;
            Vector3 Normal = Vector3.Zero;
            float RenderHeight = Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero).Translation.Y;
            Vector3 Origin = new Vector3(Owner.Position.X, RenderHeight + ShoulderHeight, Owner.Position.Y);
            if ((Active || Velocity.Length() >= Owner.Movement.BaseMoveSpeed * 1.4f) && Direction.LengthSquared() > .01f)
            {
                Direction = Vector3.Normalize(Direction);
                Found = GridContact(Floor, Origin, Direction, out Point, out Normal);
                if (Found)
                {
                    bool Left = UseLeft(Owner, Normal);
                    if (Active)
                    {
                        Left = LeftHand;
                    }
        
                    float Side = -ShoulderSide;
                    if (Left)
                    {
                        Side = ShoulderSide;
                    }
        
                    Xna.Vector3 Across = Xna.Vector3.TransformNormal(Xna.Vector3.UnitX, Owner.RotationMatrix);
                    Origin += new Vector3(Across.X, Across.Y, Across.Z) * Side;
                    Found = GridContact(Floor, Origin, Direction, out Point, out Normal);
                }
            }
        
            Advance(Owner, Velocity, Wish, Found, Point, Normal, Seconds);
        }

        internal static bool GridContact(DungeonFloor Floor, Vector3 Origin, Vector3 Direction, out Vector3 Point, out Vector3 Normal)
        {
            Point = Vector3.Zero;
            Normal = Vector3.Zero;
            for (int S = 1; S <= 28; S++)
            {
                Vector3 Sample = Origin + Direction * (S * .5f);
                int X = Convert.ToInt32(MathF.Floor(Sample.X / DungeonView.Cell));
                int Y = Convert.ToInt32(MathF.Floor(Sample.Z / DungeonView.Cell));
                DungeonCell Cell = Floor.At(X, Y);
                if (Cell == null || Cell.Walkable())
                {
                    continue;
                }
        
                float EntryX = float.NegativeInfinity;
                float EntryY = float.NegativeInfinity;
                float FaceX = X * DungeonView.Cell;
                float FaceY = Y * DungeonView.Cell;
                if (Direction.X < 0f)
                {
                    FaceX += DungeonView.Cell;
                }
        
                if (Direction.Z < 0f)
                {
                    FaceY += DungeonView.Cell;
                }
        
                if (MathF.Abs(Direction.X) > .0001f)
                {
                    EntryX = (FaceX - Origin.X) / Direction.X;
                }
        
                if (MathF.Abs(Direction.Z) > .0001f)
                {
                    EntryY = (FaceY - Origin.Z) / Direction.Z;
                }
        
                float Entry = MathF.Max(EntryX, EntryY);
                if (Entry < 0f)
                {
                    return false;
                }
        
                Normal = new Vector3(0f, 0f, -MathF.Sign(Direction.Z));
                if (EntryX > EntryY)
                {
                    Normal = new Vector3(-MathF.Sign(Direction.X), 0f, 0f);
                }
        
                Point = Origin + Direction * Entry;
                return true;
            }
        
            return false;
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
                if (Offset.LengthSquared() > 625f)
                {
                    Reset();
                    return;
                }
        
                bool SameWall = Found && Vector3.Dot(Normal, ContactNormal) > .95f && MathF.Abs(Vector3.Dot(Point - ContactPoint, ContactNormal)) < .6f;
                if (!SameWall || Vector3.Dot(Wish, ContactNormal) > -.5f || Offset.Length() > 17f)
                {
                    Holding = false;
                    Cooldown = .35f;
                }
            }
        
            if (!Active && !Holding && Cooldown == 0f && Found)
            {
                float Closing = -Vector3.Dot(Velocity, Normal);
                Xna.Vector3 Facing = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Owner.RotationMatrix);
                float FacingWall = -Vector3.Dot(new Vector3(Facing.X, Facing.Y, Facing.Z), Normal);
                if (Velocity.Length() >= Owner.Movement.BaseMoveSpeed * 1.4f && Closing >= Owner.Movement.BaseMoveSpeed * 1.1f && FacingWall > .65f)
                {
                    Holding = true;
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
        
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Prepare(Owner, Armature, ListNodes);
            }
        
            if (!Ready)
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
            foreach (Chain Leg in ListLegs)
            {
                Leg.EndPose = ListNodes[Leg.End].ModelMatrix;
            }
        
            Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
            Pelvis.Translation += (-Normal * (1.05f + Compression * .8f) - Vector3.UnitY * (.35f + Compression * .5f)) * Weight / Scale;
            Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            Matrix4x4 Chest = ListNodes[Spine].ModelMatrix;
            Quaternion Lean = Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, -Normal)), (.045f + .045f * Compression) * Weight);
            Write(Armature, ListNodes[Spine], Chest, Lean, Chest.Translation);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Spine] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int Side = 1;
            float Outward = -1f;
            if (LeftHand)
            {
                Side = 0;
                Outward = 1f;
            }
        
            Hand Support = ListHands[Side];
            Chain Arm = Support.Arm;
            Matrix4x4 HandPose = ListNodes[Arm.End].ModelMatrix;
            Vector3 HandScale;
            Quaternion Rotation;
            Vector3 Translation;
            Matrix4x4.Decompose(HandPose, out HandScale, out Rotation, out Translation);
            Vector3 Palm = Vector3.Transform(Support.Palm, Rotation);
            Quaternion Align = FootPlant.FromTo(Palm, -Normal);
            Vector3 Forward = Vector3.Transform(Vector3.Transform(Support.Forward, Rotation), Align);
            Vector3 Up = Vector3.Normalize(Vector3.UnitY - Normal * Normal.Y);
            float Roll = MathF.Atan2(Vector3.Dot(-Normal, Vector3.Cross(Forward, Up)), Vector3.Dot(Forward, Up));
            Quaternion Swing = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(-Normal, Roll) * Align);
            Quaternion PlantedRotation = Quaternion.Normalize(Swing * Rotation);
            Vector3 Target = Vector3.Transform(ContactPoint + ContactNormal * .12f, Inverse) - Vector3.Transform(Support.Pad, PlantedRotation);
            Target = Vector3.Lerp(HandPose.Translation, Target, Weight);
            Vector3 Shoulder = ListNodes[Arm.Upper].ModelMatrix.Translation;
            Vector3 Elbow = ListNodes[Arm.Lower].ModelMatrix.Translation;
            float Reach = Vector3.Distance(Shoulder, Elbow) + Vector3.Distance(Elbow, HandPose.Translation);
            Vector3 Offset = Target - Shoulder;
            float Distance = Offset.Length();
            if (Distance > Reach * .94f)
            {
                Vector3 Correction = Offset / Distance * MathF.Min(Distance - Reach * .94f, 2.5f / Scale) * Weight;
                Pelvis = ListNodes[Hips].ModelMatrix;
                Pelvis.Translation += Correction;
                Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
        
            Quaternion HandSwing = Quaternion.Slerp(Quaternion.Identity, Swing, Weight);
            Shoulder = ListNodes[Arm.Upper].ModelMatrix.Translation;
            Elbow = ListNodes[Arm.Lower].ModelMatrix.Translation;
            Vector3 Guide = ElbowGuide(Shoulder, Elbow, Target, new Vector3(Outward * .8f, -.85f, -.15f), Weight);
            PlaceChain(Armature, ListNodes, Arm, Target, Guide, HandPose, HandSwing);
            foreach (Finger SupportFinger in Support.ListFingers)
            {
                Armature.SetLocalMatrix(ListNodes[SupportFinger.Node].Name, SeatMotion.Blend(ListNodes[SupportFinger.Node].LocalMatrix, SupportFinger.Rest, Weight));
            }
        
            Weapon Held = Owner.Combat.CurrentWeapon();
            if (LeftHand && Held != null && Held.GetShownVisual() != null)
            {
                PoseWeaponAway(Owner, Armature, ListNodes, Held.GetShownVisual(), Normal, Weight);
            }
        
            foreach (Chain Leg in ListLegs)
            {
                PlaceChain(Armature, ListNodes, Leg, Leg.EndPose.Translation, Vector3.Zero, Leg.EndPose, Quaternion.Identity);
            }
        }

        void PoseWeaponAway(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, WeaponVisual Visual, Vector3 Normal, float Weight)
        {
            Chain Arm = ListHands[1].Arm;
            Matrix4x4 HandPose = ListNodes[Arm.End].ModelMatrix;
            Xna.Vector3 Shaft = Visual.AttachmentWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity).Up;
            Vector3 Along = Vector3.Normalize(new Vector3(Shaft.X, Shaft.Y, Shaft.Z));
            Vector3 SafeDirection = Vector3.Normalize(Vector3.UnitY * .96f + Normal * .28f);
            Quaternion Swing = Quaternion.Slerp(Quaternion.Identity, FootPlant.FromTo(Along, SafeDirection), Weight);
            Vector3 Shoulder = ListNodes[Arm.Upper].ModelMatrix.Translation;
            Vector3 Elbow = ListNodes[Arm.Lower].ModelMatrix.Translation;
            float Length = Vector3.Distance(Shoulder, Elbow) + Vector3.Distance(Elbow, HandPose.Translation);
            Vector3 Rest = Shoulder + (-Normal * .25f - Vector3.UnitY * .65f - Vector3.UnitX * .15f) * Length;
            Vector3 Target = Vector3.Lerp(HandPose.Translation, Rest, Weight);
            Vector3 Guide = ElbowGuide(Shoulder, Elbow, Target, new Vector3(-.8f, -.85f, -.15f), Weight);
            PlaceChain(Armature, ListNodes, Arm, Target, Guide, HandPose, Swing);
        }

        static Vector3 ElbowGuide(Vector3 Shoulder, Vector3 Elbow, Vector3 Target, Vector3 Desired, float Weight)
        {
            Vector3 Axis = Vector3.Normalize(Target - Shoulder);
            Vector3 Natural = Elbow - Shoulder;
            Natural -= Axis * Vector3.Dot(Natural, Axis);
            Desired -= Axis * Vector3.Dot(Desired, Axis);
            if (Natural.LengthSquared() < .0001f || Desired.LengthSquared() < .0001f)
            {
                return Desired;
            }
        
            Natural = Vector3.Normalize(Natural);
            Desired = Vector3.Normalize(Desired);
            float Angle = MathF.Atan2(Vector3.Dot(Axis, Vector3.Cross(Natural, Desired)), Vector3.Dot(Natural, Desired));
            return Vector3.Transform(Natural, Quaternion.CreateFromAxisAngle(Axis, Angle * Weight));
        }

        void PlaceChain(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, Chain Chain, Vector3 Target, Vector3 Pole, Matrix4x4 EndPose, Quaternion EndSwing)
        {
            Matrix4x4 Upper = ListNodes[Chain.Upper].ModelMatrix;
            Matrix4x4 Lower = ListNodes[Chain.Lower].ModelMatrix;
            Matrix4x4 End = ListNodes[Chain.End].ModelMatrix;
            Vector3 Middle;
            Vector3 Tip;
            if (!FootPlant.Solve(Upper.Translation, Lower.Translation, End.Translation, Target, Pole, out Middle, out Tip))
            {
                return;
            }
        
            Write(Armature, ListNodes[Chain.Upper], Upper, FootPlant.FromTo(Lower.Translation - Upper.Translation, Middle - Upper.Translation), Upper.Translation);
            Write(Armature, ListNodes[Chain.Lower], Lower, FootPlant.FromTo(End.Translation - Lower.Translation, Tip - Middle), Middle);
            Write(Armature, ListNodes[Chain.End], EndPose, EndSwing, Tip);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Chain.Upper] = true;
            ArrayPosed[Chain.Lower] = true;
            ArrayPosed[Chain.End] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
        }

        static void Write(ArmatureInstance Armature, NodeInstance Node, Matrix4x4 Source, Quaternion Swing, Vector3 Position)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Previous;
            Matrix4x4.Decompose(Source, out Scale, out Rotation, out Previous);
            FootPlant.Write(Armature, Node.Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            Reset();
            Rig = Armature;
            Ready = false;
            ArrayPosed = new bool[ListNodes.Count];
            Hips = SeatMotion.Find(ListNodes, "Hips");
            Spine = SeatMotion.Find(ListNodes, "Spine1");
            if (Hips < 0 || Spine < 0)
            {
                return;
            }
        
            foreach (string Side in new List<string>
            { "Left", "Right" }
        
            )
            {
                foreach (string Bone in new List<string>
                { "Arm", "ForeArm", "Hand", "HandMiddle1", "HandIndex1", "HandPinky1", "UpLeg", "Leg", "Foot" }
        
                )
                {
                    if (SeatMotion.Find(ListNodes, Side + Bone) < 0)
                    {
                        return;
                    }
                }
            }
        
            Ready = true;
            ListSaved.Clear();
            ListHands.Clear();
            ListLegs.Clear();
            foreach (NodeInstance PoseNode in ListNodes)
            {
                ListSaved.Add(PoseNode.LocalMatrix);
            }
        
            Armature.SetPoseTransforms();
            foreach (string Side in new List<string>
            { "Left", "Right" }
        
            )
            {
                Hand Hand = new Hand();
                Hand.Arm = new Chain
                { Upper = SeatMotion.Find(ListNodes, Side + "Arm"), Lower = SeatMotion.Find(ListNodes, Side + "ForeArm"), End = SeatMotion.Find(ListNodes, Side + "Hand") };
                Matrix4x4 Wrist = ListNodes[Hand.Arm.End].ModelMatrix;
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Translation;
                Matrix4x4.Decompose(Wrist, out Scale, out Rotation, out Translation);
                Vector3 Forward = ListNodes[SeatMotion.Find(ListNodes, Side + "HandMiddle1")].ModelMatrix.Translation - Translation;
                Vector3 Radial = ListNodes[SeatMotion.Find(ListNodes, Side + "HandIndex1")].ModelMatrix.Translation - ListNodes[SeatMotion.Find(ListNodes,
                    Side + "HandPinky1")].ModelMatrix.Translation;
                Vector3 Palm = Vector3.Normalize(Vector3.Cross(Radial, Forward));
                if (Side == "Left")
                {
                    Palm = -Palm;
                }
        
                Hand.Forward = Vector3.Normalize(Vector3.Transform(Forward, Quaternion.Inverse(Rotation)));
                Hand.Palm = Vector3.Transform(Palm, Quaternion.Inverse(Rotation));
                Hand.Pad = Hand.Forward * Forward.Length() * .5f + Hand.Palm * Forward.Length() * .08f;
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    if (ListNodes[N].Name.Contains(Side + "Hand") && N != Hand.Arm.End)
                    {
                        Hand.ListFingers.Add(new Finger { Node = N, Rest = ListNodes[N].LocalMatrix });
                    }
                }
        
                ListHands.Add(Hand);
                ListLegs.Add(new Chain { Upper = SeatMotion.Find(ListNodes, Side + "UpLeg"), Lower = SeatMotion.Find(ListNodes, Side + "Leg"), End = SeatMotion.Find(ListNodes, Side + "Foot") });
            }
        
            ShoulderHeight = ListNodes[ListHands[0].Arm.Upper].ModelMatrix.Translation.Y * Owner.Animation.BodyScale + .6f;
            ShoulderSide = MathF.Abs(ListNodes[ListHands[0].Arm.Upper].ModelMatrix.Translation.X * Owner.Animation.BodyScale) + .6f;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, ListSaved[N]);
            }
        }
    }
}
