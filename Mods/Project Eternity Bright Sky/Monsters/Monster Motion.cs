using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One motion of a monster's model: the key frames it plays and the frames it advances each tick at its normal speed.
    /// Scripts name frames of this range, and the model's animation of the same index plays it from Start at Speed.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class MonsterMotion
    {
        private int _Start;
        private int _End;
        private float _Speed;

        public MonsterMotion()
        {
            _Start = 0;
            _End = 1;
            _Speed = 1f;
        }

        public MonsterMotion(int Start, int End, float Speed)
        {
            _Start = Start;
            _End = End;
            _Speed = Speed;
        }

        public MonsterMotion(BinaryReader BR)
        {
            _Start = BR.ReadInt32();
            _End = BR.ReadInt32();
            _Speed = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Start);
            BW.Write(_End);
            BW.Write(_Speed);
        }

        /// <summary>
        /// Seconds into the model's animation at a key frame of the motion. A motion that does not advance only has its first frame.
        /// </summary>
        public float GetSeconds(float Frame)
        {
            if (_Speed <= 0f)
            {
                return 0f;
            }

            return (Frame - _Start) / _Speed / DungeonPlayer.TicksPerSecond;
        }

        /// <summary>
        /// The key frame that many seconds into the motion at its own speed.
        /// </summary>
        public float GetFrame(float Seconds)
        {
            return _Start + Seconds * _Speed * DungeonPlayer.TicksPerSecond;
        }

        public override string ToString()
        {
            return _Start + " to " + _End + " at " + _Speed;
        }

        #region Properties

        [Category("Motion"),
        Description("First key frame of the motion."),
        DefaultValue(0)]
        public int Start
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

        [Category("Motion"),
        Description("Key frame the motion ends or loops on."),
        DefaultValue(1)]
        public int End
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

        [Category("Motion"),
        Description("Key frames the motion advances each tick when a script does not give its own speed."),
        DefaultValue(1f)]
        public float Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        #endregion
    }
}
