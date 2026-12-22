using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the degree of its save, the creature can't observe the spell user until the end of its turn: the spell user is at least hidden to it, as a curse of
    // outrage. Added at the Spell Cast moment.
    public sealed class SpellBlocksObservationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Blocks Observation";

        private string _When = "Success";

        public SpellBlocksObservationEffect()
            : base(Name, false)
        {
        }

        public SpellBlocksObservationEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.BlocksObservationWhen = _When;

            return "Blocks observation";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBlocksObservationEffect NewEffect = new SpellBlocksObservationEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBlocksObservationEffect CopyEffect = (SpellBlocksObservationEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Observation")]
        [Description("The degrees of the save at which the creature can't observe the spell user, separated by |, such as Success|Failure|CriticalFailure.")]
        [DefaultValue("Success")]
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
