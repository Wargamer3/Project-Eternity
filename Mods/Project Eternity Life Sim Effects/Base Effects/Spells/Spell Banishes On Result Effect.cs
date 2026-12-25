using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell sends a creature away with the result: it leaves the fight and the place, as one sent back to its home plane.
    public sealed class SpellBanishesOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Banishes On Result";

        private string _When = "Failure";

        public SpellBanishesOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellBanishesOnResultEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.BanishesWhen = _When;
            return "Banishes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBanishesOnResultEffect NewEffect = new SpellBanishesOnResultEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBanishesOnResultEffect CopyEffect = (SpellBanishesOnResultEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Outcome")]
        [Description("The results of the save or of the Strike it needs: Hit, Critical, Success, Failure, FailureOnly, CriticalFailure or Always, or several of them separated by |.")]
        [DefaultValue("Failure")]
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
