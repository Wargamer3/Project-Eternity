using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target of a hit makes a save or gets a condition, as the cold of a frost weapon that slows it, against a fixed difficulty or the class DC of the attacker. Runs at
    // the After Strike Hit moment.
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
        private bool _UsesClassDC = false;
        private int _SaveCircumstancePenalty = 0;
        private int _SpeedPenaltyFeet = 0;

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
            _UsesClassDC = BR.ReadBoolean();
            _SaveCircumstancePenalty = BR.ReadInt32();
            _SpeedPenaltyFeet = BR.ReadInt32();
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
            BW.Write(_UsesClassDC);
            BW.Write(_SaveCircumstancePenalty);
            BW.Write(_SpeedPenaltyFeet);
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

            int SaveDC = ClassDifficulty.GetItemDC(Attacker, _DC);
            if (_UsesClassDC)
            {
                SaveDC = Math.Max(ClassDifficulty.GetClassDC(Attacker), Params.BattleContext.Roll.ClassDCReplacement);
            }

            // Circumstance penalties don't add up: the modifier has the worst the target already takes.
            int TakenCircumstancePenalty = Math.Max(Target.Combat.CircumstancePenalty(_SaveType), Target.Combat.CircumstancePenalty("Save"));
            int AddedPenalty = Math.Max(0, _SaveCircumstancePenalty - TakenCircumstancePenalty);
            int SaveModifier = Target.Combat.GetSaveModifier(_SaveType, 0);
            List<string> ListConditionName = new List<string>();
            ListConditionName.Add(_ConditionName);
            SaveEffect HitEffect = new SaveEffect(Attacker, _EffectName, new List<string>(), ListConditionName, false, Target);
            DefensiveSave ConditionSave = Fight.RollDefensiveSave(HitEffect, Target, _SaveType, RandomHelper.Next(20) + 1, SaveModifier, AddedPenalty, SaveDC, 0);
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

            List<RollCondition> ListGivenCondition = new List<RollCondition>();
            ListGivenCondition.Add(GivenCondition);
            if (_SpeedPenaltyFeet > 0)
            {
                ListGivenCondition.Add(new RollCondition { Name = "Reduced Speed", Speed = _SpeedPenaltyFeet, Rounds = 1 });
            }

            Fight.StartSequence(new EncounterSaveCondition(Fight, Attacker, Target, _SaveType, ConditionSave, ListGivenCondition, _CriticalFailureRounds), Attacker);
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
            NewEffect._UsesClassDC = _UsesClassDC;
            NewEffect._SaveCircumstancePenalty = _SaveCircumstancePenalty;
            NewEffect._SpeedPenaltyFeet = _SpeedPenaltyFeet;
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
            _UsesClassDC = CopyEffect._UsesClassDC;
            _SaveCircumstancePenalty = CopyEffect._SaveCircumstancePenalty;
            _SpeedPenaltyFeet = CopyEffect._SpeedPenaltyFeet;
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
        [Description("Difficulty of the save, when it isn't the class DC of the attacker.")]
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

        [Category("Save")]
        [Description("The save is against the class DC of the attacker.")]
        [DefaultValue(false)]
        public bool UsesClassDC
        {
            get
            {
                return _UsesClassDC;
            }
            set
            {
                _UsesClassDC = value;
            }
        }

        [Category("Save")]
        [Description("Circumstance penalty of the target to the save.")]
        [DefaultValue(0)]
        public int SaveCircumstancePenalty
        {
            get
            {
                return _SaveCircumstancePenalty;
            }
            set
            {
                _SaveCircumstancePenalty = value;
            }
        }

        [Category("Condition")]
        [Description("Status penalty of a target that fails to its Speed for 1 round, in feet.")]
        [DefaultValue(0)]
        public int SpeedPenaltyFeet
        {
            get
            {
                return _SpeedPenaltyFeet;
            }
            set
            {
                _SpeedPenaltyFeet = value;
            }
        }

        #endregion
    }
}
