using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character grows by one size if it is at most a given size, such as a mature animal companion that grows when it is Medium or smaller.
    public class UnlockableSizeIncrease : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Size Increase";

        private CharacterAncestry.CharacterSizes _LargestGrowingSize = CharacterAncestry.CharacterSizes.Medium;

        public UnlockableSizeIncrease()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.CreatureSize.AddIncrease(_LargestGrowingSize);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_LargestGrowingSize);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSizeIncrease { _LargestGrowingSize = _LargestGrowingSize };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSizeIncrease { _LargestGrowingSize = (CharacterAncestry.CharacterSizes)BR.ReadByte() };
        }

        #region Properties

        [Category("Size Increase")]
        [Description("Largest size at which the character still grows by one size. A larger character keeps its size.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes LargestGrowingSize
        {
            get
            {
                return _LargestGrowingSize;
            }

            set
            {
                _LargestGrowingSize = value;
            }
        }

        #endregion
    }
}
