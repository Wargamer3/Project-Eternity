using System;
using System.Collections.Generic;
using System.Numerics;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Closes the hands of a body on the weapons they hold, whatever its animation does with the fingers.
    public sealed class WeaponGripMotion
    {
        // How fast a hand closes and opens.
        private const float ClosingRate = 18f;
        // The hand that helps closes on a handle this close to where it would hold it, and leaves one that is farther than the second. In meters.
        private const float HoldingDistance = .045f;
        private const float LeavingDistance = .09f;
        // A handle that goes the way of the fingers isn't held.
        private const float LargestSlope = .75f;

        // In a fight, the hand that helps comes back to a handle this close, and leaves it alone past the second.
        private const float JoiningDistance = .13f;
        private const float PartingDistance = .19f;

        private readonly PlayerCharacter Owner;
        public readonly SupportingHand SupportingHand;
        private readonly List<Weapon> ListHeldWeapon;
        // The last body whose hands were posed.
        private LifeSimModel PosedBody;
        private float LeftShare;
        private float RightShare;
        // How much the left arm goes to the handle that both hands hold.
        private float JoinedShare;

        public WeaponGripMotion(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            SupportingHand = new SupportingHand();
            ListHeldWeapon = new List<Weapon>();
        }

        // After everything that moves the arms.
        public void PoseBody(float Seconds)
        {
            LifeSimModel Body = Owner.Animation.BodyModel;
            HandleHand LeftHand = Body.GetHandleHand(true);
            HandleHand RightHand = Body.GetHandleHand(false);
            if (!LeftHand.HasFingers() || !RightHand.HasFingers())
            {
                return;
            }

            float Eased = 1f - MathF.Exp(-Seconds * ClosingRate);
            if (PosedBody != Body)
            {
                PosedBody = Body;
                Eased = 1f;
            }

            float LeftTarget = 0f;
            float RightTarget = 0f;
            if (Owner.Movement.TraversalEquipment.Phase == TraversalEquipmentPhases.Idle)
            {
                Owner.Animation.CopyShownWeapons(ListHeldWeapon, Owner.Combat.CarriedShieldVisual());
                foreach (Weapon HeldWeapon in ListHeldWeapon)
                {
                    WeaponVisual Visual = Owner.Animation.GetHeldVisual(HeldWeapon);
                    if (!Visual.HasHandle() || !Visual.HasReadModel(Body.GetRenderResources()))
                    {
                        continue;
                    }

                    if (Visual.IsInLeftHand())
                    {
                        LeftTarget = Hold(LeftHand, Body, Visual);
                        continue;
                    }

                    RightTarget = Hold(RightHand, Body, Visual);
                    if (ListHeldWeapon.Count == 1 && Owner.Combat.CarriedShieldVisual() == null)
                    {
                        if (HeldWeapon.HandType == Weapon.HandTypes.TwoHands && HeldWeapon.WeaponType != Weapon.WeaponTypes.Range)
                        {
                            float JoinedTarget = 1f - SeatMotion.Smooth((GetDistance(LeftHand, Body, Visual) - JoiningDistance) / (PartingDistance - JoiningDistance));
                            JoinedShare += (JoinedTarget - JoinedShare) * Eased;
                            // The carry already brought it there.
                            if (Owner.Animation.FightOwnsPose)
                            {
                                SupportingHand.Hold(Body, Visual, float.MaxValue, JoinedShare);
                            }
                        }

                        LeftTarget = Hold(LeftHand, Body, Visual);
                    }
                }
            }

            LeftShare += (LeftTarget - LeftShare) * Eased;
            RightShare += (RightTarget - RightShare) * Eased;
            LeftHand.CloseFingers(LeftShare);
            RightHand.CloseFingers(RightShare);
        }

        // Finds how the hand closes on the weapon where it is. Returns how much it does, 0 for a hand that is away from it.
        private static float Hold(HandleHand HoldingHand, LifeSimModel Body, WeaponVisual Visual)
        {
            Xna.Matrix World = Visual.AttachmentWorld(Body, Xna.Matrix.Identity);
            Vector3 Origin = new Vector3(World.Translation.X, World.Translation.Y, World.Translation.Z);
            Vector3 Along = Vector3.Normalize(new Vector3(World.Up.X, World.Up.Y, World.Up.Z));
            float Height = Vector3.Dot(HoldingHand.GetHandlePlace(0f) - Origin, Along) / Visual.Scale;
            WeaponHandle Handle = Visual.GetHandle(Body.GetRenderResources());
            if (Height < Handle.Lowest || Height > Handle.Highest || MathF.Abs(Vector3.Dot(Along, HoldingHand.GetForward())) > LargestSlope)
            {
                return 0f;
            }

            float Distance = GetDistance(HoldingHand, Body, Visual);
            if (Distance >= LeavingDistance)
            {
                return 0f;
            }

            HoldingHand.FindClosedFingers(Origin + Along * (Height * Visual.Scale), Along, Visual.GetHandleRadius(Body, Height));
            return 1f - SeatMotion.Smooth((Distance - HoldingDistance) / (LeavingDistance - HoldingDistance));
        }

        // From where the hand would hold a handle to the line of the weapon, in meters.
        private static float GetDistance(HandleHand HoldingHand, LifeSimModel Body, WeaponVisual Visual)
        {
            Xna.Matrix World = Visual.AttachmentWorld(Body, Xna.Matrix.Identity);
            Vector3 Origin = new Vector3(World.Translation.X, World.Translation.Y, World.Translation.Z);
            Vector3 Along = Vector3.Normalize(new Vector3(World.Up.X, World.Up.Y, World.Up.Z));
            float Height = Vector3.Dot(HoldingHand.GetHandlePlace(0f) - Origin, Along) / Visual.Scale;
            Vector3 Apart = HoldingHand.GetHandlePlace(Visual.GetHandleRadius(Body, Height)) - Origin;
            return (Apart - Along * Vector3.Dot(Apart, Along)).Length() / HoldingHand.GetMeterLength();
        }
    }
}
