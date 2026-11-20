using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hand retargeting moves the pelvis. Refit the legs against the actual
    // ledge afterwards, preserving bone lengths and the authored knee bend.
    internal static class ParkourLedgeFeet
    {
        public static void BlendStanding(PlayerCharacter Owner, float Seconds)
        {
            ParkourMotion Motion = Owner.Movement.Parkour;
            if (Motion == null || Motion.Phase != ParkourPhase.Complete || Motion.LedgeRecovery == null)
            {
                return;
            }

            if (Owner.Movement.CurrentPose == Pose.Stand)
            {
                if (Motion.LedgeRecovery.BlendIntoStanding(Owner.Animation.BodyModel.Armature, Seconds))
                {
                    Motion.LedgeRecovery = null;
                }
            }
            else
            {
                Motion.LedgeRecovery = null;
            }
        }

        public static void Apply(PlayerCharacter Owner, float Seconds)
        {
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Owner.Movement.Parkour.LedgeRecovery == null)
            {
                Owner.Movement.Parkour.LedgeRecovery = new RecoveryPose(Owner);
            }
            float RecoveryWeight = Smooth((Owner.Movement.Parkour.AnimationProgress - .90f) / .10f);
            // Run the leg solve on the blended pose so recovery cannot put a boot back through the ledge.
            Owner.Movement.Parkour.LedgeRecovery.BlendTowardIdle(Armature, RecoveryWeight);

            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Microsoft.Xna.Framework.Vector3.Zero));
            Matrix4x4 Inverse;
            if (!Matrix4x4.Invert(World, out Inverse))
            {
                return;
            }
            Microsoft.Xna.Framework.Vector3 Position = ChunkOrigin.ModelWorld(Owner.Position, Microsoft.Xna.Framework.Vector3.Zero);
            Vector3 Ledge = new Vector3(Position.X, Position.Y, Position.Z) + Owner.Movement.BodyPhysics.GetParkourLedgeOffset(Owner);
            Vector3 Normal = Owner.Movement.Parkour.LedgeNormal;
            bool[] ArrayPosed = new bool[ListNodes.Count];
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                int HipIndex = Find(ListNodes, Side + "UpLeg");
                int KneeIndex = Find(ListNodes, Side + "Leg");
                int FootIndex = Find(ListNodes, Side + "Foot");
                int ToeIndex = Find(ListNodes, Side + "ToeBase");
                if (HipIndex < 0 || KneeIndex < 0 || FootIndex < 0 || ToeIndex < 0)
                {
                    continue;
                }
                Matrix4x4 HipMatrix = ListNodes[HipIndex].ModelMatrix;
                Matrix4x4 KneeMatrix = ListNodes[KneeIndex].ModelMatrix;
                Matrix4x4 FootMatrix = ListNodes[FootIndex].ModelMatrix;
                Vector3 Hip = Vector3.Transform(HipMatrix.Translation, World);
                Vector3 Knee = Vector3.Transform(KneeMatrix.Translation, World);
                Vector3 Foot = Vector3.Transform(FootMatrix.Translation, World);
                Vector3 Toe = Vector3.Transform(ListNodes[ToeIndex].ModelMatrix.Translation, World);
                Vector3 OriginalShin = Foot - Knee;
                Vector3 OriginalWorldNormal = Vector3.Normalize(Vector3.Cross(Knee - Hip, OriginalShin));
                float UpperLength = Vector3.Distance(Hip, Knee);
                float LowerLength = Vector3.Distance(Knee, Foot);
                float BootRadius = LowerLength * .10f;
                Vector3 Target = Foot;
                float KneePreference = .05f;
                float Plant = .20f;
                float Release = .32f;
                float Drop = (UpperLength + LowerLength) * .95f;
                float Spread = Owner.Movement.Parkour.HandSpread * .55f;
                if (Side == "Right")
                {
                    Plant = .28f;
                    Release = .40f;
                    Drop = (UpperLength + LowerLength) * 1.10f;
                    Spread = -Spread;
                }
                float Progress = Owner.Movement.Parkour.AnimationProgress;
                if (Side == "Right")
                {
                    // Bring the trailing knee forward while the pelvis is still
                    // outside the wall, instead of folding the heel into the coat.
                    float Lift = Smooth((Progress - .46f) / .16f) * (1f - Smooth((Progress - .76f) / .12f));
                    float Angle = 75f * MathF.PI / 180f;
                    Vector3 LiftedKnee = Hip + (Owner.Movement.Parkour.Forward * MathF.Sin(Angle) - Vector3.UnitY * MathF.Cos(Angle)) * UpperLength;
                    Knee = Vector3.Lerp(Knee, LiftedKnee, Lift);
                    KneePreference += 3f * Lift;
                }
                float Brace = Smooth((Progress - Plant + .08f) / .08f) * (1f - Smooth((Progress - Release) / .14f));
                Vector3 ToeAnchor = Ledge + Normal * BootRadius - Vector3.UnitY * Drop + Vector3.Cross(Vector3.UnitY, Owner.Movement.Parkour.Forward) * Spread;
                Target = Vector3.Lerp(Target, ToeAnchor - (Toe - Foot), Brace);
                float StepPlant = Smooth((Progress - .54f) / .10f);
                float StepDepth = UpperLength * .85f;
                if (Side == "Right")
                {
                    StepPlant = Smooth((Progress - .70f) / .14f);
                    StepDepth = UpperLength * .45f;
                }
                Vector3 StepAnchor = Ledge + Owner.Movement.Parkour.Forward * StepDepth + Vector3.UnitY * BootRadius + Vector3.Cross(Vector3.UnitY, Owner.Movement.Parkour.Forward) * Spread;
                Matrix4x4 RecoveryFoot = Owner.Movement.Parkour.LedgeRecovery.LeftFoot;
                if (Side == "Right")
                {
                    RecoveryFoot = Owner.Movement.Parkour.LedgeRecovery.RightFoot;
                }
                Vector3 StandingFoot = Vector3.Transform(RecoveryFoot.Translation, World) + Owner.Movement.BodyPhysics.GetParkourLandingOffset(Owner);
                if (Side == "Right")
                {
                    StepAnchor = StandingFoot;
                }
                else
                {
                    // Take one recovery step after the trailing foot has landed.
                    float RecoveryStep = Smooth((Progress - .85f) / .14f);
                    StepAnchor = Vector3.Lerp(StepAnchor, StandingFoot, RecoveryStep);
                    StepAnchor.Y += MathF.Sin(RecoveryStep * MathF.PI) * LowerLength * .22f;
                }
                Target = Vector3.Lerp(Target, StepAnchor, StepPlant);
                float Contact = Math.Clamp(Brace + StepPlant, 0f, 1f);
                // Extend the ankle after takeoff, then relax it into the wall
                // brace or top plant. A free foot should not keep a flat sole.
                float ToeExtension = Smooth(Progress / .07f) * (1f - Contact);
                Vector2 PreviousAngles = Owner.Movement.Parkour.LeftLedgeLegAngles;
                Vector3 PreviousHipOffset = Owner.Movement.Parkour.LeftLedgeHipOffset;
                if (Side == "Right")
                {
                    PreviousAngles = Owner.Movement.Parkour.RightLedgeLegAngles;
                    PreviousHipOffset = Owner.Movement.Parkour.RightLedgeHipOffset;
                }
                LedgeLegPose Pose = GetLegPose(Hip, Knee, Target, Toe - Foot, Owner.Movement.Parkour.Forward, Ledge, Normal, UpperLength, LowerLength, PreviousAngles, PreviousHipOffset, Owner.Movement.Parkour.LedgeLegsPosed, Seconds, KneePreference, OriginalShin, OriginalWorldNormal, Contact, ToeExtension);
                Vector3 ModelKnee = Vector3.Transform(Pose.Knee, Inverse);
                Vector3 ModelFoot = Vector3.Transform(Pose.Foot, Inverse);
                if (Side == "Left")
                {
                    Owner.Movement.Parkour.LeftLedgeLegAngles = Pose.Angles;
                    Owner.Movement.Parkour.LeftLedgeHipOffset = Hip - Ledge;
                }
                else
                {
                    Owner.Movement.Parkour.RightLedgeLegAngles = Pose.Angles;
                    Owner.Movement.Parkour.RightLedgeHipOffset = Hip - Ledge;
                }
                Vector3 OriginalNormal = Vector3.Normalize(Vector3.Cross(KneeMatrix.Translation - HipMatrix.Translation, FootMatrix.Translation - KneeMatrix.Translation));
                Vector3 HingeNormal = Vector3.Normalize(Vector3.Cross(ModelKnee - HipMatrix.Translation, ModelFoot - ModelKnee));
                Quaternion HipSwing = AlignHinge(KneeMatrix.Translation - HipMatrix.Translation, ModelKnee - HipMatrix.Translation, OriginalNormal, HingeNormal);
                Quaternion KneeSwing = AlignHinge(FootMatrix.Translation - KneeMatrix.Translation, ModelFoot - ModelKnee, OriginalNormal, HingeNormal);
                Write(Armature, ListNodes[HipIndex].Name, HipMatrix, HipSwing, HipMatrix.Translation);
                Write(Armature, ListNodes[KneeIndex].Name, KneeMatrix, KneeSwing, ModelKnee);
                // A swinging ankle follows the shin. Keeping its old world
                // rotation after a large IK change can bend the ankle backwards.
                // Only contact with the wall/top holds the authored sole angle.
                Vector3 OriginalToe = Vector3.TransformNormal(Toe - Foot, Inverse);
                Quaternion FootSwing = GetFootSwing(KneeSwing, ModelFoot - ModelKnee, OriginalToe, Contact, ToeExtension);
                Write(Armature, ListNodes[FootIndex].Name, FootMatrix, FootSwing, ModelFoot);
                ArrayPosed[HipIndex] = true;
                ArrayPosed[KneeIndex] = true;
                ArrayPosed[FootIndex] = true;
            }
            Owner.Movement.Parkour.LedgeLegsPosed = true;
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            if (RecoveryWeight > 0f)
            {
                Owner.Movement.Parkour.LedgeRecovery.SaveLandingPose(ListNodes);
            }
        }

        static Quaternion GetFootSwing(Quaternion KneeSwing, Vector3 Shin, Vector3 OriginalToe, float Contact, float ToeExtension)
        {
            Quaternion FootSwing = Quaternion.Slerp(KneeSwing, Quaternion.Identity, Contact);
            Vector3 PosedToe = Vector3.Transform(OriginalToe, FootSwing);
            Shin = Vector3.Normalize(Shin);
            float AnkleAngle = MathF.Acos(Math.Clamp(Vector3.Dot(Shin, Vector3.Normalize(PosedToe)), -1f, 1f));
            float LimitedAngle = Math.Clamp(AnkleAngle - ToeExtension * 25f * MathF.PI / 180f, 40f * MathF.PI / 180f, 110f * MathF.PI / 180f);
            Vector3 AcrossShin = Vector3.Normalize(PosedToe - Shin * Vector3.Dot(PosedToe, Shin));
            Vector3 LimitedToe = Shin * MathF.Cos(LimitedAngle) + AcrossShin * MathF.Sin(LimitedAngle);
            return Quaternion.Normalize(FootPlant.FromTo(PosedToe, LimitedToe) * FootSwing);
        }

        static LedgeLegPose GetLegPose(Vector3 Hip, Vector3 AuthoredKnee, Vector3 Target, Vector3 ToeOffset, Vector3 Forward, Vector3 Ledge, Vector3 Normal, float Upper, float Lower,
            Vector2 PreviousAngles, Vector3 PreviousHipOffset, bool HasPrevious, float Seconds, float KneePreference, Vector3 OriginalShin, Vector3 OriginalNormal, float Contact, float ToeExtension)
        {
            float MinimumThigh = -30f;
            float MaximumThigh = 110f;
            float MinimumKnee = 5f;
            float MaximumKnee = 145f;
            Vector3 Anticipation = Vector3.Zero;
            if (HasPrevious)
            {
                Anticipation = (Hip - Ledge - PreviousHipOffset) * Math.Min(4f, .06f / Math.Max(.001f, Seconds));
                MinimumThigh = Math.Max(MinimumThigh, PreviousAngles.X - 720f * Seconds);
                MaximumThigh = Math.Min(MaximumThigh, PreviousAngles.X + 720f * Seconds);
                MinimumKnee = Math.Max(MinimumKnee, PreviousAngles.Y - 900f * Seconds);
                MaximumKnee = Math.Min(MaximumKnee, PreviousAngles.Y + 900f * Seconds);
            }
            LedgeLegPose Best = new LedgeLegPose();
            Best.Score = float.MaxValue;
            float LowThigh = MinimumThigh;
            float HighThigh = MaximumThigh;
            float LowKnee = MinimumKnee;
            float HighKnee = MaximumKnee;
            // Both bones share one forward-bending hinge. Search only its two
            // flexion angles, then refine locally; sideways and inverted knee
            // solutions are never candidates, even if they clear the wall.
            for (int P = 0; P < 2; P++)
            {
                float Step = 5f;
                if (P == 1)
                {
                    Step = 1f;
                }
                for (float T = LowThigh; T <= HighThigh + .001f; T += Step)
                {
                    float ThighRadians = T * MathF.PI / 180f;
                    Vector3 Knee = Hip + (Forward * MathF.Sin(ThighRadians) - Vector3.UnitY * MathF.Cos(ThighRadians)) * Upper;
                    for (float F = LowKnee; F <= HighKnee + .001f; F += Step)
                    {
                        float ShinRadians = (T - F) * MathF.PI / 180f;
                        Vector3 Foot = Knee + (Forward * MathF.Sin(ShinRadians) - Vector3.UnitY * MathF.Cos(ShinRadians)) * Lower;
                        Vector3 Hinge = Vector3.Normalize(Vector3.Cross(Knee - Hip, Foot - Knee));
                        Quaternion Swing = AlignHinge(OriginalShin, Foot - Knee, OriginalNormal, Hinge);
                        Vector3 PosedToe = Foot + Vector3.Transform(ToeOffset, GetFootSwing(Swing, Foot - Knee, ToeOffset, Contact, ToeExtension));
                        float Penetration = GetPenetration(Hip, Knee, Foot, Ledge, Normal, Upper * .18f);
                        for (int B = 0; B <= 8; B++)
                        {
                            Penetration = Math.Max(Penetration, GetClearance(Vector3.Lerp(Foot, PosedToe, B / 8f), Ledge, Normal, Lower * .10f).Length());
                        }
                        float Upcoming = GetPenetration(Hip + Anticipation, Knee + Anticipation, Foot + Anticipation, Ledge, Normal, Upper * .18f);
                        Penetration = Math.Max(Penetration, Upcoming);
                        float Score = Penetration * Penetration * 100000f + Vector3.DistanceSquared(Foot, Target) + Vector3.DistanceSquared(Knee, AuthoredKnee) * KneePreference;
                        if (Score < Best.Score)
                        {
                            Best.Knee = Knee;
                            Best.Foot = Foot;
                            Best.Angles = new Vector2(T, F);
                            Best.Score = Score;
                        }
                    }
                }
                LowThigh = Math.Max(MinimumThigh, Best.Angles.X - 5f);
                HighThigh = Math.Min(MaximumThigh, Best.Angles.X + 5f);
                LowKnee = Math.Max(MinimumKnee, Best.Angles.Y - 5f);
                HighKnee = Math.Min(MaximumKnee, Best.Angles.Y + 5f);
            }
            return Best;
        }

        struct LedgeLegPose
        {
            public Vector3 Knee;
            public Vector3 Foot;
            public Vector2 Angles;
            public float Score;
        }

        internal sealed class RecoveryPose
        {
            readonly List<Matrix4x4> ListIdleLocals;
            readonly List<Matrix4x4> ListLandingLocals;
            float StandingSeconds;
            public readonly Matrix4x4 LeftFoot;
            public readonly Matrix4x4 RightFoot;

            public RecoveryPose(PlayerCharacter Owner)
            {
                ListIdleLocals = new List<Matrix4x4>();
                ListLandingLocals = new List<Matrix4x4>();
                ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
                IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
                List<Matrix4x4> ListCurrent = new List<Matrix4x4>();
                foreach (NodeInstance Node in ListNodes)
                {
                    ListCurrent.Add(Node.LocalMatrix);
                }
                string Idle = CharacterAnimation.FindClip(Owner.Animation.BodyModel, "Idle");
                int IdleTrack = new List<string>(Owner.Animation.BodyModel.AnimationNames).IndexOf(Idle);
                Armature.SetAnimationFrame(IdleTrack, 0f, false);
                LeftFoot = ListNodes[Find(ListNodes, "LeftFoot")].ModelMatrix;
                RightFoot = ListNodes[Find(ListNodes, "RightFoot")].ModelMatrix;
                foreach (NodeInstance Node in ListNodes)
                {
                    ListIdleLocals.Add(Node.LocalMatrix);
                }
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    Armature.SetLocalMatrix(ListNodes[N].Name, ListCurrent[N]);
                }
            }

            public void BlendTowardIdle(ArmatureInstance Armature, float Weight)
            {
                BlendTowardPose(Armature, ListIdleLocals, Weight);
            }

            public void SaveLandingPose(IReadOnlyList<NodeInstance> ListNodes)
            {
                ListLandingLocals.Clear();
                foreach (NodeInstance Node in ListNodes)
                {
                    ListLandingLocals.Add(Node.LocalMatrix);
                }
            }

            public bool BlendIntoStanding(ArmatureInstance Armature, float Seconds)
            {
                // Carry the last collision-corrected pose into the standing animation.
                StandingSeconds += Seconds;
                if (StandingSeconds >= .20f || ListLandingLocals.Count == 0)
                {
                    return true;
                }

                BlendTowardPose(Armature, ListLandingLocals, 1f - Smooth(StandingSeconds / .20f));
                return false;
            }

            static void BlendTowardPose(ArmatureInstance Armature, List<Matrix4x4> ListPoseLocals, float Weight)
            {
                if (Weight <= 0f)
                {
                    return;
                }
                IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    Vector3 Scale;
                    Quaternion Rotation;
                    Vector3 Position;
                    Vector3 TargetScale;
                    Quaternion TargetRotation;
                    Vector3 TargetPosition;
                    Matrix4x4.Decompose(ListNodes[N].LocalMatrix, out Scale, out Rotation, out Position);
                    Matrix4x4.Decompose(ListPoseLocals[N], out TargetScale, out TargetRotation, out TargetPosition);
                    Matrix4x4 Blended = Matrix4x4.CreateScale(Vector3.Lerp(Scale, TargetScale, Weight)) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Rotation, TargetRotation,
                        Weight)) * Matrix4x4.CreateTranslation(Vector3.Lerp(Position, TargetPosition, Weight));
                    Armature.SetLocalMatrix(ListNodes[N].Name, Blended);
                }
            }
        }

        static Quaternion AlignHinge(Vector3 Original, Vector3 Direction, Vector3 OriginalNormal, Vector3 HingeNormal)
        {
            Quaternion Swing = FootPlant.FromTo(Original, Direction);
            Quaternion Roll = FootPlant.FromTo(Vector3.Transform(OriginalNormal, Swing), HingeNormal);
            return Quaternion.Normalize(Roll * Swing);
        }

        static Vector3 GetClearance(Vector3 Point, Vector3 Ledge, Vector3 Normal, float Radius)
        {
            float Outside = Vector3.Dot(Point - Ledge, Normal);
            float Above = Point.Y - Ledge.Y;
            // Distance to the solid's closest face/edge. Around the corner the
            // contact normal rotates continuously instead of switching between
            // a horizontal push and a vertical push on a square expanded box.
            Vector3 Offset = Normal * Math.Max(0f, Outside) + Vector3.UnitY * Math.Max(0f, Above);
            float Distance = Offset.Length();
            if (Distance >= Radius)
            {
                return Vector3.Zero;
            }
            if (Distance > .0001f)
            {
                return Offset * ((Radius - Distance) / Distance);
            }
            if (Above > Outside)
            {
                return Vector3.UnitY * (Radius - Above);
            }
            return Normal * (Radius - Outside);
        }

        static float Smooth(float Value)
        {
            Value = Math.Clamp(Value, 0f, 1f);
            return Value * Value * (3f - 2f * Value);
        }

        static float GetPenetration(Vector3 Hip, Vector3 Knee, Vector3 Foot, Vector3 Ledge, Vector3 Normal, float Radius)
        {
            float Maximum = 0f;
            for (int S = 0; S <= 20; S++)
            {
                float Fraction = S / 20f;
                Maximum = Math.Max(Maximum, GetClearance(Vector3.Lerp(Hip, Knee, Fraction), Ledge, Normal, Radius).Length());
                Maximum = Math.Max(Maximum, GetClearance(Vector3.Lerp(Knee, Foot, Fraction), Ledge, Normal, Radius * .75f).Length());
            }
            return Maximum;
        }

        static int Find(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            for (int N = 0; N < ListNodes.Count; N++)
            {
                if (ListNodes[N].Name == "mixamorig:" + Name || ListNodes[N].Name == Name)
                {
                    return N;
                }
            }
            return -1;
        }

        static void Write(ArmatureInstance Armature, string Name, Matrix4x4 Original, Quaternion Swing, Vector3 Position)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Translation;
            Matrix4x4.Decompose(Original, out Scale, out Rotation, out Translation);
            FootPlant.Write(Armature, Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }
    }
}
