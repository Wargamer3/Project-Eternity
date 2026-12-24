using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike gives a condition, by its result.
    public sealed class StrikeConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Condition";

        private string _ConditionName = "Frightened";
        private int _Value = 1;
        private int _Floor = 0;
        private string _When = "Failure";
        private string _Scope = "Target";
        private string _Status = "";
        private string _Circumstance = "";
        private int _CircumstanceValue = 0;
        private int _Actions = 0;
        private int _FlatCheck = 0;
        private int _CastCheck = 0;
        private string _Clock = "";
        private int _Rounds = 0;
        private string _Flag = "";
        private int _Speed = 0;
        private bool _LosesReaction = false;
        private bool _Help = false;
        private float _Weight = 0f;

        public StrikeConditionEffect()
            : base(Name, false)
        {
        }

        public StrikeConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _Floor = BR.ReadInt32();
            _When = BR.ReadString();
            _Scope = BR.ReadString();
            _Status = BR.ReadString();
            _Circumstance = BR.ReadString();
            _CircumstanceValue = BR.ReadInt32();
            _Actions = BR.ReadInt32();
            _FlatCheck = BR.ReadInt32();
            _CastCheck = BR.ReadInt32();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
            _Flag = BR.ReadString();
            _Speed = BR.ReadInt32();
            _LosesReaction = BR.ReadBoolean();
            _Help = BR.ReadBoolean();
            _Weight = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write(_Floor);
            BW.Write(_When);
            BW.Write(_Scope);
            BW.Write(_Status);
            BW.Write(_Circumstance);
            BW.Write(_CircumstanceValue);
            BW.Write(_Actions);
            BW.Write(_FlatCheck);
            BW.Write(_CastCheck);
            BW.Write(_Clock);
            BW.Write(_Rounds);
            BW.Write(_Flag);
            BW.Write(_Speed);
            BW.Write(_LosesReaction);
            BW.Write(_Help);
            BW.Write(_Weight);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            RollCondition Condition = new RollCondition();
            Condition.Name = _ConditionName;
            Condition.Value = _Value;
            Condition.Floor = _Floor;
            Condition.When = _When;
            Condition.Scope = _Scope;
            Condition.Status = _Status;
            Condition.Circumstance = _Circumstance;
            Condition.CircumstanceValue = _CircumstanceValue;
            Condition.Actions = _Actions;
            Condition.FlatCheck = _FlatCheck;
            Condition.CastCheck = _CastCheck;
            Condition.Clock = _Clock;
            Condition.Rounds = _Rounds;
            // The rounds of a duration until the end of a turn of the attacker count the turn the Strike is made in: a Strike made outside of it has one fewer to wait for.
            // An estimate of the damage has no fight.
            if (_Clock == "SourceEnd" && Params.BattleContext.Fight != null && Params.BattleContext.Fight.Acting != Params.BattleContext.Self)
            {
                Condition.Rounds = Math.Max(1, _Rounds - 1);
            }

            Condition.Flag = _Flag;
            Condition.Speed = _Speed;
            Condition.LosesReaction = _LosesReaction;
            Condition.Help = _Help;
            Condition.Weight = _Weight;
            Params.BattleContext.Roll.Conditions.Add(Condition);

            return _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeConditionEffect NewEffect = new StrikeConditionEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._Floor = _Floor;
            NewEffect._When = _When;
            NewEffect._Scope = _Scope;
            NewEffect._Status = _Status;
            NewEffect._Circumstance = _Circumstance;
            NewEffect._CircumstanceValue = _CircumstanceValue;
            NewEffect._Actions = _Actions;
            NewEffect._FlatCheck = _FlatCheck;
            NewEffect._CastCheck = _CastCheck;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            NewEffect._Flag = _Flag;
            NewEffect._Speed = _Speed;
            NewEffect._LosesReaction = _LosesReaction;
            NewEffect._Help = _Help;
            NewEffect._Weight = _Weight;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeConditionEffect CopyEffect = (StrikeConditionEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _Floor = CopyEffect._Floor;
            _When = CopyEffect._When;
            _Scope = CopyEffect._Scope;
            _Status = CopyEffect._Status;
            _Circumstance = CopyEffect._Circumstance;
            _CircumstanceValue = CopyEffect._CircumstanceValue;
            _Actions = CopyEffect._Actions;
            _FlatCheck = CopyEffect._FlatCheck;
            _CastCheck = CopyEffect._CastCheck;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
            _Flag = CopyEffect._Flag;
            _Speed = CopyEffect._Speed;
            _LosesReaction = CopyEffect._LosesReaction;
            _Help = CopyEffect._Help;
            _Weight = CopyEffect._Weight;
        }

        #region Properties

        [Category("Condition")]
        [Description("Name of the condition.")]
        [DefaultValue("Frightened")]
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
        [Description("The condition cannot drop below this value.")]
        [DefaultValue(0)]
        public int Floor
        {
            get
            {
                return _Floor;
            }
            set
            {
                _Floor = value;
            }
        }

        [Category("Condition")]
        [Description("Hit, Failure, CriticalFailure, Critical, or Always.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Condition")]
        [Description("Target or Sight.")]
        [DefaultValue("Target")]
        public string Scope
        {
            get
            {
                return _Scope;
            }
            set
            {
                _Scope = value;
            }
        }

        [Category("Penalties")]
        [Description("Comma-separated rolls that take this value as a status penalty. Attack, AC, Fortitude, Reflex, Will, Spell, STR, DEX, CON, INT, WIS, CHA.")]
        [DefaultValue("")]
        public string Status
        {
            get
            {
                return _Status;
            }
            set
            {
                _Status = value;
            }
        }

        [Category("Penalties")]
        [Description("Comma-separated rolls that take a circumstance penalty.")]
        [DefaultValue("")]
        public string Circumstance
        {
            get
            {
                return _Circumstance;
            }
            set
            {
                _Circumstance = value;
            }
        }

        [Category("Penalties")]
        [Description("Circumstance penalty. Zero uses the condition value.")]
        [DefaultValue(0)]
        public int CircumstanceValue
        {
            get
            {
                return _CircumstanceValue;
            }
            set
            {
                _CircumstanceValue = value;
            }
        }

        [Category("Penalties")]
        [Description("Actions removed at the start of the target's turn.")]
        [DefaultValue(0)]
        public int Actions
        {
            get
            {
                return _Actions;
            }
            set
            {
                _Actions = value;
            }
        }

        [Category("Penalties")]
        [Description("Flat check difficulty class required to target this creature. Zero skips the check. Concealed uses 5 and hidden uses 11.")]
        [DefaultValue(0)]
        public int FlatCheck
        {
            get
            {
                return _FlatCheck;
            }
            set
            {
                _FlatCheck = value;
            }
        }

        [Category("Penalties")]
        [Description("Flat check difficulty class the affected creature must pass to cast a spell. Zero skips the check.")]
        [DefaultValue(0)]
        public int CastCheck
        {
            get
            {
                return _CastCheck;
            }
            set
            {
                _CastCheck = value;
            }
        }

        [Category("Duration")]
        [Description("End reduces the value by one at the end of the target's turn. Source clears it when the source starts a turn.")]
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

        [Category("Duration")]
        [Description("Rounds the condition lasts. Zero leaves the duration to its clock. SourceEnd counts the end of the turn the Strike is made in.")]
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

        [Category("Condition")]
        [Description("Off-guard, Prone, Grabbed, Concealed, Hidden, Muzzled, Charmed, or Commanded.")]
        [DefaultValue("")]
        public string Flag
        {
            get
            {
                return _Flag;
            }
            set
            {
                _Flag = value;
            }
        }

        [Category("Penalties")]
        [Description("Speed penalty in feet.")]
        [DefaultValue(0)]
        public int Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        [Category("Penalties")]
        [Description("The target cannot take reactions while this value is above zero.")]
        [DefaultValue(false)]
        public bool LosesReaction
        {
            get
            {
                return _LosesReaction;
            }
            set
            {
                _LosesReaction = value;
            }
        }

        [Category("AI")]
        [Description("The effect helps the target.")]
        [DefaultValue(false)]
        public bool Help
        {
            get
            {
                return _Help;
            }
            set
            {
                _Help = value;
            }
        }

        [Category("AI")]
        [Description("How much an ally or enemy values applying this. Zero uses 2.")]
        [DefaultValue(0f)]
        public float Weight
        {
            get
            {
                return _Weight;
            }
            set
            {
                _Weight = value;
            }
        }

        #endregion
    }
}
