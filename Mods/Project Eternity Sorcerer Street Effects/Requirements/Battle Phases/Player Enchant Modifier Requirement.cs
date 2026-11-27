using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetPlayerEnchantModifierRequirement : SorcererStreetRequirement
    {
        public SorcererStreetPlayerEnchantModifierRequirement()
            : this(null)
        {
        }

        public SorcererStreetPlayerEnchantModifierRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattlePlayerEnchantModifierPhase.RequirementName, Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetPlayerEnchantModifierRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
