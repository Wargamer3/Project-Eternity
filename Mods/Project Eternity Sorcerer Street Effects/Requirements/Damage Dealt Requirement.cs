using System.IO;
using System.ComponentModel;
using System.Globalization;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetDamageDealtRequirement : SorcererStreetRequirement
    {

        public enum DamageDealers { Self, Opponent }

        private DamageDealers _DamageDealer;
        private Operators.LogicOperators _LogicOperator;
        private string _DamageThresholdFormula;

        public SorcererStreetDamageDealtRequirement()
            : this(null)
        {
        }

        public SorcererStreetDamageDealtRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Damage Dealt", Params)
        {
            _DamageDealer = DamageDealers.Self;
            _LogicOperator = Operators.LogicOperators.LowerOrEqual;
            _DamageThresholdFormula = string.Empty;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_DamageDealer);
            BW.Write((byte)_LogicOperator);
            BW.Write(_DamageThresholdFormula);
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageDealer = (DamageDealers)BR.ReadByte();
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _DamageThresholdFormula = BR.ReadString();
        }

        public override bool CanActivatePassive()
        {
            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            BattleCreatureInfo DamageRecipient = BattleContext.OpponentCreature;
            if (_DamageDealer == DamageDealers.Opponent)
            {
                DamageRecipient = BattleContext.SelfCreature;
            }

            long DamageDealt = DamageRecipient.DamageReceived;
            if (BattleContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                DamageDealt = DamageRecipient.AttackDamageReceived;
            }

            long DamageThreshold = int.Parse(Params.ActiveParser.Evaluate(_DamageThresholdFormula), CultureInfo.InvariantCulture);
            int DamageComparedToThreshold = DamageDealt.CompareTo(DamageThreshold);
            return Operators.CompareValue(_LogicOperator, DamageComparedToThreshold, 0);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetDamageDealtRequirement NewRequirement = new SorcererStreetDamageDealtRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetDamageDealtRequirement CopyRequirement = (SorcererStreetDamageDealtRequirement)Copy;
            _DamageDealer = CopyRequirement._DamageDealer;
            _LogicOperator = CopyRequirement._LogicOperator;
            _DamageThresholdFormula = CopyRequirement._DamageThresholdFormula;
        }

        #region Properties

        [Category("Requirement"),
        Description("The side that dealt the damage."),
        DefaultValue(DamageDealers.Self)]
        public DamageDealers DamageDealer
        {
            get
            {
                return _DamageDealer;
            }
            set
            {
                _DamageDealer = value;
            }
        }

        [Category("Requirement"),
        Description("How the damage dealt is compared with the threshold."),
        DefaultValue(Operators.LogicOperators.LowerOrEqual)]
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

        [Category("Requirement"),
        Description("The formula for the damage threshold."),
        DefaultValue("")]
        public string DamageThresholdFormula
        {
            get
            {
                return _DamageThresholdFormula;
            }
            set
            {
                _DamageThresholdFormula = value;
            }
        }

        #endregion
    }
}
