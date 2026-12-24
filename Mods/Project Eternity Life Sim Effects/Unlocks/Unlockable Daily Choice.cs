using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can make one of its choices again while it plays, as the feat a flexible fighter prepares each morning. The choice itself is offered by another unlockable,
    // as a Feat Slot.
    public class UnlockableDailyChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Daily Choice";

        private string _ChoiceName = "";
        private int _RetrainingHours = 0;

        public UnlockableDailyChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            double WaitHours = double.PositiveInfinity;
            if (_RetrainingHours > 0)
            {
                WaitHours = _RetrainingHours;
            }

            Params.Owner.DailyChoices.Allow(_ChoiceName, WaitHours);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_RetrainingHours);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableDailyChoice { _ChoiceName = _ChoiceName, _RetrainingHours = _RetrainingHours };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableDailyChoice { _ChoiceName = BR.ReadString(), _RetrainingHours = BR.ReadInt32() };
        }

        #region Properties

        [Category("Daily Choice")]
        [Description("Name of the choice the character can make again, as given to the unlockable that offers it.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Daily Choice")]
        [Description("Hours before the choice can change again. 0 for once between two daily preparations.")]
        [DefaultValue(0)]
        public int RetrainingHours
        {
            get
            {
                return _RetrainingHours;
            }

            set
            {
                _RetrainingHours = value;
            }
        }

        #endregion
    }
}
