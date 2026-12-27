using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The condition the character just gained lasts less long, when it lasts long enough.
    public sealed class ShortensGainedConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shortens Gained Condition";

        private int _Rounds = 1;
        private int _LeastRounds = 2;

        public ShortensGainedConditionEffect()
            : base(Name, false)
        {
        }

        public ShortensGainedConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rounds = BR.ReadInt32();
            _LeastRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rounds);
            BW.Write(_LeastRounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveCondition GainedCondition = Params.SpellCastContext.Trigger.GainedCondition;
            if (GainedCondition.Rounds >= _LeastRounds)
            {
                GainedCondition.Rounds -= _Rounds;
            }

            return "Shorter " + GainedCondition.Name;
        }

        protected override BaseEffect DoCopy()
        {
            ShortensGainedConditionEffect NewEffect = new ShortensGainedConditionEffect(Params);
            NewEffect._Rounds = _Rounds;
            NewEffect._LeastRounds = _LeastRounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShortensGainedConditionEffect CopyEffect = (ShortensGainedConditionEffect)Copy;
            _Rounds = CopyEffect._Rounds;
            _LeastRounds = CopyEffect._LeastRounds;
        }

        #region Properties

        [Category("Condition")]
        [Description("How many rounds less.")]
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

        [Category("Condition")]
        [Description("The shortest duration that changes, in rounds.")]
        [DefaultValue(2)]
        public int LeastRounds
        {
            get
            {
                return _LeastRounds;
            }

            set
            {
                _LeastRounds = value;
            }
        }

        #endregion
    }
}
