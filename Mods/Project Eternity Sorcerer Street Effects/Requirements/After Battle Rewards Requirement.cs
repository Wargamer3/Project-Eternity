using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAfterBattleRewardsRequirement : SorcererStreetRequirement
    {
        public SorcererStreetAfterBattleRewardsRequirement()
            : this(null)
        {
        }

        public SorcererStreetAfterBattleRewardsRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleAfterBattleRewardsPhase.RequirementName, Params)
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
            return new SorcererStreetAfterBattleRewardsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
