using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character itself gains a condition, as one that falls unconscious once it was nearly killed.
    public sealed class CharacterGainsConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Character Gains Condition";

        private string _ConditionName = "Unconscious";
        private int _Value = 1;
        private string _Clock = "SourceStart";
        private int _Rounds = 1;

        public CharacterGainsConditionEffect()
            : base(Name, false)
        {
        }

        public CharacterGainsConditionEffect(LifeSimCharacterParams Params)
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
            return true;
        }

        protected override string DoExecuteEffect()
        {
            // Gaining a condition can start other reactions, which write their own context.
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = _ConditionName;
            GivenCondition.Value = _Value;
            GivenCondition.Clock = _Clock;
            GivenCondition.Rounds = _Rounds;
            BattleCondition.Ensure(GivenCondition);
            PlayerCharacter MomentOpponent = Params.BattleContext.Opponent;
            StrikeRoll MomentRoll = Params.BattleContext.Roll;
            Self.Combat.TakeCondition(GivenCondition, Self);
            Params.BattleContext.Self = Self;
            Params.BattleContext.Opponent = MomentOpponent;
            Params.BattleContext.Roll = MomentRoll;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" is ").AddCondition(_ConditionName.ToLowerInvariant()).AddText("."));
            return _ConditionName + " " + _Value;
        }

        protected override BaseEffect DoCopy()
        {
            CharacterGainsConditionEffect NewEffect = new CharacterGainsConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            CharacterGainsConditionEffect CopyEffect = (CharacterGainsConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition.")]
        [DefaultValue("Unconscious")]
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
        [Description("Its value.")]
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
        [Description("What its duration counts, as the clock of a spell's condition: SourceStart for the starts of the character's turns. Empty for one without a duration.")]
        [DefaultValue("SourceStart")]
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
        [Description("How many of them it lasts.")]
        [DefaultValue(1)]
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
