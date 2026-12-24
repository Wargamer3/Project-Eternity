using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hit gives the target a condition that it ends with Interact actions, as an arrow that sticks it to a wall until it pulls the arrow free. Runs at the After Strike Hit
    // moment.
    public sealed class StrikeInteractConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Interact Condition";

        private string _ConditionName = "Immobilized";
        private int _Interactions = 1;
        private string _SkillCheck = "Athletics";
        private int _SkillCheckDC = 10;

        public StrikeInteractConditionEffect()
            : base(Name, false)
        {
        }

        public StrikeInteractConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Interactions = BR.ReadInt32();
            _SkillCheck = BR.ReadString();
            _SkillCheckDC = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Interactions);
            BW.Write(_SkillCheck);
            BW.Write(_SkillCheckDC);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            RollCondition GivenCondition = new RollCondition { Name = _ConditionName, InteractionsToEnd = _Interactions, InteractionCheck = _SkillCheck, SourceDifficulty = _SkillCheckDC };
            PlayerCharacter Target = Params.BattleContext.Opponent;
            if (Target.ActiveSpells.IsImmune(_ConditionName))
            {
                return "Immune to " + _ConditionName;
            }

            // Kept apart from the same condition given by a spell, which the target can't end this way.
            Target.Combat.AddIndependentCondition(GivenCondition, Params.BattleContext.Self);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" is ").AddCondition(_ConditionName.ToLowerInvariant()).AddText(" until it pulls itself free."));

            return _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeInteractConditionEffect NewEffect = new StrikeInteractConditionEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._Interactions = _Interactions;
            NewEffect._SkillCheck = _SkillCheck;
            NewEffect._SkillCheckDC = _SkillCheckDC;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeInteractConditionEffect CopyEffect = (StrikeInteractConditionEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _Interactions = CopyEffect._Interactions;
            _SkillCheck = CopyEffect._SkillCheck;
            _SkillCheckDC = CopyEffect._SkillCheckDC;
        }

        #region Properties

        [Category("Condition")]
        [Description("Condition of the target.")]
        [DefaultValue("Immobilized")]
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

        [Category("End")]
        [Description("How many Interact actions end the condition.")]
        [DefaultValue(1)]
        public int Interactions
        {
            get
            {
                return _Interactions;
            }
            set
            {
                _Interactions = value;
            }
        }

        [Category("End")]
        [Description("Skill check each of these actions needs, such as Athletics. Empty for none.")]
        [DefaultValue("Athletics")]
        public string SkillCheck
        {
            get
            {
                return _SkillCheck;
            }
            set
            {
                _SkillCheck = value;
            }
        }

        [Category("End")]
        [Description("Difficulty of the skill check.")]
        [DefaultValue(10)]
        public int SkillCheckDC
        {
            get
            {
                return _SkillCheckDC;
            }
            set
            {
                _SkillCheckDC = value;
            }
        }

        #endregion
    }
}
