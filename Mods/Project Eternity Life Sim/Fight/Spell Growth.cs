using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The room a creature needs when a spell makes it bigger, and what it answers once it is.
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

        // The creatures a polymorph effect left bigger than they were are asked about it. PreviousSizes: their sizes before it, in the same order.
        public static void OfferGrowth(List<PlayerCharacter> ListCreature, List<CharacterAncestry.CharacterSizes> ListPreviousSize)
        {
            for (int C = 0; C < ListCreature.Count; C++)
            {
                PlayerCharacter GrownCreature = ListCreature[C];
                if (GrownCreature.Combat.CombatEncounter != null && GrownCreature.CreatureSize.GetSize() > ListPreviousSize[C])
                {
                    GrownCreature.Combat.CombatEncounter.Fight.OfferGrowth(GrownCreature);
                }
            }
        }
    }
}
