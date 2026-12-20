using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.TripleThunderScreen
{
    public sealed class SelfAttackTargetType : AttackTargetType
    {
        public static string Name = "Self Attack";

        public SelfAttackTargetType()
            : this(null)
        {

        }

        public SelfAttackTargetType(TripleThunderAttackContext GlobalContext)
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

        public override AutomaticSkillTargetType Copy()
        {
            return new SelfAttackTargetType(GlobalContext);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                ActiveEffect.Copy().ExecuteEffect();
                GlobalContext.OwnerProjectile.ListActiveSkill.AddRange(ActiveEffect.ListFollowingSkill);
            }
        }
    }
}
