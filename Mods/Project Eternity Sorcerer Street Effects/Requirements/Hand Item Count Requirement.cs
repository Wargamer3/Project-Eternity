using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The target player holds enough items.
    /// </summary>
    public sealed class HandItemCountRequirement : SorcererStreetRequirement
    {
        private int _MinimumItems = 1;

        public HandItemCountRequirement()
            : this(null)
        {
        }

        public HandItemCountRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Hand Item Count", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumItems = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumItems);
        }

        public override bool CanActivatePassive()
        {
            return Params.GlobalSpellContext.Target.GetHandCardCount(ItemCard.ItemCardType) >= _MinimumItems;
        }

        public override BaseSkillRequirement Copy()
        {
            HandItemCountRequirement NewRequirement = new HandItemCountRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HandItemCountRequirement Source = (HandItemCountRequirement)Copy;
            _MinimumItems = Source._MinimumItems;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The number of items that must be in the hand.")]
        [DefaultValue(1)]
        public int MinimumItems
        {
            get
            {
                return _MinimumItems;
            }
            set
            {
                _MinimumItems = value;
            }
        }

        #endregion
    }
}
