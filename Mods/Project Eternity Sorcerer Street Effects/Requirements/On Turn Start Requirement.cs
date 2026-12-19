using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetOnTurnStartRequirement : SorcererStreetRequirement
    {
        public SorcererStreetOnTurnStartRequirement()
            : this(null)
        {
        }

        public SorcererStreetOnTurnStartRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelPlayerDefault.TurnStartRequirementName, Params)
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
            return new SorcererStreetOnTurnStartRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
