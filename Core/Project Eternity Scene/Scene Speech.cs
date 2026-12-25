using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What the mouth of a model says from a frame on, sound by sound, for a voice whose sounds are known. While it lasts, the mouth follows it instead of its keys and of the
    /// line on screen.
    /// </summary>
    public sealed class SceneSpeech : SceneEvent
    {
        private int _Frame;
        private string _ModelName;
        private readonly List<SceneSpokenSound> ListSound;

        public SceneSpeech()
            : base("Speech")
        {
            _ModelName = string.Empty;
            ListSound = new List<SceneSpokenSound>();
        }

        public List<SceneSpokenSound> GetSounds()
        {
            return ListSound;
        }

        /// <summary>
        /// The frames the sounds last.
        /// </summary>
        public int GetLength()
        {
            int Length = 0;
            foreach (SceneSpokenSound SpokenSound in ListSound)
            {
                Length += SpokenSound.FrameCount;
            }

            return Length;
        }

        /// <summary>
        /// The sound said that many frames after the first one starts.
        /// </summary>
        public SceneFacePose.MouthSounds GetSound(float ElapsedFrames)
        {
            float SoundEnd = 0;
            foreach (SceneSpokenSound SpokenSound in ListSound)
            {
                SoundEnd += SpokenSound.FrameCount;
                if (ElapsedFrames < SoundEnd)
                {
                    return SpokenSound.Sound;
                }
            }

            return SceneFacePose.MouthSounds.Silence;
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Sounds = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Sounds);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneSpeech CopyTo(int NewFrame)
        {
            SceneSpeech MovedCue = new SceneSpeech();
            MovedCue.Frame = NewFrame;
            MovedCue.ModelName = ModelName;
            MovedCue.ListSound.AddRange(ListSound);
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneSpeech();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListSpeech.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the first sound is said.")]
        [DefaultValue(0)]
        public override int Frame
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

        [Category("Scene")]
        [Description("Stage model whose mouth moves.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = value;
            }
        }

        [Category("Scene")]
        [Description("Sounds said one after the other, each with the frames it lasts, such as: M 5, A 12, Silence 8. "
            + "The sounds are Silence, A, E, I, O, U, ShortU, K, S, H, M, Y, R, D, N, Hum, J, L and F.")]
        [DefaultValue("")]
        public string Sounds
        {
            get
            {
                StringBuilder SoundText = new StringBuilder();
                foreach (SceneSpokenSound SpokenSound in ListSound)
                {
                    if (SoundText.Length > 0)
                    {
                        SoundText.Append(", ");
                    }

                    SoundText.Append(SpokenSound.Sound);
                    SoundText.Append(' ');
                    SoundText.Append(SpokenSound.FrameCount);
                }

                return SoundText.ToString();
            }
            set
            {
                List<SceneSpokenSound> ListReadSound = new List<SceneSpokenSound>();
                foreach (string SoundText in value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] ArrayPart = SoundText.Trim().Split(' ');
                    ListReadSound.Add(new SceneSpokenSound(Enum.Parse<SceneFacePose.MouthSounds>(ArrayPart[0], true), int.Parse(ArrayPart[ArrayPart.Length - 1])));
                }

                ListSound.Clear();
                ListSound.AddRange(ListReadSound);
            }
        }

        #endregion
    }
}
