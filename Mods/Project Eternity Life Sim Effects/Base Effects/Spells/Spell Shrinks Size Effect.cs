using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects are of this size while it lasts, when theirs is bigger. Runs at the Spell Cast moment.
    public sealed class SpellShrinksSizeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shrinks Size";

        private string _Size = "Small";

        public SpellShrinksSizeEffect()
            : base(Name, false)
        {
        }

        public SpellShrinksSizeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Size = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Size);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ShrinksSize = true;
            LastingSpell.Size = Enum.Parse<CharacterAncestry.CharacterSizes>(_Size);
            return "Shrinks to " + _Size;
        }

        protected override BaseEffect DoCopy()
        {
            SpellShrinksSizeEffect NewEffect = new SpellShrinksSizeEffect(Params);
            NewEffect._Size = _Size;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellShrinksSizeEffect CopyEffect = (SpellShrinksSizeEffect)Copy;
            _Size = CopyEffect._Size;
        }

        #region Properties

        [Category("Size")]
        [Description("Tiny, Small, Medium, Large or Huge.")]
        [DefaultValue("Small")]
        public string Size
        {
            get
            {
                return _Size;
            }

            set
            {
                _Size = value;
            }
        }

        #endregion
    }
}
