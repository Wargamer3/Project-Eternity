using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The gestures a weapon, or a part of the body, strikes with, by the files they are in. A situation without a gesture has the usual one.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class TechniqueBlow
    {
        private string _UsualGestureName;
        private string _PiercingGestureName;
        private string _LungeGestureName;
        private string _AmbushGestureName;
        private string _LeapGestureName;
        private string _DownwardGestureName;
        private string _ProneGestureName;
        private bool _RaisesWeaponInLeap;

        public TechniqueBlow()
        {
            _UsualGestureName = string.Empty;
            _PiercingGestureName = string.Empty;
            _LungeGestureName = string.Empty;
            _AmbushGestureName = string.Empty;
            _LeapGestureName = string.Empty;
            _DownwardGestureName = string.Empty;
            _ProneGestureName = string.Empty;
        }

        public TechniqueBlow(BinaryReader BR)
        {
            _UsualGestureName = BR.ReadString();
            _PiercingGestureName = BR.ReadString();
            _LungeGestureName = BR.ReadString();
            _AmbushGestureName = BR.ReadString();
            _LeapGestureName = BR.ReadString();
            _DownwardGestureName = BR.ReadString();
            _ProneGestureName = BR.ReadString();
            _RaisesWeaponInLeap = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_UsualGestureName);
            BW.Write(_PiercingGestureName);
            BW.Write(_LungeGestureName);
            BW.Write(_AmbushGestureName);
            BW.Write(_LeapGestureName);
            BW.Write(_DownwardGestureName);
            BW.Write(_ProneGestureName);
            BW.Write(_RaisesWeaponInLeap);
        }

        public string GetUsual(string DamageType)
        {
            if (DamageType == "Piercing" && _PiercingGestureName.Length > 0)
            {
                return _PiercingGestureName;
            }

            return _UsualGestureName;
        }

        public string GetOutOfReach(string DamageType)
        {
            if (_LungeGestureName.Length > 0)
            {
                return _LungeGestureName;
            }

            return GetUsual(DamageType);
        }

        public string GetOnUnawareTarget(string DamageType)
        {
            if (_AmbushGestureName.Length > 0)
            {
                return _AmbushGestureName;
            }

            return GetUsual(DamageType);
        }

        // RaisedOnTheWay: the body leaped to strike, and is in the middle of the gesture of a weapon that is raised in the leap.
        public string GetAtEndOfLeap(string DamageType, bool RaisedOnTheWay)
        {
            if (_LeapGestureName.Length > 0 && (RaisedOnTheWay || !_RaisesWeaponInLeap))
            {
                return _LeapGestureName;
            }

            return GetUsual(DamageType);
        }

        public string GetOnTargetOnGround(string DamageType)
        {
            if (_DownwardGestureName.Length > 0)
            {
                return _DownwardGestureName;
            }

            return GetUsual(DamageType);
        }

        public string GetFromGround(string DamageType)
        {
            if (_ProneGestureName.Length > 0)
            {
                return _ProneGestureName;
            }

            return GetUsual(DamageType);
        }

        public override string ToString()
        {
            return _UsualGestureName;
        }

        #region Properties

        [Category("Blow"),
        DisplayName("Usual"),
        Description("The gesture of a Strike in reach."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string UsualGestureName
        {
            get
            {
                return _UsualGestureName;
            }
            set
            {
                _UsualGestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("Piercing"),
        Description("The gesture of a Strike in reach that deals piercing damage. Leave it empty for the usual one."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string PiercingGestureName
        {
            get
            {
                return _PiercingGestureName;
            }
            set
            {
                _PiercingGestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("Out of reach"),
        Description("On a foe farther than the weapon reaches by itself. Leave it empty for the usual one."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string LungeGestureName
        {
            get
            {
                return _LungeGestureName;
            }
            set
            {
                _LungeGestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("Unaware target"),
        Description("On a foe that looks away and doesn't know the attacker is behind it. Leave it empty for the usual one."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string AmbushGestureName
        {
            get
            {
                return _AmbushGestureName;
            }
            set
            {
                _AmbushGestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("End of a leap"),
        Description("At the end of a leap. Leave it empty for the usual one."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string LeapGestureName
        {
            get
            {
                return _LeapGestureName;
            }
            set
            {
                _LeapGestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("Raised in the leap"),
        Description("The weapon goes up as the body leaps to strike: the gesture of the end of a leap is that of the whole leap, and starts where the weapon is raised."),
        DefaultValue(false)]
        public bool RaisesWeaponInLeap
        {
            get
            {
                return _RaisesWeaponInLeap;
            }
            set
            {
                _RaisesWeaponInLeap = value;
            }
        }

        [Category("Blow"),
        DisplayName("Target on the ground"),
        Description("On a body that lies on the ground. Leave it empty for the usual one."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string DownwardGestureName
        {
            get
            {
                return _DownwardGestureName;
            }
            set
            {
                _DownwardGestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("From the ground"),
        Description("Of a body that lies on the ground itself. Leave it empty for the usual one."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string ProneGestureName
        {
            get
            {
                return _ProneGestureName;
            }
            set
            {
                _ProneGestureName = value;
            }
        }

        #endregion
    }
}
