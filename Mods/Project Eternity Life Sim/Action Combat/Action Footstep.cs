using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One foot of a body its blow carries forward. It stays where it stands until the clip lifts it or its leg is too short, then steps to where the clip has it.
    // The foot that leads sets off as soon as the body does.
    public sealed class ActionFootstep
    {
        private const float StepSeconds = .12f;
        private const float StepHeight = .06f * PracticeMath.UnitsPerMeter;
        // From here up, the toes are off the ground in the clip.
        private const float LiftedHeight = .035f * PracticeMath.UnitsPerMeter;
        // A body that went this far in one frame was put somewhere else.
        private const float LongestTravel = 1f * PracticeMath.UnitsPerMeter;
        private const float LongestLegShare = .985f;
        private const float LeadingOffset = .10f * PracticeMath.UnitsPerMeter;

        private readonly string Side;
        private readonly ActionFooting Footing;
        private bool IsStanding;
        private bool IsStepping;
        // Where the toes stand, and where the clip had them in the frame before.
        private Vector3 StandingPoint;
        private Vector3 PreviousPoint;
        // From where the clip has the foot to where it left the ground, when its step began.
        private Vector3 StepOffset;
        private float SteppedSeconds;
        private float SteppedHeight;

        public ActionFootstep(PlayerCharacter Character, string Side)
        {
            this.Side = Side;
            Footing = new ActionFooting(Character);
        }

        public void LeaveGround()
        {
            IsStanding = false;
            IsStepping = false;
        }

        // Where the clip has the toes.
        public Vector3 GetToePoint(ArmatureInstance Armature, Matrix4x4 World)
        {
            int Toes = SeatMotion.Find(Armature.LogicalNodes, Side + "ToeBase");
            if (Toes < 0)
            {
                return World.Translation;
            }

            return Vector3.Transform(Armature.LogicalNodes[Toes].ModelMatrix.Translation, World);
        }

        // How far ahead of the body the clip has the foot. 0 for one it holds in the air, as a kick.
        public float GetStride(ArmatureInstance Armature, Matrix4x4 World, Vector3 Ahead)
        {
            Vector3 FromBody = GetToePoint(Armature, World) - World.Translation;
            if (FromBody.Y > LiftedHeight * 4f)
            {
                return 0f;
            }

            return Vector3.Dot(FromBody, Ahead);
        }

        public void PoseLeg(ArmatureInstance Armature, Matrix4x4 World, Matrix4x4 ToBody, Xna.Vector3 Shift, bool IsLeading, float Seconds)
        {
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            int Thigh = SeatMotion.Find(ListNodes, Side + "UpLeg");
            int Knee = SeatMotion.Find(ListNodes, Side + "Leg");
            int Foot = SeatMotion.Find(ListNodes, Side + "Foot");
            if (Thigh < 0 || Knee < 0 || Foot < 0)
            {
                return;
            }

            Vector3 Hip = Vector3.Transform(ListNodes[Thigh].ModelMatrix.Translation, World);
            Vector3 Ankle = Vector3.Transform(ListNodes[Foot].ModelMatrix.Translation, World);
            Vector3 KneePoint = Vector3.Transform(ListNodes[Knee].ModelMatrix.Translation, World);
            Vector3 ToePoint = GetToePoint(Armature, World);
            float LegLength = Vector3.Distance(Hip, KneePoint) + Vector3.Distance(KneePoint, Ankle);
            if (!IsStanding || Vector3.Distance(ToePoint, PreviousPoint) > LongestTravel)
            {
                Footing.Forget();
                IsStanding = true;
                IsStepping = false;
                StandingPoint = ToePoint;
            }

            PreviousPoint = ToePoint;
            bool IsLifted = ToePoint.Y - World.Translation.Y > LiftedHeight;
            Vector3 Offset = StandingPoint - ToePoint;
            Offset.Y = 0f;
            if (!IsStepping && (IsLifted || (IsLeading && Offset.Length() > LeadingOffset) || (Ankle + Offset - Hip).Length() > LegLength * LongestLegShare))
            {
                BeginStep(Offset, IsLifted);
            }

            if (IsStepping)
            {
                Offset = GetSteppingOffset(ToePoint, IsLifted, Seconds);
            }

            Offset += Footing.GetOffset(ToePoint + Offset, Hip, IsLifted, World.Translation, Shift, Seconds);
            if (Offset.LengthSquared() < .0001f)
            {
                return;
            }

            Vector3 FootScale;
            Quaternion FootRotation;
            Vector3 FootPosition;
            Matrix4x4.Decompose(ListNodes[Foot].ModelMatrix, out FootScale, out FootRotation, out FootPosition);
            FootPlant.PlaceLimb(Armature, ListNodes, Thigh, Knee, Foot, Vector3.Transform(Ankle + Offset, ToBody), FootRotation, Vector3.Zero);
        }

        private void BeginStep(Vector3 Offset, bool IsLifted)
        {
            IsStepping = true;
            StepOffset = Offset;
            SteppedSeconds = 0f;
            SteppedHeight = StepHeight;
            if (IsLifted)
            {
                SteppedHeight = 0f;
            }
        }

        // From where the clip has the foot to where it is on its way there.
        private Vector3 GetSteppingOffset(Vector3 ToePoint, bool IsLifted, float Seconds)
        {
            SteppedSeconds += Seconds;
            float Share = Math.Min(1f, SteppedSeconds / StepSeconds);
            if (Share >= 1f)
            {
                // A foot the clip still holds in the air goes with it.
                StandingPoint = ToePoint;
                IsStepping = IsLifted;
                return Vector3.Zero;
            }

            Vector3 Offset = StepOffset * (1f - Share * Share * (3f - 2f * Share));
            Offset.Y = SteppedHeight * MathF.Sin(MathF.PI * Share);
            return Offset;
        }
    }
}
