using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAfterBattleRecoveryRequirement : SorcererStreetRequirement
    {
        public SorcererStreetAfterBattleRecoveryRequirement()
            : this(null)
        {
        }

        public SorcererStreetAfterBattleRecoveryRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleAfterRecoveryPhase.RequirementName, Params)
        {
        }

        public override bool CanActicateManually(string ManualActivationName)
        {
            if (!base.CanActicateManually(ManualActivationName))
            {
                return false;
            }

            return Params.GlobalContext.SelfCreature.FinalHP > 0 && !Params.GlobalContext.SelfCreature.Creature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Battle);
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetAfterBattleRecoveryRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
