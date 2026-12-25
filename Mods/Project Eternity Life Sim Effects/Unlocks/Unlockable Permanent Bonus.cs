using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A bonus the character always has, over the bonuses of its items and of its level, as that of an iconic trait. Several of them add up.
    public sealed class UnlockablePermanentBonus : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Permanent Bonus";

        private AutomaticBonuses.PermanentStatistics _Statistic = AutomaticBonuses.PermanentStatistics.ArmorClass;
        private int _Amount = 1;

        public UnlockablePermanentBonus()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.AutomaticBonuses.Add(_Statistic, _Amount);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_Statistic);
            BW.Write(_Amount);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockablePermanentBonus NewUnlockable = new UnlockablePermanentBonus();
            NewUnlockable._Statistic = _Statistic;
            NewUnlockable._Amount = _Amount;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockablePermanentBonus NewUnlockable = new UnlockablePermanentBonus();
            NewUnlockable._Statistic = (AutomaticBonuses.PermanentStatistics)BR.ReadByte();
            NewUnlockable._Amount = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Permanent Bonus")]
        [Description("What the bonus raises.")]
        [DefaultValue(AutomaticBonuses.PermanentStatistics.ArmorClass)]
        public AutomaticBonuses.PermanentStatistics Statistic
        {
            get
            {
                return _Statistic;
            }

            set
            {
                _Statistic = value;
            }
        }

        [Category("Permanent Bonus")]
        [Description("The bonus.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
