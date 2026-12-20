using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeStatsEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        // Final changes battle stats. Base changes the creature's own stats.
        // Final stats change only for this battle. Base stats change on the creature card.
        public enum Stats { FinalST, BaseST, FinalHP, BaseHP, MaxHP, MaxHPWithoutHealing }

        public static string Name = "Sorcerer Street Change Stats";
        private const int MediumEffectiveness = 4;
        private const int HighEffectiveness = 7;
        private const int LowMinimumHeal = 10;
        private const int MediumMinimumHeal = 20;
        private const int HighMinimumHeal = 30;

        private Targets _Target;
        private Stats _Stat;
        private SignOperators _SignOperator;
        private string _Value;


        public ChangeStatsEffect()
            : base(Name, false)
        {
            _Target = Targets.Self;
            _Stat = Stats.FinalST;
            _SignOperator = SignOperators.PlusEqual;
            _Value = string.Empty;
        }

        public ChangeStatsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Target = Targets.Self;
            _Stat = Stats.FinalST;
            _SignOperator = SignOperators.PlusEqual;
            _Value = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _Stat = (Stats)BR.ReadByte();
            _SignOperator = (SignOperators)BR.ReadByte();
            _Value = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_Stat);
            BW.Write((byte)_SignOperator);
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            int StatChangeOperand = GetSpellStatChangeOperand(ExpectedCreatureState.MaxHP, out bool UseStatChangeOperand);
            if (!UseStatChangeOperand)
            {
                return false;
            }

            switch (_Stat)
            {
                case Stats.BaseST:
                    ExpectedCreatureState.ST = Math.Clamp(ApplyOperator(ExpectedCreatureState.ST, StatChangeOperand), 0, 100);
                    return true;

                case Stats.BaseHP:
                    int PreviousHP = ExpectedCreatureState.HP;
                    ExpectedCreatureState.HP = Math.Clamp(ApplyOperator(ExpectedCreatureState.HP, StatChangeOperand), 0, ExpectedCreatureState.MaxHP);
                    if (ExpectedCreatureState.HP > PreviousHP && Params.AIEffectPreview.SpellContext != null
                        && ExpectedCreatureState.MaxHP - PreviousHP < GetMinimumHealAI(Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness))
                    {
                        Params.AIEffectPreview.TargetExcludedByAI = true;
                    }

                    return true;

                case Stats.FinalST:
                    ExpectedCreatureState.BonusST = ApplyOperator(ExpectedCreatureState.BonusST, StatChangeOperand);
                    return true;

                case Stats.FinalHP:
                    ExpectedCreatureState.BonusHP = ApplyOperator(ExpectedCreatureState.BonusHP, StatChangeOperand);
                    return true;

                case Stats.MaxHP:
                case Stats.MaxHPWithoutHealing:
                    int PreviousMaxHP = ExpectedCreatureState.MaxHP;
                    ExpectedCreatureState.MaxHP = Math.Clamp(ApplyOperator(ExpectedCreatureState.MaxHP, StatChangeOperand), 0, 100);
                    if (_Stat == Stats.MaxHP)
                    {
                        ExpectedCreatureState.HP += ExpectedCreatureState.MaxHP - PreviousMaxHP;
                    }
                    ExpectedCreatureState.HP = Math.Clamp(ExpectedCreatureState.HP, 0, ExpectedCreatureState.MaxHP);
                    return true;

                default:
                    return false;
            }
        }

        private static int GetMinimumHealAI(int SpellEffectiveness)
        {
            if (SpellEffectiveness < MediumEffectiveness)
            {
                return LowMinimumHeal;
            }

            if (SpellEffectiveness < HighEffectiveness)
            {
                return MediumMinimumHeal;
            }

            return HighMinimumHeal;
        }

        private int GetSpellStatChangeOperand(int MaxHP, out bool UseReturnedResult)
        {
            if (string.Equals(_Value, "selfcreature.mhp", StringComparison.OrdinalIgnoreCase))
            {
                UseReturnedResult = true;
                return MaxHP;
            }

            UseReturnedResult = int.TryParse(_Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int StatChangeOperand) && (StatChangeOperand != 0
                || (_SignOperator != SignOperators.DividedEqual && _SignOperator != SignOperators.ModuloEqual));

            return StatChangeOperand;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo TargetCreature = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = LocalContext.OpponentCreature;
            }

            int StatChangeOperand = int.Parse(Params.ActiveParser.Evaluate(_Value), CultureInfo.InvariantCulture);
            CreatureCard Creature = TargetCreature.Creature;
            string StatChangeMessage;

            bool ChangesHP = _Stat != Stats.FinalST && _Stat != Stats.BaseST;
            if (ChangesHP && LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle
                && Creature.IsHPProtected(LocalContext.EffectActivationPhase))
            {
                return "Protected";
            }

            switch (_Stat)
            {
                case Stats.FinalST:
                    int PreviousFinalST = TargetCreature.FinalST;
                    TargetCreature.BonusST = ApplyOperator(PreviousFinalST, StatChangeOperand) - Creature.CurrentST;
                    return GetSTOrHPMessage("ST", PreviousFinalST, TargetCreature.FinalST);

                case Stats.BaseST:
                    int PreviousBaseST = Creature.CurrentST;
                    Creature.CurrentST = Math.Clamp(ApplyOperator(PreviousBaseST, StatChangeOperand), 0, 100);
                    return GetSTOrHPMessage("ST", PreviousBaseST, Creature.CurrentST);

                case Stats.FinalHP:
                    int PreviousFinalHP = TargetCreature.FinalHP;
                    TargetCreature.BonusHP = ApplyOperator(PreviousFinalHP, StatChangeOperand) - Creature.CurrentHP - TargetCreature.LandHP;
                    ClearHPOnDefeat(TargetCreature);
                    StatChangeMessage = GetSTOrHPMessage("HP", PreviousFinalHP, TargetCreature.FinalHP);
                    break;

                case Stats.BaseHP:
                    int PreviousBaseHP = Creature.CurrentHP;
                    Creature.CurrentHP = Math.Max(0, Math.Min(Creature.MaxHP, ApplyOperator(PreviousBaseHP, StatChangeOperand)));
                    ClearHPOnDefeat(TargetCreature);
                    StatChangeMessage = GetSTOrHPMessage("HP", PreviousBaseHP, Creature.CurrentHP);
                    break;

                case Stats.MaxHP:
                case Stats.MaxHPWithoutHealing:
                    int PreviousMaxHP = Creature.MaxHP;
                    int PreviousCurrentHP = Creature.CurrentHP;
                    Creature.MaxHP = Math.Clamp(ApplyOperator(PreviousMaxHP, StatChangeOperand), 0, 100);
                    if (_Stat == Stats.MaxHP)
                    {
                        Creature.CurrentHP += Creature.MaxHP - PreviousMaxHP;
                    }
                    Creature.CurrentHP = Math.Max(0, Math.Min(Creature.MaxHP, Creature.CurrentHP));
                    ClearHPOnDefeat(TargetCreature);
                    StatChangeMessage = GetSignedStatChangeMessage("MHP", Creature.MaxHP - PreviousMaxHP);
                    if (Creature.CurrentHP != PreviousCurrentHP)
                    {
                        StatChangeMessage += " " + GetSignedStatChangeMessage("HP", Creature.CurrentHP - PreviousCurrentHP);
                    }
                    break;

                default:
                    return null;
            }

            Params.RemoveDeadBattleCreaturesFromBoard();
            return StatChangeMessage;
        }

        private static void ClearHPOnDefeat(BattleCreatureInfo TargetCreature)
        {
            if (TargetCreature.Creature.CurrentHP <= 0 || TargetCreature.FinalHP <= 0)
            {
                TargetCreature.Creature.CurrentHP = 0;
                TargetCreature.BonusHP = 0;
                TargetCreature.LandHP = 0;
            }
        }

        private string GetSTOrHPMessage(string Stat, int PreviousStat, int CurrentStat)
        {
            if (_SignOperator == SignOperators.Equal)
            {
                return Stat + "=" + CurrentStat.ToString(CultureInfo.InvariantCulture);
            }

            return GetSignedStatChangeMessage(Stat, CurrentStat - PreviousStat);
        }

        private static string GetSignedStatChangeMessage(string Stat, int StatChange)
        {
            return Stat + StatChange.ToString("+0;-0", CultureInfo.InvariantCulture);
        }

        private int ApplyOperator(int CurrentValue, int Value)
        {
            switch (_SignOperator)
            {
                case SignOperators.Equal:
                    return Value;

                case SignOperators.PlusEqual:
                    return CurrentValue + Value;

                case SignOperators.MinusEqual:
                    return CurrentValue - Value;

                case SignOperators.MultiplicatedEqual:
                    return CurrentValue * Value;

                case SignOperators.DividedEqual:
                    return CurrentValue / Value;

                case SignOperators.ModuloEqual:
                    return CurrentValue % Value;

                default:
                    return CurrentValue;
            }
        }

        protected override BaseEffect DoCopy()
        {
            ChangeStatsEffect NewEffect = new ChangeStatsEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._Stat = _Stat;
            NewEffect._SignOperator = _SignOperator;
            NewEffect._Value = _Value;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeStatsEffect NewEffect = (ChangeStatsEffect)Copy;

            _Target = NewEffect._Target;
            _Stat = NewEffect._Stat;
            _SignOperator = NewEffect._SignOperator;
            _Value = NewEffect._Value;
        }

        #region Properties

        [Category("Effects")]
        [Description("The creature whose stat changes.")]
        [DefaultValue(Targets.Self)]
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

        [Category("Effects")]
        [Description("The battle or creature stat to change.")]
        [DefaultValue(Stats.FinalST)]
        public Stats Stat
        {
            get
            {
                return _Stat;
            }
            set
            {
                _Stat = value;
            }
        }

        [Category("Effects")]
        [Description("The arithmetic operation to apply to the stat.")]
        [DefaultValue(SignOperators.PlusEqual)]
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

        [Category("Effects")]
        [Description("The formula that supplies the number used by the arithmetic operation.")]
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
