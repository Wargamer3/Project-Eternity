using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public readonly struct GroundContact
    {
        public readonly float Height;
        public readonly float SlopeX;
        public readonly float SlopeY;

        public GroundContact(float Height, float SlopeX, float SlopeY)
        {
            this.Height = Height;
            this.SlopeX = SlopeX;
            this.SlopeY = SlopeY;
        }
    }

    public delegate GroundContact GroundSample(float MapX, float MapY);

    // After the clip, each Mixamo foot is moved onto the ground under it.
    // A walking step that has lifted stays lifted. An idle keeps both feet down.
    // Each skeleton brings its own sole. A baked rig and a plain Mixamo rig do not share a foot axis.
    public static class FootPlant
    {
        const float PlantFraction = 0.22f;

        static readonly ConditionalWeakTable<ArmatureInstance, RigSoles> Measured;

        static FootPlant()
        {
            Measured = new ConditionalWeakTable<ArmatureInstance, RigSoles>();
        }


        public static void Apply(PlayerCharacter Who, Xna.Vector3 ChunkShift)
        {
            Apply(Who, ChunkShift, null);
        }

        public static void Apply(PlayerCharacter Who, Xna.Vector3 ChunkShift, GroundSample Sample)
        {
            if (Who == null || Who.Animation.BodyModel == null || Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem || Who.Movement.Sneak.Active || Who.Movement.Swimming.Active
                || Who.Movement.Swimming.Blend > .05f || Who.Movement.CurrentPose == Pose.MidAir || Who.Movement.CurrentPose == Pose.Climb || Who.Movement.CurrentPose == Pose.Sit || (Who.Movement.OnBike && !Who.Movement.DungeonPose))
            {
                return;
            }
        
        
            string ClipName = Who.Animation.BodyModel.ActiveAnimationName;
            if (!string.IsNullOrEmpty(ClipName) && (ClipName.IndexOf("Laying", StringComparison.OrdinalIgnoreCase) >= 0 || ClipName.IndexOf("Climbing", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return;
            }
        
        
            ArmatureInstance Armature = Who.Animation.BodyModel.Armature;
            if (Armature == null)
            {
                return;
            }
        
        
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Leg Left;
            Leg Right;
            if (!FindLeg(ListNodes, "Left", out Left) || !FindLeg(ListNodes, "Right", out Right))
            {
                return;
            }
        
        
            RigSoles Rig = SolesOf(Who, Armature, ListNodes, Left, Right);
            if (!Rig.Ready)
            {
                return;
            }
        
        
            Xna.Matrix Drawn = Who.Rendering.GetBodyWorld(ChunkShift);
            Matrix4x4 World = ToNumerics(Drawn);
            if (!Matrix4x4.Invert(World, out Matrix4x4 Inverse))
            {
                return;
            }
        
        
            GroundSample Ground = Sample;
            if (Ground == null)
            {
                Ground = Who.Movement.TownGround;
            }
        
            bool Stay = Standing(Who);
            bool[] ArrayPosed = new bool[ListNodes.Count];
            PrepareTerrain(Who, Armature, ListNodes, Left, Right, Rig, World, Inverse, ChunkShift, Ground);
            Place(Who, Armature, ListNodes, Left, Rig.Left, World, Inverse, ChunkShift, Ground, Stay, ArrayPosed, Rig.LeftTerrain);
            Place(Who, Armature, ListNodes, Right, Rig.Right, World, Inverse, ChunkShift, Ground, Stay, ArrayPosed, Rig.RightTerrain);
            SettleChildren(Armature, ListNodes, ArrayPosed);
        }

        static void PrepareTerrain(PlayerCharacter Who, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, Leg Left, Leg Right, RigSoles Rig, Matrix4x4 World, Matrix4x4 Inverse,
            Xna.Vector3 Shift, GroundSample Ground)
        {
            Rig.LeftTerrain.Enabled = false;
            Rig.RightTerrain.Enabled = false;
            Rig.LeftTerrain.Sampled = false;
            Rig.RightTerrain.Sampled = false;
            if (!Who.Movement.Locomotion.GroundingEnabled)
            {
                Rig.TerrainTracking = false;
                return;
            }
        
            float Scale = ScaleOf(World);
            float Length = Vector3.Distance(ListNodes[Left.Thigh].ModelMatrix.Translation,
                ListNodes[Left.Knee].ModelMatrix.Translation) + Vector3.Distance(ListNodes[Left.Knee].ModelMatrix.Translation, ListNodes[Left.Foot].ModelMatrix.Translation);
            Length *= Scale;
            if (Rig.TerrainRevision != Who.Movement.Locomotion.GroundingRevision)
            {
                Rig.TerrainTracking = false;
            }
        
            Rig.TerrainRevision = Who.Movement.Locomotion.GroundingRevision;
            if (!Rig.TerrainTracking)
            {
                Rig.LeftTerrain.Swinging = false;
                Rig.RightTerrain.Swinging = false;
                Rig.TerrainSeconds = 0f;
                Rig.StairBlend = 0f;
                Rig.StairGrade = 0f;
                Rig.BodyShift = Vector3.Zero;
            }
        
            PrepareFootTerrain(Who, ListNodes, Left, Rig.Left, Rig.LeftTerrain, World, Shift, Ground, Length, .5f);
            PrepareFootTerrain(Who, ListNodes, Right, Rig.Right, Rig.RightTerrain, World, Shift, Ground, Length, 0f);
            // Ground-contact grace can retain a standing pose briefly after leaving a ledge.
            // A surface beyond either leg's reach must not pull the pelvis down before the falling pose takes over.
            float HighestSupport = MathF.Max(Rig.LeftTerrain.Contact.Height, Rig.RightTerrain.Contact.Height) + Shift.Y;
            if (HighestSupport < World.Translation.Y - Length)
            {
                Rig.TerrainTracking = false;
                return;
            }
        
            float Floor = MathF.Min(Rig.LeftTerrain.SupportHeight, Rig.RightTerrain.SupportHeight);
            PrepareStairSupport(Who, Rig, World, Shift, Ground, Length, ref Floor);
            float Goal = Math.Clamp(Floor - World.Translation.Y, -Length * .35f, Length * .15f);
            bool Uneven = MathF.Abs(Goal) > .3f || MathF.Abs(Rig.LeftTerrain.Contact.Height - Rig.RightTerrain.Contact.Height) > .3f;
            Uneven |= Rig.StairBlend > .01f;
            Uneven |= Rig.LeftTerrain.Rising || Rig.RightTerrain.Rising;
            Uneven |= MathF.Abs(Rig.LeftTerrain.Contact.SlopeX) + MathF.Abs(Rig.LeftTerrain.Contact.SlopeY) > .02f;
            Uneven |= MathF.Abs(Rig.RightTerrain.Contact.SlopeX) + MathF.Abs(Rig.RightTerrain.Contact.SlopeY) > .02f;
            if (!Rig.TerrainTracking)
            {
                Rig.PelvisOffset = 0f;
                Rig.OriginHeight = World.Translation.Y;
                Rig.TerrainTracking = true;
            }
        
            Rig.PelvisOffset -= World.Translation.Y - Rig.OriginHeight;
            Rig.OriginHeight = World.Translation.Y;
            float Seconds = Who.Movement.Locomotion.GroundingSeconds;
            if (Uneven)
            {
                Rig.TerrainSeconds = .25f;
            }
            else
            {
                Rig.TerrainSeconds = MathF.Max(0f, Rig.TerrainSeconds - Seconds);
            }
        
            float ReachLimit = Length * .2f;
            if (Uneven || Rig.TerrainSeconds > 0f)
            {
                ReachLimit = MathF.Min(ReachLimit, ReachOffset(ListNodes, Left, Rig.Left, Rig.LeftTerrain, World, Rig.BodyShift));
                ReachLimit = MathF.Min(ReachLimit, ReachOffset(ListNodes, Right, Rig.Right, Rig.RightTerrain, World, Rig.BodyShift));
                Goal = MathF.Min(Goal, ReachLimit);
            }
        
            Rig.PelvisOffset += (Goal - Rig.PelvisOffset) * (1f - MathF.Exp(-Seconds * 12f));
            // Lower the body smoothly; only actual leg reach can require immediate correction.
            if (ReachLimit < Rig.PelvisOffset)
            {
                Rig.PelvisOffset = ReachLimit;
            }
        
            Rig.PelvisOffset = Math.Clamp(Rig.PelvisOffset, -Length * .4f, Length * .2f);
            if (Rig.TerrainSeconds <= 0f && MathF.Abs(Rig.PelvisOffset) < .05f)
            {
                Rig.PelvisOffset = 0f;
                return;
            }
        
            Rig.LeftTerrain.Enabled = true;
            Rig.RightTerrain.Enabled = true;
            if (Who.Movement.Locomotion.SprintBlend > .05f)
            {
                LimitSwingHeight(ListNodes, Left, Rig.Left, Rig.LeftTerrain, World, Rig.PelvisOffset, Length, Who.Movement.Locomotion.SprintBlend, Shift.Y);
                LimitSwingHeight(ListNodes, Right, Rig.Right, Rig.RightTerrain, World, Rig.PelvisOffset, Length, Who.Movement.Locomotion.SprintBlend, Shift.Y);
            }
        
            int Hips = Find(ListNodes, "Hips");
            Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
            Vector3 HipPosition = Pelvis.Translation;
            Vector3 Travel = new Vector3(Who.Movement.Locomotion.GroundTravel.X, 0f, Who.Movement.Locomotion.GroundTravel.Y);
            if (Travel.LengthSquared() > .000001f && Rig.StairBlend > .001f)
            {
                Vector3 Lean = Vector3.TransformNormal(Vector3.Normalize(Travel) * Rig.StairGrade * .18f * Rig.StairBlend, Inverse);
                Quaternion Tilt = FromTo(Vector3.UnitY, Vector3.UnitY + Lean * Scale);
                Pelvis *= Matrix4x4.CreateFromQuaternion(Tilt);
            }
        
            Pelvis.Translation = HipPosition + Vector3.TransformNormal(Vector3.UnitY * Rig.PelvisOffset + Rig.BodyShift, Inverse);
            Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Hips] = true;
            SettleChildren(Armature, ListNodes, ArrayPosed);
        }

        static void PrepareStairSupport(PlayerCharacter Who, RigSoles Rig, Matrix4x4 World, Xna.Vector3 Shift, GroundSample Ground, float Length, ref float Floor)
        {
            float Seconds = Who.Movement.Locomotion.GroundingSeconds;
            Vector3 Travel = new Vector3(Who.Movement.Locomotion.GroundTravel.X, 0f, Who.Movement.Locomotion.GroundTravel.Y);
            float GoalBlend = 0f;
            float Grade = Rig.StairGrade;
            if (Travel.LengthSquared() > .000001f && Who.Movement.Locomotion.Speed > 2f && Who.Movement.Locomotion.Forward > .8f && !Who.Movement.Turning.Active)
            {
                Travel = Vector3.Normalize(Travel);
                Vector3 Position = World.Translation;
                float Look = Length * .65f;
                GroundContact Ahead = FootGround(Who, Ground, Position.X - Shift.X + Travel.X * Look, Position.Z - Shift.Z + Travel.Z * Look);
                GroundContact Behind = FootGround(Who, Ground, Position.X - Shift.X - Travel.X * Look, Position.Z - Shift.Z - Travel.Z * Look);
                float Rise = Ahead.Height - Behind.Height;
                float SurfaceSlope = MathF.Abs(Ahead.SlopeX) + MathF.Abs(Ahead.SlopeY) + MathF.Abs(Behind.SlopeX) + MathF.Abs(Behind.SlopeY);
                if (MathF.Abs(Rise) > .5f && MathF.Abs(Rise) < Length && SurfaceSlope < .08f)
                {
                    GoalBlend = Who.Movement.Locomotion.MovingBlend;
                    Grade = Math.Clamp(Rise / (Look * 2f), -.65f, .65f);
                }
            }
            float Response = 1f - MathF.Exp(-Seconds * 10f);
            Rig.StairBlend += (GoalBlend - Rig.StairBlend) * Response;
            Who.Movement.Locomotion.StairBlend = Rig.StairBlend;
            Rig.StairGrade += (Grade - Rig.StairGrade) * Response;
            float LeftLoad = SupportLoad(Rig.LeftTerrain.Phase, Who.Movement.Locomotion.StanceFraction);
            float RightLoad = SupportLoad(Rig.RightTerrain.Phase, Who.Movement.Locomotion.StanceFraction);
            float Load = LeftLoad + RightLoad;
            Vector3 ShiftGoal = Vector3.Zero;
            if (Load > .001f)
            {
                float LoadedFloor = (Rig.LeftTerrain.SupportHeight * LeftLoad + Rig.RightTerrain.SupportHeight * RightLoad) / Load;
                Floor += (LoadedFloor - Floor) * Rig.StairBlend;
                Vector3 Support = (Rig.LeftTerrain.AnkleWorld * LeftLoad + Rig.RightTerrain.AnkleWorld * RightLoad) / Load;
                ShiftGoal = (Support - World.Translation) * .12f;
                ShiftGoal.Y = 0f;
                float Distance = ShiftGoal.Length();
                if (Distance > Length * .08f)
                {
                    ShiftGoal *= Length * .08f / Distance;
                }
                ShiftGoal *= Rig.StairBlend;
            }
            Rig.BodyShift += (ShiftGoal - Rig.BodyShift) * Response;
            PrepareStairFoot(Who, Rig.LeftTerrain, Rig.StairBlend, Rig.StairGrade, Length);
            PrepareStairFoot(Who, Rig.RightTerrain, Rig.StairBlend, Rig.StairGrade, Length);
        }

        static float SupportLoad(float Phase, float Stance)
        {
            if (Phase >= Stance)
            {
                return 0f;
            }
        
            float Transfer = MathF.Min(.12f, Stance * .25f);
            return SeatMotion.Smooth(Phase / Transfer) * (1f - SeatMotion.Smooth((Phase - Stance + Transfer) / Transfer));
        }

        static void PrepareStairFoot(PlayerCharacter Who, TerrainFoot Foot, float Blend, float Grade, float Length)
        {
            float Stance = Who.Movement.Locomotion.StanceFraction;
            float Push = SeatMotion.Smooth((Foot.Phase - Stance * .65f) / (Stance * .35f));
            if (Foot.Swinging)
            {
                Push = 1f - SeatMotion.Smooth(Foot.SwingPhase / .35f);
                // Extra riser clearance belongs only to an ascending step.
                float Lift = MathF.Sin(MathF.PI * MathF.Pow(Foot.SwingPhase, .7f));
                float StepHeight = MathF.Max(0f, Foot.LandingFloor - Foot.LiftFloor);
                Foot.Height += Lift * MathF.Min(Length * .10f, StepHeight * .35f) * Blend;
            }
            float Ascent = Math.Clamp(Grade * 5f, 0f, 1f);
            Foot.Roll = Push * Blend * .28f * Ascent;
        }

        static void LimitSwingHeight(IReadOnlyList<NodeInstance> ListNodes, Leg Chain, SoleAxis Sole, TerrainFoot Foot, Matrix4x4 World, float PelvisOffset, float Length, float Blend, float ShiftY)
        {
            if (!Foot.Swinging)
            {
                return;
            }
        
            Vector3 Hip = Vector3.Transform(ListNodes[Chain.Thigh].ModelMatrix.Translation, World);
            float Ceiling = Hip.Y + PelvisOffset - Sole.Clearance * ScaleOf(World) - Length * .25f;
            float Height = MathF.Max(Foot.Contact.Height + ShiftY, MathF.Min(Foot.Height, Ceiling));
            Foot.Height += (Height - Foot.Height) * Blend;
        }

        static float ReachOffset(IReadOnlyList<NodeInstance> ListNodes, Leg Chain, SoleAxis Sole, TerrainFoot Foot, Matrix4x4 World, Vector3 BodyShift)
        {
            Vector3 Hip = Vector3.Transform(ListNodes[Chain.Thigh].ModelMatrix.Translation, World);
            Vector3 Knee = Vector3.Transform(ListNodes[Chain.Knee].ModelMatrix.Translation, World);
            Vector3 Ankle = Vector3.Transform(ListNodes[Chain.Foot].ModelMatrix.Translation, World);
            float Length = (Vector3.Distance(Hip, Knee) + Vector3.Distance(Knee, Ankle)) * .98f;
            Hip += BodyShift;
            float Across = (Hip.X - Ankle.X) * (Hip.X - Ankle.X) + (Hip.Z - Ankle.Z) * (Hip.Z - Ankle.Z);
            float Height = MathF.Sqrt(MathF.Max(0f, Length * Length - Across));
            return Foot.Height + Sole.Clearance * ScaleOf(World) + Height - Hip.Y;
        }

        static void PrepareFootTerrain(PlayerCharacter Who, IReadOnlyList<NodeInstance> ListNodes, Leg Chain, SoleAxis Sole, TerrainFoot Foot, Matrix4x4 World, Xna.Vector3 Shift, GroundSample Ground,
            float Length, float PhaseOffset)
        {
            Matrix4x4 Pose = ListNodes[Chain.Foot].ModelMatrix;
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Pose, out Scale, out Rotation, out Position);
            Vector3 Ankle = Vector3.Transform(Position, World);
            Foot.AnkleWorld = Ankle;
            Foot.Rotation = Rotation;
            Foot.Roll = 0f;
            Vector3 Offset = Vector3.TransformNormal(Vector3.Transform(Sole.Down * Sole.Clearance, Rotation), World);
            float AnimatedLift = MathF.Max(0f, Ankle.Y + Offset.Y - World.Translation.Y);
            Foot.Contact = FootGround(Who, Ground, Ankle.X - Shift.X, Ankle.Z - Shift.Z);
            Foot.Sampled = true;
            float Phase = (Who.Movement.Locomotion.Phase + PhaseOffset) % 1f;
            Foot.Phase = Phase;
            float Stance = Who.Movement.Locomotion.StanceFraction;
            float Swing = Math.Clamp((Phase - Stance) / (1f - Stance), 0f, 1f);
            float Floor = Foot.Contact.Height + Shift.Y;
            Foot.Weight = 1f;
            Foot.Height = Floor;
            Foot.SupportHeight = Floor;
            Foot.Rising = false;
            if (Who.Movement.Locomotion.Speed > .5f && Phase >= Stance)
            {
                if (!Foot.Swinging || Swing < Foot.SwingPhase)
                {
                    Foot.LiftFloor = Floor;
                    Foot.LandingFloor = Floor;
                }
                Foot.Swinging = true;
                Foot.SwingPhase = Swing;
                Xna.Vector3 Travel = Who.Movement.Locomotion.GroundTravel;
                float Distance = Travel.Length();
                float Ahead = Floor;
                if (Distance > .0001f)
                {
                    Travel /= Distance;
                    float Look = MathF.Min(Length * .65f, Who.Movement.Locomotion.Speed * .20f);
                    Ahead = FootGround(Who, Ground, Ankle.X - Shift.X + Travel.X * Look, Ankle.Z - Shift.Z + Travel.Y * Look).Height + Shift.Y;
                }
                Foot.Rising = MathF.Abs(Ahead - Floor) > .3f;
                Foot.LandingFloor += (Ahead - Foot.LandingFloor) * (1f - MathF.Exp(-Who.Movement.Locomotion.GroundingSeconds * 18f));
                float FloorPath = Foot.LiftFloor + (Foot.LandingFloor - Foot.LiftFloor) * SeatMotion.Smooth(Swing);
                Foot.SupportHeight = MathF.Max(Floor, FloorPath);
                float Arch = MathF.Sin(Swing * MathF.PI);
                float Clearance = MathF.Max(AnimatedLift, Arch * Length * .16f);
                float Descent = SeatMotion.Smooth((Foot.LiftFloor - Foot.LandingFloor) / MathF.Max(.5f, Length * .05f));
                // Reach down with a small toe lift instead of retaining the clip's uphill knee lift.
                float DownwardClearance = Length * (.035f + .065f * Who.Movement.Locomotion.SprintBlend);
                Clearance += (Arch * DownwardClearance - Clearance) * Descent;
                Foot.Height = MathF.Max(Floor, FloorPath + Clearance);
                Foot.Weight = 1f - Arch;
            }
            else
            {
                Foot.Swinging = false;
                if (Who.Movement.Locomotion.Settling || Who.Movement.Turning.Active || Who.Movement.Turning.TurnBlend > .001f)
                {
                    Foot.Height += AnimatedLift;
                    Foot.Weight = PlantWeight(AnimatedLift, 0f, Length * PlantFraction);
                }
            }
        }

        static GroundContact FootGround(PlayerCharacter Who, GroundSample Ground, float MapX, float MapY)
        {
            GroundContact Contact = Ground(MapX, MapY);
            if (!Who.Movement.DungeonPose && Who.SharedMapContex != null && Who.SharedMapContex.CurrentMapInfo != null)
            {
                Contact = GroundFootprints.Surface(Who.SharedMapContex.CurrentMapInfo, MapX, MapY, Contact);
            }
            return Contact;
        }

        // Animated and Ground are the sole and the floor in the same space. Origin is the floor the clip was built on.
        // Reach is how high a step lifts the sole. Weight fades from a planted foot to a foot in the air.
        public static float FootHeight(float Animated, float Ground, float Origin, float Reach)
        {
            float Lift = Animated - Origin;
            float Weight = 1f;
            if (Reach > 0.0001f)
            {
                float Along = Lift / Reach;
                if (Along < 0f)
                {
                    Along = 0f;
                }
                else if (Along > 1f)
                {
                    Along = 1f;
                }

                Weight = 1f - Along;
            }

            float Raised;
            if (Animated < Ground)
            {
                Raised = Ground;
            }
            else
            {
                Raised = Animated;
            }
            return Raised + (Ground - Raised) * Weight;
        }

        public static float PlantWeight(float Animated, float Origin, float Reach)
        {
            float Lift = Animated - Origin;
            if (Reach <= 0.0001f)
            {
                return 1f;
            }

            float Along = Lift / Reach;
            if (Along < 0f)
            {
                Along = 0f;
            }
            else if (Along > 1f)
            {
                Along = 1f;
            }

            return 1f - Along;
        }

        public static Vector3 SlopeNormal(float SlopeX, float SlopeY)
        {
            Vector3 Normal = new Vector3(-SlopeX, 1f, -SlopeY);
            if (Normal.LengthSquared() < 0.0000001f)
            {
                return Vector3.UnitY;
            }

            return Vector3.Normalize(Normal);
        }

        public static bool Solve(Vector3 Hip, Vector3 Knee, Vector3 Ankle, Vector3 Target, out Vector3 NewKnee, out Vector3 NewAnkle)
        {
            return Solve(Hip, Knee, Ankle, Target, Vector3.Zero, out NewKnee, out NewAnkle);
        }

        internal static bool Solve(Vector3 Hip, Vector3 Knee, Vector3 Ankle, Vector3 Target, Vector3 BendDirection, out Vector3 NewKnee, out Vector3 NewAnkle)
        {
            NewKnee = Knee;
            NewAnkle = Ankle;
            float Upper = Vector3.Distance(Hip, Knee);
            float Lower = Vector3.Distance(Knee, Ankle);
            if (Upper < 0.0001f || Lower < 0.0001f)
            {
                return false;
            }
        
        
            Vector3 To = Target - Hip;
            float Dist = To.Length();
            if (Dist < 0.0001f)
            {
                To = Knee - Hip;
                Dist = To.Length();
                if (Dist < 0.0001f)
                {
                    return false;
                }
            }
        
        
            float Max = Upper + Lower - 0.0001f;
            float Min = MathF.Abs(Upper - Lower) + 0.0001f;
            if (Dist > Max)
            {
                Dist = Max;
            }
            else if (Dist < Min)
            {
                Dist = Min;
            }
        
        
            Vector3 Direction = Vector3.Normalize(To);
            NewAnkle = Hip + Direction * Dist;
        
            Vector3 Pole = Knee - Hip;
            if (BendDirection.LengthSquared() > .0001f)
            {
                Pole = BendDirection;
            }
        
            Vector3 Side = Vector3.Cross(Direction, Pole);
            if (Side.LengthSquared() < 0.0000001f)
            {
                Side = Vector3.Cross(Direction, Vector3.UnitX);
                if (Side.LengthSquared() < 0.0000001f)
                {
                    Side = Vector3.Cross(Direction, Vector3.UnitZ);
                }
            }
        
        
            Vector3 Bend = Vector3.Normalize(Vector3.Cross(Side, Direction));
            if (Vector3.Dot(Bend, Pole) < 0f)
            {
                Bend = -Bend;
            }
        
        
            float Cos = (Upper * Upper + Dist * Dist - Lower * Lower) / (2f * Upper * Dist);
            if (Cos < -1f)
            {
                Cos = -1f;
            }
            else if (Cos > 1f)
            {
                Cos = 1f;
            }
        
        
            float Sin = MathF.Sqrt(MathF.Max(0f, 1f - Cos * Cos));
            NewKnee = Hip + Direction * (Upper * Cos) + Bend * (Upper * Sin);
            return true;
        }

        static bool Standing(PlayerCharacter Who)
        {
            if (Who.Movement.Locomotion.Settling || Who.Movement.Turning.Active || Who.Movement.Turning.TurnBlend > .001f)
            {
                return false;
            }
            string Name = Who.Animation.BodyModel.ActiveAnimationName;
            if (string.IsNullOrEmpty(Name))
            {
                return false;
            }

            return Name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0 && Name.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) < 0;
        }

        static void Place(PlayerCharacter Who, ArmatureInstance Armature, IReadOnlyList<NodeInstance> Nodes, Leg Chain, SoleAxis Sole, Matrix4x4 World, Matrix4x4 Inverse, Xna.Vector3 ChunkShift,
            GroundSample Ground, bool Stay, bool[] Posed, TerrainFoot Terrain)
        {
            Matrix4x4 Thigh = Nodes[Chain.Thigh].ModelMatrix;
            Matrix4x4 Shin = Nodes[Chain.Knee].ModelMatrix;
            Matrix4x4 Foot = Nodes[Chain.Foot].ModelMatrix;
            Vector3 Hip = Thigh.Translation;
            Vector3 Knee = Shin.Translation;
            Vector3 Ankle = Foot.Translation;
            float Upper = Vector3.Distance(Hip, Knee);
            float Lower = Vector3.Distance(Knee, Ankle);
            if (Upper < 0.0001f || Lower < 0.0001f)
            {
                return;
            }
        
        
            Vector3 AnkleRender = Vector3.Transform(Ankle, World);
            float MapX = AnkleRender.X - ChunkShift.X;
            float MapY = AnkleRender.Z - ChunkShift.Z;
            if (Terrain.Enabled)
            {
                MapX = Terrain.AnkleWorld.X - ChunkShift.X;
                MapY = Terrain.AnkleWorld.Z - ChunkShift.Z;
            }
        
            GroundContact Contact = Terrain.Contact;
            if (!Terrain.Sampled)
            {
                Contact = FootGround(Who, Ground, MapX, MapY);
            }
        
            float GroundRender = Contact.Height + ChunkShift.Y;
            float Scale = ScaleOf(World);
            float Reach = PlantFraction * (Upper + Lower) * Scale;
            if (!Matrix4x4.Decompose(Thigh, out Vector3 ThighScale, out Quaternion ThighRotation, out _) || !Matrix4x4.Decompose(Shin, out Vector3 ShinScale, out Quaternion ShinRotation, out _)
                || !Matrix4x4.Decompose(Foot, out Vector3 FootScale, out Quaternion FootRotation, out _))
            {
                return;
            }
        
        
            if (Terrain.Enabled)
            {
                FootRotation = Terrain.Rotation;
            }
        
        
            Vector3 ModelNormal = Vector3.TransformNormal(SlopeNormal(Contact.SlopeX, Contact.SlopeY), Inverse);
            if (ModelNormal.LengthSquared() > 0.0000001f)
            {
                ModelNormal = Vector3.Normalize(ModelNormal);
            }
            else
            {
                ModelNormal = Vector3.UnitY;
            }
        
        
            Vector3 AnimatedOffset = Vector3.TransformNormal(Vector3.Transform(Sole.Down * Sole.Clearance, FootRotation), World);
            float AnimatedSole = AnkleRender.Y + AnimatedOffset.Y;
            float Weight;
            if (Stay)
            {
                Weight = 1f;
            }
            else
            {
                Weight = PlantWeight(AnimatedSole, World.Translation.Y, Reach);
            }
            float TargetSole;
            if (Stay)
            {
                TargetSole = GroundRender;
            }
            else
            {
                TargetSole = FootHeight(AnimatedSole, GroundRender, World.Translation.Y, Reach);
            }
            if (Terrain.Enabled)
            {
                Weight = Terrain.Weight;
                TargetSole = Terrain.Height;
            }
        
            GroundFootprints.Contact(Who, Nodes[Chain.Foot].Name, Foot, World, Weight, AnimatedSole, GroundRender);
            Vector3 PlantedOffset = Vector3.TransformNormal(-ModelNormal * Sole.Clearance, World);
            Vector3 UsedOffset = Vector3.Lerp(AnimatedOffset, PlantedOffset, Weight);
            Vector3 FootShift = Vector3.Zero;
            Quaternion TerrainRotation = FootRotation;
            if (Terrain.Enabled)
            {
                Quaternion Alignment = FromTo(Vector3.Transform(Sole.Down, FootRotation), -ModelNormal);
                TerrainRotation = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, Alignment, Weight) * FootRotation);
                UsedOffset = Vector3.TransformNormal(Vector3.Transform(Sole.Down * Sole.Clearance, TerrainRotation), World);
                if (Terrain.Roll > .0001f && Chain.Toe >= 0)
                {
                    Vector3 Toe = Vector3.TransformNormal(Nodes[Chain.Toe].ModelMatrix.Translation - Foot.Translation, World);
                    Toe.Y = 0f;
                    float Lever = Toe.Length();
                    GroundContact ToeGround = FootGround(Who, Ground, MapX + Toe.X + UsedOffset.X, MapY + Toe.Z + UsedOffset.Z);
                    bool ToeSupported = MathF.Abs(ToeGround.Height - Terrain.Contact.Height) < .2f;
                    if (Lever > .001f && (Terrain.Swinging || ToeSupported))
                    {
                        Vector3 Direction = Vector3.TransformNormal(Toe / Lever, Inverse);
                        Vector3 Axis = Vector3.Normalize(Vector3.Cross(ModelNormal, Direction));
                        Quaternion Roll = Quaternion.CreateFromAxisAngle(Axis, Terrain.Roll);
                        Vector3 Pivot = Vector3.TransformNormal(Toe + UsedOffset, Inverse);
                        FootShift = Vector3.TransformNormal(Pivot - Vector3.Transform(Pivot, Roll), World);
                        Vector3 FlatOffset = UsedOffset;
                        TerrainRotation = Quaternion.Normalize(Roll * TerrainRotation);
                        UsedOffset = Vector3.TransformNormal(Vector3.Transform(Sole.Down * Sole.Clearance, TerrainRotation), World);
                        TargetSole += FootShift.Y + UsedOffset.Y - FlatOffset.Y;
                    }
                }
        
                GroundContact SoleGround = FootGround(Who, Ground, MapX + UsedOffset.X, MapY + UsedOffset.Z);
                TargetSole = MathF.Max(TargetSole, SoleGround.Height + ChunkShift.Y);
            }
        
            float DropBy = TargetSole - (AnkleRender.Y + UsedOffset.Y);
            bool Drop = MathF.Abs(DropBy) >= 0.002f * Scale;
            Drop |= Terrain.Enabled;
            if (!Drop && Weight <= 0.001f)
            {
                return;
            }
        
        
            Vector3 NewKnee = Knee;
            Vector3 NewAnkle = Ankle;
            Quaternion ThighSwing = Quaternion.Identity;
            Quaternion ShinSwing = Quaternion.Identity;
            if (Drop)
            {
                Vector3 TargetRender = new Vector3(AnkleRender.X, AnkleRender.Y + DropBy, AnkleRender.Z);
                if (Terrain.Enabled)
                {
                    TargetRender.X = Terrain.AnkleWorld.X + FootShift.X;
                    TargetRender.Z = Terrain.AnkleWorld.Z + FootShift.Z;
                }
        
                Vector3 Target = Vector3.Transform(TargetRender, Inverse);
                Vector3 BendDirection = Vector3.Zero;
                if (Who.Movement.Locomotion.GroundingEnabled)
                {
                    BendDirection = new Vector3(-.06f, 0f, 1f);
                    if (Nodes[Chain.Thigh].Name.Contains("Left"))
                    {
                        BendDirection.X = .06f;
                    }
                }
        
                if (!Solve(Hip, Knee, Ankle, Target, BendDirection, out NewKnee, out NewAnkle))
                {
                    return;
                }
        
        
                ThighSwing = FromTo(Knee - Hip, NewKnee - Hip);
                ShinSwing = FromTo(Ankle - Knee, NewAnkle - NewKnee);
            }
        
        
            Quaternion PosedFoot = ShinSwing * FootRotation;
            if (Terrain.Enabled)
            {
                PosedFoot = TerrainRotation;
            }
        
            Vector3 Down = Vector3.Transform(Sole.Down, PosedFoot);
            Quaternion Align = FromTo(Down, -ModelNormal);
            if (Terrain.Enabled)
            {
                Align = Quaternion.Identity;
            }
        
            if (Weight < 0.999f)
            {
                Align = Quaternion.Slerp(Quaternion.Identity, Align, Weight);
            }
        
        
            if (Drop)
            {
                Write(Armature, Nodes[Chain.Thigh].Name, ThighScale, Quaternion.Normalize(ThighSwing * ThighRotation), Hip);
                Write(Armature, Nodes[Chain.Knee].Name, ShinScale, Quaternion.Normalize(ShinSwing * ShinRotation), NewKnee);
                Posed[Chain.Thigh] = true;
                Posed[Chain.Knee] = true;
            }
        
        
            Write(Armature, Nodes[Chain.Foot].Name, FootScale, Quaternion.Normalize(Align * PosedFoot), NewAnkle);
            Posed[Chain.Foot] = true;
        }

        internal static void Write(ArmatureInstance Armature, string Name, Vector3 Scale, Quaternion Rotation, Vector3 Position)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return;
            }

            Matrix4x4 Posed = Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Position);
            Armature.SetModelMatrix(Name, Posed);
        }

        internal static void SettleChildren(ArmatureInstance Armature, IReadOnlyList<NodeInstance> Nodes, bool[] Posed)
        {
            int[] ArrayParentOf = new int[Nodes.Count];
            Dictionary<NodeInstance, int> DicIndexOf = new Dictionary<NodeInstance, int>(Nodes.Count);
            for (int N = 0; N < Nodes.Count; N++)
            {
                DicIndexOf[Nodes[N]] = N;
                ArrayParentOf[N] = -1;
            }
        
        
            for (int N = 0; N < Nodes.Count; N++)
            {
                NodeInstance Parent = Nodes[N].VisualParent;
                int ParentIndex;
                if (Parent != null && DicIndexOf.TryGetValue(Parent, out ParentIndex))
                {
                    ArrayParentOf[N] = ParentIndex;
                }
            }
        
        
            for (int N = 0; N < Nodes.Count; N++)
            {
                int Parent = ArrayParentOf[N];
                if (Parent < 0 || !Posed[Parent] || Posed[N])
                {
                    continue;
                }
        
        
                string Name = Nodes[N].Name;
                if (!string.IsNullOrEmpty(Name))
                {
                    Armature.SetLocalMatrix(Name, Nodes[N].LocalMatrix);
                }
        
        
                Posed[N] = true;
            }
        }

        // World-space sole disks for the terrain contact. A foot that has lifted is left out.
        // Returns the number of disks written, starting at Count.
        public static int CollectSoles(PlayerCharacter Who, Xna.Vector3 ChunkShift, Xna.Vector4[] Dest, int Count, int Capacity)
        {
            if (Who == null || Dest == null || Count >= Capacity || Who.Movement.CurrentPose == Pose.MidAir || Who.Movement.DungeonPose)
            {
                return Count;
            }

            Xna.Matrix Drawn = Who.Rendering.GetBodyWorld(ChunkShift);
            Matrix4x4 World = ToNumerics(Drawn);
            ArmatureInstance Armature;
            if (Who.Animation.BodyModel == null)
            {
                Armature = null;
            }
            else
            {
                Armature = Who.Animation.BodyModel.Armature;
            }
            IReadOnlyList<NodeInstance> ListNodes;
            if (Armature == null)
            {
                ListNodes = null;
            }
            else
            {
                ListNodes = Armature.LogicalNodes;
            }
            Leg Left = default;
            Leg Right = default;
            if (ListNodes == null || !FindLeg(ListNodes, "Left", out Left) || !FindLeg(ListNodes, "Right", out Right))
            {
                return Count;
            }

            RigSoles Rig = SolesOf(Who, Armature, ListNodes, Left, Right);
            if (!Rig.Ready)
            {
                return Count;
            }

            float Radius = 8f * ScaleOf(World);
            Xna.Vector3 Sole;
            if (Count < Capacity && TrySole(Who, ListNodes, Left, Rig.Left, World, ChunkShift, out Sole))
            {
                Dest[Count] = new Xna.Vector4(Sole.X, Sole.Y, Sole.Z, Radius);
                Count++;
            }

            if (Count < Capacity && TrySole(Who, ListNodes, Right, Rig.Right, World, ChunkShift, out Sole))
            {
                Dest[Count] = new Xna.Vector4(Sole.X, Sole.Y, Sole.Z, Radius);
                Count++;
            }

            return Count;
        }

        static bool TrySole(PlayerCharacter Who, IReadOnlyList<NodeInstance> Nodes, Leg Chain, SoleAxis SoleAxis, Matrix4x4 World, Xna.Vector3 ChunkShift, out Xna.Vector3 Sole)
        {
            Sole = Xna.Vector3.Zero;
            Matrix4x4 Foot = Nodes[Chain.Foot].ModelMatrix;
            Quaternion Rotation;
            Vector3 Ankle;
            if (!Matrix4x4.Decompose(Foot, out _, out Rotation, out Ankle))
            {
                return false;
            }

            Vector3 AnkleRender = Vector3.Transform(Ankle, World);
            Vector3 Offset = Vector3.TransformNormal(Vector3.Transform(SoleAxis.Down * SoleAxis.Clearance, Rotation), World);
            Vector3 At = AnkleRender + Offset;
            float MapX = At.X - ChunkShift.X;
            float MapY = At.Z - ChunkShift.Z;
            float GroundY = Who.Movement.TownGround(MapX, MapY).Height + ChunkShift.Y;
            if (At.Y - GroundY > 3.5f)
            {
                return false;
            }

            Sole = new Xna.Vector3(At.X, GroundY, At.Z);
            return true;
        }

        static RigSoles SolesOf(PlayerCharacter Who, ArmatureInstance Armature, IReadOnlyList<NodeInstance> Nodes, Leg Left, Leg Right)
        {
            RigSoles Have;
            if (Measured.TryGetValue(Armature, out Have))
            {
                return Have;
            }

            int Track = -1;
            string Active = Who.Animation.BodyModel.ActiveAnimationName;
            if (!string.IsNullOrEmpty(Active))
            {
                IReadOnlyList<string> ListNames = Who.Animation.BodyModel.AnimationNames;
                for (int N = 0; N < ListNames.Count; N++)
                {
                    if (ListNames[N] == Active)
                    {
                        Track = N;
                        break;
                    }
                }
            }

            float Time = (float)Who.Animation.BodyModel.AnimationSeconds;
            RigSoles Made = new RigSoles();
            Armature.SetPoseTransforms();
            try
            {
                SoleAxis LeftSole = new SoleAxis();
                SoleAxis RightSole = new SoleAxis();
                Made.Ready = ReadSole(Nodes[Left.Foot].ModelMatrix, out LeftSole) && ReadSole(Nodes[Right.Foot].ModelMatrix, out RightSole);
                Made.Left = LeftSole;
                Made.Right = RightSole;
            }
            finally
            {
                if (Track >= 0)
                {
                    Armature.SetAnimationFrame(Track, Time, false);
                }
            }

            Measured.Add(Armature, Made);
            return Made;
        }

        // Bind pose stands on Y = 0. The foot bone's local axis that points at the ground is the sole, and its height is the clearance.
        static bool ReadSole(Matrix4x4 Bind, out SoleAxis Sole)
        {
            Sole = new SoleAxis();
            Quaternion Rotation;
            Vector3 Position;
            if (!Matrix4x4.Decompose(Bind, out _, out Rotation, out Position))
            {
                return false;
            }

            Vector3 Local = Vector3.Transform(-Vector3.UnitY, Quaternion.Inverse(Quaternion.Normalize(Rotation)));
            if (Local.LengthSquared() < 0.0000001f)
            {
                return false;
            }

            float Clearance = Position.Y;
            if (Clearance < 0f)
            {
                Clearance = 0f;
            }

            Sole = new SoleAxis(Vector3.Normalize(Local), Clearance);
            return true;
        }

        static bool FindLeg(IReadOnlyList<NodeInstance> Nodes, string Side, out Leg Chain)
        {
            Chain = new Leg();
            Chain.Thigh = Find(Nodes, Side + "UpLeg");
            Chain.Knee = Find(Nodes, Side + "Leg");
            Chain.Foot = Find(Nodes, Side + "Foot");
            Chain.Toe = Find(Nodes, Side + "ToeBase");
            return Chain.Thigh >= 0 && Chain.Knee >= 0 && Chain.Foot >= 0;
        }

        static int Find(IReadOnlyList<NodeInstance> Nodes, string Bone)
        {
            for (int N = 0; N < Nodes.Count; N++)
            {
                string Name = Nodes[N].Name;
                if (Name == Bone || (Name != null && Name.EndsWith(":" + Bone, StringComparison.Ordinal)))
                {
                    return N;
                }
            }

            return -1;
        }

        static float ScaleOf(Matrix4x4 Matrix)
        {
            float Length = new Vector3(Matrix.M11, Matrix.M12, Matrix.M13).Length();
            if (Length > 0.0001f)
            {
                return Length;
            }
            else
            {
                return 1f;
            }
        }

        internal static Matrix4x4 ToNumerics(Xna.Matrix World)
        {
            return new Matrix4x4(World.M11, World.M12, World.M13, World.M14, World.M21, World.M22, World.M23, World.M24, World.M31, World.M32, World.M33, World.M34, World.M41, World.M42, World.M43, World.M44);
        }

        internal static Quaternion FromTo(Vector3 From, Vector3 To)
        {
            if (From.LengthSquared() <= 0.0000001f || To.LengthSquared() <= 0.0000001f)
            {
                return Quaternion.Identity;
            }

            Vector3 A = Vector3.Normalize(From);
            Vector3 B = Vector3.Normalize(To);
            float Dot = Vector3.Dot(A, B);
            if (Dot > 0.9999f)
            {
                return Quaternion.Identity;
            }

            if (Dot < -0.9999f)
            {
                Vector3 Axis = Vector3.Cross(Vector3.UnitX, A);
                if (Axis.LengthSquared() < 0.000001f)
                {
                    Axis = Vector3.Cross(Vector3.UnitY, A);
                }

                return Quaternion.CreateFromAxisAngle(Vector3.Normalize(Axis), MathF.PI);
            }

            Vector3 Cross = Vector3.Cross(A, B);
            return Quaternion.Normalize(new Quaternion(Cross, 1f + Dot));
        }

        struct Leg
        {
            public int Thigh;
            public int Knee;
            public int Foot;
            public int Toe;
        }

        readonly struct SoleAxis
        {
            public readonly Vector3 Down;
            public readonly float Clearance;

            public SoleAxis(Vector3 Down, float Clearance)
            {
                this.Down = Down;
                this.Clearance = Clearance;
            }
        }

        sealed class RigSoles
        {
            public SoleAxis Left;
            public SoleAxis Right;
            public bool Ready;
            public readonly TerrainFoot LeftTerrain;
            public readonly TerrainFoot RightTerrain;
            public bool TerrainTracking;
            public int TerrainRevision;
            public float PelvisOffset;
            public float OriginHeight;
            public float TerrainSeconds;
            public float StairBlend;
            public float StairGrade;
            public Vector3 BodyShift;

            public RigSoles()
            {
                LeftTerrain = new TerrainFoot();
                RightTerrain = new TerrainFoot();
            }

        }

        sealed class TerrainFoot
        {
            public bool Enabled;
            public bool Sampled;
            public bool Rising;
            public bool Swinging;
            public float SwingPhase;
            public float LiftFloor;
            public float LandingFloor;
            public float SupportHeight;
            public GroundContact Contact;
            public float Height;
            public float Weight;
            public float Phase;
            public float Roll;
            public Vector3 AnkleWorld;
            public Quaternion Rotation;
        }
    }
}
