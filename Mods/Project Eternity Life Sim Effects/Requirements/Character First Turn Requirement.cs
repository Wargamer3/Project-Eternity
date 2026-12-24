using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid during the first turn of the character in the fight.
    public sealed class CharacterFirstTurnRequirement : LifeSimRequirement
    {
        public CharacterFirstTurnRequirement()
            : this(null)
        {
        }

        public CharacterFirstTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character First Turn", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            return Params.BattleContext.Fight.Acting == Self && Self.Combat.HasOnlyStartedFirstTurn();
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterFirstTurnRequirement NewRequirement = new CharacterFirstTurnRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
