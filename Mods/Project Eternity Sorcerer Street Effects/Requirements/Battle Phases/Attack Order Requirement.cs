using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAttackOrderRequirement : SorcererStreetRequirement
    {
        public SorcererStreetAttackOrderRequirement()
            : this(null)
        {
        }

        public SorcererStreetAttackOrderRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleAttackOrderPhase.RequirementName, Params)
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
            return new SorcererStreetAttackOrderRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
