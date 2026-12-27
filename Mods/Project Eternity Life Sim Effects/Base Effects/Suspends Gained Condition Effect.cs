using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The condition the character just gained waits before it takes hold, and its duration starts only then. Runs at the Gains Condition moment.
    public sealed class SuspendsGainedConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Suspends Gained Condition";

        private int _Rounds = 3;

        public SuspendsGainedConditionEffect()
            : base(Name, false)
        {
        }

        public SuspendsGainedConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            ActiveCondition GainedCondition = Params.SpellCastContext.Trigger.GainedCondition;
            Self.Combat.SuspendCondition(GainedCondition, _Rounds);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" isn't ").AddCondition(GainedCondition.Name.ToLowerInvariant()).AddText(" yet."));
            return "Delays " + GainedCondition.Name;
        }

        protected override BaseEffect DoCopy()
        {
            SuspendsGainedConditionEffect NewEffect = new SuspendsGainedConditionEffect(Params);
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SuspendsGainedConditionEffect CopyEffect = (SuspendsGainedConditionEffect)Copy;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How many rounds it waits.")]
        [DefaultValue(3)]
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
