using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage dice of the weapon are larger for the Strike, up to a d12, as when both barrels are fired.
    public sealed class StrikeDamageDieSizeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Damage Die Size";

        private int _Steps = 1;
        private bool _RaisesFatalDie = false;

        public StrikeDamageDieSizeEffect()
            : base(Name, false)
        {
        }

        public StrikeDamageDieSizeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Steps = BR.ReadInt32();
            _RaisesFatalDie = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Steps);
            BW.Write(_RaisesFatalDie);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            Roll.DiceFaces = PracticeMath.GetLargerDieFaces(Roll.DiceFaces, _Steps);
            if (_RaisesFatalDie)
            {
                Roll.FatalDieSteps += _Steps;
            }

            return "Damage die d" + Roll.DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDamageDieSizeEffect NewEffect = new StrikeDamageDieSizeEffect(Params);

            NewEffect._Steps = _Steps;
            NewEffect._RaisesFatalDie = _RaisesFatalDie;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDamageDieSizeEffect CopyEffect = (StrikeDamageDieSizeEffect)Copy;

            _Steps = CopyEffect._Steps;
            _RaisesFatalDie = CopyEffect._RaisesFatalDie;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many sizes larger the dice are, from d4 to d12.")]
        [DefaultValue(1)]
        public int Steps
        {
            get
            {
                return _Steps;
            }
            set
            {
                _Steps = value;
            }
        }

        [Category("Strike")]
        [Description("Makes the die a fatal weapon takes on a critical hit larger too.")]
        [DefaultValue(false)]
        public bool RaisesFatalDie
        {
            get
            {
                return _RaisesFatalDie;
            }
            set
            {
                _RaisesFatalDie = value;
            }
        }

        #endregion
    }
}
