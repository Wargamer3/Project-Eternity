using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The left hand of a body that holds a weapon in each. The clips hold theirs in the right one, so the left arm carries the second weapon as their mirror image, and the whole
    // body takes that image to strike with it.
    public sealed class SecondWeaponMotion
    {
        private const string CarryClipPrefix = "One Handed ";

        private readonly PlayerCharacter Owner;
        private readonly WeaponLocomotion Carry;
        public readonly HangingWeaponMotion HangingWeapon;
        // The weapon the left hand had when the body was last posed, null for none. It stays there until a Strike ends, even when the weapon in the right hand is thrown and this
        // one becomes the main weapon.
        private Weapon HeldWeapon;
        // A Strike, a reload or a catch plays, and the hands keep what they had when it began.
        private bool KeepsWeapons;
        private bool UsesLeftHand;
        private MirroredRig Mirror;
        // The bones of the left fingers, and their places when they are closed on a weapon.
        private readonly List<int> ListFinger;
        private readonly List<Matrix4x4> ListFingerGrip;

        public SecondWeaponMotion(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            Carry = new WeaponLocomotion(Weapon.HandTypes.OneHand, CarryClipPrefix, CarryArms.RightOnLeft);
            HangingWeapon = new HangingWeaponMotion(Owner, true);
            ListFinger = new List<int>();
            ListFingerGrip = new List<Matrix4x4>();
        }

        public bool HoldsWeapon()
        {
            return HeldWeapon != null;
        }

        public bool IsHolding(Weapon ShownWeapon)
        {
            return HeldWeapon != null && HeldWeapon == ShownWeapon;
        }

        // The look of the second weapon in the left hand, null when that hand has none.
        public WeaponVisual GetVisual()
        {
            if (HeldWeapon == null)
            {
                return null;
            }

            return HeldWeapon.GetShownVisual().GetLeftHandVisual();
        }

        // The left hand takes what the character holds now.
        public void UpdateWeapon()
        {
            HeldWeapon = null;
            if (HasWeaponInEachHand())
            {
                HeldWeapon = Owner.Combat.OtherWeapon;
            }
        }

        // The body starts to use a weapon, with the hand that holds it.
        public void BeginMotion(Weapon UsedWeapon)
        {
            KeepsWeapons = true;
            UsesLeftHand = IsHolding(UsedWeapon);
        }

        public void EndMotion()
        {
            KeepsWeapons = false;
            UsesLeftHand = false;
        }

        public bool PosesMirroredClip()
        {
            return UsesLeftHand && Owner.Animation.CombatClipOwnsPose;
        }

        // After the clip posed the body. The left arm is the one that doesn't strike there, until the whole body takes the mirror image.
        public void PoseBody(float Seconds)
        {
            if (!KeepsWeapons || !Owner.Animation.CombatClipOwnsPose)
            {
                UpdateWeapon();
            }

            Carry.PoseBody(Owner, Seconds);
            if (HeldWeapon != null && Owner.Movement.TraversalEquipment.Phase == TraversalEquipmentPhases.Idle)
            {
                CloseLeftHand();
            }

            // Until its clip is read, the body keeps a pose that is already mirrored.
            if (PosesMirroredClip() && Owner.Animation.BodyModel.HasReadAnimation(Owner.Animation.BodyModel.ActiveAnimationName))
            {
                GetMirror().MirrorBody();
            }
        }

        public MirroredRig GetMirror()
        {
            if (Mirror == null || Mirror.Armature != Owner.Animation.BodyModel.Armature)
            {
                Mirror = new MirroredRig(Owner.Animation.BodyModel.Armature);
                ReadFingerGrip();
            }

            return Mirror;
        }

        private bool HasWeaponInEachHand()
        {
            Weapon MainWeapon = Owner.Combat.CurrentWeapon();
            return MainWeapon != Owner.Combat.OtherWeapon && TakesRightHandOnly(Owner.Combat.OtherWeapon) && TakesRightHandOnly(MainWeapon)
                && !IsSameWeapon(MainWeapon, Owner.Combat.OtherWeapon) && Owner.Combat.CarriedShieldVisual() == null;
        }

        // A stat block prints the weapon that a creature strikes and throws with twice.
        private static bool IsSameWeapon(Weapon MainWeapon, Weapon OtherWeapon)
        {
            return MainWeapon.HasPrintedAttackBonus && MainWeapon.WeaponType != OtherWeapon.WeaponType
                && MainWeapon.Name.Equals(OtherWeapon.Name, StringComparison.OrdinalIgnoreCase);
        }

        private bool TakesRightHandOnly(Weapon CarriedWeapon)
        {
            if (!Owner.Combat.IsHoldingWeapon(CarriedWeapon) || CarriedWeapon.HandType != Weapon.HandTypes.OneHand || RangedStrikeMotion.TakesBothHands(CarriedWeapon))
            {
                return false;
            }

            WeaponVisual Visual = CarriedWeapon.GetShownVisual();
            return Visual != null && Visual.IsInRightHand() && !Visual.TakesBothHands;
        }

        // The clips leave open the hand that doesn't strike.
        private void CloseLeftHand()
        {
            ArmatureInstance Armature = GetMirror().Armature;
            for (int F = 0; F < ListFinger.Count; F++)
            {
                Armature.SetLocalMatrix(Armature.LogicalNodes[ListFinger[F]].Name, ListFingerGrip[F]);
            }
        }

        private void ReadFingerGrip()
        {
            ArmatureInstance Armature = Mirror.Armature;
            IReadOnlyList<NodeInstance> ListBone = Armature.LogicalNodes;
            List<Matrix4x4> ListPreviousPose = new List<Matrix4x4>();
            ListFinger.Clear();
            ListFingerGrip.Clear();
            for (int B = 0; B < ListBone.Count; B++)
            {
                ListPreviousPose.Add(ListBone[B].LocalMatrix);
                if (ListBone[B].Name.Contains("LeftHand") && !ListBone[B].Name.EndsWith("LeftHand", StringComparison.Ordinal))
                {
                    ListFinger.Add(B);
                }
            }

            List<string> ListClipName = new List<string>(Owner.Animation.BodyModel.AnimationNames);
            Armature.SampleMotionFrame(ListClipName.IndexOf(CarryClipPrefix + "Idle"), 0f, false);
            Mirror.MirrorRightArm();
            foreach (int Finger in ListFinger)
            {
                ListFingerGrip.Add(ListBone[Finger].LocalMatrix);
            }

            for (int B = 0; B < ListBone.Count; B++)
            {
                Armature.SetLocalMatrix(ListBone[B].Name, ListPreviousPose[B]);
            }
        }
    }
}
