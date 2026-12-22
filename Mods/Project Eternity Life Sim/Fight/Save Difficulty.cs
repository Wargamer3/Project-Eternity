using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The DC a creature's save sets for what is rolled against it, as a Grapple against its Fortitude: 10 plus its modifier to the save, with the bonuses its spells
    // and its other effects give the save.
    public static class SaveDifficulty
    {
        // The roll a modifier names to count only against Athletics actions, such as Disarm, Grapple, Reposition, Shove and Trip, as a song that steadies its listeners.
        public const string ManeuverDefenseRoll = "Athletics DC";

        public static int GetDC(PlayerCharacter Defender, string Save)
        {
            return GetDC(Defender, Save, 0, 0);
        }

        public static int GetManeuverDC(PlayerCharacter Defender, string Save)
        {
            return GetDC(Defender, Save, Defender.ActiveSpells.GetBonus("Status", ManeuverDefenseRoll), Defender.ActiveSpells.GetBonus("Circumstance", ManeuverDefenseRoll));
        }

        // StatusBonus and CircumstanceBonus: bonuses to this DC only, which don't stack with those to the save of the same kind.
        private static int GetDC(PlayerCharacter Defender, string Save, int StatusBonus, int CircumstanceBonus)
        {
            CharacterActiveSpells Spells = Defender.ActiveSpells;
            return 10 + Defender.Combat.GetSaveModifier(Save, 0) + Math.Max(StatusBonus, Defender.Combat.GetSaveStatusBonus(Save))
                + Math.Max(CircumstanceBonus, Spells.GetBonus("Circumstance", Save)) + Spells.GetBonus("Item", Save);
        }
    }
}
