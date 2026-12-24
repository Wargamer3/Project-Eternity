using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Whether a creature uses a type of item in the battle.
    /// </summary>
    public sealed class EquippedItemTypeRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }

        private Targets _Target = Targets.Self;
        private ItemCard.ItemTypes _ItemType = ItemCard.ItemTypes.Weapon;
        private bool _Equipped = true;

        public EquippedItemTypeRequirement()
            : this(null)
        {
        }

        public EquippedItemTypeRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Equipped Item Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _ItemType = (ItemCard.ItemTypes)BR.ReadByte();
            _Equipped = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_ItemType);
            BW.Write(_Equipped);
        }

        public override bool CanActivatePassive()
        {
            Card EquippedItem = Params.GlobalContext.SelfCreature.Item;
            if (_Target == Targets.Opponent)
            {
                EquippedItem = Params.GlobalContext.OpponentCreature.Item;
            }

            bool HasItemType = false;
            if (EquippedItem != null)
            {
                HasItemType = EquippedItem.IsItemOfType(_ItemType);
            }

            return HasItemType == _Equipped;
        }

        public override BaseSkillRequirement Copy()
        {
            EquippedItemTypeRequirement NewRequirement = new EquippedItemTypeRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            EquippedItemTypeRequirement Source = (EquippedItemTypeRequirement)Copy;
            _Target = Source._Target;
            _ItemType = Source._ItemType;
            _Equipped = Source._Equipped;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The creature whose item is read.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Requirement")]
        [Description("The type of item to look for.")]
        [DefaultValue(ItemCard.ItemTypes.Weapon)]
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

        [Category("Requirement")]
        [Description("Whether the creature must use the type of item, or must not.")]
        [DefaultValue(true)]
        public bool Equipped
        {
            get
            {
                return _Equipped;
            }
            set
            {
                _Equipped = value;
            }
        }

        #endregion
    }
}
