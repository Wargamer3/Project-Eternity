using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target of a hit makes a save against a fixed difficulty or gets a condition, as the cold of a frost weapon that slows it. Runs at the After Strike Hit
    // moment.
    public sealed class StrikeHitSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Hit Save";

        private string _EffectName = "";
        private string _SaveType = "Fortitude";
        private int _DC = 24;
        private string _ConditionName = "Slowed";
        private int _ConditionValue = 1;
        private int _Rounds = 0;
        private int _CriticalFailureRounds = 0;
        private bool _UntilAttackerTurnEnd = false;

        public StrikeHitSaveEffect()
            : base(Name, false)
        {
        }

        public StrikeHitSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EffectName = BR.ReadString();
            _SaveType = BR.ReadString();
            _DC = BR.ReadInt32();
            _ConditionName = BR.ReadString();
            _ConditionValue = BR.ReadInt32();
            _Rounds = BR.ReadInt32();
            _CriticalFailureRounds = BR.ReadInt32();
            _UntilAttackerTurnEnd = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EffectName);
            BW.Write(_SaveType);
            BW.Write(_DC);
            BW.Write(_ConditionName);
            BW.Write(_ConditionValue);
            BW.Write(_Rounds);
            BW.Write(_CriticalFailureRounds);
            BW.Write(_UntilAttackerTurnEnd);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            if (Target.Combat.Dead || Target.CurrentHP <= 0)
            {
                return "No creature to save";
            }

            List<string> ListConditionName = new List<string>();
            ListConditionName.Add(_ConditionName);
            SaveEffect HitEffect = new SaveEffect(Attacker, _EffectName, new List<string>(), ListConditionName, false, Target);
            DefensiveSave ConditionSave = Fight.RollDefensiveSave(HitEffect, Target, _SaveType, RandomHelper.Next(20) + 1, Target.Combat.GetSaveModifier(_SaveType, 0), 0, _DC, 0);
            RollCondition GivenCondition = new RollCondition { Name = _ConditionName, Value = _ConditionValue, Rounds = _Rounds };
            if (_UntilAttackerTurnEnd)
            {
                GivenCondition.Clock = "SourceEnd";
                GivenCondition.Rounds = 1;
                if (Fight.Acting == Attacker)
                {
                    GivenCondition.Rounds = 2;
                }
            }

            Fight.StartSequence(new EncounterSaveCondition(Fight, Attacker, Target, _SaveType, ConditionSave, GivenCondition, _CriticalFailureRounds), Attacker);
            return "Save against " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHitSaveEffect NewEffect = new StrikeHitSaveEffect(Params);
            NewEffect._EffectName = _EffectName;
            NewEffect._SaveType = _SaveType;
            NewEffect._DC = _DC;
            NewEffect._ConditionName = _ConditionName;
            NewEffect._ConditionValue = _ConditionValue;
            NewEffect._Rounds = _Rounds;
            NewEffect._CriticalFailureRounds = _CriticalFailureRounds;
            NewEffect._UntilAttackerTurnEnd = _UntilAttackerTurnEnd;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeHitSaveEffect CopyEffect = (StrikeHitSaveEffect)Copy;
            _EffectName = CopyEffect._EffectName;
            _SaveType = CopyEffect._SaveType;
            _DC = CopyEffect._DC;
            _ConditionName = CopyEffect._ConditionName;
            _ConditionValue = CopyEffect._ConditionValue;
            _Rounds = CopyEffect._Rounds;
            _CriticalFailureRounds = CopyEffect._CriticalFailureRounds;
            _UntilAttackerTurnEnd = CopyEffect._UntilAttackerTurnEnd;
        }

        #region Properties

        [Category("Save")]
        [Description("Name of the effect in the combat log, such as Frost.")]
        [DefaultValue("")]
        public string EffectName
        {
            get
            {
                return _EffectName;
            }
            set
            {
                _EffectName = value;
            }
        }

        [Category("Save")]
        [Description("The save of the target: Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string SaveType
        {
            get
            {
                return _SaveType;
            }
            set
            {
                _SaveType = value;
            }
        }

        [Category("Save")]
        [Description("Difficulty of the save.")]
        [DefaultValue(24)]
        public int DC
        {
            get
            {
                return _DC;
            }
            set
            {
                _DC = value;
            }
        }

        [Category("Condition")]
        [Description("Condition of a target that fails.")]
        [DefaultValue("Slowed")]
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
        public int ConditionValue
        {
            get
            {
                return _ConditionValue;
            }
            set
            {
                _ConditionValue = value;
            }
        }

        [Category("Condition")]
        [Description("How many rounds it lasts, 0 for the rest of the fight.")]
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
        [Description("How many rounds it lasts on a critical failure, 0 for the rest of the fight.")]
        [DefaultValue(0)]
        public int CriticalFailureRounds
        {
            get
            {
                return _CriticalFailureRounds;
            }
            set
            {
                _CriticalFailureRounds = value;
            }
        }

        [Category("Condition")]
        [Description("It lasts until the end of the attacker's next turn instead.")]
        [DefaultValue(false)]
        public bool UntilAttackerTurnEnd
        {
            get
            {
                return _UntilAttackerTurnEnd;
            }
            set
            {
                _UntilAttackerTurnEnd = value;
            }
        }

        #endregion
    }
}
