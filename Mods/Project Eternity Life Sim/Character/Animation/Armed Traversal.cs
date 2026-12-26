using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using XnaMatrix = Microsoft.Xna.Framework.Matrix;
using XnaVector = Microsoft.Xna.Framework.Vector3;
using XnaQuaternion = Microsoft.Xna.Framework.Quaternion;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum TraversalEquipmentPhases { Idle, Stowing, Stowed, Drawing }

    public sealed class ArmedTraversal
    {
        private enum EquipmentKinds { Weapon, SecondWeapon, Shield }

        private const float GroundStowSeconds = .65f;

        public TraversalEquipmentPhases Phase { get; private set; }
        public float Progress { get; private set; }
        public bool Preparing
        {
            get
            {
                return Phase == TraversalEquipmentPhases.Stowing;
            }
        }
        public bool Stored { get; private set; }
        // On the back until Draw, with the hands free. A climb leaves it there.
        public bool IsWorn
        {
            get
            {
                return StaysOnBack && Stored;
            }
        }
        bool StaysOnBack;
        Weapon HeldWeapon;
        WeaponVisual Shield;
        WeaponVisual MainVisual;
        // The weapon in the left hand, which goes to the back at the same time as the main one. Null for none.
        WeaponVisual SecondVisual;
        GltfModel Body;
        NodeInstance Spine;
        bool[] ArrayArms;
        int StowTrack;
        int DrawTrack;
        float StowDuration;
        float DrawDuration;
        float PrepareSeconds;
        XnaMatrix WeaponOffset;
        XnaMatrix SecondWeaponOffset;
        XnaMatrix ShieldOffset;
        XnaMatrix WeaponSocket;
        XnaMatrix SecondWeaponSocket;
        XnaMatrix ShieldSocket;
        readonly List<Matrix4x4> ListBase;
        readonly List<Matrix4x4> ListEntry;
        readonly List<Matrix4x4> ListReadyBody;

        public ArmedTraversal()
        {
            ListBase = new List<Matrix4x4>();
            ListEntry = new List<Matrix4x4>();
            ListReadyBody = new List<Matrix4x4>();
        }


        // Starts reading the stow and draw clips of the held weapon in the background.
        internal void PrepareClips(PlayerCharacter Owner)
        {
            Weapon Equipped = Owner.Combat.CurrentWeapon();
            if (!IsStowable(Equipped))
            {
                return;
            }

            string Prefix = GetClipPrefix(Equipped, Owner.Combat.CarriedShieldVisual());
            Owner.Animation.BodyModel.PrepareAnimation(Prefix + "Traversal Stow");
            Owner.Animation.BodyModel.PrepareAnimation(Prefix + "Traversal Draw");
        }

        // A one- or two-handed weapon shown in the right hand, which the body stows to climb and draws again after.
        static bool IsStowable(Weapon Equipped)
        {
            if (Equipped == null || Equipped.GetShownVisual() == null)
            {
                return false;
            }

            if (Equipped.HandType != Weapon.HandTypes.OneHand && Equipped.HandType != Weapon.HandTypes.TwoHands)
            {
                return false;
            }

            return Equipped.GetShownVisual().IsInRightHand();
        }

        static string GetClipPrefix(Weapon Equipped, WeaponVisual Shield)
        {
            if (Shield != null)
            {
                return "Shield ";
            }

            if (Equipped.HandType == Weapon.HandTypes.TwoHands)
            {
                return "Two Handed ";
            }

            return "One Handed ";
        }

        public void Begin(PlayerCharacter Owner)
        {
            if (IsWorn)
            {
                return;
            }

            Reset();
            ParkourMotion Motion = Owner.Movement.Parkour;
            if (Motion.AnimationName == "Low Vault" || !TakeEquipment(Owner))
            {
                return;
            }

            PrepareSeconds = GroundStowSeconds;
            if (Motion.Kind == Traversal.LedgeClimb)
            {
                PrepareSeconds = .75f;
            }
            if (Motion.WallCatch)
            {
                PrepareSeconds = .12f;
            }
        
            Phase = TraversalEquipmentPhases.Stowing;
        }

        // Puts the held weapon on the back and keeps it there until Draw. Called each frame: it moves for that many seconds of the way.
        public void Wear(PlayerCharacter Owner, float Seconds)
        {
            if (Phase == TraversalEquipmentPhases.Idle)
            {
                bool IsClimbing = Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive;
                if (IsClimbing || Owner.Combat.Incapacitated || !TakeEquipment(Owner))
                {
                    return;
                }

                PrepareSeconds = GroundStowSeconds;
                StaysOnBack = true;
                Phase = TraversalEquipmentPhases.Stowing;
            }

            if (StaysOnBack)
            {
                Prepare(Owner, Seconds);
            }
        }

        // Takes back in hand a weapon that Wear put on the back.
        public void Draw(PlayerCharacter Owner)
        {
            if (StaysOnBack)
            {
                StaysOnBack = false;
                End(Owner);
            }
        }

        // Remembers what the body holds and how it stands. False when it holds nothing that goes on the back.
        bool TakeEquipment(PlayerCharacter Owner)
        {
            Weapon Equipped = Owner.Combat.CurrentWeapon();
            if (Owner.Animation.BodyModel == null || !IsStowable(Equipped))
            {
                return false;
            }
        
            HeldWeapon = Equipped;
            MainVisual = Equipped.GetShownVisual();
            SecondVisual = Owner.Animation.SecondWeapon.GetVisual();
            Shield = Owner.Combat.CarriedShieldVisual();
            Body = Owner.Animation.BodyModel;
            string Prefix = GetClipPrefix(Equipped, Shield);
            List<string> ListNames = new List<string>(Body.AnimationNames);
            StowTrack = ListNames.IndexOf(Prefix + "Traversal Stow");
            DrawTrack = ListNames.IndexOf(Prefix + "Traversal Draw");
            if (StowTrack < 0 || DrawTrack < 0)
            {
                Reset();
                return false;
            }
        
            StowDuration = Convert.ToSingle(Body.AnimationDuration(Prefix + "Traversal Stow"));
            DrawDuration = Convert.ToSingle(Body.AnimationDuration(Prefix + "Traversal Draw"));
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            Spine = ListNodes[SeatMotion.Find(ListNodes, "Spine2")];
            ArrayArms = new bool[ListNodes.Count];
            ListEntry.Clear();
            for (int N = 0; N < ListNodes.Count; N++)
            {
                string Name = ListNodes[N].Name;
                ArrayArms[N] = IsArm(Name, "Right");
                if (Shield != null || SecondVisual != null || Equipped.HandType == Weapon.HandTypes.TwoHands)
                {
                    ArrayArms[N] |= IsArm(Name, "Left");
                }
        
                ListEntry.Add(ListNodes[N].LocalMatrix);
            }
        
            SavePose();
            Body.Armature.SampleMotionFrame(ListNames.IndexOf(CharacterAnimation.FindClip(Body, "Idle")), 0f, false);
            ListReadyBody.Clear();
            foreach (NodeInstance ReadyPoseNode in ListNodes)
            {
                ListReadyBody.Add(ReadyPoseNode.LocalMatrix);
            }
        
            RestorePose();
            return true;
        }

        public bool Prepare(PlayerCharacter Owner, float Seconds)
        {
            CheckEquipment(Owner);
            if (!Preparing)
            {
                return true;
            }
        
            Progress = MathF.Min(1f, Progress + Seconds / PrepareSeconds);
            if (!Stored && Progress >= .60f)
            {
                SavePose();
                SampleArms(Owner, StowTrack, StowDuration * .60f);
                XnaMatrix Inverse = XnaMatrix.Invert(SpineWorld());
                WeaponOffset = HeldWeapon.GetShownVisual().AttachmentWorld(Body, XnaMatrix.Identity) * Inverse;
                WeaponSocket = Socket(HeldWeapon.GetShownVisual(), EquipmentKinds.Weapon) * Inverse;
                if (SecondVisual != null)
                {
                    SecondWeaponOffset = SecondVisual.AttachmentWorld(Body, XnaMatrix.Identity) * Inverse;
                    SecondWeaponSocket = Socket(SecondVisual, EquipmentKinds.SecondWeapon) * Inverse;
                }

                if (Shield != null)
                {
                    ShieldOffset = Shield.AttachmentWorld(Body, XnaMatrix.Identity) * Inverse;
                    ShieldSocket = Socket(Shield, EquipmentKinds.Shield) * Inverse;
                }
        
                RestorePose();
                Stored = true;
            }
        
            if (Progress < 1f)
            {
                return false;
            }
        
            Phase = TraversalEquipmentPhases.Stowed;
            return true;
        }

        public void End(PlayerCharacter Owner)
        {
            CheckEquipment(Owner);
            if (Phase == TraversalEquipmentPhases.Idle || StaysOnBack)
            {
                return;
            }
        
            ListEntry.Clear();
            foreach (NodeInstance EntryPoseNode in Body.Armature.LogicalNodes)
            {
                ListEntry.Add(EntryPoseNode.LocalMatrix);
            }
        
            Progress = 1f - Progress;
            Phase = TraversalEquipmentPhases.Drawing;
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            CheckEquipment(Owner);
            if (Phase == TraversalEquipmentPhases.Idle || Phase == TraversalEquipmentPhases.Stowed)
            {
                return;
            }
        
            int Track = StowTrack;
            float Time = Progress * StowDuration;
            float Weight = 1f;
            if (Phase == TraversalEquipmentPhases.Drawing)
            {
                Progress = MathF.Min(1f, Progress + Seconds / .65f);
                if (Progress >= .40f)
                {
                    Stored = false;
                }
        
                Track = DrawTrack;
                Time = Progress * DrawDuration;
                Weight = 1f - SeatMotion.Smooth((Progress - .80f) / .20f);
            }
        
            SavePose();
            SampleArms(Owner, Track, Time);
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                if (!ArrayArms[N])
                {
                    continue;
                }
        
                Matrix4x4 Pose = ListNodes[N].LocalMatrix;
                if (Preparing)
                {
                    Pose = SeatMotion.Blend(ListEntry[N], Pose, SeatMotion.Smooth(Progress / .18f));
                }
                else
                {
                    Pose = SeatMotion.Blend(ListEntry[N], Pose, SeatMotion.Smooth(Progress / .18f));
                    Pose = SeatMotion.Blend(ListBase[N], Pose, Weight);
                }
        
                Body.Armature.SetLocalMatrix(ListNodes[N].Name, Pose);
            }
        
            if (Phase == TraversalEquipmentPhases.Drawing && Progress >= 1f)
            {
                Reset();
            }
        }

        public void PosePreparationBody(PlayerCharacter Owner)
        {
            if (!Preparing || Owner.Movement.Parkour.WallCatch)
            {
                return;
            }
        
            float Weight = SeatMotion.Smooth((Progress - .65f) / .35f);
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Matrix4x4 Ready = SeatMotion.Blend(ListEntry[N], ListReadyBody[N], SeatMotion.Smooth(Progress / .25f));
                Body.Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(Ready, ListNodes[N].LocalMatrix, Weight));
            }
        }

        public XnaMatrix AttachmentWorld(PlayerCharacter Owner, WeaponVisual Visual, XnaMatrix World)
        {
            CheckEquipment(Owner);
            if (Stored)
            {
                float StowProgress = Progress;
                if (Phase == TraversalEquipmentPhases.Drawing)
                {
                    StowProgress = 1f - Progress;
                }
        
                float Weight = SeatMotion.Smooth((StowProgress - .60f) / .28f);
                if (Visual == HeldWeapon.GetShownVisual())
                {
                    return BlendAttachment(WeaponOffset, WeaponSocket, Weight) * SpineWorld() * World;
                }
        
                if (Visual == SecondVisual)
                {
                    return BlendAttachment(SecondWeaponOffset, SecondWeaponSocket, Weight) * SpineWorld() * World;
                }

                if (Visual == Shield)
                {
                    return BlendAttachment(ShieldOffset, ShieldSocket, Weight) * SpineWorld() * World;
                }
            }
        
            return Visual.AttachmentWorld(Owner.Animation.BodyModel, World);
        }

        XnaMatrix Socket(WeaponVisual Visual, EquipmentKinds StowedKind)
        {
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            Vector3 Center = Spine.ModelMatrix.Translation;
            Vector3 Up = Vector3.Normalize(Center - ListNodes[SeatMotion.Find(ListNodes, "Hips")].ModelMatrix.Translation);
            Vector3 Right = Vector3.Normalize(ListNodes[SeatMotion.Find(ListNodes, "RightShoulder")].ModelMatrix.Translation - ListNodes[SeatMotion.Find(ListNodes, "LeftShoulder")].ModelMatrix.Translation);
            Vector3 Back = Vector3.Normalize(Vector3.Cross(Right, Up));
            string Side = "Right";
            if (StowedKind != EquipmentKinds.Weapon)
            {
                Side = "Left";
            }
        
            Vector3 Hand = ListNodes[SeatMotion.Find(ListNodes, Side + "Hand")].ModelMatrix.Translation;
            Vector3 Forward = ListNodes[SeatMotion.Find(ListNodes, Side + "HandMiddle1")].ModelMatrix.Translation - Hand;
            float Metres = Forward.Length() / .10987182f;
            Forward = Vector3.Normalize(Forward);
            Vector3 Radial = ListNodes[SeatMotion.Find(ListNodes, Side + "HandIndex1")].ModelMatrix.Translation - ListNodes[SeatMotion.Find(ListNodes, Side + "HandPinky1")].ModelMatrix.Translation;
            Radial = Vector3.Normalize(Radial - Forward * Vector3.Dot(Radial, Forward));
            Vector3 Across = Vector3.Cross(-Forward, Radial);
            float PalmOffset = .026f;
            Vector3 Target = Center + (Right * .14f + Back * .23f + Up * .10f) * Metres;
            Vector3 Direction = -Up;
            XnaVector Axis = XnaVector.UnitY;
            if (HeldWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                Target = Center + (Right * .16f + Back * .23f - Up * .10f) * Metres;
                Direction = Up;
            }
        
            if (StowedKind == EquipmentKinds.SecondWeapon)
            {
                PalmOffset = -.026f;
                Target = Center + (-Right * .14f + Back * .23f + Up * .10f) * Metres;
            }
            else if (StowedKind == EquipmentKinds.Shield)
            {
                PalmOffset = -.026f;
                Target = Center + (-Right * .10f + Back * .30f - Up * .15f) * Metres;
                Direction = Back;
                Axis = XnaVector.UnitZ;
            }
        
            Vector3 Contact = Hand + (Forward * .120f + Across * PalmOffset) * Metres;
            XnaMatrix Source = Visual.AttachmentWorld(Body, XnaMatrix.Identity);
            XnaVector CurrentDirection = XnaVector.Normalize(XnaVector.TransformNormal(Axis, Source));
            Quaternion Swing = FootPlant.FromTo(new Vector3(CurrentDirection.X, CurrentDirection.Y, CurrentDirection.Z), Direction);
            XnaMatrix Rotation = XnaMatrix.CreateFromQuaternion(new XnaQuaternion(Swing.X, Swing.Y, Swing.Z, Swing.W));
            XnaVector Grip = new XnaVector(Contact.X, Contact.Y, Contact.Z);
            XnaVector Position = XnaVector.TransformNormal(Source.Translation - Grip, Rotation) + new XnaVector(Target.X, Target.Y, Target.Z);
            Source *= Rotation;
            Source.Translation = Position;
            return Source;
        }

        static XnaMatrix BlendAttachment(XnaMatrix From, XnaMatrix To, float Weight)
        {
            XnaVector FromScale;
            XnaVector FromPosition;
            XnaQuaternion FromRotation;
            XnaVector ToScale;
            XnaVector ToPosition;
            XnaQuaternion ToRotation;
            From.Decompose(out FromScale, out FromRotation, out FromPosition);
            To.Decompose(out ToScale, out ToRotation, out ToPosition);
            return XnaMatrix.CreateScale(FromScale) * XnaMatrix.CreateFromQuaternion(XnaQuaternion.Slerp(FromRotation, ToRotation, Weight)) * XnaMatrix.CreateTranslation(XnaVector.Lerp(FromPosition,
                ToPosition, Weight));
        }

        void CheckEquipment(PlayerCharacter Owner)
        {
            if (Phase == TraversalEquipmentPhases.Idle)
            {
                return;
            }
        
            if (Owner.Combat.Incapacitated || Owner.Animation.BodyModel != Body || Owner.Combat.CurrentWeapon() != HeldWeapon || HeldWeapon.GetShownVisual() != MainVisual
                || Owner.Animation.SecondWeapon.GetVisual() != SecondVisual || Owner.Combat.CarriedShieldVisual() != Shield)
            {
                Reset();
                return;
            }
        
            if (Phase == TraversalEquipmentPhases.Drawing && (!JumpMotion.UsesGroundBody(Owner) || Owner.RealTimeAction.StrikeAnimationPlaying))
            {
                Reset();
            }
        }

        void Reset()
        {
            Phase = TraversalEquipmentPhases.Idle;
            StaysOnBack = false;
            Stored = false;
            Progress = 0f;
            HeldWeapon = null;
            MainVisual = null;
            SecondVisual = null;
            Shield = null;
            Body = null;
        }

        XnaMatrix SpineWorld()
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Spine.ModelMatrix, out Scale, out Rotation, out Position);
            return XnaMatrix.CreateFromQuaternion(new XnaQuaternion(Rotation.X, Rotation.Y, Rotation.Z, Rotation.W)) * XnaMatrix.CreateTranslation(Position.X, Position.Y, Position.Z);
        }

        void SavePose()
        {
            ListBase.Clear();
            foreach (NodeInstance BasePoseNode in Body.Armature.LogicalNodes)
            {
                ListBase.Add(BasePoseNode.LocalMatrix);
            }
        }

        void RestorePose()
        {
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Body.Armature.SetLocalMatrix(ListNodes[N].Name, ListBase[N]);
            }
        }

        void SampleArms(PlayerCharacter Owner, int Track, float Seconds)
        {
            Body.Armature.SampleMotionFrame(Track, Seconds, false);
            if (SecondVisual != null)
            {
                Owner.Animation.SecondWeapon.GetMirror().MirrorRightArm();
            }

            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                if (!ArrayArms[N])
                {
                    Body.Armature.SetLocalMatrix(ListNodes[N].Name, ListBase[N]);
                }
            }
        }

        static bool IsArm(string Name, string Side)
        {
            return Name.EndsWith(Side + "Shoulder", StringComparison.Ordinal) || Name.EndsWith(Side + "Arm", StringComparison.Ordinal) || Name.EndsWith(Side + "ForeArm", StringComparison.Ordinal)
                || Name.Contains(Side + "Hand");
        }
    }
}
