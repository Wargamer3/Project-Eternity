using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetItemDefeatRewardsRequirement : SorcererStreetRequirement
    {
        public SorcererStreetItemDefeatRewardsRequirement()
            : this(null)
        {
        }

        public SorcererStreetItemDefeatRewardsRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleItemDefeatRewardsPhase.RequirementName, Params)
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

        public override bool CanActicateManually(string ManualActivationName)
        {
            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            return ManualActivationName == SkillRequirementName && BattleContext.CanUseDefeatAbilities(BattleContext.SelfCreature);
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetItemDefeatRewardsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
