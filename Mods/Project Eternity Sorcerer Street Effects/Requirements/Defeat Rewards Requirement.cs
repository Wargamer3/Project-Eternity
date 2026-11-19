using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetDefeatRewardsRequirement : SorcererStreetRequirement
    {
        public SorcererStreetDefeatRewardsRequirement()
            : this(null)
        {
        }

        public SorcererStreetDefeatRewardsRequirement(SorcererStreetBattleParams Params)
            : base(SorcererStreetBattleContext.DefeatRewardsRequirement, Params)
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
            return new SorcererStreetDefeatRewardsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
