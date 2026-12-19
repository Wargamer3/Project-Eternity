using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A sound a Dark Cloud 2 character plays at a key frame of its motions (an SE or SELP line of its pack's info.cfg, CHRINFO_SE).
    /// CCharacter2::SePlay plays it once when the motion passes Frame, then waits 6 ticks before it can play again. A loop (SELP, LoopTicks above 0)
    /// is asked for every tick the frame is between Frame and EndFrame, and stops LoopTicks ticks after the last time.
    /// Feet kinds play the ground's step sound from the floor's base bank; the others play from the character's bank or the battle bank.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class ActionSoundCue
    {
        public enum SoundKinds { LeftFoot, RightFoot, Character, Battle, CharacterFoot }

        private string _MotionName;
        private SoundKinds _Kind;
        private int _SoundNumber;
        private float _Frame;
        private float _EndFrame;
        private int _LoopTicks;

        public ActionSoundCue()
        {
            _MotionName = string.Empty;
            _Kind = SoundKinds.Character;
            _SoundNumber = 0;
            _Frame = 0f;
            _EndFrame = 0f;
            _LoopTicks = 0;
        }

        public ActionSoundCue(string MotionName, SoundKinds Kind, int SoundNumber, float Frame, float EndFrame, int LoopTicks)
        {
            _MotionName = MotionName;
            _Kind = Kind;
            _SoundNumber = SoundNumber;
            _Frame = Frame;
            _EndFrame = EndFrame;
            _LoopTicks = LoopTicks;
        }

        public ActionSoundCue(BinaryReader BR)
        {
            _MotionName = BR.ReadString();
            _Kind = (SoundKinds)BR.ReadByte();
            _SoundNumber = BR.ReadInt32();
            _Frame = BR.ReadSingle();
            _EndFrame = BR.ReadSingle();
            _LoopTicks = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_MotionName);
            BW.Write((byte)_Kind);
            BW.Write(_SoundNumber);
            BW.Write(_Frame);
            BW.Write(_EndFrame);
            BW.Write(_LoopTicks);
        }

        public override string ToString()
        {
            return _Kind + " sound " + _SoundNumber + " at frame " + _Frame + " of " + _MotionName;
        }

        #region Properties

        [Category("Sound"),
        Description("Motion whose key range gave the frame (the cue plays on any motion of the character that passes it, as the game's cues do)."),
        DefaultValue("")]
        public string MotionName
        {
            get
            {
                return _MotionName;
            }
            set
            {
                _MotionName = value;
            }
        }

        [Category("Sound"),
        Description("Where the sound comes from: the ground's left or right step, the character's bank, the battle bank, or the character's bank with a step."),
        DefaultValue(SoundKinds.Character)]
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
        Description("Entry of the bank that plays (unused by the feet kinds, which play the ground's step)."),
        DefaultValue(0)]
        public int SoundNumber
        {
            get
            {
                return _SoundNumber;
            }
            set
            {
                _SoundNumber = value;
            }
        }

        [Category("Sound"),
        Description("Key frame at which the sound plays, or the loop starts."),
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
        Description("Key frame at which a loop stops being asked for (0 for a sound played once)."),
        DefaultValue(0f)]
        public float EndFrame
        {
            get
            {
                return _EndFrame;
            }
            set
            {
                _EndFrame = value;
            }
        }

        [Category("Sound"),
        Description("Ticks a loop goes on after it was last asked for; 0 for a sound played once."),
        DefaultValue(0)]
        public int LoopTicks
        {
            get
            {
                return _LoopTicks;
            }
            set
            {
                _LoopTicks = value;
            }
        }

        #endregion
    }
}
