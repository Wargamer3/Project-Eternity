using System;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The spoken line of a story event (the _STREAM_ functions). Its end and its silences are counted from the file itself a tick at a time, so an
    /// event goes on at the same pace without sound.
    /// </summary>
    public class StoryEventVoice
    {
        /// <summary>
        /// _STREAM_SILENT_CHECK: a level within this much of nothing is a silence.
        /// </summary>
        private const int SilenceLevel = 10;
        private const int ChunkHeaderSize = 8;
        private const int FirstChunkStart = 12;
        private const int BytesPerSample = 2;

        private readonly ActionSounds Sounds;

        /// <summary>
        /// Whether each tick of the line is heard.
        /// </summary>
        private bool[] ArrayLoud;
        private int VoiceNumber;
        private int Tick;
        private bool _IsPlaying;

        public StoryEventVoice(ActionSounds Sounds)
        {
            this.Sounds = Sounds;
            ArrayLoud = new bool[0];
            VoiceNumber = 0;
            Tick = 0;
            _IsPlaying = false;
        }

        public bool IsPlaying
        {
            get
            {
                return _IsPlaying;
            }
        }

        public bool IsLoud
        {
            get
            {
                return _IsPlaying && Tick < ArrayLoud.Length && ArrayLoud[Tick];
            }
        }

        /// <summary>
        /// _STREAM_OPEN3: readies the line of that number.
        /// </summary>
        public void Open(int VoiceNumber)
        {
            Stop();
            this.VoiceNumber = VoiceNumber;
            ArrayLoud = new bool[0];
            string VoicePath = BrightSky2Content.GetSoundPath(BrightSky2Content.StoryVoiceBank, VoiceNumber);
            if (File.Exists(VoicePath))
            {
                ReadLevels(File.ReadAllBytes(VoicePath));
            }
        }

        /// <summary>
        /// The 16-bit samples of a WAV file, cut into ticks.
        /// </summary>
        private void ReadLevels(byte[] ArrayFile)
        {
            int BytesPerSecond = 0;
            int ChunkStart = FirstChunkStart;
            while (ChunkStart + ChunkHeaderSize <= ArrayFile.Length)
            {
                string ChunkName = Encoding.ASCII.GetString(ArrayFile, ChunkStart, 4);
                int ChunkSize = Math.Min(BitConverter.ToInt32(ArrayFile, ChunkStart + 4), ArrayFile.Length - ChunkStart - ChunkHeaderSize);
                int DataStart = ChunkStart + ChunkHeaderSize;
                if (ChunkName == "fmt ")
                {
                    BytesPerSecond = BitConverter.ToInt32(ArrayFile, DataStart + 8);
                }
                else if (ChunkName == "data" && BytesPerSecond > 0)
                {
                    int BytesPerTick = BytesPerSecond / ActionCharacter.TicksPerSecond;
                    ArrayLoud = new bool[ChunkSize / BytesPerTick + 1];
                    for (int B = 0; B + BytesPerSample <= ChunkSize; B += BytesPerSample)
                    {
                        if (Math.Abs((int)BitConverter.ToInt16(ArrayFile, DataStart + B)) > SilenceLevel)
                        {
                            ArrayLoud[B / BytesPerTick] = true;
                        }
                    }

                    return;
                }

                ChunkStart = DataStart + ChunkSize + ChunkSize % 2;
            }
        }

        public void Play()
        {
            Tick = 0;
            _IsPlaying = ArrayLoud.Length > 0;
            if (_IsPlaying)
            {
                Sounds.Play(BrightSky2Content.StoryVoiceBank, VoiceNumber);
            }
        }

        public void Stop()
        {
            if (_IsPlaying)
            {
                Sounds.Stop(BrightSky2Content.StoryVoiceBank, VoiceNumber);
            }

            _IsPlaying = false;
        }

        public void Step()
        {
            if (!_IsPlaying)
            {
                return;
            }

            ++Tick;
            if (Tick >= ArrayLoud.Length)
            {
                _IsPlaying = false;
            }
        }
    }
}
