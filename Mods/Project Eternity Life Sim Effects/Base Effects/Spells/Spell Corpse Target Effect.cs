using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is cast at a corpse instead of a creature, as one that raises a ghost from it. Added at the Spell Cast moment; at a higher rank, a later activation
    // allows larger ones.
    public sealed class SpellCorpseTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Corpse Target";

        private CharacterAncestry.CharacterSizes _LargestSize = CharacterAncestry.CharacterSizes.Medium;

        public SpellCorpseTargetEffect()
            : base(Name, false)
        {
        }

        public SpellCorpseTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LargestSize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_LargestSize);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.TargetsCorpse = true;
            Params.SpellCastContext.LargestCorpseSize = _LargestSize;

            return "Targets a corpse";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCorpseTargetEffect NewEffect = new SpellCorpseTargetEffect(Params);

            NewEffect._LargestSize = _LargestSize;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCorpseTargetEffect CopyEffect = (SpellCorpseTargetEffect)Copy;

            _LargestSize = CopyEffect._LargestSize;
        }

        #region Properties

        [Category("Target")]
        [Description("The largest size of the corpse.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes LargestSize
        {
            get
            {
                return _LargestSize;
            }
            set
            {
                _LargestSize = value;
            }
        }

        #endregion
    }
}
