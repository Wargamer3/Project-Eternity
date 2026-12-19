using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A hull a vehicle offers, which a craft can pick by name. Its strength and mass scale both multiply the damage the ship takes before it explodes.
    /// The mass scale also divides the thrust by 1 plus 0.05 per unit above 1. A bot's ship ignores its hull.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class HullPerformance
    {
        private string _Name = "";
        private float _Strength = 1f;
        private float _MassScale = 1f;

        public HullPerformance()
        {
        }

        public HullPerformance(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Strength = BR.ReadSingle();
            _MassScale = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Strength);
            BW.Write(_MassScale);
        }

        #region Properties

        [Category("Hull"),
        Description("The name the garage shows for this hull."),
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

        [Category("Hull"),
        Description("Scale of the damage the ship takes before it explodes."),
        DefaultValue(1f)]
        public float Strength
        {
            get
            {
                return _Strength;
            }
            set
            {
                _Strength = value;
            }
        }

        [Category("Hull"),
        Description("Scale of the mass the damage capacity counts. It also divides the thrust by 1 plus 0.05 per unit above 1."),
        DefaultValue(1f)]
        public float MassScale
        {
            get
            {
                return _MassScale;
            }
            set
            {
                _MassScale = value;
            }
        }

        #endregion
    }
}
