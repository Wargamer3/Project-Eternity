using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetPlayerTransformationRequirement : SorcererStreetRequirement
    {
        public SorcererStreetPlayerTransformationRequirement()
            : this(null)
        {
        }

        public SorcererStreetPlayerTransformationRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattlePlayerTransformationPhase.RequirementName, Params)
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
            return new SorcererStreetPlayerTransformationRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
