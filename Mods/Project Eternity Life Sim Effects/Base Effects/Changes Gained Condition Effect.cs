using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The condition the opponent just gained becomes another one with the same value, as a fright that turns the stomach. Runs at the Gains Condition moment.
    public sealed class ChangesGainedConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Changes Gained Condition";

        private string _ConditionName = "Sickened";
        private string _SkillName = "Intimidation";

        public ChangesGainedConditionEffect()
            : base(Name, false)
        {
        }

        public ChangesGainedConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _SkillName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_SkillName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            ActiveCondition GainedCondition = Params.SpellCastContext.Trigger.GainedCondition;
            PlayerCharacter Affected = BattleContext.Opponent;
            Affected.Combat.EndCondition(GainedCondition);
            RollCondition ChangedCondition = new RollCondition();
            ChangedCondition.Name = _ConditionName;
            ChangedCondition.Value = GainedCondition.Value;
            BattleCondition.Ensure(ChangedCondition);
            Affected.Combat.TakeCondition(ChangedCondition, BattleContext.Self);
            ActiveCondition AppliedCondition = Affected.Combat.FindConditionFrom(_ConditionName, BattleContext.Self);
            if (AppliedCondition != null)
            {
                AppliedCondition.SourceDifficulty = 10 + BattleContext.Self.Combat.GetSkillCheckModifier(_SkillName);
            }

            BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Affected).AddText(" is ").AddCondition(_ConditionName.ToLowerInvariant()).AddText(" instead of ")
                .AddCondition(GainedCondition.Name.ToLowerInvariant()).AddText("."));
            return _ConditionName + " " + GainedCondition.Value;
        }

        protected override BaseEffect DoCopy()
        {
            ChangesGainedConditionEffect NewEffect = new ChangesGainedConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._SkillName = _SkillName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangesGainedConditionEffect CopyEffect = (ChangesGainedConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _SkillName = CopyEffect._SkillName;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The condition the opponent has instead.")]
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

        [Category("Reaction")]
        [Description("The skill of the character whose DC the saves to recover from it are against.")]
        [DefaultValue("Intimidation")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }

            set
            {
                _SkillName = value;
            }
        }

        #endregion
    }
}
