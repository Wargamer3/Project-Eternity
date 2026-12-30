using System.Collections.Generic;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a body that runs into a wall stops itself with, by what its hands hold: a free palm, the face of its shield, or the forearm of a hand that keeps its weapon.
    public sealed class WallSupport
    {
        public enum Parts { Palm, Shield, Forearm }

        // The box around the shield, in its own space.
        public static readonly Xna.BoundingBox ShieldBounds = new Xna.BoundingBox(new Xna.Vector3(-.25f, -.51f, .04f), new Xna.Vector3(.4f, .45f, .2f));

        private static readonly Dictionary<Parts, WallSupport> DicSupportByPart = new Dictionary<Parts, WallSupport>
        {
            { Parts.Palm, new WallSupport(Parts.Palm, 6f, 0f, .12f, 0f, 1f, 1.05f) },
            { Parts.Shield, new WallSupport(Parts.Shield, 24f, 17f, .4f, -3.5f, .6f, -1f) },
            { Parts.Forearm, new WallSupport(Parts.Forearm, 9f, 10.5f, .2f, -1.5f, 1f, .6f) },
        };

        public readonly Parts Part;
        // How much farther than the body the wall is met, and how close the middle of the body gets to it. In units of the map.
        public readonly float ReachUnits;
        public readonly float StopUnits;
        // It stops after that long even when it isn't that close.
        public readonly float BrakeSeconds;
        // Where it touches the wall: over the shoulders, and how much of the way from the middle of the body to the shoulder.
        public readonly float OverShouldersUnits;
        public readonly float SideShare;
        // How much closer to the wall the hips lean. Less than nothing for a body that stays behind what it holds.
        public readonly float LeanUnits;

        private WallSupport(Parts Part, float ReachUnits, float StopUnits, float BrakeSeconds, float OverShouldersUnits, float SideShare, float LeanUnits)
        {
            this.Part = Part;
            this.ReachUnits = ReachUnits;
            this.StopUnits = StopUnits;
            this.BrakeSeconds = BrakeSeconds;
            this.OverShouldersUnits = OverShouldersUnits;
            this.SideShare = SideShare;
            this.LeanUnits = LeanUnits;
        }

        // That of a body with nothing in its hands.
        public static WallSupport GetFree()
        {
            return DicSupportByPart[Parts.Palm];
        }

        public static WallSupport Get(PlayerCharacter Owner)
        {
            Parts Part = Parts.Palm;
            if (Owner.Movement.TraversalEquipment.Phase != TraversalEquipmentPhases.Idle)
            {
                // It wears what it had in its hands.
                return DicSupportByPart[Part];
            }

            if (Owner.Combat.CarriedShieldVisual() != null)
            {
                Part = Parts.Shield;
            }
            else if (Owner.Animation.SecondWeapon.HoldsWeapon())
            {
                Part = Parts.Forearm;
            }

            return DicSupportByPart[Part];
        }

        // A sling, which hangs from the hand and has no blade to raise.
        public static bool IsHanging(PlayerCharacter Owner, bool IsLeftHand)
        {
            return !IsLeftHand && Owner.Combat.CurrentWeapon().HangsFromHand();
        }

        // The look of what the hand holds, null when nothing shows there.
        public static WeaponVisual GetHeldVisual(PlayerCharacter Owner, bool IsLeftHand)
        {
            if (Owner.Movement.TraversalEquipment.Phase != TraversalEquipmentPhases.Idle)
            {
                return null;
            }

            if (IsLeftHand && Owner.Animation.SecondWeapon.HoldsWeapon())
            {
                return Owner.Animation.SecondWeapon.GetVisual();
            }

            Weapon MainWeapon = Owner.Combat.CurrentWeapon();
            if (MainWeapon == null)
            {
                return null;
            }

            WeaponVisual Visual = MainWeapon.GetShownVisual();
            if (Visual == null || Visual.IsWorn() || Visual.IsInRightHand() == IsLeftHand)
            {
                return null;
            }

            return Visual;
        }
    }
}
