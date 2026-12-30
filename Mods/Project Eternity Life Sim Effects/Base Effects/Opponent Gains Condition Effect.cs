using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent of the character gains a condition, as one shaken by a pair of Strikes.
    public sealed class OpponentGainsConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Opponent Gains Condition";

        private string _ConditionName = "Sickened";
        private int _Value = 1;
        private string _Clock = "";
        private int _Rounds = 0;

        public OpponentGainsConditionEffect()
            : base(Name, false)
        {
        }

        public OpponentGainsConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write(_Clock);
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = _ConditionName;
            GivenCondition.Value = _Value;
            GivenCondition.Clock = _Clock;
            GivenCondition.Rounds = _Rounds;
            // The rounds of a duration until the end of a turn of the character count the turn the condition is given in, as for a Strike (Strike Condition).
            if (_Clock == "SourceEnd" && Params.BattleContext.Fight.Acting != Self)
            {
                GivenCondition.Rounds = Math.Max(1, _Rounds - 1);
            }

            BattleCondition.Ensure(GivenCondition);
            // Gaining a condition can start reactions, which write their own context.
            StrikeRoll MomentRoll = Params.BattleContext.Roll;
            Opponent.Combat.TakeCondition(GivenCondition, Self);
            Params.BattleContext.Self = Self;
            Params.BattleContext.Opponent = Opponent;
            Params.BattleContext.Roll = MomentRoll;
            string ConditionText = _ConditionName.ToLowerInvariant();
            // One that only has a flag, as being off-guard, has no degrees.
            if (string.IsNullOrEmpty(GivenCondition.Flag))
            {
                ConditionText += " " + _Value;
            }

            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Opponent).AddText(" is ").AddCondition(ConditionText).AddText("."));
            return _ConditionName + " " + _Value;
        }

        protected override BaseEffect DoCopy()
        {
            OpponentGainsConditionEffect NewEffect = new OpponentGainsConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpponentGainsConditionEffect CopyEffect = (OpponentGainsConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Condition")]
        [Description("Name of the condition, as in its file.")]
        [DefaultValue("Sickened")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        [Category("Condition")]
        [Description("Value of the condition.")]
        [DefaultValue(1)]
        public int Value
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

        [Category("Condition")]
        [Description("When its rounds are counted, as in the Clock of a spell condition. Empty for one that lasts until something else ends it.")]
        [DefaultValue("")]
        public string Clock
        {
            get
            {
                return _Clock;
            }
            set
            {
                _Clock = value;
            }
        }

        [Category("Condition")]
        [Description("How many rounds it lasts.")]
        [DefaultValue(0)]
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

        #endregion
    }
}
