using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SteaGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Steal Gold";

        private string _Value;

        public SteaGoldEffect()
            : base(Name, false)
        {
            _Value = string.Empty;
        }

        public SteaGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Value = string.Empty;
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
            Player PlayerGainingGold = LocalContext.SelfCreature.Owner;
            Player PlayerLosingGold = LocalContext.OpponentCreature.Owner;

            if (LocalContext.SpellContext != null)
            {
                PlayerGainingGold = LocalContext.SpellContext.SpellUser;
                PlayerLosingGold = LocalContext.SpellContext.Target;
            }

            int GoldToSteal = GetGoldToSteal(Params.ActiveParser, PlayerLosingGold.Gold);

            PlayerLosingGold.Gold -= GoldToSteal;
            PlayerGainingGold.Gold += GoldToSteal;
            if (Params.Map != null)
            {
                Params.Map.UpdateTotalMagic();
            }

            string GoldStolenMessage = "Stole " + GoldToSteal;
            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                Params.GlobalContext.AbilityPlayback.QueueAnimation(new BattleCreatureMessage(LocalContext.OpponentCreature, GoldStolenMessage));
            }
            return GoldStolenMessage;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;

            if (_Value.Contains("random.", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (ResourceEstimates.SpellContext.Target != ResourceEstimates.SpellContext.SpellUser)
            {
                int GoldToSteal = GetGoldToSteal(ResourceEstimates.CreateFormulaParser(), ResourceEstimates.TargetGold);
                ResourceEstimates.ChangeGold(GoldToSteal, -GoldToSteal);
            }
            return true;
        }

        private int GetGoldToSteal(FormulaParser Parser, int VictimGold)
        {
            int GoldToSteal = decimal.ToInt32(decimal.Truncate(decimal.Parse(Parser.Evaluate(_Value), CultureInfo.InvariantCulture)));
            return Math.Clamp(GoldToSteal, 0, Math.Max(0, VictimGold));
        }

        protected override BaseEffect DoCopy()
        {
            SteaGoldEffect NewEffect = new SteaGoldEffect(Params);

            NewEffect._Value = _Value;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SteaGoldEffect NewEffect = (SteaGoldEffect)Copy;

            _Value = NewEffect._Value;
        }

        #region Properties

        [CategoryAttribute(""),
        DescriptionAttribute("How much to steal."),
        DefaultValueAttribute(0)]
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
