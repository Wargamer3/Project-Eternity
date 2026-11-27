using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreatureCombinationRequirement : SorcererStreetRequirement
    {
        public SorcererStreetCreatureCombinationRequirement()
            : this(null)
        {
        }

        public SorcererStreetCreatureCombinationRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleCreatureCombinationPhase.RequirementName, Params)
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
            return new SorcererStreetCreatureCombinationRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
