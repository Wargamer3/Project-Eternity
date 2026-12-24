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

        // ManeuverName: Shove, Reposition, Grapple or Trip. A bonus can count against every maneuver, or against one of them, as Trip DC.
        public static int GetManeuverDC(PlayerCharacter Defender, string Save, string ManeuverName)
        {
            return GetDC(Defender, Save, GetManeuverBonus(Defender, "Status", ManeuverName), GetManeuverBonus(Defender, "Circumstance", ManeuverName));
        }

        // The DC against a Disarm, which a stance can raise with a circumstance bonus.
        public static int GetDisarmDC(PlayerCharacter Defender)
        {
            int CircumstanceBonus = Math.Max(GetManeuverBonus(Defender, "Circumstance", "Disarm"), Defender.Combat.GetStanceDisarmDefenseBonus());
            return GetDC(Defender, "Reflex", GetManeuverBonus(Defender, "Status", "Disarm"), CircumstanceBonus);
        }

        private static int GetManeuverBonus(PlayerCharacter Defender, string Kind, string ManeuverName)
        {
            CharacterActiveSpells Spells = Defender.ActiveSpells;
            return Math.Max(Spells.GetBonus(Kind, ManeuverDefenseRoll), Spells.GetBonus(Kind, ManeuverName + " DC"));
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
