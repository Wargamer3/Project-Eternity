using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has its own body, and not the battle form a spell gives it.
    public sealed class CharacterWithoutBattleFormRequirement : LifeSimRequirement
    {
        public CharacterWithoutBattleFormRequirement()
            : this(null)
        {
        }

        public CharacterWithoutBattleFormRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Without Battle Form", Params)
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
            return !Params.BattleContext.Self.BattleForm.HasForm();
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterWithoutBattleFormRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
