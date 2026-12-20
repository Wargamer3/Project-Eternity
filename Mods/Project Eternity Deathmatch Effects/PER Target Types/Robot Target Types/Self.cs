using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public sealed class SelfTargetType : SquadTargetType
    {
        public static string Name = "Squad PER";

        public SelfTargetType()
            : this(null)
        {
        }

        public SelfTargetType(SquadPERParams Params)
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
                ActiveEffect.Copy().ExecuteEffect();
            }
        }

        public override AutomaticSkillTargetType Copy()
        {
            return new SelfTargetType(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
