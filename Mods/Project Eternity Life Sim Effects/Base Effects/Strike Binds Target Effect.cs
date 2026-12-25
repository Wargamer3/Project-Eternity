using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hit leaves the target with a condition it can only Escape from, against the class DC of the attacker, as one driven into the ground. Runs at the After Strike Hit
    // moment.
    public sealed class StrikeBindsTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Binds Target";

        private string _ConditionName = "Immobilized";

        public StrikeBindsTargetEffect()
            : base(Name, false)
        {
        }

        public StrikeBindsTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            if (Target.Combat.IsImmune(_ConditionName))
            {
                return "Immune to " + _ConditionName;
            }

            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = _ConditionName;
            GivenCondition.EscapeDifficulty = ClassDifficulty.GetClassDC(Self);
            Target.Combat.AddIndependentCondition(GivenCondition, Self);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" is ").AddCondition(_ConditionName.ToLowerInvariant()).AddText(" until it Escapes."));
            return _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeBindsTargetEffect NewEffect = new StrikeBindsTargetEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeBindsTargetEffect CopyEffect = (StrikeBindsTargetEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Condition")]
        [Description("Name of the condition, as in its file.")]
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

        #endregion
    }
}
