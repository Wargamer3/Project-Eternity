using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A key frame at which an event character's motion sounds (a FOOT or EVENT line of its cfg, CCharacter's SetFootSound and SetEvent): the step of the
    /// ground it stands on, for its left foot (0) or its right (1), or a sound of its own (CCharacter::Step). A foot line's step makes the next ones wait
    /// 5 ticks; an event line's does not.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonMotionSound
    {
        public enum SoundKinds { FootLine, FootStep, SoundEffect }

        private float _Frame;
        private SoundKinds _Kind;
        private int _Number;

        public DungeonMotionSound()
        {
            _Frame = 0f;
            _Kind = SoundKinds.FootLine;
            _Number = 0;
        }

        public DungeonMotionSound(float Frame, SoundKinds Kind, int Number)
        {
            _Frame = Frame;
            _Kind = Kind;
            _Number = Number;
        }

        public DungeonMotionSound(BinaryReader BR)
        {
            _Frame = BR.ReadSingle();
            _Kind = (SoundKinds)BR.ReadInt32();
            _Number = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Frame);
            BW.Write((int)_Kind);
            BW.Write(_Number);
        }

        public override string ToString()
        {
            if (_Kind == SoundKinds.SoundEffect)
            {
                return "Sound " + _Number + " at key " + _Frame;
            }

            return "Foot " + _Number + " at key " + _Frame;
        }

        #region Properties

        [Category("Sound"),
        Description("Key frame of the model at which it sounds."),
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

        [Category("Sound"),
        Description("FootLine and FootStep are the step of the ground; a FootLine waits 5 ticks after the last. SoundEffect is a sound of its own."),
        DefaultValue(SoundKinds.FootLine)]
        public SoundKinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Sound"),
        Description("The foot of a step, 0 for the left and 1 for the right, or the number of the sound."),
        DefaultValue(0)]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        #endregion
    }
}
