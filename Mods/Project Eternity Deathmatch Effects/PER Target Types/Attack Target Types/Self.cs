using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public sealed class SelfAttackTargetType : AttackTargetType
    {
        public static string Name = "Attack PER";

        public SelfAttackTargetType()
            : this(null)
        {

        }

        public SelfAttackTargetType(AttackPERParams Params)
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

        public override AutomaticSkillTargetType Copy()
        {
            return new SelfAttackTargetType(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                ActiveEffect.Copy().ExecuteEffect();
            }
        }
    }
}
