using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature starts to hold its breath with only a share of its air. With none, it suffocates at once.
    public sealed class SpellStealsBreathEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Steals Breath";

        private string _When = "Always";
        private int _KeptPercent = 50;

        public SpellStealsBreathEffect()
            : base(Name, false)
        {
        }

        public SpellStealsBreathEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _KeptPercent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_KeptPercent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.ListBreathTheft.Add(new SpellBreathTheft(_When, _KeptPercent));
            return "Steals breath";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStealsBreathEffect NewEffect = new SpellStealsBreathEffect(Params);
            NewEffect._When = _When;
            NewEffect._KeptPercent = _KeptPercent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStealsBreathEffect CopyEffect = (SpellStealsBreathEffect)Copy;
            _When = CopyEffect._When;
            _KeptPercent = CopyEffect._KeptPercent;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees of the result it is for, separated by |, as Failure for a failure or worse, FailureOnly, Success, Hit or Always.")]
        [DefaultValue("Always")]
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

        [Category("Breath")]
        [Description("The share of its air it keeps, in percent. 0 for none.")]
        [DefaultValue(50)]
        public int KeptPercent
        {
            get
            {
                return _KeptPercent;
            }

            set
            {
                _KeptPercent = value;
            }
        }

        #endregion
    }
}
