using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a character that has a deity.
    public sealed class CharacterHasDeityRequirement : LifeSimRequirement
    {
        public CharacterHasDeityRequirement()
            : this(null)
        {
        }

        public CharacterHasDeityRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Deity", Params)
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
            return Params.BattleContext.Self.Deity.RelativePath.Length > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterHasDeityRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
