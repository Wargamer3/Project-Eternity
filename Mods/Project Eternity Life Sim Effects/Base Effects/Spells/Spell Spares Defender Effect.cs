using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of the save of the creature the moment acts on, the effect the reactor was about to save against doesn't affect it. Runs at the Before Save moment.
    public sealed class SpellSparesDefenderEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spares Defender";

        private string _When = "CriticalFailure";

        public SpellSparesDefenderEffect()
            : base(Name, false)
        {
        }

        public SpellSparesDefenderEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.SparesDefenderWhen = _When;
            Params.SpellCastContext.Outcome.SparedSave = Params.SaveContext.Save;
            return "Defender spared";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSparesDefenderEffect NewEffect = new SpellSparesDefenderEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSparesDefenderEffect CopyEffect = (SpellSparesDefenderEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which the effect is stopped, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("CriticalFailure")]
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

        #endregion
    }
}
