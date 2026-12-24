using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetScrollAttackHitsRequirement : SorcererStreetRequirement
    {
        public SorcererStreetScrollAttackHitsRequirement()
            : this(null)
        {
        }

        public SorcererStreetScrollAttackHitsRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleAttackDamagePhase.ScrollHitRequirementName, Params)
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
            BattleCreatureInfo Attacker = BattleContext.SelfCreature;
            BattleCreatureInfo Defender = BattleContext.OpponentCreature;

            return BattleContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Attacker.FinalHP > 0 && Defender.FinalHP > 0 && !Attacker.DisplacedFromBattle
                && !Defender.DisplacedFromBattle && Attacker.Creature.GetCurrentAbilities(BattleContext.EffectActivationPhase).ScrollAttack
                && !Defender.Creature.GetCurrentAbilities(BattleContext.EffectActivationPhase).NeutralizesAttackType(ActionPanelBattleAttackDamagePhase.AttackTypes.Scrolls);
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetScrollAttackHitsRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
