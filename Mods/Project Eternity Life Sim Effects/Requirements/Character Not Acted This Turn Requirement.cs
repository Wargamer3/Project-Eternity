using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid until the character uses its first action of the turn, for what it does as its turn begins.
    public sealed class CharacterNotActedThisTurnRequirement : LifeSimRequirement
    {
        public CharacterNotActedThisTurnRequirement()
            : this(null)
        {
        }

        public CharacterNotActedThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Not Acted This Turn", Params)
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
            return !Params.BattleContext.Self.Combat.HasActedThisTurn;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterNotActedThisTurnRequirement NewRequirement = new CharacterNotActedThisTurnRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
