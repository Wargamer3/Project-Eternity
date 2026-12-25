using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character ignores a condition an effect with the trait gives it until the end of its next turn, the first it has of those named. It can do so only once for each.
    // Runs at the end of its turn.
    public sealed class SuspendsOwnConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Suspends Own Condition";

        private string _ConditionNames = "Confused|Frightened";
        private string _TraitPath = "";

        public SuspendsOwnConditionEffect()
            : base(Name, false)
        {
        }

        public SuspendsOwnConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionNames = BR.ReadString();
            _TraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionNames);
            BW.Write(_TraitPath);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.FindConditionFromTrait(_ConditionNames, _TraitPath) != null;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            ActiveCondition IgnoredCondition = OwnCombat.FindConditionFromTrait(_ConditionNames, _TraitPath);
            OwnCombat.SuspendCondition(IgnoredCondition, 2);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Params.BattleContext.Self).AddText(" ignores ").AddCondition(IgnoredCondition.Name.ToLowerInvariant()).AddText(" for a turn."));
            return "Ignores " + IgnoredCondition.Name;
        }

        // The AI always uses it.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            SuspendsOwnConditionEffect NewEffect = new SuspendsOwnConditionEffect(Params);
            NewEffect._ConditionNames = _ConditionNames;
            NewEffect._TraitPath = _TraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SuspendsOwnConditionEffect CopyEffect = (SuspendsOwnConditionEffect)Copy;
            _ConditionNames = CopyEffect._ConditionNames;
            _TraitPath = CopyEffect._TraitPath;
        }

        #region Properties

        [Category("Condition")]
        [Description("The names of the conditions, the worst first, separated by |.")]
        [DefaultValue("Confused|Frightened")]
        public string ConditionNames
        {
            get
            {
                return _ConditionNames;
            }
            set
            {
                _ConditionNames = value;
            }
        }

        [Category("Condition")]
        [Description("The trait the effect that gives the condition must have, as mental.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }
            set
            {
                _TraitPath = value;
            }
        }

        #endregion
    }
}
