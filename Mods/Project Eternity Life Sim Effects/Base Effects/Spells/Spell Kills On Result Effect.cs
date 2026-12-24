using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature dies on the degree of its save, as at a word of death, unless something keeps it alive. A Spell Condition Immunity named Death makes it immune to that
    // for a time. Runs at the Spell Cast moment.
    public sealed class SpellKillsOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Kills On Result";

        private string _When = "CriticalFailure";

        public SpellKillsOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellKillsOnResultEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.KillsWhen = _When;
            return "Kills on " + _When;
        }

        protected override BaseEffect DoCopy()
        {
            SpellKillsOnResultEffect NewEffect = new SpellKillsOnResultEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellKillsOnResultEffect CopyEffect = (SpellKillsOnResultEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("Degree of the save that kills the creature: CriticalSuccess, Hit, Failure, FailureOnly or CriticalFailure.")]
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
