using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LifeSimSelfTargetType : LifeSimAutomaticTargetType
    {
        public LifeSimSelfTargetType()
            : this(null)
        {
        }

        public LifeSimSelfTargetType(LifeSimCharacterParams Params)
            : base(SelfTargetName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect)
        {
            return ActiveSkillEffect.CanActivate();
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                Params.ActivationContext.User = Params.BattleContext.Self;
                Params.ActivationContext.Target = Params.BattleContext.Opponent;
                ActiveEffect.Copy().ExecuteEffect();
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new LifeSimSelfTargetType(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
