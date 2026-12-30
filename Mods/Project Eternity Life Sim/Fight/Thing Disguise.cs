using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that took the shape of a thing, as a statue or a tree, passes for one outside a fight: the foes its Deception check fools don't start one with it.
    public static class ThingDisguise
    {
        private const string SkillName = "Deception";
        // The square of the speed under which a body only settles where it stands.
        private const float StillSpeed = 1f;

        // The result of the check it makes as it takes the shape. Its level counts even when it is untrained.
        public static int RollCheck(PlayerCharacter Disguised, int StatusBonus)
        {
            int Modifier = Disguised.Combat.GetSkillCheckModifier(SkillName) - Disguised.Combat.CircumstancePenalty(SkillName);
            if (Disguised.Combat.GetSkillRank(SkillName) == Proficiency.ProficiencyRanks.None)
            {
                Modifier += Disguised.Level;
            }

            return RandomHelper.Next(20) + 1 + Modifier + StatusBonus;
        }

        // A thing that walks fools nobody.
        public static bool Fools(PlayerCharacter Disguised, PlayerCharacter Observer)
        {
            if (Disguised.Movement.MovementSpeed.LengthSquared() > StillSpeed)
            {
                return false;
            }

            foreach (ActiveSpell AffectingSpell in Disguised.ActiveSpells.GetAffectingSpells())
            {
                if (AffectingSpell.DisguiseResult > 0 && AffectingSpell.DisguiseResult >= Observer.Combat.GetPerceptionDC())
                {
                    return true;
                }
            }

            return false;
        }
    }
}
