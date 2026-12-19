using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character wears no armor, or armor of the Unarmored category.
    public sealed class CharacterUnarmoredRequirement : LifeSimRequirement
    {
        public CharacterUnarmoredRequirement()
            : this(null)
        {
        }

        public CharacterUnarmoredRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Unarmored", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            Armor WornArmor = Params.BattleContext.Self.Combat.WornArmor;

            return WornArmor == null || string.Equals(WornArmor.Category, "Unarmored", StringComparison.OrdinalIgnoreCase);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterUnarmoredRequirement NewRequirement = new CharacterUnarmoredRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
