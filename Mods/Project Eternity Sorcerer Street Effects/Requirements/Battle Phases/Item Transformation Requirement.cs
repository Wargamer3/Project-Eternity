using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetItemTransformationRequirement : SorcererStreetRequirement
    {
        public SorcererStreetItemTransformationRequirement()
            : this(null)
        {
        }

        public SorcererStreetItemTransformationRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleItemTransformationPhase.RequirementName, Params)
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
            return new SorcererStreetItemTransformationRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
