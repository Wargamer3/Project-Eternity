using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The degree a saving throw of the character counts as when it rolls another one, such as a success on a Fortitude save that becomes a critical success,
    // and how much of the damage it takes with that degree.
    public class UnlockableSavingThrowOutcome : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Saving Throw Outcome";

        private string _SavingThrow = "Fortitude";
        private StrikeDegree _RolledDegree = StrikeDegree.Success;
        private StrikeDegree _FinalDegree = StrikeDegree.CriticalSuccess;
        private int _DamageDivisor = 1;

        public UnlockableSavingThrowOutcome()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.Combat.SetSaveOutcome(_SavingThrow, _RolledDegree, _FinalDegree, _DamageDivisor);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SavingThrow);
            BW.Write((byte)_RolledDegree);
            BW.Write((byte)_FinalDegree);
            BW.Write(_DamageDivisor);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableSavingThrowOutcome NewUnlockable = new UnlockableSavingThrowOutcome();
            NewUnlockable._SavingThrow = _SavingThrow;
            NewUnlockable._RolledDegree = _RolledDegree;
            NewUnlockable._FinalDegree = _FinalDegree;
            NewUnlockable._DamageDivisor = _DamageDivisor;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableSavingThrowOutcome NewUnlockable = new UnlockableSavingThrowOutcome();
            NewUnlockable._SavingThrow = BR.ReadString();
            NewUnlockable._RolledDegree = (StrikeDegree)BR.ReadByte();
            NewUnlockable._FinalDegree = (StrikeDegree)BR.ReadByte();
            NewUnlockable._DamageDivisor = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Saving Throw Outcome")]
        [Description("The saving throw: Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string SavingThrow
        {
            get
            {
                return _SavingThrow;
            }

            set
            {
                _SavingThrow = value;
            }
        }

        [Category("Saving Throw Outcome")]
        [Description("The degree the character rolls.")]
        [DefaultValue(StrikeDegree.Success)]
        public StrikeDegree RolledDegree
        {
            get
            {
                return _RolledDegree;
            }

            set
            {
                _RolledDegree = value;
            }
        }

        [Category("Saving Throw Outcome")]
        [Description("The degree it gets instead. The same as the one it rolls when only the damage changes.")]
        [DefaultValue(StrikeDegree.CriticalSuccess)]
        public StrikeDegree FinalDegree
        {
            get
            {
                return _FinalDegree;
            }

            set
            {
                _FinalDegree = value;
            }
        }

        [Category("Saving Throw Outcome")]
        [Description("What the damage of the effect is divided by with this degree. 1 for the usual damage, 2 for half.")]
        [DefaultValue(1)]
        public int DamageDivisor
        {
            get
            {
                return _DamageDivisor;
            }

            set
            {
                _DamageDivisor = value;
            }
        }

        #endregion
    }
}
