using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Traits the spell only has with this option, or at this moment, besides its own, as the fear of a poltergeist that shows itself: what protects a creature from them
    // protects it from that option.
    public sealed class SpellEffectTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Effect Traits";

        private string _TraitPaths = "";

        public SpellEffectTraitsEffect()
            : base(Name, false)
        {
        }

        public SpellEffectTraitsEffect(LifeSimCharacterParams Params)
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
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.SpellCastContext.ListEffectTraitPath.Add(TraitPath);
            }

            return "Effect traits";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEffectTraitsEffect NewEffect = new SpellEffectTraitsEffect(Params);

            NewEffect._TraitPaths = _TraitPaths;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEffectTraitsEffect CopyEffect = (SpellEffectTraitsEffect)Copy;

            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Spell")]
        [Description("The traits, separated by |.")]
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
