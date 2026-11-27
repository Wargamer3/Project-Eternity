using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The creature's HP and MHP can be changed: it has no HP protection.
    public sealed class SorcererStreetNotHPProtectedRequirement : SorcererStreetRequirement
    {
        public SorcererStreetNotHPProtectedRequirement()
            : this(null)
        {
        }

        public SorcererStreetNotHPProtectedRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Not HP Protected", Params)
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
            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            return !BattleContext.SelfCreature.Creature.GetCurrentAbilities(BattleContext.EffectActivationPhase).HPProtection;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetNotHPProtectedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
