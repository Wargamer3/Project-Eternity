using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the rules of a granted move let it end.
    public static class GrantedMoveEnding
    {
        // The cosine of the widest angle, about 30 degrees, between a move and the one it follows.
        private const float LeastFollowedCosine = .866f;
        // The cosine of the narrowest angle, about 155 degrees, between two sides of a creature that are across from each other.
        private const float MostAcrossCosine = -.9f;

        // The end is in the frame of the mover's chunk.
        public static bool IsAllowed(OverworldEncounter Encounter, GrantedMove Move, Vector3 End)
        {
            if (Move.Rules.FoeWithinFeet > 0 && !IsNearFoeOfSpell(Encounter.Fight, Move, End))
            {
                return false;
            }

            if (Move.Rules.EndsInGrantingZone && !IsInGrantingZone(Move, End))
            {
                return false;
            }

            switch (Move.Rules.Ending)
            {
                case GrantedMoveRules.Endings.NextToEnemy:
                    return IsNearEnemy(Encounter.Fight, Move, End, 5f, 0f);

                case GrantedMoveRules.Endings.EnemyInReach:
                    return IsNearEnemy(Encounter.Fight, Move, End, MeleeReach.GetFeet(Move.Mover), 0f);

                case GrantedMoveRules.Endings.NextToTarget:
                    return Move.Target != null && IsWithinReach(Move.Mover, End, Move.Target, 5f, 0f);

                case GrantedMoveRules.Endings.NearerToTarget:
                    return Move.Target != null && IsNearer(Move.Mover, End, Move.Target);

                case GrantedMoveRules.Endings.OnGround:
                    return LandingSpace.IsOnGround(Move.Mover, End);

                case GrantedMoveRules.Endings.Safe:
                    return SafeMove.IsSafe(Encounter.Fight, Move, End);

                case GrantedMoveRules.Endings.Downhill:
                    return SlopingGround.GoesDownTo(Move.Mover, End);

                case GrantedMoveRules.Endings.AcrossTarget:
                    return Move.Target != null && IsAcross(Move.Mover, End, Move.Target);

                case GrantedMoveRules.Endings.AwayFromEnemies:
                    return !IsNearEnemy(Encounter.Fight, Move, End, 5f, 0f);

                case GrantedMoveRules.Endings.BehindCover:
                    return IsBehindCover(Encounter.Fight, Move, End);

                case GrantedMoveRules.Endings.InFollowedDirection:
                    return Move.FollowedMove != null && IsInFollowedDirection(Move, End);

                default:
                    return true;
            }
        }

        // True when an enemy is close enough for a move of this length to end near it, or when the move doesn't have to.
        public static bool HasEnemyWithin(OverworldEncounter Encounter, GrantedMove Move, float MoveUnits)
        {
            switch (Move.Rules.Ending)
            {
                case GrantedMoveRules.Endings.NextToEnemy:
                    return IsNearEnemy(Encounter.Fight, Move, Move.Mover.Position, 5f, MoveUnits);

                case GrantedMoveRules.Endings.EnemyInReach:
                    return IsNearEnemy(Encounter.Fight, Move, Move.Mover.Position, MeleeReach.GetFeet(Move.Mover), MoveUnits);

                default:
                    return true;
            }
        }

        // As IsAllowed, and tells the player why the move can't end there.
        public static bool CheckEnd(OverworldEncounter Encounter, GrantedMove Move, Vector3 End)
        {
            if (IsAllowed(Encounter, Move, End))
            {
                return true;
            }

            Encounter.Fight.ShowPrompt("The move must end " + GetPlaceName(Move) + ".");
            return false;
        }

        // The place a move must end at, as "next to an enemy". Empty for one that ends anywhere.
        public static string GetPlaceName(GrantedMove Move)
        {
            if (Move.Rules.FoeWithinFeet > 0)
            {
                return "within " + Move.Rules.FoeWithinFeet + " feet of its foe";
            }

            if (Move.Rules.EndsInGrantingZone)
            {
                return "in the area of the spell";
            }

            switch (Move.Rules.Ending)
            {
                case GrantedMoveRules.Endings.NextToEnemy:
                    return "next to an enemy";

                case GrantedMoveRules.Endings.EnemyInReach:
                    return "where you can reach an enemy";

                case GrantedMoveRules.Endings.NextToTarget:
                    return "next to the target";

                case GrantedMoveRules.Endings.NearerToTarget:
                    return "nearer to the target than you are";

                case GrantedMoveRules.Endings.OnGround:
                    return "on the ground";

                case GrantedMoveRules.Endings.Safe:
                    return "somewhere safe, no nearer to an enemy on the way";

                case GrantedMoveRules.Endings.Downhill:
                    return "lower, on ground that goes down all the way";

                case GrantedMoveRules.Endings.AcrossTarget:
                    return "on the other side of the target, beside it";

                case GrantedMoveRules.Endings.AwayFromEnemies:
                    return "beside no enemy";

                case GrantedMoveRules.Endings.BehindCover:
                    return "behind cover from an enemy";

                case GrantedMoveRules.Endings.InFollowedDirection:
                    return "in the direction " + Move.FollowedMove.Mover.Name + " moved";

                default:
                    return string.Empty;
            }
        }

        private static bool IsInGrantingZone(GrantedMove Move, Vector3 End)
        {
            ActiveSpell GrantingSpell = Move.SourceSpell.SourceCastableSpell.GrantingSpell;
            if (GrantingSpell == null)
            {
                return false;
            }

            if (IsInZoneOf(GrantingSpell, Move.Mover, End))
            {
                return true;
            }

            // The zone can be that of the spell the granting one lasts as long as.
            foreach (ActiveSpell OtherSpell in GrantingSpell.SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OtherSpell.CastSpell.RelativePath == GrantingSpell.EndsWithSpellPath && IsInZoneOf(OtherSpell, Move.Mover, End))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInZoneOf(ActiveSpell PlacingSpell, PlayerCharacter Mover, Vector3 End)
        {
            foreach (SpellZone PlacedZone in PlacingSpell.ListZone)
            {
                if (PlacedZone.ContainsPoint(End, CombatFrame.FrameOf(Mover)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNearFoeOfSpell(Skirmish Fight, GrantedMove Move, Vector3 End)
        {
            foreach (PlayerCharacter AffectedCreature in Move.SourceSpell.ListAffected)
            {
                if (Fight.Relations.IsHostile(Move.Mover, AffectedCreature) && IsWithinReach(Move.Mover, End, AffectedCreature, Move.Rules.FoeWithinFeet, 0f))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNearEnemy(Skirmish Fight, GrantedMove Move, Vector3 Point, float ReachFeet, float AddedUnits)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsNear = Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Move.Mover, Combatant) && IsWithinReach(Move.Mover, Point, Combatant, ReachFeet, AddedUnits);
                if (IsNear && Combatant != Move.Rules.LeftCreature)
                {
                    return true;
                }
            }

            return false;
        }

        // True when what stands between the point and an enemy the mover sees gives the mover cover there.
        private static bool IsBehindCover(Skirmish Fight, GrantedMove Move, Vector3 End)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || !Fight.Relations.IsEnemy(Move.Mover, Combatant) || !ConditionRules.SeesCreature(Move.Mover, Combatant))
                {
                    continue;
                }

                RangedCover Cover = RangedCover.MeasureAt(Combatant, Move.Mover, End);
                if (Cover.Blocked || Cover.ArmorBonus >= StealthRules.StandardCoverBonus)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInFollowedDirection(GrantedMove Move, Vector3 End)
        {
            Vector2 Way = new Vector2(End.X - Move.Mover.Position.X, End.Y - Move.Mover.Position.Y);
            return Vector2.Dot(Way, Move.FollowedMove.GetDirectionFor(Move.Mover)) >= LeastFollowedCosine * Way.Length();
        }

        // True when a line from the mover to the end goes through the middle of the creature, both being beside it.
        private static bool IsAcross(PlayerCharacter Mover, Vector3 End, PlayerCharacter Creature)
        {
            Vector3 CreaturePosition = CombatFrame.PositionSeenBy(Mover, Creature);
            Vector2 FromCreature = new Vector2(Mover.Position.X - CreaturePosition.X, Mover.Position.Y - CreaturePosition.Y);
            Vector2 ToEnd = new Vector2(End.X - CreaturePosition.X, End.Y - CreaturePosition.Y);
            return IsWithinReach(Mover, End, Creature, 5f, 0f) && Vector2.Dot(FromCreature, ToEnd) <= MostAcrossCosine * FromCreature.Length() * ToEnd.Length();
        }

        private static bool IsNearer(PlayerCharacter Mover, Vector3 End, PlayerCharacter Creature)
        {
            Vector3 CreaturePosition = CombatFrame.PositionSeenBy(Mover, Creature);
            return Vector3.Distance(End, CreaturePosition) < Vector3.Distance(Mover.Position, CreaturePosition);
        }

        // A creature diagonal to another is next to it too.
        private static bool IsWithinReach(PlayerCharacter Mover, Vector3 Point, PlayerCharacter Creature, float ReachFeet, float AddedUnits)
        {
            return Vector3.Distance(Point, CombatFrame.PositionSeenBy(Mover, Creature)) <= OverworldEncounter.GetReachUnits(Mover, Creature, ReachFeet) + AddedUnits;
        }
    }
}
