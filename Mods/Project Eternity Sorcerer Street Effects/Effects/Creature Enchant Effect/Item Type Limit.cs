using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature cannot use a type of items.
    /// </summary>
    public sealed class ItemTypeLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Item Type Limit";

        private ItemCard.ItemTypes _ItemType = ItemCard.ItemTypes.Armor;

        public ItemTypeLimitEffect()
            : this(null)
        {
        }

        public ItemTypeLimitEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ItemType = (ItemCard.ItemTypes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_ItemType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ListItemTypeLimit.Add(_ItemType);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ItemTypeLimitEffect NewEffect = new ItemTypeLimitEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ItemTypeLimitEffect Source = (ItemTypeLimitEffect)Copy;
            _ItemType = Source._ItemType;
        }

        #region Properties

        [Category("Effects")]
        [Description("The type of items the creature cannot use.")]
        [DefaultValue(ItemCard.ItemTypes.Armor)]
        public ItemCard.ItemTypes ItemType
        {
            get
            {
                return _ItemType;
            }
            set
            {
                _ItemType = value;
            }
        }

        #endregion
    }
}
