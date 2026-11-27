using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAfterDefenseRequirement : SorcererStreetRequirement
    {
        public SorcererStreetAfterDefenseRequirement()
            : this(null)
        {
        }

        public SorcererStreetAfterDefenseRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleAfterDefensePhase.RequirementName, Params)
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
            return new SorcererStreetAfterDefenseRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
