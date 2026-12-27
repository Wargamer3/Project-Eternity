using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character ignores one of its conditions until its turn ends, whatever gave it, as one that shakes off what controls it. It comes back then.
    public sealed class IgnoresOwnConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Ignores Own Condition";

        private string _ConditionName = "Controlled";

        public IgnoresOwnConditionEffect()
            : base(Name, false)
        {
        }

        public IgnoresOwnConditionEffect(LifeSimCharacterParams Params)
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
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            ActiveCondition IgnoredCondition = Self.Combat.FindCondition(_ConditionName);
            Self.Combat.SuspendCondition(IgnoredCondition, 1);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" ignores ").AddCondition(IgnoredCondition.Name.ToLowerInvariant()).AddText(" for this turn."));
            return "Ignores " + IgnoredCondition.Name;
        }

        protected override BaseEffect DoCopy()
        {
            IgnoresOwnConditionEffect NewEffect = new IgnoresOwnConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            IgnoresOwnConditionEffect CopyEffect = (IgnoresOwnConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Condition")]
        [Description("The name of the condition.")]
        [DefaultValue("Controlled")]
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
