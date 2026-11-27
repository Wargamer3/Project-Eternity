using System;
using System.IO;
using System.ComponentModel;
using System.Globalization;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeTollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Change Toll";

        private SignOperators _SignOperator;
        private string _TollModifier;

        public ChangeTollEffect()
            : base(Name, false)
        {
            _SignOperator = SignOperators.PlusEqual;
            _TollModifier = string.Empty;
        }

        public ChangeTollEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _SignOperator = SignOperators.PlusEqual;
            _TollModifier = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _SignOperator = (SignOperators)BR.ReadByte();
            _TollModifier = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_SignOperator);
            BW.Write(_TollModifier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            decimal TollModifierValue = decimal.Parse(Params.ActiveParser.Evaluate(_TollModifier), CultureInfo.InvariantCulture);

            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ListTollModifier.Add(new ValueModifier(_SignOperator, TollModifierValue));

            return "Toll " + _SignOperator + " " + TollModifierValue.ToString(CultureInfo.InvariantCulture);
        }

        protected override BaseEffect DoCopy()
        {
            ChangeTollEffect NewEffect = new ChangeTollEffect(Params);

            NewEffect._SignOperator = _SignOperator;
            NewEffect._TollModifier = _TollModifier;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeTollEffect NewEffect = (ChangeTollEffect)Copy;

            _SignOperator = NewEffect._SignOperator;
            _TollModifier = NewEffect._TollModifier;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public SignOperators SignOperator
        {
            get
            {
                return _SignOperator;
            }
            set
            {
                _SignOperator = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public string TollModifier
        {
            get
            {
                return _TollModifier;
            }
            set
            {
                _TollModifier = value;
            }
        }

        #endregion
    }
}
