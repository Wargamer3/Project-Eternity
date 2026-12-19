using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds to the encumbrance threshold and the maximum carried Bulk of the character.
    public sealed class PassiveBulkLimitBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Bulk Limit Bonus";

        private byte _BulkBonus;

        public PassiveBulkLimitBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveBulkLimitBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BulkBonus = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BulkBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Inventory.BulkLimitBonus += _BulkBonus;

            return "Bulk limits +" + _BulkBonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBulkLimitBonusEffect NewEffect = new PassiveBulkLimitBonusEffect(Params);

            NewEffect._BulkBonus = _BulkBonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBulkLimitBonusEffect CopyEffect = (PassiveBulkLimitBonusEffect)Copy;

            _BulkBonus = CopyEffect._BulkBonus;
        }

        #region Properties

        [Category("Inventory")]
        [Description("Adds to both the encumbrance threshold and maximum carried Bulk.")]
        [DefaultValue(typeof(byte), "0")]
        public byte BulkBonus
        {
            get
            {
                return _BulkBonus;
            }

            set
            {
                _BulkBonus = value;
            }
        }

        #endregion
    }
}
