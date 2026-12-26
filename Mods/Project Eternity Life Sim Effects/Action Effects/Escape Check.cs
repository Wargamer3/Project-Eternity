using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The roll a creature Escapes with: an unarmed attack, or a check of a skill.
    public sealed class EscapeCheck
    {
        public readonly CheckEvent.CheckKinds Kind;
        // Empty for an unarmed attack.
        public readonly string SkillName;
        public readonly int Modifier;

        private EscapeCheck(CheckEvent.CheckKinds Kind, string SkillName, int Modifier)
        {
            this.Kind = Kind;
            this.SkillName = SkillName;
            this.Modifier = Modifier;
        }

        public static EscapeCheck CreateUnarmed(PlayerCharacter Creature, Weapon UnarmedAttack)
        {
            int Penalty = Creature.Combat.StatusPenalty("Attack") + Creature.Combat.CircumstancePenalty("Attack");
            return new EscapeCheck(CheckEvent.CheckKinds.Attack, string.Empty, PracticeMath.AttackBonus(Creature, UnarmedAttack) - Penalty);
        }

        // SkilledCreature: the creature whose modifier the check uses, which can be the user of the spell that frees another one.
        public static EscapeCheck CreateSkill(PlayerCharacter SkilledCreature, string SkillName)
        {
            return new EscapeCheck(CheckEvent.CheckKinds.Skill, SkillName, GetSkillModifier(SkilledCreature, SkillName));
        }

        private static int GetSkillModifier(PlayerCharacter SkilledCreature, string SkillName)
        {
            switch (SkillName)
            {
                case "Acrobatics":
                    return SkilledCreature.Combat.GetSkillAttackModifier("Acrobatics") - SkilledCreature.Combat.CircumstancePenalty("Acrobatics");

                case "Athletics":
                    return AthleticsManeuverRules.GetEscapeModifier(SkilledCreature);

                default:
                    return SkilledCreature.Combat.GetSkillAttackModifier(SkillName) - SkilledCreature.Combat.CircumstancePenalty(SkillName);
            }
        }

        // The best roll of the creature, with its own modifiers and those of the skills its helper lends it. HelperSkillNames: the skills separated by commas, empty for none.
        public static EscapeCheck GetBest(PlayerCharacter Creature, PlayerCharacter Helper, string HelperSkillNames)
        {
            EscapeCheck BestCheck = GetBetter(CreateSkill(Creature, "Acrobatics"), CreateSkill(Creature, "Athletics"));
            if (Creature.Combat.UnarmedAttack != null)
            {
                BestCheck = GetBetter(BestCheck, CreateUnarmed(Creature, Creature.Combat.UnarmedAttack));
            }

            foreach (string HelperSkillName in HelperSkillNames.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                BestCheck = GetBetter(BestCheck, CreateSkill(Helper, HelperSkillName));
            }

            return BestCheck;
        }

        private static EscapeCheck GetBetter(EscapeCheck FirstCheck, EscapeCheck SecondCheck)
        {
            if (SecondCheck.Modifier > FirstCheck.Modifier)
            {
                return SecondCheck;
            }

            return FirstCheck;
        }
    }
}
