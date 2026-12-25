using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body protects the character as armor would when it wears none.
    public sealed class UnlockableNaturalArmor : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Natural Armor";

        private int _ItemBonus = 1;
        private int _DexterityCap = 4;

        public UnlockableNaturalArmor()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.Combat.NaturalArmor = new NaturalArmor(_ItemBonus, _DexterityCap);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ItemBonus);
            BW.Write(_DexterityCap);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableNaturalArmor NewUnlockable = new UnlockableNaturalArmor();
            NewUnlockable._ItemBonus = _ItemBonus;
            NewUnlockable._DexterityCap = _DexterityCap;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableNaturalArmor NewUnlockable = new UnlockableNaturalArmor();
            NewUnlockable._ItemBonus = BR.ReadInt32();
            NewUnlockable._DexterityCap = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Natural Armor")]
        [Description("Item bonus to AC.")]
        [DefaultValue(1)]
        public int ItemBonus
        {
            get
            {
                return _ItemBonus;
            }

            set
            {
                _ItemBonus = value;
            }
        }

        [Category("Natural Armor")]
        [Description("The most Dexterity the character adds to its AC.")]
        [DefaultValue(4)]
        public int DexterityCap
        {
            get
            {
                return _DexterityCap;
            }

            set
            {
                _DexterityCap = value;
            }
        }

        #endregion
    }
}
