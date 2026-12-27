using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The foe a player keeps its eyes on in an action fight: the camera and the body turn to it.
    public sealed class ActionTargetLock
    {
        private const float LockMeters = 18f;
        // A foe already locked is kept a little farther.
        private const float KeptMeters = 24f;
        // The foes in this part of the view come first.
        private const float ViewDegrees = 100f;
        // How close to its attack a foe has to be to turn the body to it without a lock.
        private const float AimedMeters = 1.2f;

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Character;
        // Null without one.
        private PlayerCharacter LockedTarget;

        public ActionTargetLock(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            this.Encounter = Encounter;
            this.Character = Character;
        }

        public bool HasTarget()
        {
            return LockedTarget != null;
        }

        public PlayerCharacter GetTarget()
        {
            return LockedTarget;
        }

        public void Release()
        {
            LockedTarget = null;
        }

        // Keeps the foe another character of the group fought, when it is close enough. TargetedFoe: null for none.
        public void Keep(PlayerCharacter TargetedFoe)
        {
            if (TargetedFoe != null && IsWithin(TargetedFoe, KeptMeters))
            {
                LockedTarget = TargetedFoe;
            }
        }

        // A target that falls or runs too far hands the lock to the nearest foe left.
        public void Update(float CameraYaw)
        {
            if (LockedTarget != null && !IsWithin(LockedTarget, KeptMeters))
            {
                LockedTarget = GetNextTarget(null, CameraYaw);
            }
        }

        // Locks the foe nearest to the middle of the view, then the others one after the other, then none.
        public void SwitchTarget(float CameraYaw)
        {
            LockedTarget = GetNextTarget(LockedTarget, CameraYaw);
        }

        // The foe something is cast or shot at: the locked one, or else the one closest to the middle of the view. Null without one in sight.
        public PlayerCharacter GetFacedFoe(float CameraYaw)
        {
            if (LockedTarget != null)
            {
                return LockedTarget;
            }

            return GetNextTarget(null, CameraYaw);
        }

        // Which way a blow goes: to the locked foe, or else to the foe closest to where the player points, or else straight on.
        public float GetAimYaw(Weapon AttackWeapon, float WantedYaw)
        {
            if (LockedTarget != null)
            {
                return ActionArc.GetYawTo(Character, LockedTarget);
            }

            float BestYaw = WantedYaw;
            float SmallestTurn = MathHelper.PiOver2;
            foreach (PlayerCharacter Foe in Encounter.Fight.Bodies)
            {
                if (!Encounter.Action.IsStandingFoe(Character, Foe))
                {
                    continue;
                }

                float Reach = OverworldEncounter.GetMeleeReachUnits(Character, Foe, AttackWeapon) + AimedMeters * PracticeMath.UnitsPerMeter;
                float YawToFoe = ActionArc.GetYawTo(Character, Foe);
                float Turn = Math.Abs(MathHelper.WrapAngle(YawToFoe - WantedYaw));
                if (ActionArc.GetDistance(Character, Foe) <= Reach && Turn < SmallestTurn)
                {
                    SmallestTurn = Turn;
                    BestYaw = YawToFoe;
                }
            }

            return BestYaw;
        }

        // The foe after the one given, from the closest to the middle of the view to the farthest. Null after the last one.
        private PlayerCharacter GetNextTarget(PlayerCharacter PreviousTarget, float CameraYaw)
        {
            List<PlayerCharacter> ListFoe = new List<PlayerCharacter>();
            foreach (PlayerCharacter Foe in Encounter.Fight.Bodies)
            {
                if (Encounter.Action.IsStandingFoe(Character, Foe) && IsWithin(Foe, LockMeters))
                {
                    int Rank = 0;
                    while (Rank < ListFoe.Count && GetViewCost(ListFoe[Rank], CameraYaw) <= GetViewCost(Foe, CameraYaw))
                    {
                        Rank++;
                    }

                    ListFoe.Insert(Rank, Foe);
                }
            }

            int NextRank = ListFoe.IndexOf(PreviousTarget) + 1;
            if (NextRank >= ListFoe.Count)
            {
                return null;
            }

            return ListFoe[NextRank];
        }

        // How far the foe is, in meters, more for one out of the view.
        private float GetViewCost(PlayerCharacter Foe, float CameraYaw)
        {
            float Turn = Math.Abs(MathHelper.WrapAngle(ActionArc.GetYawTo(Character, Foe) - CameraYaw));
            float Cost = ActionArc.GetDistance(Character, Foe) / PracticeMath.UnitsPerMeter * (1f + Turn);
            if (Turn > MathHelper.ToRadians(ViewDegrees * .5f))
            {
                Cost += LockMeters;
            }

            return Cost;
        }

        private bool IsWithin(PlayerCharacter Foe, float Meters)
        {
            return Encounter.Action.IsStandingFoe(Character, Foe) && ActionArc.GetDistance(Character, Foe) <= Meters * PracticeMath.UnitsPerMeter;
        }
    }
}
