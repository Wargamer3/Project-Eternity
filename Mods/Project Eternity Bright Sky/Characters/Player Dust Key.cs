using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A range of key frames of the character's model during which a puff of dust rises at its feet each tick (movechara's CRunFx Set): from
    /// Start to End, both included, in the motion Motion or in any motion (AnyMotion), while the move of the tick is at least MinimumMove
    /// (the stick times the run speed, or the stick alone when locked on). A step's dust (IsStep) rises only while the character can move;
    /// all the step ranges a tick meets raise one puff between them, and the other ranges one more.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class PlayerDustKey
    {
        public const int AnyMotion = -1;

        private float _Start;
        private float _End;
        private int _Motion;
        private float _MinimumMove;
        private bool _IsStep;

        public PlayerDustKey()
        {
            _Start = 0f;
            _End = 0f;
            _Motion = AnyMotion;
            _MinimumMove = 0f;
            _IsStep = true;
        }

        public PlayerDustKey(float Start, float End, int Motion, float MinimumMove, bool IsStep)
        {
            _Start = Start;
            _End = End;
            _Motion = Motion;
            _MinimumMove = MinimumMove;
            _IsStep = IsStep;
        }

        public PlayerDustKey(BinaryReader BR)
        {
            _Start = BR.ReadSingle();
            _End = BR.ReadSingle();
            _Motion = BR.ReadInt32();
            _MinimumMove = BR.ReadSingle();
            _IsStep = BR.ReadBoolean();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Start);
            BW.Write(_End);
            BW.Write(_Motion);
            BW.Write(_MinimumMove);
            BW.Write(_IsStep);
        }

        /// <summary>
        /// Whether the range raises dust at this key of this motion with this move.
        /// </summary>
        public bool IsMet(int ActiveMotion, float Key, float Move)
        {
            if (_Motion != AnyMotion && _Motion != ActiveMotion)
            {
                return false;
            }

            return Key >= _Start && Key <= _End && Move >= _MinimumMove;
        }

        public override string ToString()
        {
            string Kind = "Dust";
            if (_IsStep)
            {
                Kind = "Step dust";
            }

            string MotionText = "any motion";
            if (_Motion != AnyMotion)
            {
                MotionText = "motion " + _Motion;
            }

            return Kind + " keys " + _Start + " to " + _End + " in " + MotionText;
        }

        #region Properties

        [Category("Dust"),
        Description("First key frame of the range."),
        DefaultValue(0f)]
        public float Start
        {
            get
            {
                return _Start;
            }
            set
            {
                _Start = value;
            }
        }

        [Category("Dust"),
        Description("Last key frame of the range, included."),
        DefaultValue(0f)]
        public float End
        {
            get
            {
                return _End;
            }
            set
            {
                _End = value;
            }
        }

        [Category("Dust"),
        Description("Motion the range belongs to, or -1 for any motion."),
        DefaultValue(AnyMotion)]
        public int Motion
        {
            get
            {
                return _Motion;
            }
            set
            {
                _Motion = value;
            }
        }

        [Category("Dust"),
        Description("Least move of the tick (the stick times the run speed, the stick alone when locked on) for the range to raise dust."),
        DefaultValue(0f)]
        public float MinimumMove
        {
            get
            {
                return _MinimumMove;
            }
            set
            {
                _MinimumMove = value;
            }
        }

        [Category("Dust"),
        Description("A step: it raises dust only while the character can move, and all the step ranges met in a tick raise one puff."),
        DefaultValue(true)]
        public bool IsStep
        {
            get
            {
                return _IsStep;
            }
            set
            {
                _IsStep = value;
            }
        }

        #endregion
    }
}
