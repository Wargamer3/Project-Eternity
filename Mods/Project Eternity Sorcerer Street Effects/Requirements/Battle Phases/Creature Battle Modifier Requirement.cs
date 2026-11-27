using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreatureBattleModifierRequirement : SorcererStreetRequirement
    {
        public SorcererStreetCreatureBattleModifierRequirement()
            : this(null)
        {
        }

        public SorcererStreetCreatureBattleModifierRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleCreatureEnchantModifierPhase.RequirementName, Params)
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
            return new SorcererStreetCreatureBattleModifierRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
