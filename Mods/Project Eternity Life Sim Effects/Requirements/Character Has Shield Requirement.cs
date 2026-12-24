using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a shield to raise: the one it holds, or that of a spell.
    public sealed class CharacterHasShieldRequirement : LifeSimRequirement
    {
        public CharacterHasShieldRequirement()
            : this(null)
        {
        }

        public CharacterHasShieldRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Shield", Params)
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
            return ShieldBlock.HasShieldToRaise(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterHasShieldRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
