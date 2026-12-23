using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics.Importing;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that holds another by the collar, or that is held: both pull against each other until the hold ends, and the hand stays on the collar
    // whatever the size of the two bodies.
    public sealed class GrappleHoldMotion
    {
        // From the base of the target's neck to the wrist of the hand that holds it, in metres of the target's body.
        private const float WristInFront = .20f;
        private const float WristBelow = .14f;
        private const float GripEase = 14f;

        private readonly PlayerCharacter Character;
        private PlayerCharacter HeldTarget;
        private string HoldClip;
        private bool GripsWithRightHand;
        private float GripWeight;

        public GrappleHoldMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool OwnsPose()
        {
            return HoldClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == HoldClip;
        }

        // True for the creature whose hand holds the other one.
        public bool HoldsTarget()
        {
            return HeldTarget != null && OwnsPose();
        }

        // True while a hold picks the clip of the body.
        public bool PlayClip(string HandsName)
        {
            HeldTarget = GetHeldCreature();
            string FoundClip = null;
            if (HeldTarget != null)
            {
                FoundClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Grapple Hold " + HandsName);
            }
            else if (IsHeld())
            {
                FoundClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Grabbed " + HandsName);
            }

            if (FoundClip == null)
            {
                HeldTarget = null;
                GripWeight = 0f;
                return false;
            }

            HoldClip = FoundClip;
            // An armed body holds with its free left hand.
            GripsWithRightHand = HandsName == "Unarmed";
            Character.Animation.HoldFightClip(HoldClip);
            return true;
        }

        private PlayerCharacter GetHeldCreature()
        {
            if (Character.Combat.CombatEncounter == null)
            {
                return null;
            }

            foreach (PlayerCharacter Combatant in Character.Combat.CombatEncounter.Fight.Bodies)
            {
                if (Combatant != Character && Combatant.Combat.IsHeldByHand(Character))
                {
                    return Combatant;
                }
            }

            return null;
        }

        private bool IsHeld()
        {
            if (Character.Combat.CombatEncounter == null)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Character.Combat.CombatEncounter.Fight.Bodies)
            {
                if (Combatant != Character && Character.Combat.IsHeldByHand(Combatant))
                {
                    return true;
                }
            }

            return false;
        }

        // Brings the hand to the target's collar, after the clip posed the body.
        public void PoseGrip(float Seconds)
        {
            if (HeldTarget == null || HeldTarget.Animation.BodyModel == null || !OwnsPose())
            {
                GripWeight = 0f;
                return;
            }

            ArmatureInstance Armature = Character.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            string Side = "Left";
            if (GripsWithRightHand)
            {
                Side = "Right";
            }

            int UpperArm = SeatMotion.Find(ListNodes, Side + "Arm");
            int Forearm = SeatMotion.Find(ListNodes, Side + "ForeArm");
            int Hand = SeatMotion.Find(ListNodes, Side + "Hand");
            int TargetNeck = SeatMotion.Find(HeldTarget.Animation.BodyModel.Armature.LogicalNodes, "Neck");
            Matrix4x4 World = FootPlant.ToNumerics(Character.Rendering.GetBodyWorld(ChunkOrigin.Near(CombatFrame.FrameOf(Character))));
            Matrix4x4 ToBody;
            if (UpperArm < 0 || Forearm < 0 || Hand < 0 || TargetNeck < 0 || !Matrix4x4.Invert(World, out ToBody))
            {
                return;
            }

            GripWeight += (1f - GripWeight) * (1f - MathF.Exp(-Seconds * GripEase));
            Vector3 Shoulder = ListNodes[UpperArm].ModelMatrix.Translation;
            Vector3 Elbow = ListNodes[Forearm].ModelMatrix.Translation;
            Matrix4x4 HandPose = ListNodes[Hand].ModelMatrix;
            Vector3 Wrist = Vector3.Lerp(HandPose.Translation, Vector3.Transform(GetCollar(TargetNeck, World.Translation), ToBody), GripWeight);
            Vector3 HandScale;
            Quaternion HandRotation;
            Vector3 HandPosition;
            Matrix4x4.Decompose(HandPose, out HandScale, out HandRotation, out HandPosition);
            FootPlant.PlaceLimb(Armature, ListNodes, UpperArm, Forearm, Hand, Wrist, HandRotation, Elbow - Shoulder);
        }

        // Where the wrist of the hand goes, in the world: in front of the target's neck, on the side of its grappler.
        private Vector3 GetCollar(int TargetNeck, Vector3 GrapplerPlace)
        {
            Matrix4x4 TargetWorld = FootPlant.ToNumerics(HeldTarget.Rendering.GetBodyWorld(ChunkOrigin.Near(CombatFrame.FrameOf(HeldTarget))));
            Vector3 Neck = Vector3.Transform(HeldTarget.Animation.BodyModel.Armature.LogicalNodes[TargetNeck].ModelMatrix.Translation, TargetWorld);
            Vector3 ToGrappler = GrapplerPlace - Neck;
            ToGrappler.Y = 0f;
            if (ToGrappler.LengthSquared() < .0001f)
            {
                return Neck;
            }

            return Neck + Vector3.Normalize(ToGrappler) * (WristInFront * PracticeMath.UnitsPerMeter) - Vector3.UnitY * (WristBelow * PracticeMath.UnitsPerMeter);
        }
    }
}
