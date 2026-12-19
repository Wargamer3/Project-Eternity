using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetSpellUserGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Spell User Gold";

        private string _Value = "0";

        public SetSpellUserGoldEffect()
            : base(Name, false)
        {
        }

        public SetSpellUserGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            Value = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;

            if (Value.Contains("random.", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            int NewGold = GetNewGold(ResourceEstimates.CreateFormulaParser());
            if (NewGold < 0)
            {
                return false;
            }

            ResourceEstimates.ChangeGold(NewGold - ResourceEstimates.SpellUserGold, 0);
            return true;
        }

        private int GetNewGold(FormulaParser Parser)
        {
            return decimal.ToInt32(decimal.Truncate(decimal.Parse(Parser.Evaluate(Value), CultureInfo.InvariantCulture)));
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            int Gold = GetNewGold(Params.ActiveParser);
            if (Gold < 0)
            {
                return null;
            }

            LocalContext.SpellContext.SpellUser.Gold = Gold;
            Params.Map.UpdateTotalMagic();
            return "Gold set to " + Gold;
        }

        protected override BaseEffect DoCopy()
        {
            return new SetSpellUserGoldEffect(Params) { Value = Value };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            Value = ((SetSpellUserGoldEffect)Copy).Value;
        }

        #region Properties

        [Category("Effect")]
        [Description("The formula for the player's new gold amount.")]
        [DefaultValue("0")]
        public string Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        #endregion
    }
}
