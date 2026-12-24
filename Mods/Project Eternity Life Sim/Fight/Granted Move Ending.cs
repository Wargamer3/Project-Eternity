using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the rules of a granted move let it end.
    public static class GrantedMoveEnding
    {
        // The cosine of the widest angle, about 30 degrees, between a move and the one it follows.
        private const float LeastFollowedCosine = .866f;

        // The end is in the frame of the mover's chunk.
        public static bool IsAllowed(OverworldEncounter Encounter, GrantedMove Move, Vector3 End)
        {
            switch (Move.Rules.Ending)
            {
                case GrantedMoveRules.Endings.NextToEnemy:
                    return IsNearEnemy(Encounter.Fight, Move, End, 5f, 0f);

                case GrantedMoveRules.Endings.EnemyInReach:
                    return IsNearEnemy(Encounter.Fight, Move, End, MeleeReach.GetFeet(Move.Mover), 0f);

                case GrantedMoveRules.Endings.NextToTarget:
                    return Move.Target != null && IsWithinReach(Move.Mover, End, Move.Target, 5f, 0f);

                case GrantedMoveRules.Endings.OnGround:
                    return LandingSpace.IsOnGround(Move.Mover, End);

                case GrantedMoveRules.Endings.Safe:
                    return SafeMove.IsSafe(Encounter.Fight, Move, End);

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
            switch (Move.Rules.Ending)
            {
                case GrantedMoveRules.Endings.NextToEnemy:
                    return "next to an enemy";

                case GrantedMoveRules.Endings.EnemyInReach:
                    return "where you can reach an enemy";

                case GrantedMoveRules.Endings.NextToTarget:
                    return "next to the target";

                case GrantedMoveRules.Endings.OnGround:
                    return "on the ground";

                case GrantedMoveRules.Endings.Safe:
                    return "somewhere safe, no nearer to an enemy on the way";

                case GrantedMoveRules.Endings.InFollowedDirection:
                    return "in the direction " + Move.FollowedMove.Mover.Name + " moved";

                default:
                    return string.Empty;
            }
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

        private static bool IsInFollowedDirection(GrantedMove Move, Vector3 End)
        {
            Vector2 Way = new Vector2(End.X - Move.Mover.Position.X, End.Y - Move.Mover.Position.Y);
            return Vector2.Dot(Way, Move.FollowedMove.GetDirectionFor(Move.Mover)) >= LeastFollowedCosine * Way.Length();
        }

        // A creature diagonal to another is next to it too.
        private static bool IsWithinReach(PlayerCharacter Mover, Vector3 Point, PlayerCharacter Creature, float ReachFeet, float AddedUnits)
        {
            return Vector3.Distance(Point, CombatFrame.PositionSeenBy(Mover, Creature)) <= OverworldEncounter.GetReachUnits(Mover, Creature, ReachFeet) + AddedUnits;
        }
    }
}
