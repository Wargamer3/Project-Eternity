using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way out of an action fight in a dungeon by a stair: the group of the player takes it together, those who fell too, and the foes stay on their floor.
    public static class ActionStairs
    {
        // A foe this close lets nobody turn its back to it.
        private const float FoeMeters = 4f;

        // True when the character stands in front of a stair of its dungeon.
        public static bool IsAtStairs(PlayerCharacter Character)
        {
            DungeonPlace Place = WorldStream.DungeonPlaces.GetPlaceOf(Character);
            return Place != null && Place.HasStairsNear(ArenaGround.GetWorldPosition(Character)) && WorldStream.DungeonPlaces.GetGroupOf(Character) != null;
        }

        public static bool IsHeldByFoe(OverworldEncounter Encounter, PlayerCharacter Character)
        {
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (Encounter.Action.IsStandingFoe(Character, OtherCreature) && ActionArc.GetDistance(Character, OtherCreature) <= FoeMeters * PracticeMath.UnitsPerMeter)
                {
                    return true;
                }
            }

            return false;
        }

        // Ends the fight first: those another group still fights start again by themselves.
        public static void Take(NavMapGameManager MapManager, PlayerCharacter Character)
        {
            Vector3 WorldPoint = ArenaGround.GetWorldPosition(Character);
            DungeonGroup Group = WorldStream.DungeonPlaces.GetGroupOf(Character);
            DungeonStairs.Destinations Destination = Group.Place.GetStairsNear(WorldPoint);
            Character.Logs.AddLog("The group flees by the stairs.");
            MapManager.Encounters.End(MapManager, Character.Combat.CombatEncounter);
            Group.TakeStairs(Destination);
        }

        public static string GetPrompt(PlayerCharacter Character)
        {
            switch (WorldStream.DungeonPlaces.GetPlaceOf(Character).GetStairsNear(ArenaGround.GetWorldPosition(Character)))
            {
                case DungeonStairs.Destinations.FloorBelow:
                    return "Enter / A flee down the stairs with the group";

                case DungeonStairs.Destinations.FloorAbove:
                    return "Enter / A flee up the stairs with the group";

                default:
                    return "Enter / A flee out of the dungeon with the group";
            }
        }
    }
}
