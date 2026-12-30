using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using Xna = Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the hands hold stays out of a wall the body faces: a weapon tilts up as much as it has to, and a shield turns to the side of the body.
    public sealed class WallClearance
    {
        // How far ahead of the body a wall can be in the way of a long weapon, in units of the map.
        private const float LongestReach = 52f;
        private const float ChestShare = .62f;
        private const float BodyUnits = 35.42f;
        // How far from the wall it stays, and how long before it is there it starts to move.
        private const float MarginUnits = .5f;
        private const float LeadSeconds = .1f;
        private const float EaseRate = 14f;
        private const float LeastShare = .002f;
        private const int CheckedShares = 10;
        // How far what hangs from a hand swings, and how much of the length of an arm a hand is pulled back at most.
        private const float SwingUnits = 4.5f;
        private const float LongestPull = .6f;
        // The other hand on a weapon lets go of it once the weapon came that much closer to the body, in lengths of an arm, and how fast it does.
        private const float LettingGoStart = .04f;
        private const float LettingGoEnd = .2f;
        private const float LettingGoRate = 11f;
        // It goes around the belly on its way down.
        private const float LettingGoArc = .16f;
        private const float RelaxedFingers = .6f;

        private readonly List<Vector3> ListCorner;
        // How much each arm has moved away from the wall, from 0 to 1, the left one first.
        private readonly float[] ArrayShare;
        // From 0, the other hand holds the weapon, to 1, it has left it.
        private float LettingGo;
        private ArmRig Rig;
        private bool HasWall;
        // It will stop itself on the wall: its shield stays in front of it for that.
        private bool IsRunningIntoWall;
        // In the space the body is drawn in, without the shift of its chunk.
        private Vector3 WallPoint;
        private Vector3 WallNormal;

        public WallClearance()
        {
            ListCorner = new List<Vector3>();
            ArrayShare = new float[2];
        }

        public void ObservePhysics(PhysicsManager Physics, PlayerCharacter Owner, Vector3 Velocity)
        {
            HasWall = false;
            IsRunningIntoWall = false;
            if (!CanMeetWall(Owner))
            {
                return;
            }

            Xna.Vector3 Facing = Xna.Vector3.TransformNormal(Xna.Vector3.UnitZ, Owner.RotationMatrix);
            Vector3 Ahead = Vector3.Normalize(new Vector3(Facing.X, 0f, Facing.Z));
            Vector3 Feet = Physics.GetParkourFeet(Owner);
            Vector3 Start = Feet + Vector3.UnitY * (BodyUnits * ChestShare * Owner.Animation.BodyScale);
            ParkourHit Hit = Physics.ProbeParkour(Owner, Start, Ahead * LongestReach);
            if (!Hit.Hit || Hit.Overlap || MathF.Abs(Hit.Normal.Y) > .25f)
            {
                return;
            }

            HasWall = true;
            WallNormal = Vector3.Normalize(new Vector3(Hit.Normal.X, 0f, Hit.Normal.Z));
            Velocity.Y = 0f;
            IsRunningIntoWall = WallBraceMotion.IsRunningInto(Owner, Velocity, WallNormal);
            float Closing = MathF.Max(0f, -Vector3.Dot(Velocity, WallNormal));
            Vector3 Surface = Start + Ahead * (LongestReach * Hit.Fraction) - WallNormal;
            WallPoint = new Vector3(Owner.Position.X, Owner.Position.Z, Owner.Position.Y) + Surface - Feet + WallNormal * (Closing * LeadSeconds);
        }

        // After the clips posed the body, and before it leans on the wall.
        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            LifeSimModel BodyModel = Owner.Animation.BodyModel;
            if (BodyModel == null || !Owner.Animation.HasHumanSkeleton())
            {
                return;
            }

            if (Rig == null || Rig.Armature != BodyModel.Armature)
            {
                Rig = new ArmRig(BodyModel.Armature);
            }

            if (!Rig.IsReady())
            {
                return;
            }

            if (IsClimbing(Owner))
            {
                // The hands are on what it climbs. It leaves the wall it had in front of it.
                HasWall = false;
                LettingGo = 0f;
                Array.Clear(ArrayShare, 0, ArrayShare.Length);
                return;
            }

            PoseShieldArm(Owner, Seconds);
            PoseWeaponArm(Owner, true, Seconds);
            PoseWeaponArm(Owner, false, Seconds);
        }

        private static bool IsClimbing(PlayerCharacter Owner)
        {
            ParkourMotion Parkour = Owner.Movement.Parkour;
            return Owner.Movement.WallRun.Active || (Parkour != null && Parkour.IsActive) || Owner.Movement.CurrentPose == Pose.Climb;
        }

        private static bool CanMeetWall(PlayerCharacter Owner)
        {
            if (Owner.Animation.BodyModel == null || Owner.Movement.TraversalEquipment.Phase != TraversalEquipmentPhases.Idle)
            {
                return false;
            }

            // Its hands have something else to do.
            CharacterMovement Movement = Owner.Movement;
            bool IsUsingHands = Movement.Pickup.Active || Movement.HandingItem || Movement.OnBike || Movement.Swimming.Active || Owner.Animation.DoorMotionPlaying;
            if (IsClimbing(Owner) || IsUsingHands || Movement.Seating.Active || Movement.BedRest.Active)
            {
                return false;
            }

            // The hands of a fighter in real time stay on its guard.
            if (Owner.Combat.CombatEncounter != null && Owner.Combat.CombatEncounter.RealTime)
            {
                return false;
            }

            bool HoldsWeapon = WallSupport.GetHeldVisual(Owner, false) != null || WallSupport.GetHeldVisual(Owner, true) != null;
            return HoldsWeapon || Owner.Combat.CarriedShieldVisual() != null;
        }

        private void PoseShieldArm(PlayerCharacter Owner, float Seconds)
        {
            WeaponVisual Shield = Owner.Combat.CarriedShieldVisual();
            if (Shield == null || (!HasWall && ArrayShare[ArmRig.LeftSide] == 0f))
            {
                return;
            }

            ArmRig.Limb Arm = Rig.ListHand[ArmRig.LeftSide].Arm;
            Matrix4x4 ShieldWorld = Shield.AttachmentWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity).ToNumerics();
            Vector3 Along = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, ShieldWorld));
            Vector3 Upright = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, ShieldWorld));
            // Its face to the left, with the elbow behind the hand.
            Quaternion Swing = ArmRig.GetTurn(Along, Upright, -Vector3.UnitZ, Vector3.UnitY);
            Vector3 Wrist = Rig.GetPose(Arm.Upper).Translation + new Vector3(.3f, -.62f, -.05f) * Rig.GetReach(Arm);
            WallPlant Aside = new WallPlant(Swing, Wrist, new Vector3(.3f, -.2f, -1f));
            float NeededShare = 0f;
            if (HasWall && !Owner.Movement.WallBrace.IsHolding() && !IsRunningIntoWall)
            {
                CopyCorners(WallSupport.ShieldBounds, ShieldWorld, Rig.GetPose(Arm.End).Translation);
                Aside = PullBack(Owner, Arm, Aside);
                NeededShare = GetNeededShare(Owner, Arm, Aside);
            }

            Ease(ArmRig.LeftSide, NeededShare, Seconds);
            MoveArm(Arm, Aside, ArrayShare[ArmRig.LeftSide]);
        }

        private void PoseWeaponArm(PlayerCharacter Owner, bool IsLeftHand, float Seconds)
        {
            int Side = ArmRig.RightSide;
            float Outward = -1f;
            if (IsLeftHand)
            {
                Side = ArmRig.LeftSide;
                Outward = 1f;
            }

            WeaponVisual Visual = WallSupport.GetHeldVisual(Owner, IsLeftHand);
            if (Visual == null)
            {
                if (!IsLeftHand || Owner.Combat.CarriedShieldVisual() == null)
                {
                    ArrayShare[Side] = 0f;
                }

                return;
            }

            if (!HasWall && ArrayShare[Side] == 0f)
            {
                LettingGo = 0f;
                return;
            }

            ArmRig.Limb Arm = Rig.ListHand[Side].Arm;
            WallPlant Away = GetWeaponPlant(Owner, Visual, IsLeftHand, Outward, Arm);
            float NeededShare = 0f;
            if (HasWall)
            {
                Away = PullBack(Owner, Arm, Away);
                NeededShare = GetNeededShare(Owner, Arm, Away);
            }

            Ease(Side, NeededShare, Seconds);
            // A bow is carried in the left hand alone.
            bool IsHeldByBoth = !IsLeftHand && Owner.Combat.CurrentWeapon().HandType == Weapon.HandTypes.TwoHands;
            if (IsHeldByBoth)
            {
                MoveBothArms(Side, Away, ArrayShare[Side], Seconds);
            }
            else
            {
                MoveArm(Arm, Away, ArrayShare[Side]);
            }
        }

        // Upright beside the head for a weapon, and beside the hip for a hand that something hangs from. Notes the corners of what it holds.
        private WallPlant GetWeaponPlant(PlayerCharacter Owner, WeaponVisual Visual, bool IsLeftHand, float Outward, ArmRig.Limb Arm)
        {
            Vector3 Shoulder = Rig.GetPose(Arm.Upper).Translation;
            Vector3 Elbow = new Vector3(Outward * .8f, -.85f, -.15f);
            if (WallSupport.IsHanging(Owner, IsLeftHand))
            {
                ListCorner.Clear();
                ListCorner.Add(Vector3.UnitZ * (SwingUnits / Owner.Animation.BodyScale));
                return new WallPlant(Quaternion.Identity, Shoulder + new Vector3(Outward * .3f, -.85f, 0f) * Rig.GetReach(Arm), Elbow);
            }

            Vector3 WantedShaft = new Vector3(Outward * .08f, .96f, -.26f);
            Vector3 WantedArm = new Vector3(Outward * .18f, -.65f, .25f);
            if (IsLeftHand && Owner.Combat.CurrentWeapon().HandType == Weapon.HandTypes.TwoHands)
            {
                // The limbs of a bow go past the head.
                WantedShaft = new Vector3(Outward * .3f, .94f, -.12f);
                WantedArm = new Vector3(Outward * .42f, -.6f, .05f);
            }

            if (!IsLeftHand && Owner.Combat.CurrentWeapon().HandType == Weapon.HandTypes.TwoHands)
            {
                // Its long handle goes down past the hip.
                WantedShaft = new Vector3(0f, .96f, -.26f);
                WantedArm = new Vector3(Outward * .32f, -.62f, .2f);
            }

            Matrix4x4 WeaponWorld = Visual.AttachmentWorld(Owner.Animation.BodyModel, Xna.Matrix.Identity).ToNumerics();
            CopyCorners(Visual.GetModelBounds(Owner.Animation.BodyModel.GetRenderResources()), WeaponWorld, Rig.GetPose(Arm.End).Translation);
            Vector3 Shaft = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, WeaponWorld));
            return new WallPlant(FootPlant.FromTo(Shaft, Vector3.Normalize(WantedShaft)), Shoulder + WantedArm * Rig.GetReach(Arm), Elbow);
        }

        // Farther from the wall by what is still in it, as the guard of a great sword or the arms of a crossbow.
        private WallPlant PullBack(PlayerCharacter Owner, ArmRig.Limb Arm, WallPlant Plant)
        {
            ReadWall(Owner, out Vector3 Point, out Vector3 Normal);
            float Depth = GetDepth(Plant.Wrist, Plant, 1f, Point, Normal) + MarginUnits / Owner.Animation.BodyScale;
            return new WallPlant(Plant.Swing, Plant.Wrist + Normal * Math.Clamp(Depth, 0f, Rig.GetReach(Arm) * LongestPull), Plant.ElbowGuide);
        }

        // From the wrist to each corner of what the hand holds, in the space of the body.
        private void CopyCorners(Xna.BoundingBox Bounds, Matrix4x4 HeldWorld, Vector3 Wrist)
        {
            ListCorner.Clear();
            foreach (Xna.Vector3 Corner in Bounds.GetCorners())
            {
                ListCorner.Add(Vector3.Transform(new Vector3(Corner.X, Corner.Y, Corner.Z), HeldWorld) - Wrist);
            }
        }

        // The least move that keeps every corner on this side of the wall. The whole of it when none does.
        private float GetNeededShare(PlayerCharacter Owner, ArmRig.Limb Arm, WallPlant Plant)
        {
            if (!HasWall)
            {
                return 0f;
            }

            ReadWall(Owner, out Vector3 Point, out Vector3 Normal);
            Vector3 Wrist = Rig.GetPose(Arm.End).Translation;
            for (int S = 0; S < CheckedShares; S++)
            {
                float Share = S / Convert.ToSingle(CheckedShares);
                if (GetDepth(Wrist, Plant, Share, Point, Normal) <= -MarginUnits / Owner.Animation.BodyScale)
                {
                    return Share;
                }
            }

            return 1f;
        }

        // The wall in the space of the body.
        private void ReadWall(PlayerCharacter Owner, out Vector3 Point, out Vector3 Normal)
        {
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Xna.Vector3.Zero));
            Matrix4x4.Invert(World, out Matrix4x4 ToBody);
            Normal = Vector3.Normalize(Vector3.TransformNormal(WallNormal, ToBody));
            Point = Vector3.Transform(WallPoint + WallNormal * Owner.Movement.WallBrace.GetLeanUnits(), ToBody);
        }

        // How far the farthest corner is in the wall. Less than nothing when all are in front of it.
        private float GetDepth(Vector3 Wrist, WallPlant Plant, float Share, Vector3 Point, Vector3 Normal)
        {
            Vector3 MovedWrist = Vector3.Lerp(Wrist, Plant.Wrist, Share);
            Quaternion Turn = Quaternion.Slerp(Quaternion.Identity, Plant.Swing, Share);
            float Deepest = float.MinValue;
            foreach (Vector3 Corner in ListCorner)
            {
                Deepest = MathF.Max(Deepest, Vector3.Dot(Point - MovedWrist - Vector3.Transform(Corner, Turn), Normal));
            }

            return Deepest;
        }

        private void Ease(int Side, float NeededShare, float Seconds)
        {
            ArrayShare[Side] += (NeededShare - ArrayShare[Side]) * (1f - MathF.Exp(-EaseRate * Seconds));
            if (NeededShare == 0f && ArrayShare[Side] < LeastShare)
            {
                ArrayShare[Side] = 0f;
            }
        }

        private void MoveArm(ArmRig.Limb Arm, WallPlant Plant, float Share)
        {
            if (Share > 0f)
            {
                Vector3 Wrist = Vector3.Lerp(Rig.GetPose(Arm.End).Translation, Plant.Wrist, Share);
                Rig.PlaceArm(Arm, Wrist, Plant.ElbowGuide, Quaternion.Slerp(Quaternion.Identity, Plant.Swing, Share), Share);
            }
        }

        // The other hand stays where it holds the weapon, and lets go of it when that would be in the body.
        private void MoveBothArms(int Side, WallPlant Plant, float Share, float Seconds)
        {
            if (Share <= 0f)
            {
                return;
            }

            ArmRig.Limb Arm = Rig.ListHand[Side].Arm;
            ArmRig.Hand OtherHand = Rig.ListHand[1 - Side];
            ArmRig.Limb OtherArm = OtherHand.Arm;
            Vector3 HeldWrist = Rig.GetPose(OtherArm.End).Translation;
            Vector3 Grip = HeldWrist - Rig.GetPose(Arm.End).Translation;
            Quaternion Turn = Quaternion.Slerp(Quaternion.Identity, Plant.Swing, Share);
            Vector3 OtherWrist = Vector3.Lerp(Rig.GetPose(Arm.End).Translation, Plant.Wrist, Share) + Vector3.Transform(Grip, Turn);
            Vector3 OtherElbow = new Vector3(-Plant.ElbowGuide.X, Plant.ElbowGuide.Y, Plant.ElbowGuide.Z);
            float MovedBack = (HeldWrist.Z - OtherWrist.Z) / Rig.GetReach(OtherArm);
            float NeededLettingGo = SeatMotion.Smooth(Math.Clamp((MovedBack - LettingGoStart) / (LettingGoEnd - LettingGoStart), 0f, 1f));
            LettingGo += (NeededLettingGo - LettingGo) * (1f - MathF.Exp(-LettingGoRate * Seconds));
            if (LettingGo > LeastShare)
            {
                WallPlant Hanging = GetHangingPlant(OtherHand, OtherElbow.X);
                Vector3 Around = Vector3.Normalize(new Vector3(OtherElbow.X, 0f, 1f)) * (MathF.Sin(LettingGo * MathF.PI) * LettingGoArc * Rig.GetReach(OtherArm));
                OtherWrist = Vector3.Lerp(OtherWrist, Hanging.Wrist, LettingGo) + Around;
                OtherElbow = Vector3.Lerp(OtherElbow, Hanging.ElbowGuide, LettingGo);
                Turn = Quaternion.Slerp(Turn, Hanging.Swing, LettingGo);
            }

            MoveArm(Arm, Plant, Share);
            Rig.PlaceArm(OtherArm, OtherWrist, OtherElbow, Turn, Share);
            Rig.OpenFingers(OtherHand, LettingGo * RelaxedFingers);
        }

        // Down beside the hip, the palm to the body. Outward: above zero for the left hand.
        private WallPlant GetHangingPlant(ArmRig.Hand FreeHand, float Outward)
        {
            float Side = MathF.Sign(Outward);
            Quaternion Rotation = ArmRig.GetRotation(Rig.GetPose(FreeHand.Arm.End));
            Vector3 Forward = Vector3.Normalize(Vector3.Transform(FreeHand.Forward, Rotation));
            Vector3 Palm = Vector3.Normalize(Vector3.Transform(FreeHand.Palm, Rotation));
            Quaternion Swing = ArmRig.GetTurn(Forward, Palm, Vector3.Normalize(new Vector3(Side * .08f, -1f, .12f)), new Vector3(-Side, 0f, 0f));
            Vector3 Wrist = Rig.GetPose(FreeHand.Arm.Upper).Translation + new Vector3(Side * .24f, -.92f, .1f) * Rig.GetReach(FreeHand.Arm);
            return new WallPlant(Swing, Wrist, new Vector3(Side * .5f, 0f, -1f));
        }
    }
}
