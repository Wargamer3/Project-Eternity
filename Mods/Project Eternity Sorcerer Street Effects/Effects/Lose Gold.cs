using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player loses gold, never more than they have.
    public sealed class LoseGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Lose Gold";

        private string _Value = string.Empty;

        public LoseGoldEffect()
            : this(null)
        {
        }

        public LoseGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Value = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player GoldOwner = LocalContext.SelfCreature.Owner;
            int GoldToLose = decimal.ToInt32(decimal.Truncate(decimal.Parse(Params.ActiveParser.Evaluate(_Value), CultureInfo.InvariantCulture)));
            int GoldLost = Math.Clamp(GoldToLose, 0, Math.Max(0, GoldOwner.Gold));
            GoldOwner.Gold -= GoldLost;
            Params.Map.UpdateTotalMagic();
            return "Lost " + GoldLost + " Gold";
        }

        protected override BaseEffect DoCopy()
        {
            LoseGoldEffect NewEffect = new LoseGoldEffect(Params);
            NewEffect._Value = _Value;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LoseGoldEffect SourceEffect = (LoseGoldEffect)Copy;
            _Value = SourceEffect._Value;
        }

        #region Properties

        [Category("Effects")]
        [Description("The formula for the gold lost. The player never loses more gold than they have.")]
        [DefaultValue("")]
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
