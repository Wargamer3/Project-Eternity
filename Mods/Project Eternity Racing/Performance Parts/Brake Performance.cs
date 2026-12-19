using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A pair of brakes a vehicle offers, which a craft can pick by name. Their scale sets the braking force by the brake upgrade modifier per unit away from 1.
    /// A bot's ship ignores its brakes: its difficulty sets its brake power. Their upgrade level, the brake part's PartID in the original,
    /// picks the speed display's boost meter.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class BrakePerformance
    {
        private string _Name = "";
        private float _BrakeScale = 1f;
        private int _UpgradeLevel = 1;

        public BrakePerformance()
        {
        }

        public BrakePerformance(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _BrakeScale = BR.ReadSingle();
            _UpgradeLevel = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_BrakeScale);
            BW.Write(_UpgradeLevel);
        }

        #region Properties

        [Category("Brakes"),
        Description("The name the garage shows for these brakes."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Brakes"),
        Description("Braking force scale. Each unit away from 1 moves the braking force by the brake upgrade modifier."),
        DefaultValue(1f)]
        public float BrakeScale
        {
            get
            {
                return _BrakeScale;
            }
            set
            {
                _BrakeScale = value;
            }
        }

        [Category("Brakes"),
        Description("Brake upgrade level, from 1 for the stock brakes to 5. The speed display's boost meter grows with it."),
        DefaultValue(1)]
        public int UpgradeLevel
        {
            get
            {
                return _UpgradeLevel;
            }
            set
            {
                _UpgradeLevel = value;
            }
        }

        #endregion
    }
}
