using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The condition the opponent just gained lasts longer, when it lasts a number of rounds. Runs at the Gains Condition moment.
    public sealed class LengthensGainedConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Lengthens Gained Condition";

        private int _Rounds = 1;

        public LengthensGainedConditionEffect()
            : base(Name, false)
        {
        }

        public LengthensGainedConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveCondition GainedCondition = Params.SpellCastContext.Trigger.GainedCondition;
            if (GainedCondition.Rounds > 0)
            {
                GainedCondition.Rounds += _Rounds;
            }

            return "Longer " + GainedCondition.Name;
        }

        protected override BaseEffect DoCopy()
        {
            LengthensGainedConditionEffect NewEffect = new LengthensGainedConditionEffect(Params);
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LengthensGainedConditionEffect CopyEffect = (LengthensGainedConditionEffect)Copy;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The rounds added.")]
        [DefaultValue(1)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }

            set
            {
                _Rounds = value;
            }
        }

        #endregion
    }
}
