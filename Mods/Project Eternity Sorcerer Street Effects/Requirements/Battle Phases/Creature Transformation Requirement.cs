using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreatureTransformationRequirement : SorcererStreetRequirement
    {
        public SorcererStreetCreatureTransformationRequirement()
            : this(null)
        {
        }

        public SorcererStreetCreatureTransformationRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleCreatureTransformationPhase.RequirementName, Params)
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
            return new SorcererStreetCreatureTransformationRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
