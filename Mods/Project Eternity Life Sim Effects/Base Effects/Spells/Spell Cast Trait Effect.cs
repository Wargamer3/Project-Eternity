using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells the affected creatures cast have a trait too while the spell lasts, as holy. Runs at the Spell Cast moment.
    public sealed class SpellCastTraitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Cast Trait";

        private string _TraitPath = "";
        private string _ExcludedTraitPaths = "";

        public SpellCastTraitEffect()
            : base(Name, false)
        {
        }

        public SpellCastTraitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _ExcludedTraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_ExcludedTraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListCastTrait.Add(new ActiveSpellCastTrait(_TraitPath, _ExcludedTraitPaths));
            return "Trait for spells";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCastTraitEffect NewEffect = new SpellCastTraitEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            NewEffect._ExcludedTraitPaths = _ExcludedTraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCastTraitEffect CopyEffect = (SpellCastTraitEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
            _ExcludedTraitPaths = CopyEffect._ExcludedTraitPaths;
        }

        #region Properties

        [Category("Trait")]
        [Description("The trait their spells have, relative to Life Sim/Traits.")]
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

        [Category("Trait")]
        [Description("The traits that go against it, relative to Life Sim/Traits, separated by |. A spell with one of them does not get it.")]
        [DefaultValue("")]
        public string ExcludedTraitPaths
        {
            get
            {
                return _ExcludedTraitPaths;
            }
            set
            {
                _ExcludedTraitPaths = value;
            }
        }

        #endregion
    }
}
