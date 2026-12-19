using System;
using System.IO;
using System.ComponentModel;
using System.Globalization;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class GainGoldEffect : SorcererStreetEffect
    {

        public enum Targets { Self, Opponent, SourcePlayer, SelectedPlayer }

        public static string Name = "Sorcerer Street Gain Gold";

        private Targets _Target;
        private string _Value;


        private string _BattleAnimation = string.Empty;

        public GainGoldEffect()
            : base(Name, false)
        {
            _Value = string.Empty;
        }

        public GainGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Value = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _Value = BR.ReadString();
            BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write(_Value);
            BW.Write(BattleAnimation);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo TargetCreature = LocalContext.SelfCreature;
            Player GoldRecipient;

            switch (_Target)
            {
                case Targets.SourcePlayer:
                    GoldRecipient = LocalContext.EnchantmentSourcePlayer;
                    if (GoldRecipient == null)
                    {
                        GoldRecipient = LocalContext.SpellContext.SpellUser;
                    }
                    break;

                case Targets.SelectedPlayer:
                    GoldRecipient = LocalContext.SpellContext.Target;
                    break;

                case Targets.Opponent:
                    TargetCreature = LocalContext.OpponentCreature;
                    GoldRecipient = TargetCreature.Owner;
                    break;

                default:
                    GoldRecipient = TargetCreature.Owner;
                    break;
            }

            int GoldChange = GetGoldChange(Params.ActiveParser, GoldRecipient.Gold);
            GoldRecipient.Gold = checked(GoldRecipient.Gold + GoldChange);
            if (Params.Map != null)
            {
                Params.Map.UpdateTotalMagic();
            }
            if (BattleAnimation.Length > 0 && LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                Params.GlobalContext.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(TargetCreature, BattleAnimation));
            }
            if (GoldChange < 0)
            {
                return "Lost " + -(long)GoldChange + " Gold";
            }
            return "Gained " + GoldChange + " Gold";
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

            FormulaParser Parser = ResourceEstimates.CreateFormulaParser();
            if (_Target == Targets.SourcePlayer || ResourceEstimates.SpellContext.Target == ResourceEstimates.SpellContext.SpellUser)
            {
                ResourceEstimates.ChangeGold(GetGoldChange(Parser, ResourceEstimates.SpellUserGold), 0);
            }
            else
            {
                ResourceEstimates.ChangeGold(0, GetGoldChange(Parser, ResourceEstimates.TargetGold));
            }
            return true;
        }

        private int GetGoldChange(FormulaParser Parser, int CurrentGold)
        {
            int GoldChange = decimal.ToInt32(decimal.Truncate(decimal.Parse(Parser.Evaluate(_Value), CultureInfo.InvariantCulture)));
            if (GoldChange < 0)
            {
                GoldChange = Math.Max(-Math.Max(0, CurrentGold), GoldChange);
            }
            return GoldChange;
        }

        protected override BaseEffect DoCopy()
        {
            GainGoldEffect NewEffect = new GainGoldEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._Value = _Value;
            NewEffect.BattleAnimation = BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GainGoldEffect NewEffect = (GainGoldEffect)Copy;

            _Target = NewEffect._Target;
            _Value = NewEffect._Value;
            BattleAnimation = NewEffect.BattleAnimation;
        }

        #region Properties

        [CategoryAttribute(""),
        DescriptionAttribute("The Target."),
        DefaultValueAttribute(0)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("Amount of gold to gain or lose."),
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

        [Category("Animation")]
        [Description("The animation played when the effect awards gold in battle.")]
        [DefaultValue("")]
        public string BattleAnimation
        {
            get
            {
                return _BattleAnimation;
            }
            set
            {
                _BattleAnimation = value;
            }
        }

        #endregion
    }
}
