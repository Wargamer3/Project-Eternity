using System.IO;
using System.Collections.Generic;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.TripleThunderScreen
{
    public sealed class AllTargetType : RobotTargetType
    {
        public static string Name = "All Robot";

        public AllTargetType()
            : this(null)
        {
        }

        public AllTargetType(TripleThunderRobotContext GlobalContext)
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
            foreach (Layer ActiveLayer in GlobalContext.Map.ListLayer)
            {
                foreach (RobotAnimation ActiveRobot in ActiveLayer.DicRobot.Values)
                {
                    GlobalContext.Target = ActiveRobot;
                    if (ActiveSkillEffect.CanActivate())
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            foreach (BaseEffect ActiveEffect in ListEffect)
            {
                foreach (Layer ActiveLayer in GlobalContext.Map.ListLayer)
                {
                    foreach (RobotAnimation ActiveRobot in ActiveLayer.DicRobot.Values)
                    {
                        GlobalContext.Target = ActiveRobot;
                        if (ActiveEffect.CanActivate())
                        {
                            ActiveRobot.Effects.AddAndExecuteEffect(ActiveEffect, SkillName);
                        }
                    }
                }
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
