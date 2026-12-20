using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class EffectActivationEnemy : AutomaticDeathmatchTargetType
    {
        public static string Name = "Enemy";

        public EffectActivationEnemy()
            : this(null)
        {
        }

        public EffectActivationEnemy(DeathmatchParams Params)
            : base(Name, Params)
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
                string LifeType = "";

                if (ActiveEffect.Lifetime[0].LifetimeType == SkillEffect.LifetimeTypeTurns)
                {
                    LifeType = SkillEffect.LifetimeTypeTurns + Params.Map.ActivePlayerIndex;
                }

                Params.GlobalContext.EffectTargetUnit.Pilot.Effects.AddAndExecuteEffect(ActiveEffect, SkillName, LifeType);
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new EffectActivationEnemy(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
