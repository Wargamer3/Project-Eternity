using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A bonus the character has without any item, such as +1 to its saving throws. It adds to the bonuses of its items.
    public class UnlockableAutomaticBonus : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Automatic Bonus";

        private AutomaticBonuses.Statistics _Statistic = AutomaticBonuses.Statistics.AttackRolls;
        private int _Amount = 1;

        public UnlockableAutomaticBonus()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.AutomaticBonuses.Raise(_Statistic, _Amount);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_Statistic);
            BW.Write(_Amount);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableAutomaticBonus NewUnlockable = new UnlockableAutomaticBonus();
            NewUnlockable._Statistic = _Statistic;
            NewUnlockable._Amount = _Amount;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableAutomaticBonus NewUnlockable = new UnlockableAutomaticBonus();
            NewUnlockable._Statistic = (AutomaticBonuses.Statistics)BR.ReadByte();
            NewUnlockable._Amount = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Automatic Bonus")]
        [Description("What the bonus is for. SavingThrows is for the three saves. WeaponDice is how many damage dice the character's weapons and unarmed attacks have.")]
        [DefaultValue(AutomaticBonuses.Statistics.AttackRolls)]
        public AutomaticBonuses.Statistics Statistic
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

        [Category("Automatic Bonus")]
        [Description("The whole bonus from now on, not what it adds to an earlier one: +2 after +1 makes +2. For WeaponDice, the number of dice.")]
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
