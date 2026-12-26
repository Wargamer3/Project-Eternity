using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Another way a character can make its maneuvers: with another skill, or with another attribute than Strength.
    public sealed class ManeuverSkill
    {
        private readonly string[] ArrayManeuverName;
        private readonly string SkillName;
        private readonly string AttributeName;
        private readonly string AttackTraitPath;

        public ManeuverSkill(string ManeuverNames, string SkillName, string AttributeName, string AttackTraitPath)
        {
            ArrayManeuverName = ManeuverNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            this.SkillName = SkillName;
            this.AttributeName = AttributeName;
            this.AttackTraitPath = AttackTraitPath;
        }

        public bool IsFor(PlayerCharacter Character, string ManeuverName)
        {
            return Array.IndexOf(ArrayManeuverName, ManeuverName) >= 0 && (AttackTraitPath.Length == 0 || HasAttackWithTrait(Character));
        }

        private bool HasAttackWithTrait(PlayerCharacter Character)
        {
            foreach (Weapon OwnAttack in Character.UnarmedAttacks.GetReactionWeapons())
            {
                if (OwnAttack.ListTraitsRelativePath.Contains(AttackTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // The modifier of the check, before the penalties of the weapon it is made with.
        public int GetModifier(PlayerCharacter Character, List<string> ListCheckName)
        {
            string RolledSkill = "Athletics";
            int AttributeChange = 0;
            if (SkillName.Length > 0)
            {
                RolledSkill = SkillName;
            }

            PlayerCharacter.CharacterStats OtherAttribute;
            if (Enum.TryParse(AttributeName, out OtherAttribute))
            {
                AttributeChange = Character.GetAttributeModifier(OtherAttribute) - Character.GetAttributeModifier(PlayerCharacter.CharacterStats.STR);
            }

            return Character.Combat.GetSkillAttackModifier(RolledSkill) + AttributeChange + Character.ActiveSpells.GetExtraSkillBonus(RolledSkill, ListCheckName)
                - Character.Combat.CircumstancePenalty(RolledSkill);
        }
    }
}
