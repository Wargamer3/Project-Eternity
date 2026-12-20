using System.IO;
using System.Collections.Generic;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.TripleThunderScreen
{
    public sealed class EnemyTargetType : RobotTargetType
    {
        public static string Name = "Enemy Robot";

        public EnemyTargetType()
            : this(null)
        {
        }

        public EnemyTargetType(TripleThunderRobotContext GlobalContext)
            : base(Name, GlobalContext)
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
                GlobalContext.Target.Effects.AddAndExecuteEffect(ActiveEffect, SkillName);
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            throw new NotImplementedException();
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
