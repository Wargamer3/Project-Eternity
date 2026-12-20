using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetLateDefeatRequirement : SorcererStreetRequirement
    {
        public SorcererStreetLateDefeatRequirement()
            : this(null)
        {
        }

        public SorcererStreetLateDefeatRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleLateDefeatPhase.RequirementName, Params)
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
            return new SorcererStreetLateDefeatRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
