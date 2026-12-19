using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetOtherPlayerLapBonusRequirement : SorcererStreetRequirement
    {
        public SorcererStreetOtherPlayerLapBonusRequirement()
            : this(null)
        {
        }

        public SorcererStreetOtherPlayerLapBonusRequirement(SorcererStreetBattleParams Params)
            : base(SorcererStreetMap.OtherPlayerLapBonusRequirementName, Params)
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
            return new SorcererStreetOtherPlayerLapBonusRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
