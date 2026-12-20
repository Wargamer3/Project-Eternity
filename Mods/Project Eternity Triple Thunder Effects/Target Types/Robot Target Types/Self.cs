using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.TripleThunderScreen
{
    public sealed class SelfTargetType : RobotTargetType
    {
        public static string Name = "Self Robot";

        public SelfTargetType()
            : this(null)
        {
        }

        public SelfTargetType(TripleThunderRobotContext GlobalContext)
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
                ActiveEffect.Copy().ExecuteEffect();
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new SelfTargetType(GlobalContext);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
