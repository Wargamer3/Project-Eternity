using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The room a creature needs when a spell makes it bigger.
    public static class SpellGrowth
    {
        // The creature moves to where its bigger space holds the one it had. False when the other creatures leave it no room: it doesn't grow.
        public static bool MakeRoom(PlayerCharacter Creature, CharacterAncestry.CharacterSizes Size, string SpellName)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return true;
            }

            Vector3 GrownPosition;
            if (!Encounter.FindRoomForSize(Creature, Size, out GrownPosition))
            {
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" has no room to grow with ").AddAction(SpellName).AddText("."));
                return false;
            }

            Creature.Movement.PlaceAt(GrownPosition);
            return true;
        }
    }
}
