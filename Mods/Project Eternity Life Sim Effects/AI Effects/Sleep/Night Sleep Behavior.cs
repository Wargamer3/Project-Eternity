using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A town resident goes home to bed when the night comes, before being exhausted.
    /// </summary>
    public class NightSleepBehavior : SleepInBedBehavior
    {
        private const string NightSleepBehaviorName = "Sleep At Night";
        // Above a stroll, below the needs.
        private const int NightWeight = 2;

        private float _Bedtime = 21f;
        private float _WakingHour = 6f;
        private int _LowestFatigue = 30;

        public NightSleepBehavior()
            : base(NightSleepBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            NightSleepBehavior Clone = new NightSleepBehavior();
            CopyTo(Clone);
            Clone._Bedtime = _Bedtime;
            Clone._WakingHour = _WakingHour;
            Clone._LowestFatigue = _LowestFatigue;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_Bedtime);
            BW.Write(_WakingHour);
            BW.Write(_LowestFatigue);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _Bedtime = BR.ReadSingle();
            _WakingHour = BR.ReadSingle();
            _LowestFatigue = BR.ReadInt32();
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            double Hour = WorkSchedule.GetHour(Params.Owner);
            bool IsNight = Hour >= _Bedtime || Hour < _WakingHour;
            if (IsNight && Params.Owner.Sleep >= _LowestFatigue && GetResidentAtHomeTown() != null && KnowsFreeBed())
            {
                EligibilityWeight = NightWeight;
            }
        }

        #region Properties

        [Category("Behavior")]
        [Description("The hour of the evening the resident goes home to bed.")]
        [DefaultValue(21f)]
        public float Bedtime
        {
            get
            {
                return _Bedtime;
            }

            set
            {
                _Bedtime = value;
            }
        }

        [Category("Behavior")]
        [Description("The hour of the morning the resident no longer goes to bed.")]
        [DefaultValue(6f)]
        public float WakingHour
        {
            get
            {
                return _WakingHour;
            }

            set
            {
                _WakingHour = value;
            }
        }

        [Category("Behavior")]
        [Description("The least fatigue, from 0 to 100, that sends the resident to bed. One who just slept stays up.")]
        [DefaultValue(30)]
        public int LowestFatigue
        {
            get
            {
                return _LowestFatigue;
            }

            set
            {
                _LowestFatigue = value;
            }
        }

        #endregion
    }
}
