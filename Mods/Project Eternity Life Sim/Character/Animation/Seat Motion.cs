using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using ProjectEternity.Core.Graphics;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class SeatMotion
    {
        const string SittingClip = "Sitting Idle";
        bool Rising;
        bool Prepared;
        float StartYaw;
        float IdleTime;
        readonly List<Matrix4x4> ListStanding;
        readonly List<Vector3> ListFeet;
        readonly List<Quaternion> ListFootRotations;
        readonly List<Vector3> ListSeatedFeet;
        Vector3 StandingHip;
        Vector3 SeatedHip;
        Vector3 SeatOffset;
        int SittingTrack;

        public Target Chair { get; private set; }
        public bool Active { get; private set; }
        public bool Transition { get; private set; }
        public float Progress { get; private set; }
        public bool FromInput { get; private set; }
        public sealed class Target
        {
            public readonly FurnitureItem Furniture;
            public readonly MapInfo Map;
            public readonly Xna.Vector3 Point;
            readonly Xna.Vector3 Origin;
            readonly float Angle;
            readonly float Height;
            readonly float Width;
            readonly float Length;

            public Target(FurnitureItem Furniture, MapInfo Map, Xna.Vector3 Point)
            {
                this.Furniture = Furniture;
                this.Map = Map;
                this.Point = Point;
                Origin = Furniture.Position;
                Angle = Furniture.Angle;
                Height = Furniture.Height;
                Width = Furniture.Width;
                Length = Furniture.Length;
            }

            public bool Present()
            {
                return LifeKnowledge.FurniturePresent(Map, Furniture) && Furniture.Position == Origin && Furniture.Angle == Angle && Furniture.Height == Height && Furniture.Width == Width
                    && Furniture.Length == Length;
            }

            public Xna.Vector3 Approach()
            {
                return SeatMotion.Approach(Furniture.Interaction, Point, Furniture.Angle, Furniture.Length, Furniture.Width, Map);
            }
        }

        public SeatMotion()
        {
            ListStanding = new List<Matrix4x4>();
            ListFeet = new List<Vector3>();
            ListFootRotations = new List<Quaternion>();
            ListSeatedFeet = new List<Vector3>();
        }


        public static Xna.Vector3 Approach(string FurnitureName, Xna.Vector3 Point, float Angle, float Length)
        {
            // A couch's seat lies inside its solid footprint like a chair's, so a sitter stops in front of it too; the sit motion carries the hips back onto the seat.
            if (Length <= 0f)
            {
                return Point;
            }
            return Point + new Xna.Vector3(-MathF.Sin(Angle), MathF.Cos(Angle), 0f) * (Length * .5f + PhysicsManager.CharacterRadius + 1f);
        }

        public static Xna.Vector3 Approach(string FurnitureName, Xna.Vector3 Point, float Angle, float Length, float Width, MapInfo Map, FurnitureItem OmittedObstacle = null)
        {
            CatalogItem Card = BuildCatalog.Find(FurnitureName);
            float ApproachLength = Length;
            if (Card != null)
            {
                ApproachLength -= Length * Card.SeatForward * 2f;
            }
            Xna.Vector3 Front = Approach(FurnitureName, Point, Angle, ApproachLength);
            if (Map == null || Front == Point || Card == null || !Card.Seat || Card.Approach != ApproachSide.Front)
            {
                return Front;
            }

            float SearchRadius = MathF.Max(Width, Length) * .5f + PhysicsManager.CharacterRadius * 2f + 1f;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            StructureWorld.SolidsWithin(Map, Point.X - SearchRadius, Point.Y - SearchRadius, Point.X + SearchRadius, Point.Y + SearchRadius, ListSolids, null, OmittedObstacle);
            if (RoomToStand(Front, ListSolids))
            {
                return Front;
            }

            // Use a clear aisle when a table occupies the space in front of the seat.
            Xna.Vector3 Side = new Xna.Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * (Width * .5f + PhysicsManager.CharacterRadius + 1f);
            if (RoomToStand(Point - Side, ListSolids))
            {
                return Point - Side;
            }
            if (RoomToStand(Point + Side, ListSolids))
            {
                return Point + Side;
            }
            Xna.Vector3 Behind = Point - (Front - Point);
            if (FurnitureName == "Stool" && RoomToStand(Behind, ListSolids))
            {
                return Behind;
            }
            return Front;
        }

        internal static bool RoomToStand(Xna.Vector3 Feet, List<BoxVolume> ListSolids)
        {
            foreach (BoxVolume Obstacle in ListSolids)
            {
                if (Feet.Z + PhysicsManager.CharacterLength <= Obstacle.Position.Z || Feet.Z + .1f >= Obstacle.Position.Z + Obstacle.Height)
                {
                    continue;
                }
                Obstacle.MapToLocal(Feet.X, Feet.Y, out float Along, out float Across);
                float GapX = MathF.Max(0f, MathF.Abs(Along) - Obstacle.Width * .5f);
                float GapY = MathF.Max(0f, MathF.Abs(Across) - Obstacle.Length * .5f);
                if (GapX * GapX + GapY * GapY < PhysicsManager.CharacterRadius * PhysicsManager.CharacterRadius)
                {
                    return false;
                }
            }
            return true;
        }

        // Starts reading the sitting clip in the background.
        internal void PrepareClips(GltfModel Body)
        {
            Body.PrepareAnimation(SittingClip);
        }

        public void BeginSit(PlayerCharacter Owner, Target Destination)
        {
            Chair = Destination;
            Active = Destination != null;
            Transition = true;
            Rising = false;
            FromInput = false;
            Prepared = false;
            Progress = 0f;
            IdleTime = 0f;
            StartYaw = ThirdPersonRig.YawOf(Owner.RotationMatrix);
            Owner.Movement.MovementSpeed = Xna.Vector3.Zero;
        }

        public void BeginStand(PlayerCharacter Owner)
        {
            if (!Active)
            {
                BeginSit(Owner, null);
                Progress = 1f;
            }
            FromInput = false;
            Rising = true;
            Transition = true;
        }

        public void StandFromInput(PlayerCharacter Owner)
        {
            BeginStand(Owner);
            FromInput = true;
        }

        // Sitting still on the furniture, neither sitting down nor rising.
        public bool SitsOn(FurnitureItem Furniture)
        {
            return Active && !Transition && Chair != null && Chair.Furniture == Furniture;
        }

        public bool Advance(PlayerCharacter Owner, float Seconds)
        {
            if (Chair != null && !Chair.Present())
            {
                Cancel(Owner);
                return false;
            }
            float Direction = 1f;
            if (Rising)
            {
                Direction = -1f;
            }
            Progress = Math.Clamp(Progress + Direction * Seconds / 1.6f, 0f, 1f);
            if (Chair != null && !Rising)
            {
                float Yaw = -Chair.Furniture.Angle;
                Owner.RotationMatrix = Xna.Matrix.CreateRotationY(StartYaw + Xna.MathHelper.WrapAngle(Yaw - StartYaw) * Smooth(Progress / .20f));
            }
            if (Rising && Progress <= 0f)
            {
                Cancel(Owner);
                return false;
            }
            if (!Rising && Progress >= 1f)
            {
                Transition = false;
                Owner.Movement.CurrentPose = Pose.Sit;
                return false;
            }
            return true;
        }

        public void Cancel(PlayerCharacter Owner)
        {
            Active = false;
            Transition = false;
            Chair = null;
            Owner.Movement.CurrentPose = Pose.Stand;
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            if (!Active)
            {
                return;
            }
            if (Chair != null && !Chair.Present())
            {
                Cancel(Owner);
                return;
            }
            GltfModel Model = Owner.Animation.BodyModel;
            ArmatureInstance Armature = Model.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (!Prepared)
            {
                SittingTrack = new List<string>(Model.AnimationNames).IndexOf(SittingClip);
                if (SittingTrack < 0)
                {
                    return;
                }
                Prepare(Owner, Armature, ListNodes);
            }
            float Lower = Smooth((Progress - .30f) / .64f);
            IdleTime += Seconds;
            Armature.SampleMotionFrame(SittingTrack, IdleTime, true);
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, Blend(ListStanding[N], ListNodes[N].LocalMatrix, Lower));
            }
            int Hips = Find(ListNodes, "Hips");
            Vector3 FootShift = (ListSeatedFeet[0] + ListSeatedFeet[1] - ListFeet[0] - ListFeet[1]) * .5f + SeatOffset;
            FootShift.Y = 0f;
            Vector3 AlignedHip = StandingHip + FootShift * Smooth(Progress / .30f);
            Vector3 Hip = Vector3.Lerp(AlignedHip, SeatedHip + SeatOffset, Lower);
            Move(Armature, ListNodes[Hips], Quaternion.Identity, Hip);
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int Spine = Find(ListNodes, "Spine");
            float Lean = MathF.Sin(Lower * MathF.PI) * .32f - Lower * .36f;
            Move(Armature, ListNodes[Spine], Quaternion.CreateFromAxisAngle(Vector3.UnitX, Lean), ListNodes[Spine].ModelMatrix.Translation);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Spine] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int UpperSpine = Find(ListNodes, "Spine1");
            Move(Armature, ListNodes[UpperSpine], Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Lower * .12f), ListNodes[UpperSpine].ModelMatrix.Translation);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[UpperSpine] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int Neck = Find(ListNodes, "Neck");
            Move(Armature, ListNodes[Neck], Quaternion.CreateFromAxisAngle(Vector3.UnitX, Lower * .24f), ListNodes[Neck].ModelMatrix.Translation);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Neck] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            int SideIndex = 0;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                float Start = 0f;
                if (SideIndex == 1)
                {
                    Start = .13f;
                }
                float Step = Smooth((Progress - Start) / .17f);
                Vector3 Foot = Vector3.Lerp(ListFeet[SideIndex], ListSeatedFeet[SideIndex] + SeatOffset, Step);
                Foot.Y += MathF.Sin(Step * MathF.PI) * 1.5f;
                PlantLeg(Armature, ListNodes, Side, Foot, ListFootRotations[SideIndex]);
                SideIndex++;
            }
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Vector3 HipPoint = ListNodes[Find(ListNodes, Side + "UpLeg")].ModelMatrix.Translation;
                Vector3 KneePoint = ListNodes[Find(ListNodes, Side + "Leg")].ModelMatrix.Translation;
                Matrix4x4 Hand = ListNodes[Find(ListNodes, Side + "Hand")].ModelMatrix;
                Vector3 Knuckle = ListNodes[Find(ListNodes, Side + "HandMiddle1")].ModelMatrix.Translation;
                Vector3 Rest = Vector3.Lerp(HipPoint, KneePoint, .55f);
                Rest.Y += 1.5f / Owner.Animation.BodyScale;
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Hand, out Scale, out Rotation, out Position);
                Quaternion RestRotation = Quaternion.Normalize(FootPlant.FromTo(Knuckle - Position, new Vector3(0f, -.12f, 1f)) * Rotation);
                PlaceLimb(Armature, ListNodes, Side + "Arm", Side + "ForeArm", Side + "Hand", Vector3.Lerp(Position, Rest, Lower), Quaternion.Slerp(Rotation, RestRotation, Lower));
            }
        }

        void Prepare(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            ListStanding.Clear();
            ListFeet.Clear();
            ListFootRotations.Clear();
            ListSeatedFeet.Clear();
            foreach (NodeInstance StandingPoseNode in ListNodes)
            {
                ListStanding.Add(StandingPoseNode.LocalMatrix);
            }
            StandingHip = ListNodes[Find(ListNodes, "Hips")].ModelMatrix.Translation;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Matrix4x4 Foot = ListNodes[Find(ListNodes, Side + "Foot")].ModelMatrix;
                ListFeet.Add(Foot.Translation);
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Translation;
                Matrix4x4.Decompose(Foot, out Scale, out Rotation, out Translation);
                ListFootRotations.Add(Rotation);
            }
            Armature.SampleMotionFrame(SittingTrack, 0f, false);
            SeatedHip = ListNodes[Find(ListNodes, "Hips")].ModelMatrix.Translation;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Vector3 Foot = ListNodes[Find(ListNodes, Side + "Foot")].ModelMatrix.Translation;
                Foot.Y = ListFeet[ListSeatedFeet.Count].Y;
                ListSeatedFeet.Add(Foot);
            }
            SeatOffset = Vector3.Zero;
            float ShinDirection = 1f;
            if (Chair != null)
            {
                if (Chair.Furniture.Interaction == "Stool" && Chair.Approach() != Approach("Stool", Chair.Point, Chair.Furniture.Angle, Chair.Furniture.Length))
                {
                    // Leave the space ahead of a close-set stool clear for the table pedestal.
                    ShinDirection = -1f;
                }
                Xna.Vector3 Point = ChunkOrigin.Rebase(Chair.Point, Chair.Map, Owner.SharedMapContex.CurrentMapInfo);
                Xna.Vector3 SeatWorld = ChunkOrigin.ModelWorld(Point, Xna.Vector3.Zero);
                CatalogItem Card = BuildCatalog.Find(Chair.Furniture.Interaction);
                float SeatSurface = .44f;
                if (Card != null)
                {
                    SeatSurface = Card.SeatSurface;
                }
                SeatWorld.Y += Chair.Furniture.Height * SeatSurface + 1.2f;
                Xna.Matrix Aligned = Xna.Matrix.CreateScale(Owner.Animation.BodyScale) * Xna.Matrix.CreateRotationY(-Chair.Furniture.Angle) * Xna.Matrix.CreateTranslation(Owner.Rendering.GetBodyWorld(
                    Xna.Vector3.Zero).Translation);
                Matrix4x4 Inverse;
                Matrix4x4.Invert(FootPlant.ToNumerics(Aligned), out Inverse);
                Vector3 Desired = Vector3.Transform(new Vector3(SeatWorld.X, SeatWorld.Y, SeatWorld.Z), Inverse);
                SeatOffset = new Vector3(Desired.X - SeatedHip.X, 0f, Desired.Z - SeatedHip.Z);
                SeatedHip.Y = Desired.Y;
            }
            // Let the knees rise on a low chair so the shins stay nearly upright
            // and the planted feet remain close to the seat.
            float HipDrop = SeatedHip.Y - ListNodes[Find(ListNodes, "Hips")].ModelMatrix.Translation.Y;
            int SideIndex = 0;
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                Vector3 Hip = ListNodes[Find(ListNodes, Side + "UpLeg")].ModelMatrix.Translation;
                Vector3 Knee = ListNodes[Find(ListNodes, Side + "Leg")].ModelMatrix.Translation;
                Vector3 Ankle = ListNodes[Find(ListNodes, Side + "Foot")].ModelMatrix.Translation;
                float Thigh = Vector3.Distance(Hip, Knee);
                float Shin = Vector3.Distance(Knee, Ankle);
                float ShinRise = Shin * .985f;
                float KneeRise = Math.Clamp(ListFeet[SideIndex].Y + ShinRise - Hip.Y - HipDrop, -Thigh * .8f, Thigh * .8f);
                Vector3 Foot = ListSeatedFeet[SideIndex];
                Foot.X = Hip.X + (Foot.X - Hip.X) * .45f;
                Foot.Z = Hip.Z + MathF.Sqrt(Thigh * Thigh - KneeRise * KneeRise) + ShinDirection * MathF.Sqrt(Shin * Shin - ShinRise * ShinRise);
                ListSeatedFeet[SideIndex] = Foot;
                SideIndex++;
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, ListStanding[N]);
            }
            Prepared = true;
        }

        static void PlantLeg(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, string Side, Vector3 Target, Quaternion FootRotation)
        {
            PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Target, FootRotation);
        }

        internal static void PlaceLimb(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, string UpperName, string LowerName, string EndName, Vector3 Target, Quaternion EndRotation)
        {
            PlaceLimb(Armature, ListNodes, UpperName, LowerName, EndName, Target, EndRotation, Vector3.Zero);
        }

        internal static void PlaceLimb(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, string UpperName, string LowerName, string EndName, Vector3 Target, Quaternion EndRotation,
            Vector3 BendDirection)
        {
            int Upper = Find(ListNodes, UpperName);
            int Lower = Find(ListNodes, LowerName);
            int End = Find(ListNodes, EndName);
            FootPlant.PlaceLimb(Armature, ListNodes, Upper, Lower, End, Target, EndRotation, BendDirection);
        }

        internal static int Find(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            string BoneName = "mixamorig:" + Name;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                if (ListNodes[N].Name == BoneName)
                {
                    return N;
                }
            }
            return -1;
        }

        internal static void Move(ArmatureInstance Armature, NodeInstance Node, Quaternion Swing, Vector3 Position)
        {
            MoveFrom(Armature, Node.Name, Node.ModelMatrix, Swing, Position);
        }

        static void MoveFrom(ArmatureInstance Armature, string Name, Matrix4x4 Source, Quaternion Swing, Vector3 Position)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Previous;
            Matrix4x4.Decompose(Source, out Scale, out Rotation, out Previous);
            FootPlant.Write(Armature, Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }

        internal static float Smooth(float Value)
        {
            Value = Math.Clamp(Value, 0f, 1f);
            return Value * Value * (3f - 2f * Value);
        }

        internal static Matrix4x4 Blend(Matrix4x4 Start, Matrix4x4 End, float Weight)
        {
            return FootPlant.BlendPose(Start, End, Weight);
        }
    }
}
