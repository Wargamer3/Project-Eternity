using ProjectEternity.Core.Graphics.Importing;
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
        // How long the body of a jumper settles on the slope it lands on, and how fast, in lengths of its legs a second.
        const float LongestLanding = .3f;
        const float LandingRate = 3f;
        // How far under the feet of the body a foot still finds its ground, in lengths of its legs, and how long it keeps the last one where it finds none.
        const float DeepestGround = 1.4f;
        const float LongestLoss = .3f;
        // The steepest flight the feet still walk as stairs, in rise per run. The tavern's ship stairs rise 1.39 on average, and two samples
        // on steps can read a whole tread more than the average.
        const float SteepestStairGrade = 2f;
        // The lowest riser read as a step, in units, about 9 cm. Footprints in sand (0.4) or snow (up to 2) and uneven ground stay a walk.
        const float LowestStairRiser = 3f;

        static readonly ConditionalWeakTable<ArmatureInstance, RigSoles> Measured;

        static FootPlant()
        {
            Measured = new ConditionalWeakTable<ArmatureInstance, RigSoles>();
        }

        internal static Matrix4x4 BlendPose(Matrix4x4 Start, Matrix4x4 End, float Weight)
        {
            Vector3 StartScale;
            Vector3 EndScale;
            Vector3 StartPosition;
            Vector3 EndPosition;
            Quaternion StartRotation;
            Quaternion EndRotation;
            if (!Matrix4x4.Decompose(Start, out StartScale, out StartRotation, out StartPosition) ||
                !Matrix4x4.Decompose(End, out EndScale, out EndRotation, out EndPosition))
            {
                return End;
            }

            return Matrix4x4.CreateScale(Vector3.Lerp(StartScale, EndScale, Weight)) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(StartRotation, EndRotation,
                Weight)) * Matrix4x4.CreateTranslation(Vector3.Lerp(StartPosition, EndPosition, Weight));
        }

        internal static void PlaceLimb(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, int Upper, int Lower, int End, Vector3 Target,
            Quaternion EndRotation, Vector3 BendDirection)
        {
            if (Upper < 0 || Lower < 0 || End < 0)
            {
                return;
            }

            Matrix4x4 Hip = ListNodes[Upper].ModelMatrix;
            Matrix4x4 Knee = ListNodes[Lower].ModelMatrix;
            Matrix4x4 Foot = ListNodes[End].ModelMatrix;
            if (!Matrix4x4.Decompose(Hip, out Vector3 HipScale, out Quaternion HipRotation, out _) ||
                !Matrix4x4.Decompose(Knee, out Vector3 KneeScale, out Quaternion KneeRotation, out _) ||
                !Matrix4x4.Decompose(Foot, out Vector3 FootScale, out _, out _))
            {
                return;
            }

            Vector3 NewKnee;
            Vector3 NewFoot;
            Vector3 GuideKnee = Knee.Translation;
            Vector3 GuideFoot = Foot.Translation;
            if (BendDirection.LengthSquared() > .000001f)
            {
                GuideKnee = Hip.Translation + Vector3.Normalize(BendDirection) * Vector3.Distance(Hip.Translation, Knee.Translation);
                GuideFoot = GuideKnee + Foot.Translation - Knee.Translation;
            }
            if (!FootPlant.Solve(Hip.Translation, GuideKnee, GuideFoot, Target, out NewKnee, out NewFoot))
            {
                return;
            }
            Quaternion UpperSwing = FootPlant.FromTo(Knee.Translation - Hip.Translation, NewKnee - Hip.Translation);
            Quaternion LowerSwing = FootPlant.FromTo(Foot.Translation - Knee.Translation, NewFoot - NewKnee);
            SetBonePose(ListNodes[Upper], HipScale, Quaternion.Normalize(UpperSwing * HipRotation), Hip.Translation);
            SetBonePose(ListNodes[Lower], KneeScale, Quaternion.Normalize(LowerSwing * KneeRotation), NewKnee);
            SetBonePose(ListNodes[End], FootScale, EndRotation, NewFoot);
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Upper] = true;
            ArrayPosed[Lower] = true;
            ArrayPosed[End] = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
        }


        public static void Apply(PlayerCharacter Who, Xna.Vector3 ChunkShift)
        {
            Apply(Who, ChunkShift, null);
        }

        public static void Apply(PlayerCharacter Who, Xna.Vector3 ChunkShift, GroundSample Sample)
        {
            if (Who != null && Who.Animation.BodyModel != null && Who.Movement.CurrentPose == Pose.MidAir)
            {
                RaiseBody(Who, ChunkShift);
                return;
            }

            if (Who == null || Who.Animation.BodyModel == null || Who.Movement.Seating.Active || Who.Movement.BedRest.Active || Who.Movement.Pickup.Active || Who.Movement.HandingItem
                || Who.Movement.Sneak.Active || Who.Movement.Swimming.Active
                || Who.Movement.Swimming.Blend > .05f || Who.Movement.CurrentPose == Pose.MidAir || Who.Movement.CurrentPose == Pose.Climb || Who.Movement.CurrentPose == Pose.Sit || Who.Movement.OnBike)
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
            RigSoles Rig = SolesOf(Who, Armature);
            Leg Left = Rig.LeftLeg;
            Leg Right = Rig.RightLeg;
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

        // A body that jumps off a slope was lowered for its feet to reach the ground: it gets back to its height in the air.
        static void RaiseBody(PlayerCharacter Who, Xna.Vector3 ChunkShift)
        {
            ArmatureInstance Armature = Who.Animation.BodyModel.Armature;
            if (Armature == null)
            {
                return;
            }

            RigSoles Rig = SolesOf(Who, Armature);
            if (!Rig.Ready)
            {
                return;
            }

            if (Rig.TerrainTracking)
            {
                Rig.TerrainTracking = false;
                Rig.IsInAir = true;
            }

            if (!Rig.IsInAir)
            {
                return;
            }

            Rig.PelvisOffset *= MathF.Exp(-Who.Movement.Locomotion.GroundingSeconds * 10f);
            if (MathF.Abs(Rig.PelvisOffset) < .05f || !Matrix4x4.Invert(ToNumerics(Who.Rendering.GetBodyWorld(ChunkShift)), out Matrix4x4 Inverse))
            {
                Rig.PelvisOffset = 0f;
                return;
            }

            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 Pelvis = ListNodes[Rig.Hips].ModelMatrix;
            Pelvis.Translation += Vector3.TransformNormal(Vector3.UnitY * Rig.PelvisOffset, Inverse);
            ListNodes[Rig.Hips].ModelMatrix = Pelvis;
            bool[] ArrayPosed = new bool[ListNodes.Count];
            ArrayPosed[Rig.Hips] = true;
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
                // Another motion moved the feet since: the height they were placed at then has nothing to do with this step.
                Rig.LeftTerrain.Placed = false;
                Rig.RightTerrain.Placed = false;
                Rig.LeftTerrain.ChangeHeight = 0f;
                Rig.RightTerrain.ChangeHeight = 0f;
                Rig.LeftTerrain.LostSeconds = LongestLoss;
                Rig.RightTerrain.LostSeconds = LongestLoss;
                Rig.TerrainSeconds = 0f;
                Rig.StairBlend = 0f;
                Rig.StairGrade = 0f;
                Rig.BodyShift = Vector3.Zero;
            }
        
            PrepareFootTerrain(Who, Rig, ListNodes, Left, Rig.Left, Rig.LeftTerrain, World, Shift, Ground, Length, "Left", .5f);
            PrepareFootTerrain(Who, Rig, ListNodes, Right, Rig.Right, Rig.RightTerrain, World, Shift, Ground, Length, "Right", 0f);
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
                Rig.LandingSeconds = 0f;
                if (Rig.IsInAir)
                {
                    Rig.LandingSeconds = LongestLanding;
                }
                else
                {
                    Rig.PelvisOffset = 0f;
                }

                Rig.IsInAir = false;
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
            if (Rig.LandingSeconds > 0f)
            {
                // The fall goes on for a moment, down to what its feet can reach on the slope.
                Rig.LandingSeconds -= Seconds;
                ReachLimit = MathF.Max(ReachLimit, Rig.PelvisOffset - Length * LandingRate * Seconds);
            }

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
        
            int Hips = Rig.Hips;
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
            ListNodes[Hips].ModelMatrix = Pelvis;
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
                if (MathF.Abs(Rise) > .5f && MathF.Abs(Rise) < Look * 2f * SteepestStairGrade && SurfaceSlope < .08f)
                {
                    // A gentle slope rises too, so only ground with step edges is a stair flight.
                    float TreadRun = MeasureTreadRun(Who, Ground, Position.X - Shift.X - Travel.X * Look, Position.Z - Shift.Z - Travel.Z * Look, Travel, Look * 2f);
                    if (TreadRun > 0f)
                    {
                        GoalBlend = Who.Movement.Locomotion.MovingBlend;
                        Grade = Math.Clamp(Rise / (Look * 2f), -.65f, .65f);
                        Who.Movement.Locomotion.StairTreadRun = TreadRun;
                    }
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

        // The run of one tread along Travel, from the step edges met over Span from the start point, or 0 when there are fewer than two edges.
        static float MeasureTreadRun(PlayerCharacter Who, GroundSample Ground, float StartX, float StartY, Vector3 Travel, float Span)
        {
            const int Samples = 32;
            float SampleStep = Span / Samples;
            float PreviousHeight = FootGround(Who, Ground, StartX, StartY).Height;
            float FirstEdge = 0f;
            float LastEdge = 0f;
            int EdgeCount = 0;
            for (int S = 1; S <= Samples; S++)
            {
                float Along = S * SampleStep;
                float Height = FootGround(Who, Ground, StartX + Travel.X * Along, StartY + Travel.Z * Along).Height;
                if (MathF.Abs(Height - PreviousHeight) >= LowestStairRiser)
                {
                    if (EdgeCount == 0)
                    {
                        FirstEdge = Along;
                    }

                    LastEdge = Along;
                    EdgeCount++;
                }

                PreviousHeight = Height;
            }

            if (EdgeCount < 2)
            {
                return 0f;
            }

            float TreadRun = (LastEdge - FirstEdge) / (EdgeCount - 1);
            // Edges a sample apart are a slope read in steps, not treads.
            if (TreadRun < SampleStep * 2f)
            {
                return 0f;
            }

            return TreadRun;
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

        static void PrepareFootTerrain(PlayerCharacter Who, RigSoles Rig, IReadOnlyList<NodeInstance> ListNodes, Leg Chain, SoleAxis Sole, TerrainFoot Foot, Matrix4x4 World, Xna.Vector3 Shift, GroundSample Ground,
            float Length, string Side, float PhaseOffset)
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
            FindGround(Foot, FootGround(Who, Ground, Ankle.X - Shift.X, Ankle.Z - Shift.Z), World.Translation.Y - Shift.Y - Length * DeepestGround, Who.Movement.Locomotion.GroundingSeconds);
            Foot.Sampled = true;
            float Phase = (Who.Movement.Locomotion.Phase + PhaseOffset) % 1f;
            Foot.Phase = Phase;
            float Stance = Who.Movement.Locomotion.StanceFraction;
            float Swing = Math.Clamp((Phase - Stance) / (1f - Stance), 0f, 1f);
            float Floor = Foot.Contact.Height + Shift.Y;
            float Seconds = Who.Movement.Locomotion.GroundingSeconds;
            Foot.Weight = 1f;
            Foot.Height = Floor;
            Foot.SupportHeight = Floor;
            Foot.Rising = false;
            if (Who.Movement.Locomotion.Speed > .5f && Phase >= Stance)
            {
                if (!Foot.Swinging || Swing < Foot.SwingPhase)
                {
                    if (!Rig.TerrainTracking)
                    {
                        Foot.StandingFloor = Foot.Contact.Height;
                    }

                    Foot.LiftFloor = Foot.StandingFloor + Shift.Y;
                    Foot.LandingFloor = Foot.LiftFloor;
                    Foot.EdgeHeight = 0f;
                    Foot.Descent = 0f;
                    Foot.LandingSet = false;
                }
                else
                {
                    float Remaining = (1f - Swing) / MathF.Max(.001f, 1f - Foot.SwingPhase);
                    Foot.EdgeHeight *= Remaining * Remaining;
                }

                Foot.Swinging = true;
                Foot.SwingPhase = Swing;
                // A swinging foot that meets a riser is lifted over a few frames, not placed on top of it at once.
                if (Foot.Contact.Height > Foot.StandingFloor)
                {
                    Foot.StandingFloor += (Foot.Contact.Height - Foot.StandingFloor) * (1f - MathF.Exp(-Seconds * 25f));
                }
                else
                {
                    Foot.StandingFloor = Foot.Contact.Height;
                }

                Floor = Foot.StandingFloor + Shift.Y;
                Xna.Vector3 Travel = Who.Movement.Locomotion.GroundTravel;
                float Distance = Travel.Length();
                float Ahead = Floor;
                bool AimsAtTread = false;
                Vector3 Landing;
                // Climbing stairs, the swing aims for the tread the foot will touch down on instead of the ground a fixed distance ahead of the ankle.
                // Stepping down keeps the nearer ground, so the toe clears the edge of the tread it leaves.
                if (Who.Movement.Locomotion.GetStairLanding(Side, out Landing))
                {
                    if (!Foot.LandingSet && Distance > .0001f)
                    {
                        Landing = GetClearLanding(Who, Ground, Landing, new Vector3(Travel.X, 0f, Travel.Y) / Distance, Length);
                        Who.Movement.Locomotion.SetStairLanding(Side, Landing);
                        Foot.LandingSet = true;
                    }

                    float LandingHeight = FootGround(Who, Ground, Landing.X, Landing.Z).Height + Shift.Y;
                    if (LandingHeight > Foot.LiftFloor)
                    {
                        Ahead = LandingHeight;
                        AimsAtTread = true;
                    }
                }

                if (!AimsAtTread && Distance > .0001f)
                {
                    Travel /= Distance;
                    // The foot has less ground left to cover as the swing ends.
                    float Look = MathF.Min(Length * .65f, Who.Movement.Locomotion.Speed * .20f);
                    Look = MathF.Min(Look, Who.Movement.Locomotion.StrideDistance * (1f - Swing) * .5f);
                    Ahead = FootGround(Who, Ground, Ankle.X - Shift.X + Travel.X * Look, Ankle.Z - Shift.Z + Travel.Y * Look).Height + Shift.Y;
                }
                Foot.Rising = MathF.Abs(Ahead - Floor) > .3f;
                Foot.LandingFloor += (Ahead - Foot.LandingFloor) * (1f - MathF.Exp(-Seconds * 18f));
                float Rise = SeatMotion.Smooth(Swing);
                // Climbing stairs, the foot rises to its tread in the first half of the swing, so it passes over the nosings between instead of
                // being lifted onto each one as it crosses it.
                if (Foot.LandingFloor > Foot.LiftFloor)
                {
                    Rise += (SeatMotion.Smooth(Swing * 2f) - Rise) * Who.Movement.Locomotion.StairBlend;
                }

                float FloorPath = Foot.LiftFloor + (Foot.LandingFloor - Foot.LiftFloor) * Rise;
                Foot.SupportHeight = MathF.Max(Floor, FloorPath);
                float Arch = MathF.Sin(Swing * MathF.PI);
                float Clearance = MathF.Max(AnimatedLift, Arch * Length * .16f);
                float Descent = SeatMotion.Smooth((Foot.LiftFloor - Foot.LandingFloor) / MathF.Max(.5f, Length * .05f));
                Foot.Descent += (Descent - Foot.Descent) * (1f - MathF.Exp(-Seconds * 12f));
                // Reach down with a small toe lift instead of retaining the clip's uphill knee lift.
                float DownwardClearance = Length * (.035f + .065f * Who.Movement.Locomotion.SprintBlend);
                Clearance += (Arch * DownwardClearance - Clearance) * Foot.Descent;
                float SwingHeight = FloorPath + Clearance;
                // Stepping down, the tread holds the foot up until it passes the edge. The foot then comes down over the rest of the swing
                // instead of dropping to the next tread at once.
                Foot.EdgeHeight = MathF.Max(Foot.EdgeHeight, Floor - SwingHeight);
                Foot.Height = SwingHeight + Foot.EdgeHeight;
                Foot.Weight = 1f - Arch;
            }
            else
            {
                if (Foot.Swinging)
                {
                    StartFootfallBurst(Who, new Xna.Vector3(Ankle.X, Floor, Ankle.Z));
                }

                Foot.Swinging = false;
                Foot.StandingFloor = Foot.Contact.Height;
                if (Who.Movement.Locomotion.Settling || Who.Movement.Turning.Active || Who.Movement.Turning.TurnBlend > .001f)
                {
                    Foot.Height += AnimatedLift;
                    Foot.Weight = PlantWeight(AnimatedLift, 0f, Length * PlantFraction);
                }
            }
        }

        // Where a foot lands on its tread with the toes clear of the next riser and the heel clear of the one behind it.
        static Vector3 GetClearLanding(PlayerCharacter Who, GroundSample Ground, Vector3 Landing, Vector3 Travel, float Length)
        {
            float TreadHeight = FootGround(Who, Ground, Landing.X, Landing.Z).Height;
            float ToeShift = GetRiserOverlap(Who, Ground, Landing, Travel, Length * .24f, TreadHeight);
            float HeelShift = GetRiserOverlap(Who, Ground, Landing, -Travel, Length * .08f, TreadHeight);
            Vector3 ClearLanding = Landing + Travel * (HeelShift - ToeShift);
            // A tread shorter than the foot keeps the landing it had.
            if (MathF.Abs(FootGround(Who, Ground, ClearLanding.X, ClearLanding.Z).Height - TreadHeight) > .3f)
            {
                return Landing;
            }

            return ClearLanding;
        }

        // How much of the foot, from the ankle over Reach in that direction, would stand inside a riser.
        static float GetRiserOverlap(PlayerCharacter Who, GroundSample Ground, Vector3 Landing, Vector3 Direction, float Reach, float TreadHeight)
        {
            const int SampleCount = 6;
            for (int S = 1; S <= SampleCount; S++)
            {
                float Along = Reach * S / SampleCount;
                if (FootGround(Who, Ground, Landing.X + Direction.X * Along, Landing.Z + Direction.Z * Along).Height > TreadHeight + LowestStairRiser * .5f)
                {
                    return Reach - Reach * (S - 1) / SampleCount;
                }
            }

            return 0f;
        }

        // A foot set down in the sea throws spray; a sprinting foot on dry outdoor ground kicks up dust. Landing is where the foot touches, in scene space.
        static void StartFootfallBurst(PlayerCharacter Who, Xna.Vector3 Landing)
        {
            Xna.Vector3 WorldLanding = WorldAnchor.Absolute(Landing);
            Footfalls.Add(Who, WorldLanding);
            if (WorldLanding.Y < Ocean.Level)
            {
                WorldBursts.Add(WorldBursts.WaterSplash, new Xna.Vector3(WorldLanding.X, Ocean.Level, WorldLanding.Z));
            }
            else if (Who.Movement.Locomotion.SprintBlend > .5f)
            {
                WorldBursts.Add(WorldBursts.FootstepDust, WorldLanding);
            }
        }

        // The ground a foot of the body finds at a point of its map.
        public static GroundContact GetFootGround(PlayerCharacter Who, float MapX, float MapY)
        {
            return FootGround(Who, Who.Movement.TownGround, MapX, MapY);
        }

        // Over a worn edge, or between two tiles of a roof, a foot finds nothing for a few frames: it keeps the ground it had.
        static void FindGround(TerrainFoot Foot, GroundContact SeenGround, float LowestHeight, float Seconds)
        {
            if (SeenGround.Height < LowestHeight && Foot.LostSeconds < LongestLoss)
            {
                Foot.LostSeconds += Seconds;
                return;
            }

            Foot.Contact = SeenGround;
            if (SeenGround.Height >= LowestHeight)
            {
                Foot.LostSeconds = 0f;
            }
        }

        static GroundContact FootGround(PlayerCharacter Who, GroundSample Ground, float MapX, float MapY)
        {
            GroundContact Contact = Ground(MapX, MapY);
            if (Who.SharedMapContex != null && Who.SharedMapContex.CurrentMapInfo != null)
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
                if (!Terrain.Swinging)
                {
                    TargetSole = MathF.Max(TargetSole, SoleGround.Height + ChunkShift.Y);
                }
            }

            TargetSole = EaseTerrainChange(Who, Terrain, TargetSole - ChunkShift.Y, Contact.Height) + ChunkShift.Y;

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
                SetBonePose(Nodes[Chain.Thigh], ThighScale, Quaternion.Normalize(ThighSwing * ThighRotation), Hip);
                SetBonePose(Nodes[Chain.Knee], ShinScale, Quaternion.Normalize(ShinSwing * ShinRotation), NewKnee);
                Posed[Chain.Thigh] = true;
                Posed[Chain.Knee] = true;
            }
        
        
            SetBonePose(Nodes[Chain.Foot], FootScale, Quaternion.Normalize(Align * PosedFoot), NewAnkle);
            Posed[Chain.Foot] = true;
        }

        // The feet follow the clip on flat ground and the terrain on stairs and slopes. The height a foot had when it changes from one to the other, or when
        // the character stops with that foot in the air, fades out, so the foot does not jump.
        static float EaseTerrainChange(PlayerCharacter Who, TerrainFoot Terrain, float SoleHeight, float GroundHeight)
        {
            if (!Who.Movement.Locomotion.GroundingEnabled)
            {
                Terrain.Placed = false;
                Terrain.ChangeHeight = 0f;
                return SoleHeight;
            }

            bool Lands = Terrain.PlacedSwinging && !Terrain.Swinging;
            if (Terrain.Placed && (Lands || Terrain.PlacedOnTerrain != Terrain.Enabled))
            {
                Terrain.ChangeHeight = Terrain.PlacedHeight - SoleHeight;
            }

            Terrain.ChangeHeight *= MathF.Exp(-Who.Movement.Locomotion.GroundingSeconds * 14f);
            Terrain.Placed = true;
            Terrain.PlacedOnTerrain = Terrain.Enabled;
            Terrain.PlacedSwinging = Terrain.Swinging;
            Terrain.PlacedHeight = MathF.Max(SoleHeight + Terrain.ChangeHeight, MathF.Min(SoleHeight, GroundHeight));
            return Terrain.PlacedHeight;
        }

        static void SetBonePose(NodeInstance Bone, Vector3 Scale, Quaternion Rotation, Vector3 Position)
        {
            if (!string.IsNullOrEmpty(Bone.Name))
            {
                Bone.ModelMatrix = Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Position);
            }
        }

        internal static void Write(ArmatureInstance Armature, string Name, Vector3 Scale, Quaternion Rotation, Vector3 Position)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return;
            }

            Matrix4x4 Posed = Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Position);
            NodeInstance Bone = BoneIndex.GetBone(Armature, Name);
            if (Bone != null)
            {
                Bone.ModelMatrix = Posed;
            }
        }

        internal static void SettleChildren(ArmatureInstance Armature, IReadOnlyList<NodeInstance> Nodes, bool[] Posed)
        {
            int[] ArrayParentOf = GetRig(Armature).ArrayParentOf;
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
                    // Reapply the local pose to invalidate the cached model matrix after its parent moved.
                    NodeInstance Child = Nodes[N];
                    Child.LocalMatrix = Child.LocalMatrix;
                }
        
        
                Posed[N] = true;
            }
        }

        // World-space sole disks for the terrain contact. A foot that has lifted is left out.
        // Returns the number of disks written, starting at Count.
        public static int CollectSoles(PlayerCharacter Who, Xna.Vector3 ChunkShift, Xna.Vector4[] Dest, int Count, int Capacity)
        {
            if (Who == null || Dest == null || Count >= Capacity || Who.Movement.CurrentPose == Pose.MidAir)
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
            if (Armature == null)
            {
                return Count;
            }

            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            RigSoles Rig = SolesOf(Who, Armature);
            Leg Left = Rig.LeftLeg;
            Leg Right = Rig.RightLeg;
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

        static RigSoles GetRig(ArmatureInstance Armature)
        {
            return Measured.GetValue(Armature, Skeleton => new RigSoles(Skeleton.LogicalNodes));
        }

        // Each foot as the remote trace shows it, then how far the pelvis was lowered to reach the ground. Heights are in units.
        public static string GetFeetTraceText(PlayerCharacter Who)
        {
            if (Who.Animation.BodyModel == null || Who.Animation.BodyModel.Armature == null)
            {
                return "no body";
            }

            RigSoles Rig;
            if (!Measured.TryGetValue(Who.Animation.BodyModel.Armature, out Rig) || !Rig.Ready)
            {
                return "no rig";
            }

            return "L " + GetFootTraceText(Rig.LeftTerrain) + "  R " + GetFootTraceText(Rig.RightTerrain) + "  pelvis " + Rig.PelvisOffset.ToString("0.0");
        }

        // Swinging or planted with its phase, plant weight, the ground under the ankle, the sole target above that ground, and the animated ankle above the target.
        // A foot the terrain does not hold this frame reads free and keeps the clip's pose.
        static string GetFootTraceText(TerrainFoot Foot)
        {
            if (!Foot.Enabled)
            {
                return "free";
            }

            string Step;
            if (Foot.Swinging)
            {
                Step = "swing " + Foot.SwingPhase.ToString("0.00");
            }
            else
            {
                Step = "plant";
            }

            return Step + " phase " + Foot.Phase.ToString("0.00") + " weight " + Foot.Weight.ToString("0.00") + " ground " + Foot.Contact.Height.ToString("0.0")
                + " target +" + (Foot.Height - Foot.SupportHeight).ToString("0.0") + " ankle " + (Foot.AnkleWorld.Y - Foot.Height).ToString("0.0");
        }

        static RigSoles SolesOf(PlayerCharacter Who, ArmatureInstance Armature)
        {
            RigSoles Rig = GetRig(Armature);
            if (Rig.MeasuredSoles || !Rig.HasLegs)
            {
                return Rig;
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
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Armature.SetPoseTransforms();
            try
            {
                SoleAxis LeftSole = new SoleAxis();
                SoleAxis RightSole = new SoleAxis();
                Rig.Ready = ReadSole(ListNodes[Rig.LeftLeg.Foot].ModelMatrix, out LeftSole) && ReadSole(ListNodes[Rig.RightLeg.Foot].ModelMatrix, out RightSole);
                Rig.Left = LeftSole;
                Rig.Right = RightSole;
            }
            finally
            {
                if (Track >= 0)
                {
                    Armature.SampleMotionFrame(Track, Time, false);
                }
            }

            Rig.MeasuredSoles = true;
            return Rig;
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
            string Suffix = ":" + Bone;
            for (int N = 0; N < Nodes.Count; N++)
            {
                string Name = Nodes[N].Name;
                if (Name == Bone || (Name != null && Name.EndsWith(Suffix, StringComparison.Ordinal)))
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
            public readonly Leg LeftLeg;
            public readonly Leg RightLeg;
            public readonly bool HasLegs;
            public readonly int Hips;
            public readonly int[] ArrayParentOf;
            public bool MeasuredSoles;
            public SoleAxis Left;
            public SoleAxis Right;
            public bool Ready;
            public readonly TerrainFoot LeftTerrain;
            public readonly TerrainFoot RightTerrain;
            public bool TerrainTracking;
            public int TerrainRevision;
            public float PelvisOffset;
            // It jumped off the ground its feet were on, and how long its body still has to settle on the one it landed on.
            public bool IsInAir;
            public float LandingSeconds;
            public float OriginHeight;
            public float TerrainSeconds;
            public float StairBlend;
            public float StairGrade;
            public Vector3 BodyShift;

            public RigSoles(IReadOnlyList<NodeInstance> ListNodes)
            {
                HasLegs = FindLeg(ListNodes, "Left", out LeftLeg) && FindLeg(ListNodes, "Right", out RightLeg);
                Hips = Find(ListNodes, "Hips");
                ArrayParentOf = new int[ListNodes.Count];
                Dictionary<NodeInstance, int> DicNodeIndex = new Dictionary<NodeInstance, int>(ListNodes.Count);
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    DicNodeIndex.Add(ListNodes[N], N);
                }

                for (int N = 0; N < ListNodes.Count; N++)
                {
                    NodeInstance Parent = ListNodes[N].VisualParent;
                    if (Parent == null || !DicNodeIndex.TryGetValue(Parent, out ArrayParentOf[N]))
                    {
                        ArrayParentOf[N] = -1;
                    }
                }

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
            // How far the edge of a tread still holds a descending foot above its swing.
            public float EdgeHeight;
            // The ground the foot last stood on, following the ground under it while it swings. In map height.
            public float StandingFloor;
            // How far the swing has changed from the clip's lift to the small lift of a step down.
            public float Descent;
            public bool LandingSet;
            public bool Placed;
            public bool PlacedOnTerrain;
            public bool PlacedSwinging;
            public float PlacedHeight;
            public float ChangeHeight;
            public GroundContact Contact;
            // How long it has kept that ground without finding it.
            public float LostSeconds;
            public float Height;
            public float Weight;
            public float Phase;
            public float Roll;
            public Vector3 AnkleWorld;
            public Quaternion Rotation;
        }
    }
}
