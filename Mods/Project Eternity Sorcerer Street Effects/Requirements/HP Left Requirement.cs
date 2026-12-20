using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetHPLeftRequirement : SorcererStreetRequirement
    {

        public enum Targets { Self, Opponent }

        public enum HPKinds { FinalHP, HPWithoutLandBonus, MaxHP }

        private Targets _Target;
        private HPKinds _HPKind;
        private Operators.LogicOperators _LogicOperator;
        private Operators.NumberTypes _NumberType;
        private string _HPLeft;

        public SorcererStreetHPLeftRequirement()
            : this(null)
        {
            _Target = Targets.Self;
            _LogicOperator = Operators.LogicOperators.LowerOrEqual;
            _NumberType = Operators.NumberTypes.Relative;
            _HPLeft = string.Empty;
        }

        public SorcererStreetHPLeftRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street HP Left", Params)
        {
            _Target = Targets.Self;
            _LogicOperator = Operators.LogicOperators.LowerOrEqual;
            _NumberType = Operators.NumberTypes.Relative;
            _HPLeft = string.Empty;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_LogicOperator);
            BW.Write((byte)_NumberType);
            BW.Write(_HPLeft);
            BW.Write((byte)_HPKind);
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _NumberType = (Operators.NumberTypes)BR.ReadByte();
            _HPLeft = BR.ReadString();
            _HPKind = (HPKinds)BR.ReadByte();
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo TargetCreature = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = Params.GlobalContext.OpponentCreature;
            }

            int CreatureHP = GetMeasuredHP(TargetCreature);
            int CreatureMaxHP = TargetCreature.Creature.MaxHP;

            if (_NumberType == Operators.NumberTypes.Absolute)
            {
                int HPLeftFinal = int.Parse(Params.ActiveParser.Evaluate(HPLeft), CultureInfo.InvariantCulture);
                return Operators.CompareValue(LogicOperator, CreatureHP, HPLeftFinal);
            }
            else
            {
                int ExpectedHPPercent = int.Parse(Params.ActiveParser.Evaluate(HPLeft), CultureInfo.InvariantCulture);
                int HPPercent = (CreatureHP * 100) / CreatureMaxHP;
                return Operators.CompareValue(LogicOperator, HPPercent, ExpectedHPPercent);
            }
        }

        private int GetMeasuredHP(BattleCreatureInfo TargetCreature)
        {
            switch (_HPKind)
            {
                case HPKinds.HPWithoutLandBonus:
                    return TargetCreature.Creature.CurrentHP + TargetCreature.BonusHP;

                case HPKinds.MaxHP:
                    return TargetCreature.Creature.MaxHP;

                default:
                    return TargetCreature.FinalHP;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetHPLeftRequirement NewRequirement = new SorcererStreetHPLeftRequirement(Params);

            NewRequirement._Target = _Target;
            NewRequirement._HPKind = _HPKind;
            NewRequirement._LogicOperator = _LogicOperator;
            NewRequirement._NumberType = _NumberType;
            NewRequirement._HPLeft = _HPLeft;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetHPLeftRequirement CopyRequirement = (SorcererStreetHPLeftRequirement)Copy;

            _Target = CopyRequirement._Target;
            _HPKind = CopyRequirement._HPKind;
            _LogicOperator = CopyRequirement._LogicOperator;
            _NumberType = CopyRequirement._NumberType;
            _HPLeft = CopyRequirement._HPLeft;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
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
        [Description("Which HP is compared: the final battle HP, the HP without the land bonus, or the maximum HP.")]
        [DefaultValue(HPKinds.FinalHP)]
        public HPKinds HPKind
        {
            get
            {
                return _HPKind;
            }
            set
            {
                _HPKind = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public Operators.NumberTypes NumberType
        {
            get
            {
                return _NumberType;
            }
            set
            {
                _NumberType = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public string HPLeft
        {
            get
            {
                return _HPLeft;
            }
            set
            {
                _HPLeft = value;
            }
        }

        #endregion
    }
}
