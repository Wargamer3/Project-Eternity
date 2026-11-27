using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAfterOpponentRegenerationRequirement : SorcererStreetRequirement
    {
        public SorcererStreetAfterOpponentRegenerationRequirement()
            : this(null)
        {
        }

        public SorcererStreetAfterOpponentRegenerationRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleAfterOpponentRegenerationPhase.RequirementName, Params)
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
            return new SorcererStreetAfterOpponentRegenerationRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
