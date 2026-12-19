using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the base Bulk limits of the character, before Strength and the separate increases.
    public sealed class PassiveBulkBaseLimitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Bulk Base Limits";

        private byte _EncumbranceLimit;
        private byte _MaximumBulk;

        public PassiveBulkBaseLimitsEffect()
            : base(Name, false)
        {
        }

        public PassiveBulkBaseLimitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EncumbranceLimit = BR.ReadByte();
            _MaximumBulk = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EncumbranceLimit);
            BW.Write(_MaximumBulk);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Inventory.BaseEncumbranceLimit = _EncumbranceLimit;
            TraitOwner.Inventory.BaseMaximumBulk = _MaximumBulk;

            return "Base Bulk limits " + _EncumbranceLimit + " and " + _MaximumBulk;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBulkBaseLimitsEffect NewEffect = new PassiveBulkBaseLimitsEffect(Params);

            NewEffect._EncumbranceLimit = _EncumbranceLimit;
            NewEffect._MaximumBulk = _MaximumBulk;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBulkBaseLimitsEffect CopyEffect = (PassiveBulkBaseLimitsEffect)Copy;

            _EncumbranceLimit = CopyEffect._EncumbranceLimit;
            _MaximumBulk = CopyEffect._MaximumBulk;
        }

        #region Properties

        [Category("Inventory")]
        [Description("Sets the base encumbrance threshold before Strength and separate increases are applied.")]
        [DefaultValue(typeof(byte), "0")]
        public byte EncumbranceLimit
        {
            get
            {
                return _EncumbranceLimit;
            }
            set
            {
                _EncumbranceLimit = value;
            }
        }

        [Category("Inventory")]
        [Description("Sets the base maximum carried Bulk before Strength and separate increases are applied.")]
        [DefaultValue(typeof(byte), "0")]
        public byte MaximumBulk
        {
            get
            {
                return _MaximumBulk;
            }
            set
            {
                _MaximumBulk = value;
            }
        }

        #endregion
    }
}
