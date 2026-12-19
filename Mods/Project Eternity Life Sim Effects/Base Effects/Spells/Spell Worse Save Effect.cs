using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures with one of the traits get a result one degree worse than they rolled on their save against the spell, as water and plant creatures
    // against a drying spell.
    public sealed class SpellWorseSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Worse Save";

        private string _TraitPaths = "";

        public SpellWorseSaveEffect()
            : base(Name, false)
        {
        }

        public SpellWorseSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.WorseSaveTraitPaths = _TraitPaths;
            return "Worse save for " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellWorseSaveEffect NewEffect = new SpellWorseSaveEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWorseSaveEffect CopyEffect = (SpellWorseSaveEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Save")]
        [Description("The paths of the creature traits, separated by |, whose creatures get a result one degree worse, such as the water and plant traits.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
