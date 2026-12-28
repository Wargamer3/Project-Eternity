using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can carry more Bulk in all, without being encumbered any later. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveMaximumBulkBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Maximum Bulk Bonus";

        private int _BulkBonus = 3;

        public PassiveMaximumBulkBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveMaximumBulkBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BulkBonus = BR.ReadInt32();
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
            Params.BattleContext.Self.Inventory.MaximumBulkBonus += _BulkBonus;
            return "Maximum Bulk +" + _BulkBonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveMaximumBulkBonusEffect NewEffect = new PassiveMaximumBulkBonusEffect(Params);
            NewEffect._BulkBonus = _BulkBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveMaximumBulkBonusEffect CopyEffect = (PassiveMaximumBulkBonusEffect)Copy;
            _BulkBonus = CopyEffect._BulkBonus;
        }

        #region Properties

        [Category("Effects")]
        [Description("The Bulk added to the most it can carry.")]
        [DefaultValue(3)]
        public int BulkBonus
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
