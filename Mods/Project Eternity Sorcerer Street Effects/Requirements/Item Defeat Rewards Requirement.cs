using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetItemDefeatRewardsRequirement : SorcererStreetRequirement
    {
        public SorcererStreetItemDefeatRewardsRequirement()
            : this(null)
        {
        }

        public SorcererStreetItemDefeatRewardsRequirement(SorcererStreetBattleParams Params)
            : base(SorcererStreetBattleContext.ItemDefeatRewardsRequirement, Params)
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
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetItemDefeatRewardsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
