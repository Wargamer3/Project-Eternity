using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lowers the value of the condition the triggering creature just gained, which ends at 0, as a fear that is quickly mastered. Read at the Gains Condition moment.
    public sealed class LowersGainedConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Lowers Gained Condition";

        private int _Amount = 1;

        public LowersGainedConditionEffect()
            : base(Name, false)
        {
        }

        public LowersGainedConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            Trigger.TriggeringCreature.Combat.LowerCondition(Trigger.GainedCondition, _Amount);
            return "Lowers " + Trigger.GainedCondition.Name;
        }

        // The AI only eases what happens to a creature that isn't its enemy.
        public override bool PreviewForAI()
        {
            return !Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Self, Params.SpellCastContext.Trigger.TriggeringCreature);
        }

        protected override BaseEffect DoCopy()
        {
            LowersGainedConditionEffect NewEffect = new LowersGainedConditionEffect(Params);
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LowersGainedConditionEffect CopyEffect = (LowersGainedConditionEffect)Copy;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Condition")]
        [Description("How much the value of the condition falls.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
