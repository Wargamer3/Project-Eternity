using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while what the character carries does not encumber it.
    public sealed class CharacterUnencumberedRequirement : LifeSimRequirement
    {
        public CharacterUnencumberedRequirement()
            : this(null)
        {
        }

        public CharacterUnencumberedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Unencumbered", Params)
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
            return !Params.BattleContext.Self.Inventory.IsEncumbered();
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterUnencumberedRequirement NewRequirement = new CharacterUnencumberedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
