using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The arms a carry poses. The clips of RightOnLeft hold their weapon in the right hand, and the left arm takes their mirror image.
    public enum CarryArms { Right, Both, Left, RightOnLeft }

    public sealed class WeaponLocomotion
    {
        readonly Weapon.HandTypes HandType;
        readonly string ClipPrefix;
        readonly CarryArms ArmMask;
        float AirBlend;
        // How far the shield is up in front of the body.
        float RaiseBlend;
        float IdleSeconds;
        ArmatureInstance Rig;
        GltfModel MovementBody;
        string IdleName;
        string WalkName;
        string RunName;
        bool[] ArrayArms;
        readonly List<NodeInstance> ListSupportChildren;
        int RightHand;
        int RightMiddle;
        int RightIndex;
        int RightPinky;
        int LeftHand;
        int LeftMiddle;
        int LeftIndex;
        int LeftPinky;
        int LeftUpper;
        int LeftLower;
        // Idle, walk, run, sprint, air, the sneak clips and the low vault, in the order the tracks are read, after the weapon's prefix. Then, for a shield, the raised one.
        readonly List<string> ListClipSuffix;
        readonly List<int> ListTracks;
        readonly List<float> ListDurations;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListCarry;
        readonly List<Matrix4x4> ListSneak;
        readonly List<Matrix4x4> ListPreviousCarry;
        readonly List<Matrix4x4> ListVaultEntry;
        readonly ShieldLegClearance LegClearance;
        ParkourMotion WalkingTraversal;

        public float Blend { get; private set; }

        public WeaponLocomotion(Weapon.HandTypes HandType, string ClipPrefix, CarryArms ArmMask)
        {
            ListSupportChildren = new List<NodeInstance>();
            ListClipSuffix = new List<string> { "Idle", "Walk", "Run", "Sprint", "Air", "Sneak Idle", "Sneak Walk", "Sneak Enter", "Sneak Exit", "Low Vault" };
            ListTracks = new List<int>();
            ListDurations = new List<float>();
            ListBase = new List<Matrix4x4>();
            ListCarry = new List<Matrix4x4>();
            ListSneak = new List<Matrix4x4>();
            ListPreviousCarry = new List<Matrix4x4>();
            ListVaultEntry = new List<Matrix4x4>();
            LegClearance = new ShieldLegClearance();
            this.HandType = HandType;
            this.ClipPrefix = ClipPrefix;
            this.ArmMask = ArmMask;
            if (ArmMask == CarryArms.Left)
            {
                ListClipSuffix.Add("Raised");
            }
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            if (Owner.Animation.BodyModel == null || Seconds <= 0f || !OwnsMovement(Owner))
            {
                Blend = 0f;
                AirBlend = 0f;
                return;
            }
        
            float Target = 0f;
            if (CarriesHeldWeapon(Owner))
            {
                Target = 1f;
            }
        
            Blend += (Target - Blend) * (1f - MathF.Exp(-Seconds * 16f));
            if (Blend < .001f && Target == 0f)
            {
                Blend = 0f;
                AirBlend = 0f;
                return;
            }
        
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (Rig != Armature)
            {
                Rig = Armature;
                ListTracks.Clear();
                ListPreviousCarry.Clear();
                WalkingTraversal = null;
                ListDurations.Clear();
                ArrayArms = new bool[ListNodes.Count];
                RightHand = SeatMotion.Find(ListNodes, "RightHand");
                RightMiddle = SeatMotion.Find(ListNodes, "RightHandMiddle1");
                RightIndex = SeatMotion.Find(ListNodes, "RightHandIndex1");
                RightPinky = SeatMotion.Find(ListNodes, "RightHandPinky1");
                LeftHand = SeatMotion.Find(ListNodes, "LeftHand");
                LeftMiddle = SeatMotion.Find(ListNodes, "LeftHandMiddle1");
                LeftIndex = SeatMotion.Find(ListNodes, "LeftHandIndex1");
                LeftPinky = SeatMotion.Find(ListNodes, "LeftHandPinky1");
                LeftUpper = SeatMotion.Find(ListNodes, "LeftArm");
                LeftLower = SeatMotion.Find(ListNodes, "LeftForeArm");
                ListSupportChildren.Clear();
                foreach (NodeInstance ArmatureNode in ListNodes)
                {
                    if (ArmatureNode == ListNodes[LeftLower] || ArmatureNode == ListNodes[LeftHand])
                    {
                        continue;
                    }
        
                    NodeInstance Parent = ArmatureNode.VisualParent;
                    while (Parent != null)
                    {
                        if (Parent == ListNodes[LeftUpper])
                        {
                            ListSupportChildren.Add(ArmatureNode);
                            break;
                        }
        
                        Parent = Parent.VisualParent;
                    }
                }
        
                List<string> ListNames = new List<string>(Owner.Animation.BodyModel.AnimationNames);
                foreach (string ClipSuffix in ListClipSuffix)
                {
                    ListTracks.Add(ListNames.IndexOf(ClipPrefix + ClipSuffix));
                    ListDurations.Add(Convert.ToSingle(Owner.Animation.BodyModel.AnimationDuration(ClipPrefix + ClipSuffix)));
                }
        
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    string Name = ListNodes[N].Name;
                    ArrayArms[N] = Name.EndsWith("RightShoulder", StringComparison.Ordinal) || Name.EndsWith("RightArm", StringComparison.Ordinal)
                        || Name.EndsWith("RightForeArm", StringComparison.Ordinal) || Name.Contains("RightHand");
                    if (PosesLeftArmOnly())
                    {
                        ArrayArms[N] = false;
                    }
        
                    if (ArmMask != CarryArms.Right)
                    {
                        ArrayArms[N] |= Name.EndsWith("LeftShoulder", StringComparison.Ordinal) || Name.EndsWith("LeftArm", StringComparison.Ordinal)
                            || Name.EndsWith("LeftForeArm", StringComparison.Ordinal) || Name.Contains("LeftHand");
                    }
                }
            }
        
            IdleSeconds += Seconds;
            float AirTarget = 0f;
            if (Owner.Movement.Jumping.Airborne)
            {
                AirTarget = 1f;
            }
        
        
            AirBlend += (AirTarget - AirBlend) * (1f - MathF.Exp(-Seconds * 14f));
            Save(ListBase, ListNodes);
            GroundLocomotion Gait = Owner.Movement.Locomotion;
            float GaitPhase = Gait.Phase;
            float SneakPhase = Owner.Movement.Sneak.Phase;
            if (ArmMask == CarryArms.RightOnLeft)
            {
                // The left arm swings half a stride after the right one.
                GaitPhase = (GaitPhase + .5f) % 1f;
                SneakPhase = (SneakPhase + .5f) % 1f;
            }

            bool WalkingVault = Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive && Owner.Movement.Parkour.AnimationName == "Low Vault";
            if (WalkingVault)
            {
                if (WalkingTraversal != Owner.Movement.Parkour)
                {
                    WalkingTraversal = Owner.Movement.Parkour;
                    ListVaultEntry.Clear();
                    foreach (Matrix4x4 PreviousPose in ListPreviousCarry)
                    {
                        ListVaultEntry.Add(PreviousPose);
                    }
                }
        
                SampleClip(Owner, Armature, 9, Owner.Movement.Parkour.AnimationProgress * ListDurations[9]);
                Save(ListCarry, ListNodes);
                float EntryWeight = SeatMotion.Smooth(Owner.Movement.Parkour.AnimationProgress / .18f);
                if (ListVaultEntry.Count == ListNodes.Count)
                {
                    for (int N = 0; N < ListNodes.Count; N++)
                    {
                        if (ArrayArms[N])
                        {
                            ListCarry[N] = SeatMotion.Blend(ListVaultEntry[N], ListCarry[N], EntryWeight);
                        }
                    }
                }
        
                MixClip(Owner, Armature, ListNodes, 0, IdleSeconds % ListDurations[0], SeatMotion.Smooth((Owner.Movement.Parkour.AnimationProgress - .82f) / .18f));
            }
            else if (Owner.Movement.Sneak.Blend < .15f)
            {
                SampleClip(Owner, Armature, 1, GaitPhase * ListDurations[1]);
                Save(ListCarry, ListNodes);
                MixClip(Owner, Armature, ListNodes, 2, GaitPhase * ListDurations[2], Gait.RunBlend);
                MixClip(Owner, Armature, ListNodes, 3, GaitPhase * ListDurations[3], Gait.SprintBlend);
                MixClip(Owner, Armature, ListNodes, 0, IdleSeconds % ListDurations[0], 1f - Gait.MovingBlend);
                MixClip(Owner, Armature, ListNodes, 4, Owner.Movement.Jumping.FlightSeconds % ListDurations[4], AirBlend);
            }
            else
            {
                Save(ListCarry, ListNodes);
            }
        
            if (Owner.Movement.Sneak.Active && !WalkingVault)
            {
                float MovingWeight = Owner.Movement.Sneak.WalkBlend;
                if (Owner.Movement.Sneak.Blend < 1f)
                {
                    int Track = 8;
                    float Phase = 1f - Owner.Movement.Sneak.Blend;
                    if (SneakMotion.IsCrouched(Owner))
                    {
                        Track = 7;
                        Phase = Owner.Movement.Sneak.Blend;
                    }
        
                    SampleClip(Owner, Armature, Track, Phase * ListDurations[Track]);
                    Save(ListSneak, ListNodes);
                    MovingWeight = 0f;
                }
                else
                {
                    SampleClip(Owner, Armature, 5, IdleSeconds % ListDurations[5]);
                    Save(ListSneak, ListNodes);
                    SampleClip(Owner, Armature, 6, SneakPhase * ListDurations[6]);
                }
        
                float CrouchWeight = SeatMotion.Smooth(Owner.Movement.Sneak.Blend / .15f);
                for (int N = 0; N < ListNodes.Count; N++)
                {
                    if (ArrayArms[N])
                    {
                        Matrix4x4 CrouchPose = SeatMotion.Blend(ListSneak[N], ListNodes[N].LocalMatrix, MovingWeight);
                        if (CrouchWeight == 1f)
                        {
                            ListCarry[N] = CrouchPose;
                        }
                        else
                        {
                            ListCarry[N] = SeatMotion.Blend(ListCarry[N], CrouchPose, CrouchWeight);
                        }
                    }
                }
            }
        
            if (ArmMask == CarryArms.Left)
            {
                MixRaisedShield(Owner, Armature, ListNodes, Seconds, WalkingVault);
            }

            for (int N = 0; N < ListNodes.Count; N++)
            {
                Matrix4x4 Pose = ListBase[N];
                if (ArrayArms[N])
                {
                    Pose = SeatMotion.Blend(Pose, ListCarry[N], Blend);
                }
        
                Armature.SetLocalMatrix(ListNodes[N].Name, Pose);
            }
        
            if (HandType == Weapon.HandTypes.TwoHands)
            {
                PlaceSupportingHand(Armature, ListNodes);
            }
            else if (ArmMask == CarryArms.Left && Owner.Combat.CarriedShieldVisual() != null)
            {
                LegClearance.PoseArm(Owner, Seconds, Blend);
            }

            Save(ListPreviousCarry, ListNodes);
        }

        // The shield comes up when the creature Raises it, and stays up while it walks and strikes.
        private void MixRaisedShield(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, float Seconds, bool WalkingVault)
        {
            float Target = 0f;
            if (Owner.Combat.RaisedShield && Owner.Combat.RaisedShieldSpell == null && !WalkingVault)
            {
                Target = 1f;
            }

            RaiseBlend += (Target - RaiseBlend) * (1f - MathF.Exp(-Seconds * 11f));
            MixClip(Owner, Armature, ListNodes, 10, IdleSeconds % ListDurations[10], RaiseBlend * (1f - AirBlend));
        }

        void PlaceSupportingHand(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes)
        {
            Vector3 Right = ListNodes[RightHand].ModelMatrix.Translation;
            Vector3 RightForward = ListNodes[RightMiddle].ModelMatrix.Translation - Right;
            float Metres = RightForward.Length() / .10987182f;
            RightForward = Vector3.Normalize(RightForward);
            Vector3 RightRadial = ListNodes[RightIndex].ModelMatrix.Translation - ListNodes[RightPinky].ModelMatrix.Translation;
            RightRadial = Vector3.Normalize(RightRadial - RightForward * Vector3.Dot(RightRadial, RightForward));
            Vector3 RightAcross = Vector3.Cross(-RightForward, RightRadial);
            Vector3 Grip = Right + (RightForward * .120f + RightAcross * .026f - RightRadial * .25f) * Metres;
            Matrix4x4 Hand = ListNodes[LeftHand].ModelMatrix;
            Vector3 Forward = Vector3.Normalize(ListNodes[LeftMiddle].ModelMatrix.Translation - Hand.Translation);
            Vector3 Radial = ListNodes[LeftIndex].ModelMatrix.Translation - ListNodes[LeftPinky].ModelMatrix.Translation;
            Radial = Vector3.Normalize(Radial - Forward * Vector3.Dot(Radial, Forward));
            Quaternion Swing = FootPlant.FromTo(Radial, RightRadial);
            Vector3 AlignedForward = Vector3.Transform(Forward, Swing);
            Vector3 DesiredForward = AlignedForward;
            Matrix4x4 Upper = ListNodes[LeftUpper].ModelMatrix;
            Matrix4x4 Lower = ListNodes[LeftLower].ModelMatrix;
            Vector3 Elbow = Lower.Translation;
            Vector3 Wrist = Hand.Translation;
            for (int I = 0; I < 9; I++)
            {
                Vector3 DesiredAcross = Vector3.Cross(-DesiredForward, RightRadial);
                Vector3 Target = Grip - (DesiredForward * .120f - DesiredAcross * .026f) * Metres;
                Target = Vector3.Lerp(Hand.Translation, Target, Blend);
                if (!FootPlant.Solve(Upper.Translation, Lower.Translation, Hand.Translation, Target, out Elbow, out Wrist))
                {
                    return;
                }
        
                Elbow = GuideSupportingElbow(Upper.Translation, Elbow, Wrist, RightRadial);
                if (I < 8)
                {
                    Vector3 Natural = Wrist - Elbow;
                    Natural = Vector3.Normalize(Natural - RightRadial * Vector3.Dot(Natural, RightRadial));
                    DesiredForward = Vector3.Normalize(Vector3.Lerp(DesiredForward, Natural, .55f));
                }
            }
        
            float Roll = MathF.Atan2(Vector3.Dot(RightRadial, Vector3.Cross(AlignedForward, DesiredForward)), Vector3.Dot(AlignedForward, DesiredForward));
            Swing = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(RightRadial, Roll) * Swing);
            PlaceArmJoint(Armature, ListNodes[LeftUpper].Name, Upper, FootPlant.FromTo(Lower.Translation - Upper.Translation, Elbow - Upper.Translation), Upper.Translation);
            PlaceArmJoint(Armature, ListNodes[LeftLower].Name, Lower, FootPlant.FromTo(Hand.Translation - Lower.Translation, Wrist - Elbow), Elbow);
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Hand, out Scale, out Rotation, out Position);
            Rotation = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, Swing, Blend) * Rotation);
            FootPlant.Write(Armature, ListNodes[LeftHand].Name, Scale, Rotation, Wrist);
            foreach (NodeInstance SupportChild in ListSupportChildren)
            {
                Armature.SetLocalMatrix(SupportChild.Name, SupportChild.LocalMatrix);
            }
        }

        // Rotate around the shoulder-to-wrist axis to ease wrist bend without changing either arm segment length.
        Vector3 GuideSupportingElbow(Vector3 Shoulder, Vector3 Elbow, Vector3 Wrist, Vector3 Shaft)
        {
            Vector3 Forearm = Wrist - Elbow;
            float Parallel = Vector3.Dot(Forearm, Shaft);
            float Limit = Forearm.Length() * .40f;
            if (MathF.Abs(Parallel) <= Limit)
            {
                return Elbow;
            }
        
            Vector3 Axis = Vector3.Normalize(Wrist - Shoulder);
            Vector3 Center = Shoulder + Axis * Vector3.Dot(Elbow - Shoulder, Axis);
            Vector3 Offset = Elbow - Center;
            float Radius = Offset.Length();
            Vector3 Along = Shaft - Axis * Vector3.Dot(Shaft, Axis);
            float Projection = Along.Length();
            if (Radius < .0001f || Projection < .0001f)
            {
                return Elbow;
            }
        
            Along /= Projection;
            Vector3 Across = Vector3.Cross(Axis, Along);
            if (Vector3.Dot(Offset, Across) < 0f)
            {
                Across = -Across;
            }
        
            float DesiredParallel = Math.Clamp(Parallel, -Limit, Limit);
            float Cos = Math.Clamp((Vector3.Dot(Wrist - Center, Shaft) - DesiredParallel) / (Radius * Projection), -1f, 1f);
            Vector3 Guided = Along * Cos + Across * MathF.Sqrt(MathF.Max(0f, 1f - Cos * Cos));
            Vector3 Direction = Vector3.Normalize(Vector3.Lerp(Offset / Radius, Guided, Blend));
            return Center + Direction * Radius;
        }

        static void PlaceArmJoint(ArmatureInstance Armature, string Name, Matrix4x4 Source, Quaternion Swing, Vector3 Position)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Previous;
            Matrix4x4.Decompose(Source, out Scale, out Rotation, out Previous);
            FootPlant.Write(Armature, Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }

        // Starts reading this carry's clips in the background when the body holds a weapon it carries.
        internal void PrepareClips(PlayerCharacter Owner)
        {
            if (!CarriesHeldWeapon(Owner))
            {
                return;
            }

            foreach (string ClipSuffix in ListClipSuffix)
            {
                Owner.Animation.BodyModel.PrepareAnimation(ClipPrefix + ClipSuffix);
            }
        }

        // A weapon of this carry's hands shown in the right hand, or in the left one for the second weapon, or, for the shield carry, a shield on the arm.
        bool CarriesHeldWeapon(PlayerCharacter Owner)
        {
            if (Owner.Movement.TraversalEquipment.IsWorn)
            {
                return false;
            }

            if (ArmMask == CarryArms.Left)
            {
                return Owner.Combat.CarriedShieldVisual() != null;
            }

            if (ArmMask == CarryArms.RightOnLeft)
            {
                return Owner.Animation.SecondWeapon.HoldsWeapon();
            }

            Weapon HeldWeapon = Owner.Combat.CurrentWeapon();
            if (HeldWeapon == null || HeldWeapon.HandType != HandType || HeldWeapon.GetShownVisual() == null)
            {
                return false;
            }

            return HeldWeapon.GetShownVisual().IsInRightHand();
        }

        bool OwnsMovement(PlayerCharacter Owner)
        {
            if (Owner.Combat.Incapacitated)
            {
                return false;
            }
        
            if (Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive)
            {
                return Owner.Movement.Parkour.AnimationName == "Low Vault";
            }
        
            if (!JumpMotion.UsesGroundBody(Owner))
            {
                return false;
            }

            if (Owner.Animation.FightOwnsPose || Owner.RealTimeAction.StrikeAnimationPlaying)
            {
                // The shield or the second weapon stays on guard while the other arm strikes or casts. Those clips move the left arm as if it were empty.
                // A creature on the ground leans on that arm.
                return PosesLeftArmOnly() && !Owner.Animation.ProneBody.PropsLeftHand();
            }
        
            if (MovementBody != Owner.Animation.BodyModel)
            {
                MovementBody = Owner.Animation.BodyModel;
                IdleName = CharacterAnimation.FindClip(MovementBody, "Idle");
                WalkName = CharacterAnimation.FindClip(MovementBody, "Walking");
                RunName = CharacterAnimation.FindClip(MovementBody, "Running");
            }
        
            string Name = Owner.Animation.BodyModel.ActiveAnimationName;
            return Name != null && (Name == IdleName || Name == WalkName || Name == RunName || Name.StartsWith("Locomotion ", StringComparison.Ordinal));
        }

        bool PosesLeftArmOnly()
        {
            return ArmMask == CarryArms.Left || ArmMask == CarryArms.RightOnLeft;
        }

        void SampleClip(PlayerCharacter Owner, ArmatureInstance Armature, int Track, float Time)
        {
            Armature.SampleMotionFrame(ListTracks[Track], Time, false);
            if (ArmMask == CarryArms.RightOnLeft)
            {
                Owner.Animation.SecondWeapon.GetMirror().MirrorRightArm();
            }
        }

        void MixClip(PlayerCharacter Owner, ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNodes, int Track, float Time, float Weight)
        {
            if (Weight <= .001f)
            {
                return;
            }
        
            SampleClip(Owner, Armature, Track, Time);
            for (int N = 0; N < ListNodes.Count; N++)
            {
                if (ArrayArms[N])
                {
                    ListCarry[N] = SeatMotion.Blend(ListCarry[N], ListNodes[N].LocalMatrix, Weight);
                }
            }
        }

        static void Save(List<Matrix4x4> ListPose, IReadOnlyList<NodeInstance> ListNodes)
        {
            ListPose.Clear();
            foreach (NodeInstance PoseNode in ListNodes)
            {
                ListPose.Add(PoseNode.LocalMatrix);
            }
        }
    }
}
