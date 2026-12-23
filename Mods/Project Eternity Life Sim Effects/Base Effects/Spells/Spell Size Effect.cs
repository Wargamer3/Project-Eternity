using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects grow to the size while it lasts. It gives nothing more to those already of that size or larger: a Spell Reach effect of the same spell
    // doesn't count for them. Runs at the Spell Cast moment.
    public sealed class SpellSizeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Size";

        private CharacterAncestry.CharacterSizes _Size = CharacterAncestry.CharacterSizes.Large;

        public SpellSizeEffect()
            : base(Name, false)
        {
        }

        public SpellSizeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Size = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Size);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.GivesSize = true;
            LastingSpell.Size = _Size;
            return "Grows to " + _Size;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSizeEffect NewEffect = new SpellSizeEffect(Params);
            NewEffect._Size = _Size;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSizeEffect CopyEffect = (SpellSizeEffect)Copy;
            _Size = CopyEffect._Size;
        }

        #region Properties

        [Category("Size")]
        [Description("The size the creatures grow to.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Large)]
        public CharacterAncestry.CharacterSizes Size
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
