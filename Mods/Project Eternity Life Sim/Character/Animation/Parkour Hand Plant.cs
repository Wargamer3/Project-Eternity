using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal static class ParkourHandPlant
    {
        public static void Apply(PlayerCharacter Owner)
        {
            ParkourMotion Motion = Owner.Movement.Parkour;
            if (Motion == null || !Motion.IsActive || Owner.Movement.BodyPhysics == null)
            {
                return;
            }
        
            if (Motion.FenceVault)
            {
                Motion.FencePose.ApplyEntry(Owner);
            }
        
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            int Hips = Find(ListNodes, "Hips");
            int Left = Find(ListNodes, "LeftArm");
            int Right = Find(ListNodes, "RightArm");
            if (Hips < 0 || Left < 0 || Right < 0)
            {
                return;
            }
        
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Microsoft.Xna.Framework.Vector3.Zero));
            Matrix4x4 Inverse;
            if (!Matrix4x4.Invert(World, out Inverse))
            {
                return;
            }
        
            if (Motion.HandSpread == 0f)
            {
                Vector3 LeftShoulder = Vector3.Transform(ListNodes[Left].ModelMatrix.Translation, World);
                Vector3 RightShoulder = Vector3.Transform(ListNodes[Right].ModelMatrix.Translation, World);
                Motion.HandSpread = Vector3.Distance(LeftShoulder, RightShoulder) * 0.75f;
            }
        
            Microsoft.Xna.Framework.Vector3 Position = ChunkOrigin.ModelWorld(Owner.Position, Microsoft.Xna.Framework.Vector3.Zero);
            Vector3 Center = new Vector3(Position.X, Position.Y, Position.Z) + Owner.Movement.BodyPhysics.GetParkourSupportOffset(Owner);
            Center.Y += Motion.HandSpread * 0.18f;
            Vector3 Across = Vector3.Cross(Vector3.UnitY, Motion.Forward);
            List<SupportChain> ListContacts = new List<SupportChain>();
            Vector3 HandAcross = Across;
            if (Motion.FenceVault)
            {
                HandAcross = Vector3.Cross(Vector3.UnitY, -Motion.LedgeNormal);
            }
        
            AddHand(ListContacts, ListNodes, "Left", Vector3.Transform(Center + HandAcross * Motion.HandSpread, Inverse), Weight(Motion, true));
            AddHand(ListContacts, ListNodes, "Right", Vector3.Transform(Center - HandAcross * Motion.HandSpread, Inverse), Weight(Motion, false));
            if (Motion.Kind == Traversal.LeapOver && !Motion.RunningVault && !Motion.FenceVault)
            {
                Vector3 FootAnchor = Center + Across * Motion.HandSpread + Motion.Forward * Motion.HandSpread * 1.1f;
                FootAnchor.Y += Motion.HandSpread * .23f;
                AddFoot(ListContacts, ListNodes, "Left", Vector3.Transform(FootAnchor, Inverse), Smooth((Motion.AnimationProgress - .18f) / .14f) * (1f - Smooth((Motion.AnimationProgress - .62f) / .16f)));
            }
        
            if (Motion.RunningVault || Motion.FenceVault)
            {
                Vector3 Landing = new Vector3(Position.X, Position.Y, Position.Z) + Owner.Movement.BodyPhysics.GetParkourLandingOffset(Owner);
                Landing.Y += Motion.HandSpread * .25f;
                string Lead = "Right";
                string Trail = "Left";
                Vector3 FootAcross = Across;
                if (Motion.FenceVault && Motion.LeftHandVault)
                {
                    Lead = "Left";
                    Trail = "Right";
                    FootAcross = -Across;
                }
        
                Vector3 LeadFoot = Landing - FootAcross * Motion.HandSpread * .45f + Motion.Forward * Motion.HandSpread * .61f;
                Vector3 TrailFoot = Landing + FootAcross * Motion.HandSpread * .45f - Motion.Forward * Motion.HandSpread * .30f;
                AddFoot(ListContacts, ListNodes, Lead, Vector3.Transform(LeadFoot, Inverse), Smooth((Motion.AnimationProgress - .74f) / .06f));
                AddFoot(ListContacts, ListNodes, Trail, Vector3.Transform(TrailFoot, Inverse), Smooth((Motion.AnimationProgress - .84f) / .06f));
            }
        
            bool[] ArrayPosed = new bool[ListNodes.Count];
            float SupportReach = GetSupportReach(Motion);
            Vector3 ApproachStart = ListNodes[Hips].ModelMatrix.Translation;
            bool ApproachingLedge = Motion.Kind == Traversal.LedgeClimb && Motion.AnimationProgress < .16f;
            List<SupportChain> ListPelvisContacts = ListContacts;
            if (ApproachingLedge)
            {
                // Solve the catch pose, then blend its pelvis correction once.
                // Repeating a partial weight in the solver concentrates the
                // approach into a few frames just before the grip becomes firm.
                ListPelvisContacts = new List<SupportChain>();
                AddHand(ListPelvisContacts, ListNodes, "Left", Vector3.Transform(Center + Across * Motion.HandSpread, Inverse), 1f);
                AddHand(ListPelvisContacts, ListNodes, "Right", Vector3.Transform(Center - Across * Motion.HandSpread, Inverse), 1f);
            }
        
            // Both support targets stay fixed in obstacle space. Move the pelvis
            // into reach instead of stretching bones or clamping away the grip.
            for (int I = 0; I < 12; I++)
            {
                Vector3 Shift = Vector3.Zero;
                foreach (SupportChain Hand in ListPelvisContacts)
                {
                    Vector3 Shoulder = ListNodes[Hand.Upper].ModelMatrix.Translation;
                    Vector3 Elbow = ListNodes[Hand.Lower].ModelMatrix.Translation;
                    Vector3 Wrist = ListNodes[Hand.End].ModelMatrix.Translation;
                    float Length = Vector3.Distance(Shoulder, Elbow) + Vector3.Distance(Elbow, Wrist);
                    Vector3 Offset = Hand.Anchor - Shoulder;
                    float Distance = Offset.Length();
                    float MaximumReach = Length * SupportReach;
                    if (Hand.IsFoot)
                    {
                        MaximumReach = Length * .96f;
                    }
        
                    // Let the torso travel away as the grip releases;
                    // repeated partial corrections otherwise delay release
                    // until its last frame and produce a visible snap.
                    MaximumReach += Length * 3.5f * (1f - Hand.Weight);
                    if (Distance > MaximumReach)
                    {
                        Shift += Offset / Distance * (Distance - MaximumReach) * Hand.Weight * 0.55f;
                    }
                }
        
                if (Motion.Kind == Traversal.LedgeClimb)
                {
                    int Thigh = Find(ListNodes, "LeftUpLeg");
                    int Knee = Find(ListNodes, "LeftLeg");
                    float ThighLength = Vector3.Distance(Vector3.Transform(ListNodes[Thigh].ModelMatrix.Translation, World), Vector3.Transform(ListNodes[Knee].ModelMatrix.Translation, World));
                    Vector3 Ledge = new Vector3(Position.X, Position.Y, Position.Z) + Owner.Movement.BodyPhysics.GetParkourLedgeOffset(Owner);
                    Vector3 PelvisWorld = Vector3.Transform(ListNodes[Hips].ModelMatrix.Translation + Shift, World);
                    // The trailing leg needs hip height before it can swing over
                    // the edge. Advancing a low pelvis forces the solver to kick
                    // the heel backwards, even with a valid knee hinge.
                    float StepUp = Smooth((Motion.AnimationProgress - .40f) / .34f);
                    float MinimumHeight = Ledge.Y + ThighLength * (-.50f + 2.35f * StepUp);
                    if (Motion.AnimationProgress > .40f && PelvisWorld.Y < MinimumHeight)
                    {
                        Shift += Vector3.TransformNormal(Vector3.UnitY * (MinimumHeight - PelvisWorld.Y), Inverse);
                        PelvisWorld.Y = MinimumHeight;
                    }
        
                    Vector3 Landing = new Vector3(Position.X, Position.Y, Position.Z) + Owner.Movement.BodyPhysics.GetParkourLandingOffset(Owner);
                    float LandingOutside = Vector3.Dot(Landing - Ledge, Motion.LedgeNormal);
                    float StepOver = Smooth((Motion.AnimationProgress - .50f) / .38f);
                    // A zero setback still clamps the pelvis to the front face.
                    // Move the bound onto the platform as the hips gain clearance,
                    // ending at the actual landing instead of removing it abruptly.
                    float Setback = ThighLength * .95f * (1f - StepOver) + LandingOutside * StepOver;
                    float Outside = Vector3.Dot(PelvisWorld - Ledge, Motion.LedgeNormal);
                    if (Outside < Setback)
                    {
                        Shift += Vector3.TransformNormal(Motion.LedgeNormal * (Setback - Outside), Inverse);
                    }
                }
        
                if (Shift.LengthSquared() < 0.0000001f)
                {
                    break;
                }
        
                Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
                Pelvis.Translation += Shift;
                Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
        
            if (ApproachingLedge)
            {
                Matrix4x4 Pelvis = ListNodes[Hips].ModelMatrix;
                Pelvis.Translation = Vector3.Lerp(ApproachStart, Pelvis.Translation, Smooth(Motion.AnimationProgress / .16f));
                Armature.SetModelMatrix(ListNodes[Hips].Name, Pelvis);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                ArrayPosed[Hips] = true;
                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
        
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            foreach (SupportChain Hand in ListContacts)
            {
                Matrix4x4 Upper = ListNodes[Hand.Upper].ModelMatrix;
                Matrix4x4 Lower = ListNodes[Hand.Lower].ModelMatrix;
                Matrix4x4 End = ListNodes[Hand.End].ModelMatrix;
                Vector3 Target = Vector3.Lerp(End.Translation, Hand.Anchor, Hand.Weight);
                if (!Hand.IsFoot && Motion.Kind == Traversal.LedgeClimb && Hand.Weight < .999f)
                {
                    float Length = Vector3.Distance(Upper.Translation, Lower.Translation) + Vector3.Distance(Lower.Translation, End.Translation);
                    Vector3 Offset = Target - Upper.Translation;
                    float Reach = Length * (.88f + .06f * Hand.Weight);
                    if (Offset.Length() > Reach)
                    {
                        Target = Upper.Translation + Vector3.Normalize(Offset) * Reach;
                    }
                }
        
                Vector3 Elbow;
                Vector3 Wrist;
                if (!FootPlant.Solve(Upper.Translation, Lower.Translation, End.Translation, Target, out Elbow, out Wrist))
                {
                    continue;
                }
        
                Quaternion UpperSwing = FootPlant.FromTo(Lower.Translation - Upper.Translation, Elbow - Upper.Translation);
                Quaternion LowerSwing = FootPlant.FromTo(End.Translation - Lower.Translation, Wrist - Elbow);
                Write(Armature, ListNodes[Hand.Upper].Name, Upper, UpperSwing, Upper.Translation);
                Write(Armature, ListNodes[Hand.Lower].Name, Lower, LowerSwing, Elbow);
                Quaternion WristSwing = Quaternion.Identity;
                if (!Hand.IsFoot && Motion.Kind == Traversal.LedgeClimb)
                {
                    WristSwing = Quaternion.Slerp(LowerSwing, Quaternion.Identity, Hand.Weight);
                }
        
                Write(Armature, ListNodes[Hand.End].Name, End, WristSwing, Wrist);
                ArrayPosed[Hand.Upper] = true;
                ArrayPosed[Hand.Lower] = true;
                ArrayPosed[Hand.End] = true;
            }
        
            FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            if (Motion.FenceVault)
            {
                Motion.FencePose.ClearFeet(Owner);
            }
        }

        static float GetSupportReach(ParkourMotion Motion)
        {
            if (Motion.Kind == Traversal.LeapOver)
            {
                return .94f;
            }
            // Retargeting changes shoulder-to-obstacle distance. Preserve the
            // bent-arm load and subsequent press instead of only limiting reach.
            float Begin = .14f;
            float Loaded = .25f;
            float Pressed = .44f;
            if (Motion.Kind == Traversal.LedgeClimb)
            {
                Begin = .32f;
                Loaded = .43f;
                Pressed = .55f;
            }
            if (Motion.AnimationProgress < Loaded)
            {
                return .94f - .36f * Smooth((Motion.AnimationProgress - Begin) / (Loaded - Begin));
            }
            return .58f + .36f * Smooth((Motion.AnimationProgress - Loaded) / (Pressed - Loaded));
        }

        static float Weight(ParkourMotion Motion, bool Left)
        {
            if (Motion.Kind == Traversal.LeapOver)
            {
                bool SupportLeft = Motion.FenceVault && Motion.LeftHandVault;
                if (Left != SupportLeft || !Motion.RunningVault && !Motion.FenceVault)
                {
                    return 0f;
                }
                float ReleaseProgress = .58f;
                if (Motion.RunningVault || Motion.FenceVault)
                {
                    ReleaseProgress = .55f;
                }
                return Smooth(Motion.AnimationProgress / .22f) * (1f - Smooth((Motion.AnimationProgress - ReleaseProgress) / .16f));
            }
            float Plant = 0.16f;
            float Release = 0.50f;
            if (Motion.Kind == Traversal.LedgeClimb)
            {
                Plant = 0.16f;
                Release = 0.50f;
                if (Left)
                {
                    Release = 0.58f;
                }
            }
            float ReachStart = .09f;
            if (Left)
            {
                ReachStart = .07f;
            }
            return Smooth((Motion.AnimationProgress - ReachStart) / (Plant - ReachStart)) * (1f - Smooth((Motion.AnimationProgress - Release) / 0.18f));
        }

        static float Smooth(float Value)
        {
            Value = Math.Clamp(Value, 0f, 1f);
            return Value * Value * (3f - 2f * Value);
        }

        static void Write(ArmatureInstance Armature, string Name, Matrix4x4 Original, Quaternion Swing, Vector3 Position)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Translation;
            Matrix4x4.Decompose(Original, out Scale, out Rotation, out Translation);
            FootPlant.Write(Armature, Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }

        static void AddHand(List<SupportChain> ListContacts, IReadOnlyList<NodeInstance> ListNodes, string Side, Vector3 Anchor, float Weight)
        {
            int Upper = Find(ListNodes, Side + "Arm");
            int Lower = Find(ListNodes, Side + "ForeArm");
            int End = Find(ListNodes, Side + "Hand");
            if (Upper >= 0 && Lower >= 0 && End >= 0 && Weight > 0f)
            {
                ListContacts.Add(new SupportChain { Upper = Upper, Lower = Lower, End = End, Anchor = Anchor, Weight = Weight });
            }
        }

        static void AddFoot(List<SupportChain> ListContacts, IReadOnlyList<NodeInstance> ListNodes, string Side, Vector3 Anchor, float Weight)
        {
            int Upper = Find(ListNodes, Side + "UpLeg");
            int Lower = Find(ListNodes, Side + "Leg");
            int End = Find(ListNodes, Side + "Foot");
            if (Upper >= 0 && Lower >= 0 && End >= 0 && Weight > 0f)
            {
                ListContacts.Add(new SupportChain { Upper = Upper, Lower = Lower, End = End, Anchor = Anchor, Weight = Weight, IsFoot = true });
            }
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

        sealed class SupportChain
        {
            public int Upper;
            public int Lower;
            public int End;
            public Vector3 Anchor;
            public float Weight;
            public bool IsFoot;
        }
    }
}
