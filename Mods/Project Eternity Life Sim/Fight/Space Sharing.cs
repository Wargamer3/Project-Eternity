using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The creatures whose space a creature can end its moves in: those of its allies, as in a crowd of ratfolk, or of a large enemy it tumbled under or that is prone. Only two creatures
    /// share a space. Their bodies don't push each other as long as they do.
    /// </summary>
    public sealed class SpaceSharing
    {
        // The space two creatures that only stand beside each other can have in common, in world units.
        private const float SpaceTolerance = 2f;

        private bool SharesWithAllies;
        private CharacterAncestry.CharacterSizes LargestOwnSize;
        private CharacterAncestry.CharacterSizes LargestAllySize;
        private bool EndsUnderEnemies;
        private CharacterAncestry.CharacterSizes SmallestEnemySize;
        private bool JoinsProneEnemies;
        private CharacterAncestry.CharacterSizes SmallestProneSize;
        // It goes through any creature and stops in its space, as a swarm.
        private bool SharesAnySpace;
        // The same, whatever its traits and feats: it is made that way.
        public bool SharesAnySpaceByNature;
        // Its melee weapons and its unarmed attacks Trip the enemy whose space it is in.
        public bool TripsSharers;

        // Before the traits and feats of the creature say again what it can do.
        public void Clear()
        {
            SharesWithAllies = false;
            EndsUnderEnemies = false;
            JoinsProneEnemies = false;
            SharesAnySpace = false;
            TripsSharers = false;
        }

        public void AllowAllies(CharacterAncestry.CharacterSizes LargestOwnSize, CharacterAncestry.CharacterSizes LargestAllySize)
        {
            if (!SharesWithAllies || LargestAllySize > this.LargestAllySize)
            {
                this.LargestAllySize = LargestAllySize;
            }

            SharesWithAllies = true;
            this.LargestOwnSize = LargestOwnSize;
        }

        public void AllowTumbledEnemies(CharacterAncestry.CharacterSizes SmallestEnemySize)
        {
            EndsUnderEnemies = true;
            this.SmallestEnemySize = SmallestEnemySize;
        }

        public void AllowProneEnemies(CharacterAncestry.CharacterSizes SmallestProneSize)
        {
            JoinsProneEnemies = true;
            this.SmallestProneSize = SmallestProneSize;
        }

        public void AllowAnySpace()
        {
            SharesAnySpace = true;
        }

        public bool GoesThroughEveryone()
        {
            return SharesAnySpace || SharesAnySpaceByNature;
        }

        // True when the creature Trips the target with any melee attack, as it is in its space.
        public static bool TripsWithAnyAttack(PlayerCharacter Creature, PlayerCharacter Target)
        {
            return Creature.Combat.SpaceSharing.TripsSharers && IsTogether(Creature, Target);
        }

        public bool IsAllowed()
        {
            return SharesWithAllies || EndsUnderEnemies || JoinsProneEnemies || GoesThroughEveryone();
        }

        // True when the mover can end its move in the space of the creature now.
        public static bool CanShare(Skirmish Fight, PlayerCharacter Mover, PlayerCharacter Creature)
        {
            if (!Mover.Combat.SpaceSharing.Allows(Fight, Mover, Creature))
            {
                return false;
            }

            if (Mover.Combat.SpaceSharing.GoesThroughEveryone())
            {
                return true;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Mover && Combatant != Creature && Combatant.CurrentHP > 0 && IsTogether(Combatant, Creature))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Allows(Skirmish Fight, PlayerCharacter Mover, PlayerCharacter Creature)
        {
            if (GoesThroughEveryone())
            {
                return true;
            }

            if (Fight.Relations.IsHostile(Mover, Creature))
            {
                bool JoinsProneCreature = JoinsProneEnemies && Creature.Combat.Prone && Creature.CreatureSize.GetSize() >= SmallestProneSize;
                return JoinsProneCreature || (EndsUnderEnemies && Creature.CreatureSize.GetSize() >= SmallestEnemySize && IsTumblingThrough(Mover, Creature));
            }

            return SharesWithAllies && Mover.CreatureSize.GetSize() <= LargestOwnSize && Creature.CreatureSize.GetSize() <= LargestAllySize;
        }

        // Before its check, or once the check lets it through.
        private static bool IsTumblingThrough(PlayerCharacter Mover, PlayerCharacter Creature)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Mover);
            return Move != null && Move.Rules.Crossing == GrantedMoveRules.Crossings.OneEnemyByAcrobatics && (Move.Crossing == null || Move.Crossing.PassesThrough(Creature));
        }

        // The hostile creature whose space the mover can end its move in at the point, in the frame of its chunk. Null when there is none.
        public static PlayerCharacter GetSharedCreatureAt(Skirmish Fight, PlayerCharacter Mover, Vector3 Point)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsThere = Combatant != Mover && Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Mover, Combatant);
                if (IsThere && OverworldEncounter.IsInSpaceOf(Mover, Point, Combatant, SpaceTolerance) && CanShare(Fight, Mover, Combatant))
                {
                    return Combatant;
                }
            }

            return null;
        }

        // True when the two creatures are in the same space.
        public static bool IsTogether(PlayerCharacter Creature, PlayerCharacter OtherCreature)
        {
            return IsWithin(Creature, OtherCreature, SpaceTolerance);
        }

        private static bool IsWithin(PlayerCharacter Creature, PlayerCharacter OtherCreature, float ToleranceUnits)
        {
            bool IsLevel = Math.Abs(CombatFrame.PositionSeenBy(Creature, OtherCreature).Z - Creature.Position.Z) < PhysicsManager.CharacterLength;
            return IsLevel && OverworldEncounter.IsInSpaceOf(Creature, Creature.Position, OtherCreature, ToleranceUnits);
        }

        // Each frame, the body of each creature that can share a space goes through that of the creature it shares one with, or is about to. One on its way still goes
        // through what its move passes.
        public static void Follow(OverworldEncounter Encounter)
        {
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (!Combatant.Combat.SpaceSharing.IsAllowed() || !Combatant.Movement.PhysicsDriven)
                {
                    continue;
                }

                PlayerCharacter Sharer = GetSharer(Encounter.Fight, Combatant);
                if (Sharer != null || !Encounter.IsMoving(Combatant))
                {
                    Combatant.Movement.Physics.ShareSpace(Combatant, Sharer);
                }
            }
        }

        // Null for a creature alone in its space.
        private static PlayerCharacter GetSharer(Skirmish Fight, PlayerCharacter Creature)
        {
            PlayerCharacter Sharer = null;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Creature || Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                bool IsShared = IsTogether(Creature, Combatant) || (IsWithin(Creature, Combatant, -SpaceTolerance) && CanShare(Fight, Creature, Combatant));
                if (IsShared && (Sharer == null || CombatFrame.Distance(Creature, Combatant) < CombatFrame.Distance(Creature, Sharer)))
                {
                    Sharer = Combatant;
                }
            }

            return Sharer;
        }
    }
}
