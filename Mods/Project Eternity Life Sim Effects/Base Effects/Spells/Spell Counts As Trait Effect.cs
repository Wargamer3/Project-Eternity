using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Some spells treat the creatures this one affects as though they had a trait, as undead for the spells that heal the undead.
    public sealed class SpellCountsAsTraitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counts As Trait";

        private string _TraitPaths = "";
        private string _SpellPaths = "";

        public SpellCountsAsTraitEffect()
            : base(Name, false)
        {
        }

        public SpellCountsAsTraitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _SpellPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_SpellPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.LastingSpell.ListAddedTrait.Add(new ActiveSpellAddedTrait(_TraitPaths, _SpellPaths));
            return "Counts as " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCountsAsTraitEffect NewEffect = new SpellCountsAsTraitEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._SpellPaths = _SpellPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCountsAsTraitEffect CopyEffect = (SpellCountsAsTraitEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _SpellPaths = CopyEffect._SpellPaths;
        }

        #region Properties

        [Category("Trait")]
        [Description("The paths of the traits, separated by |.")]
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

        [Category("Trait")]
        [Description("The paths of the spells, separated by |, that treat them so.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }
            set
            {
                _SpellPaths = value;
            }
        }

        #endregion
    }
}
