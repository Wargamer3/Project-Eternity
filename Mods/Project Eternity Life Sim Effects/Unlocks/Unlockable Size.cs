using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The size the character has instead of its ancestry's, such as a horse companion raised Large. Size increases apply on top of it.
    public class UnlockableSize : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Size";

        private CharacterAncestry.CharacterSizes _BaseSize = CharacterAncestry.CharacterSizes.Medium;

        public UnlockableSize()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.CreatureSize.SetTraitBaseSize(_BaseSize);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_BaseSize);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSize { _BaseSize = _BaseSize };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSize { _BaseSize = (CharacterAncestry.CharacterSizes)BR.ReadByte() };
        }

        #region Properties

        [Category("Size")]
        [Description("Size the character has instead of its ancestry's size.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes BaseSize
        {
            get
            {
                return _BaseSize;
            }

            set
            {
                _BaseSize = value;
            }
        }

        #endregion
    }
}
