using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One blow of the chain of an action fight: the gesture the body makes, from where in it, how long the body then takes to be free again, and how wide the blow goes in front of it.
    public sealed class ChainedBlow
    {
        private string _GestureName;
        private float _StartSeconds;
        private float _RecoverySeconds = .38f;
        private float _ArcDegrees = 90f;

        public ChainedBlow()
        {
            _GestureName = string.Empty;
        }

        public ChainedBlow(string GestureName)
        {
            _GestureName = GestureName;
        }

        public ChainedBlow(BinaryReader BR)
        {
            _GestureName = BR.ReadString();
            _StartSeconds = BR.ReadSingle();
            _RecoverySeconds = BR.ReadSingle();
            _ArcDegrees = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_GestureName);
            BW.Write(_StartSeconds);
            BW.Write(_RecoverySeconds);
            BW.Write(_ArcDegrees);
        }

        // What the hands that use the weapon do for this blow.
        public GestureMotion GetMotion(Weapon AttackWeapon)
        {
            return Gesture.Get(_GestureName).GetMotion(AttackWeapon.GetTechnique().GetHandsName(AttackWeapon.HandType));
        }

        public override string ToString()
        {
            return _GestureName;
        }

        #region Properties

        [Category("Blow"),
        DisplayName("Gesture"),
        Description("What the body does."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string GestureName
        {
            get
            {
                return _GestureName;
            }
            set
            {
                _GestureName = value;
            }
        }

        [Category("Blow"),
        DisplayName("Start"),
        Description("Where in the gesture the body starts, in seconds: a later start is a faster blow."),
        DefaultValue(0f)]
        public float StartSeconds
        {
            get
            {
                return _StartSeconds;
            }
            set
            {
                _StartSeconds = value;
            }
        }

        [Category("Blow"),
        DisplayName("Recovery"),
        Description("How long the body takes to be free again once the blow has landed, in seconds. The next blow of the chain comes sooner."),
        DefaultValue(.38f)]
        public float RecoverySeconds
        {
            get
            {
                return _RecoverySeconds;
            }
            set
            {
                _RecoverySeconds = value;
            }
        }

        [Category("Blow"),
        DisplayName("Arc"),
        Description("How wide the blow goes in front of the body, in degrees. Every foe in it is struck."),
        DefaultValue(90f)]
        public float ArcDegrees
        {
            get
            {
                return _ArcDegrees;
            }
            set
            {
                _ArcDegrees = value;
            }
        }

        #endregion
    }
}
