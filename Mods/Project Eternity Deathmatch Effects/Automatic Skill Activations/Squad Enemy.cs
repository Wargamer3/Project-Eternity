using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class EffectActivationSquadEnemy : AutomaticDeathmatchTargetType
    {
        public static string Name = "Squad Enemy";

        public EffectActivationSquadEnemy()
            : this(null)
        {
        }

        public EffectActivationSquadEnemy(DeathmatchParams Params)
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
            for (int U = Params.GlobalContext.EffectTargetSquad.UnitsAliveInSquad - 1; U >= 0; --U)
            {
                if (ActiveSkillEffect.CanActivate())
                    return true;
            }

            return false;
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

                for (int U = Params.GlobalContext.EffectTargetSquad.UnitsAliveInSquad - 1; U >= 0; --U)
                {
                    Params.Map.ActiveSquad[U].Pilot.Effects.AddAndExecuteEffect(ActiveEffect, SkillName, LifeType);
                }
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new EffectActivationSquadEnemy(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
