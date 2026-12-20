using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetSelfTargetType : SorcererStreetAutomaticTargetType
    {
        public static string Name = SelfTargetType;

        public SorcererStreetSelfTargetType()
            : this(null)
        {
        }

        public SorcererStreetSelfTargetType(SorcererStreetBattleParams Params)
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
            return new SorcererStreetSelfTargetType(Params);
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
        }
    }
}
