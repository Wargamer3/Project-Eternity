using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What bends in the weapon of a hand: the chain of a flail, a whip, the staves of a sansetsukon. The hand has the handle, and the rest swings after it.
    public sealed class WeaponChainMotion
    {
        private const float StepSeconds = 1f / 240f;
        private const float LongestSeconds = .1f;
        // A handle that goes farther than this between two images was moved, as by a door or a spell.
        private const float FarthestTravelMeters = 1.2f;
        // A Strike sends the chains to the target: from this long before the blow, when it starts from the hand, to this long after it.
        private const float CastBeforeSeconds = .26f;
        private const float CastAfterSeconds = .03f;
        // How fast a blade made of pieces comes loose and closes again.
        private const float LooseningRate = 11f;
        private const float TrunkMeters = .13f;
        private const float ThighMeters = .085f;
        private const float ShinMeters = .06f;
        private static readonly List<string> ListSide = new List<string> { "Left", "Right" };

        private readonly PlayerCharacter Owner;
        private readonly List<BodyCapsule> ListCapsule;
        private List<WeaponTail> ListTail;
        private Weapon SwungWeapon;
        private WeaponVisual SwungVisual;
        private Vector3 PreviousAlong;
        private float WaitingSeconds;
        // From 0, closed, to 1, loose.
        private float Loose;

        public WeaponChainMotion(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            ListCapsule = new List<BodyCapsule>();
            ListTail = new List<WeaponTail>();
        }

        public void Advance(float Seconds)
        {
            WaitingSeconds = Math.Min(WaitingSeconds + Seconds, LongestSeconds);
        }

        // Swings the chains up to now and puts the pieces of the model there. WeaponWorld: where the hand has the handle, in the render frame of the body.
        public void PoseModel(Weapon ShownWeapon, WeaponVisual Visual, GltfModel WeaponModel, Matrix WeaponWorld)
        {
            SwungWeapon = ShownWeapon;
            if (SwungVisual != Visual)
            {
                SwungVisual = Visual;
                ListTail = WeaponTail.ReadTails(WeaponModel);
                Hang(WeaponWorld);
            }
            else if (WaitingSeconds > 0f)
            {
                Swing(WeaponWorld);
            }

            foreach (WeaponTail ActiveTail in ListTail)
            {
                ActiveTail.PoseModel(WeaponModel, WeaponWorld);
            }
        }

        private void Hang(Matrix WeaponWorld)
        {
            WaitingSeconds = 0f;
            PreviousAlong = Vector3.Normalize(WeaponWorld.Up);
            foreach (WeaponTail ActiveTail in ListTail)
            {
                ActiveTail.Hang(WeaponWorld);
            }
        }

        private void Swing(Matrix WeaponWorld)
        {
            float MeterUnits = WeaponWorld.Up.Length();
            Vector3 Along = Vector3.Normalize(WeaponWorld.Up);
            int StepCount = Math.Max(1, Convert.ToInt32(WaitingSeconds / StepSeconds));
            float Seconds = WaitingSeconds / StepCount;
            float FloorHeight = Owner.WorldMatrix.Translation.Y;
            float Cast = GetCast();
            float WantedLoose = 0f;
            if (Cast > 0f)
            {
                WantedLoose = 1f;
            }

            Loose += (WantedLoose - Loose) * (1f - MathF.Exp(-LooseningRate * WaitingSeconds));
            Vector3 Ahead = Vector3.TransformNormal(Vector3.UnitZ, Owner.RotationMatrix);
            Ahead = Vector3.Normalize(new Vector3(Ahead.X, 0f, Ahead.Z));
            CopyBody(MeterUnits);
            foreach (WeaponTail ActiveTail in ListTail)
            {
                Vector3 FirstStart = ActiveTail.GetStart();
                Vector3 LastStart = WorldAnchor.Absolute(ActiveTail.GetHeldStart(WeaponWorld));
                if (Vector3.Distance(FirstStart, LastStart) > FarthestTravelMeters * MeterUnits)
                {
                    ActiveTail.Hang(WeaponWorld);
                    continue;
                }

                for (int S = 1; S <= StepCount; S++)
                {
                    float Share = Convert.ToSingle(S) / StepCount;
                    Vector3 StepAlong = Vector3.Normalize(Vector3.Lerp(PreviousAlong, Along, Share) + Along * .001f);
                    if (Cast > 0f)
                    {
                        ActiveTail.SendAhead(Ahead, MeterUnits, Cast, Seconds);
                    }

                    ActiveTail.Swing(Vector3.Lerp(FirstStart, LastStart, Share), StepAlong, MeterUnits, FloorHeight, ListCapsule, Seconds, Loose);
                }
            }

            PreviousAlong = Along;
            WaitingSeconds = 0f;
        }

        // How much of a chain the Strike has sent to its target, from the hand: 0 for none, 1 for all of it when the blow lands.
        private float GetCast()
        {
            float Seconds = Owner.Animation.GetSecondsToBlow(SwungWeapon);
            if (Seconds > CastBeforeSeconds || Seconds < -CastAfterSeconds)
            {
                return 0f;
            }

            return Math.Min(1f, 1f - Seconds / CastBeforeSeconds);
        }

        // The trunk and the legs, which the chains slide on.
        private void CopyBody(float MeterUnits)
        {
            ListCapsule.Clear();
            ListCapsule.Add(new BodyCapsule(GetBone("Hips"), GetBone("Spine2"), TrunkMeters * MeterUnits));
            foreach (string Side in ListSide)
            {
                Vector3 Knee = GetBone(Side + "Leg");
                ListCapsule.Add(new BodyCapsule(GetBone(Side + "UpLeg"), Knee, ThighMeters * MeterUnits));
                ListCapsule.Add(new BodyCapsule(Knee, GetBone(Side + "Foot"), ShinMeters * MeterUnits));
            }
        }

        private Vector3 GetBone(string BoneName)
        {
            return WorldAnchor.Absolute(Owner.Animation.GetBonePosition(BoneName));
        }
    }
}
