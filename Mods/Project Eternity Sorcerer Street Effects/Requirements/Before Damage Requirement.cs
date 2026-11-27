using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetBeforeDamageRequirement : SorcererStreetRequirement
    {
        public SorcererStreetBeforeDamageRequirement()
            : this(null)
        {
        }

        public SorcererStreetBeforeDamageRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleBeforeDamagePhase.RequirementName, Params)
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
            return new SorcererStreetBeforeDamageRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
