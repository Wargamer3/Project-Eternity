using System;
using System.Numerics;
using SharpGLTF.Runtime;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The feet of a body whose blow carries it forward. The clip of the blow stays in place and the game moves the body, so without this both feet would slide.
    public sealed class ActionFootwork
    {
        // The right foot goes first, unless the clip has the left one this far ahead of it.
        private const float LeadingStride = .08f * PracticeMath.UnitsPerMeter;
        // From the middle of the hips to the front of the body.
        private const float HipDepth = .16f * PracticeMath.UnitsPerMeter;
        private const float LongestStride = 1f * PracticeMath.UnitsPerMeter;
        private const float LongestPullBack = .4f * PracticeMath.UnitsPerMeter;
        private const float PullBackRate = 20f;

        private readonly PlayerCharacter Character;
        private readonly ActionFootstep LeftFoot;
        private readonly ActionFootstep RightFoot;
        // How far back a wall in front of it keeps the body.
        private float PullBack;

        public ActionFootwork(PlayerCharacter Character)
        {
            this.Character = Character;
            LeftFoot = new ActionFootstep(Character, "Left");
            RightFoot = new ActionFootstep(Character, "Right");
        }

        // The body no longer strikes: its legs have a motion of their own.
        public void LeaveGround()
        {
            LeftFoot.LeaveGround();
            RightFoot.LeaveGround();
            PullBack = 0f;
        }

        // After the clip posed the body.
        public void PoseLegs(ArmatureInstance Armature, float Seconds)
        {
            Xna.Vector3 Shift = ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo);
            Matrix4x4 World = FootPlant.ToNumerics(Character.Rendering.GetBodyWorld(Shift));
            Matrix4x4 ToBody;
            if (!Matrix4x4.Invert(World, out ToBody))
            {
                return;
            }

            Vector3 Ahead = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, World));
            HoldAtWall(Armature, World, ToBody, Ahead, Seconds);
            bool LeftLeads = Vector3.Dot(LeftFoot.GetToePoint(Armature, World) - RightFoot.GetToePoint(Armature, World), Ahead) > LeadingStride;
            LeftFoot.PoseLeg(Armature, World, ToBody, Shift, LeftLeads, Seconds);
            RightFoot.PoseLeg(Armature, World, ToBody, Shift, !LeftLeads, Seconds);
        }

        // The stride of a blow is longer than the body is wide: against a wall, or the side of a stage, the whole body strikes from a little farther.
        private void HoldAtWall(ArmatureInstance Armature, Matrix4x4 World, Matrix4x4 ToBody, Vector3 Ahead, float Seconds)
        {
            PhysicsManager Physics = Character.Movement.Physics;
            int Hips = SeatMotion.Find(Armature.LogicalNodes, "Hips");
            if (Physics == null || Hips < 0)
            {
                return;
            }

            Matrix4x4 Pelvis = Armature.LogicalNodes[Hips].ModelMatrix;
            float Stride = Math.Max(LeftFoot.GetStride(Armature, World, Ahead), RightFoot.GetStride(Armature, World, Ahead)) + ActionFooting.ToeLength;
            // A kick throws the hips forward while its foot is in the air.
            Stride = Math.Max(Stride, Vector3.Dot(Vector3.Transform(Pelvis.Translation, World) - World.Translation, Ahead) + HipDepth);
            float Room = Physics.GetRoomAhead(Character, new Xna.Vector3(Ahead.X, Ahead.Z, 0f), ActionFooting.HighestRise, LongestStride);
            float WantedPullBack = Math.Clamp(Stride - Room, 0f, LongestPullBack);
            PullBack += (WantedPullBack - PullBack) * (1f - MathF.Exp(-Seconds * PullBackRate));
            if (PullBack < .1f)
            {
                return;
            }

            Pelvis.Translation += Vector3.TransformNormal(-Ahead * PullBack, ToBody);
            Armature.LogicalNodes[Hips].ModelMatrix = Pelvis;
            bool[] ArrayPosed = new bool[Armature.LogicalNodes.Count];
            ArrayPosed[Hips] = true;
            FootPlant.SettleChildren(Armature, Armature.LogicalNodes, ArrayPosed);
        }
    }
}
