using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A sound a character's motion plays once, when it reaches a key frame: a swing, a shout, a smash landing. With KeptTicks above 0 it is
    /// asked for as a kept sound (SndSeSeqPlayStop) instead: a sound still playing on its voice goes on, else it starts, and it stops KeptTicks
    /// ticks after it was last asked for.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class PlayerSoundCue
    {
        private float _Key;
        private int _Sound;
        private int _KeptTicks;
        private int _Voice;

        public PlayerSoundCue()
        {
            _Key = 0f;
            _Sound = 0;
            _KeptTicks = 0;
            _Voice = 0;
        }

        public PlayerSoundCue(float Key, int Sound)
        {
            _Key = Key;
            _Sound = Sound;
            _KeptTicks = 0;
            _Voice = 0;
        }

        public PlayerSoundCue(float Key, int Sound, int KeptTicks, int Voice)
        {
            _Key = Key;
            _Sound = Sound;
            _KeptTicks = KeptTicks;
            _Voice = Voice;
        }

        public PlayerSoundCue(BinaryReader BR)
        {
            _Key = BR.ReadSingle();
            _Sound = BR.ReadInt32();
            _KeptTicks = BR.ReadInt32();
            _Voice = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Key);
            BW.Write(_Sound);
            BW.Write(_KeptTicks);
            BW.Write(_Voice);
        }

        public override string ToString()
        {
            return "Sound " + _Sound + " at key " + _Key;
        }

        #region Properties

        [Category("Sound"),
        Description("Key frame of the motion at which the sound plays."),
        DefaultValue(0f)]
        public float Key
        {
            get
            {
                return _Key;
            }
            set
            {
                _Key = value;
            }
        }

        [Category("Sound"),
        Description("Number of the sound in the dungeon's sound set."),
        DefaultValue(0)]
        public int Sound
        {
            get
            {
                return _Sound;
            }
            set
            {
                _Sound = value;
            }
        }

        [Category("Sound"),
        Description("Ticks the sound goes on after it was last asked for (SndSeSeqPlayStop), 0 for a sound played once (SndSePlay). A looping sound asked for again before that keeps playing."),
        DefaultValue(0)]
        public int KeptTicks
        {
            get
            {
                return _KeptTicks;
            }
            set
            {
                _KeptTicks = value;
            }
        }

        [Category("Sound"),
        Description("Voice of a kept sound: the same sound on another voice plays beside it."),
        DefaultValue(0)]
        public int Voice
        {
            get
            {
                return _Voice;
            }
            set
            {
                _Voice = value;
            }
        }

        #endregion
    }
}
