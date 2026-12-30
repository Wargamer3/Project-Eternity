using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // In the zones of the spell, the zones of other spells with one of the traits do nothing, as toxic clouds kept out of clean air. Added at the Spell Cast moment, with a
    // zone.
    public sealed class SpellKeepsOutSpellsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Out Spells";

        private string _TraitPaths = "";

        public SpellKeepsOutSpellsEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsOutSpellsEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ListKeptOutTraitPath.AddRange(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Keeps out other spells";
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsOutSpellsEffect NewEffect = new SpellKeepsOutSpellsEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellKeepsOutSpellsEffect CopyEffect = (SpellKeepsOutSpellsEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Zone")]
        [Description("Paths of the traits, separated by |.")]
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
