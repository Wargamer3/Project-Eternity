using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rank above legendary, which some magic gives to a few rolls: a proficiency bonus of 10 plus the level of the creature.
    public static class MythicProficiency
    {
        private const int RankBonus = 10;
        // What most creatures of the bestiary have: they list their modifiers, not their ranks.
        private const int BestiaryRankBonus = 4;

        // What it adds to the modifier the creature has for the roll. ProficiencyName: Perception, Spell Attack, a save by its name, or the path of a skill.
        public static int GetAddedBonus(PlayerCharacter Creature, string ProficiencyName)
        {
            return GetAddedBonus(Creature, Creature.Combat.GetProficiencyBonus(ProficiencyName), true);
        }

        // OwnBonus: the proficiency bonus the modifier already counts, with the level. 0 for a creature that isn't trained.
        public static int GetAddedBonus(PlayerCharacter Creature, int OwnBonus, bool MayBeListed)
        {
            if (OwnBonus == 0 && MayBeListed && Creature.DicProficiencyLevelByName.Count == 0)
            {
                return RankBonus - BestiaryRankBonus;
            }

            return Math.Max(0, RankBonus + Math.Max(1, Creature.Level) - OwnBonus);
        }
    }
}
