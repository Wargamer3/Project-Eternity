using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where an AI combatant goes to fight: the hostile its leader or its posture picks, and the place its attack reaches it from. Its Strides and the moves its spells
    /// give it go to the same places.
    /// </summary>
    public static class ApproachAI
    {
        /// <summary>
        /// The hostile the combatant fights: the one its leader told it to strike first while it still stands in the fight,
        /// or else the hostile nearest to where its posture keeps it.
        /// </summary>
        // The creature it would fight once it left one of them for another. Null when there is no other.
        public static PlayerCharacter GetTargetBesides(PlayerCharacter Combatant, PlayerCharacter LeftCreature)
        {
            PlayerCharacter Target = GetTarget(Combatant);
            if (LeftCreature == null || Target != LeftCreature)
            {
                return Target;
            }

            return Combatant.Combat.CombatEncounter.Fight.NearestHostile(Combatant, GetAnchor(Combatant), LeftCreature);
        }

        public static PlayerCharacter GetTarget(PlayerCharacter Combatant)
        {
            PlayerCharacter FocusTarget = GetFocusTarget(Combatant);
            if (FocusTarget != null)
            {
                return FocusTarget;
            }

            return Combatant.Combat.CombatEncounter.Fight.NearestHostile(Combatant, GetAnchor(Combatant));
        }

        /// <summary>
        /// The hostile the leader of the combatant told it to strike first, or the one it chose, while it still stands in the fight and the combatant can detect it. Null otherwise.
        /// In real time, one that goes with a player leaves the one it chose when it gets too far (ActionTeam.IsWithinCompany).
        /// </summary>
        public static PlayerCharacter GetFocusTarget(PlayerCharacter Combatant)
        {
            OverworldEncounter Encounter = Combatant.Combat.CombatEncounter;
            Skirmish Fight = Encounter.Fight;
            PlayerCharacter FocusTarget = Combatant.Combat.Tactics.GetFocusTarget();
            if (Encounter.RealTime && FocusTarget != null && !Combatant.Combat.Tactics.HasFocusTarget() && !Encounter.Action.Team.IsWithinCompany(Combatant, FocusTarget))
            {
                return null;
            }

            if (FocusTarget != null && FocusTarget.CurrentHP > 0 && Fight.Bodies.Contains(FocusTarget) && Fight.Relations.IsHostile(Combatant, FocusTarget)
                && EncounterAwareness.CanTarget(Fight, Combatant, FocusTarget))
            {
                return FocusTarget;
            }

            return null;
        }

        /// <summary>
        /// Where the posture of the combatant keeps it: the place it holds, the character it follows, or where it stands.
        /// </summary>
        public static Vector3 GetAnchor(PlayerCharacter Combatant)
        {
            CombatTactics Tactics = Combatant.Combat.Tactics;
            if (Tactics.Posture == CombatTactics.Postures.HoldPosition)
            {
                return Tactics.GetHeldPlace(Combatant.SharedMapContex.CurrentMapInfo);
            }
            if (Tactics.Posture == CombatTactics.Postures.Follow && IsFollowing(Combatant))
            {
                return CombatFrame.PositionSeenBy(Combatant, Tactics.FollowedCharacter);
            }

            return Combatant.Position;
        }

        /// <summary>
        /// Whether the combatant follows a character that still stands where it does: in the same chunk in a fight in turns, anywhere in a real-time one.
        /// </summary>
        public static bool IsFollowing(PlayerCharacter Combatant)
        {
            PlayerCharacter Leader = Combatant.Combat.Tactics.FollowedCharacter;
            if (Leader == null || Leader.CurrentHP <= 0 || Leader.SharedMapContex == null)
            {
                return false;
            }

            return Combatant.Combat.CombatEncounter.RealTime || Leader.SharedMapContex.CurrentMapInfo == Combatant.SharedMapContex.CurrentMapInfo;
        }

        /// <summary>
        /// The distances the combatant wants to keep from its target, taken from the weapon it moves into position for.
        /// </summary>
        public static void GetStrikeBand(PlayerCharacter Combatant, out float Near, out float Far)
        {
            FightStand.WeaponBand(Combatant, out Near, out Far);
            // The weapon it approaches with, such as the attack of its battle form, sets the band even when it is the weapon it holds.
            Weapon StrikeWeapon = Combatant.Combat.CombatEncounter.GetAIApproachWeapon(Combatant);
            if (StrikeWeapon != null)
            {
                if (StrikeWeapon.NearRange > 0f)
                {
                    Near = StrikeWeapon.NearRange;
                }

                Far = StrikeWeapon.FarRange;
                if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Melee)
                {
                    Far = Math.Max(Far, Combatant.ActiveSpells.GetMinimumReachFeet() * PracticeMath.FeetToMeters);
                }

                Far += Combatant.ActiveSpells.GetReachBonusFeet(StrikeWeapon) * PracticeMath.FeetToMeters;
                if (Far < Near)
                {
                    Near = Far;
                }
            }
        }

        /// <summary>
        /// Where the combatant goes for its attack to reach the target, within its leash while it holds a position. In a real-time fight, one that doesn't see its target, as from
        /// another room, walks up to it until it does: the edge of its range would be behind the walls.
        /// </summary>
        public static Vector3 GetDestination(PlayerCharacter Combatant, PlayerCharacter Target)
        {
            Vector3 Destination;
            if (FightsFromWithin(Combatant))
            {
                Destination = CombatFrame.PositionSeenBy(Combatant, Target);
            }
            else if (Combatant.Combat.CombatEncounter.RealTime && !IsInSight(Combatant, Target))
            {
                Destination = FightStand.FreePoint(Combatant, Target, OverworldEncounter.GetAdjacentDistanceUnits(Combatant, Target));
            }
            else
            {
                float Near;
                float Far;
                GetStrikeBand(Combatant, out Near, out Far);
                Destination = FightStand.Choose(Combatant, Target, Near, Far);
            }

            if (Combatant.Combat.Tactics.Posture == CombatTactics.Postures.HoldPosition)
            {
                return KeepWithinLeash(Combatant, Destination);
            }

            return Destination;
        }

        // A swarm doesn't Strike: it crawls over the creatures whose space it shares.
        private static bool FightsFromWithin(PlayerCharacter Combatant)
        {
            return Combatant.Combat.SpaceSharing.GoesThroughEveryone() && Combatant.Combat.HasFlag(ConditionRules.CannotStrikeFlag);
        }

        /// <summary>
        /// True when the combatant already stands where it would go: a move there goes nowhere.
        /// </summary>
        public static bool IsAt(PlayerCharacter Combatant, Vector3 Destination)
        {
            return Vector3.Distance(Destination, Combatant.Position) <= 2f * NavMeshLimits.AgentRadius;
        }

        /// <summary>
        /// True when no wall stands between the two.
        /// </summary>
        public static bool IsInSight(PlayerCharacter Combatant, PlayerCharacter Target)
        {
            return !WorldStream.DungeonPlaces.IsHidden(Target, CombatFrame.FrameOf(Combatant), Combatant.Position)
                && RangedCover.HasSightOf(Combatant, Target);
        }

        // The point of the leash around the held place nearest to Destination.
        private static Vector3 KeepWithinLeash(PlayerCharacter Combatant, Vector3 Destination)
        {
            CombatTactics Tactics = Combatant.Combat.Tactics;
            Vector3 HeldPlace = Tactics.GetHeldPlace(Combatant.SharedMapContex.CurrentMapInfo);
            Vector3 Offset = Destination - HeldPlace;
            float LeashRadius = Tactics.GetLeashRadius();
            if (Offset.Length() <= LeashRadius)
            {
                return Destination;
            }

            Offset.Normalize();
            return HeldPlace + Offset * LeashRadius;
        }
    }
}
