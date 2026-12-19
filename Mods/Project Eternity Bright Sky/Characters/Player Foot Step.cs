using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A key frame of the character's model where a foot touches the ground (a FOOT or EVENT line of its base.cfg). Whatever motion plays,
    /// crossing it plays the step of the ground the character stands on, for its left foot (0) or its right (1) (CCharacter::Step). A FOOT
    /// step makes the next FOOT steps wait 5 ticks; an EVENT step does not.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class PlayerFootStep
    {
        public const int LeftFoot = 0;
        public const int RightFoot = 1;

        private float _Frame;
        private int _Foot;
        private bool _IsFootLine;

        public PlayerFootStep()
        {
            _Frame = 0f;
            _Foot = LeftFoot;
            _IsFootLine = false;
        }

        public PlayerFootStep(float Frame, int Foot, bool IsFootLine)
        {
            _Frame = Frame;
            _Foot = Foot;
            _IsFootLine = IsFootLine;
        }

        public PlayerFootStep(BinaryReader BR)
        {
            _Frame = BR.ReadSingle();
            _Foot = BR.ReadInt32();
            _IsFootLine = BR.ReadBoolean();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Frame);
            BW.Write(_Foot);
            BW.Write(_IsFootLine);
        }

        public override string ToString()
        {
            string Line = "EVENT";
            if (_IsFootLine)
            {
                Line = "FOOT";
            }

            return Line + " foot " + _Foot + " at key " + _Frame;
        }

        #region Properties

        [Category("Step"),
        Description("Key frame of the model at which the foot touches the ground."),
        DefaultValue(0f)]
        public float Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Step"),
        Description("Foot whose step sounds: 0 for the left, 1 for the right."),
        DefaultValue(LeftFoot)]
        public int Foot
        {
            get
            {
                return _Foot;
            }
            set
            {
                _Foot = value;
            }
        }

        [Category("Step"),
        Description("A FOOT line: it needs the last FOOT step's 5 ticks to have passed and starts them again. An EVENT line does not wait."),
        DefaultValue(false)]
        public bool IsFootLine
        {
            get
            {
                return _IsFootLine;
            }
            set
            {
                _IsFootLine = value;
            }
        }

        #endregion
    }
}
