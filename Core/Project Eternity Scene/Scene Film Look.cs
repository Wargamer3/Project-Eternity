using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Makes the stage look like a film until the next cue: bright parts that glow, dark edges, grain. Dialogues, overlays and videos stay as they are.
    /// </summary>
    public sealed class SceneFilmLook : SceneEvent
    {
        private int _Frame;
        private int _BlendFrames;
        private SceneLight.Hours _Hour = SceneLight.Hours.Always;
        private float _Glow;
        private float _GlowFrom = 0.6f;
        private float _GlowSize = 0.5f;
        private string _GlowTint = "1, 1, 1";
        private float _Vignette;
        private float _VignetteSize = 0.7f;
        private float _Grain;
        private float _GrainSize = 1.5f;

        public SceneFilmLook()
            : base("FilmLook")
        {
        }

        public override void Load(BinaryReader BR)
        {
            BlendFrames = BR.ReadInt32();
            Glow = BR.ReadSingle();
            GlowFrom = BR.ReadSingle();
            GlowSize = BR.ReadSingle();
            GlowTint = BR.ReadString();
            Vignette = BR.ReadSingle();
            VignetteSize = BR.ReadSingle();
            Grain = BR.ReadSingle();
            GrainSize = BR.ReadSingle();
            Hour = Enum.Parse<SceneLight.Hours>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(BlendFrames);
            BW.Write(Glow);
            BW.Write(GlowFrom);
            BW.Write(GlowSize);
            BW.Write(GlowTint);
            BW.Write(Vignette);
            BW.Write(VignetteSize);
            BW.Write(Grain);
            BW.Write(GrainSize);
            BW.Write(Hour.ToString());
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneFilmLook CopyTo(int NewFrame)
        {
            SceneFilmLook MovedCue = new SceneFilmLook();
            MovedCue.Frame = NewFrame;
            MovedCue.BlendFrames = BlendFrames;
            MovedCue.Hour = Hour;
            MovedCue.TakeLook(this);
            return MovedCue;
        }

        /// <summary>
        /// Looks as another cue does, on its own frame and in its own time.
        /// </summary>
        public void TakeLook(SceneFilmLook OtherLook)
        {
            Glow = OtherLook.Glow;
            GlowFrom = OtherLook.GlowFrom;
            GlowSize = OtherLook.GlowSize;
            GlowTint = OtherLook.GlowTint;
            Vignette = OtherLook.Vignette;
            VignetteSize = OtherLook.VignetteSize;
            Grain = OtherLook.Grain;
            GrainSize = OtherLook.GrainSize;
        }

        public override SceneEvent Copy()
        {
            return new SceneFilmLook();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListFilmLook.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the look starts changing.")]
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
        [Description("Frames the picture takes to go smoothly from the previous look to this one.")]
        [DefaultValue(0)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = Math.Max(0, value);
            }
        }

        [Category("Scene")]
        [Description("Part of the day the look is for, by the clock of the game world. The game goes from the one of the day to the one of the night as its sun sets.")]
        [DefaultValue(SceneLight.Hours.Always)]
        public SceneLight.Hours Hour
        {
            get
            {
                return _Hour;
            }
            set
            {
                _Hour = value;
            }
        }

        [Category("Glow")]
        [Description("How strongly the bright parts shine around themselves. 0 is none, 0.3 the one of a film, 1 the one of a dream.")]
        [DefaultValue(0f)]
        public float Glow
        {
            get
            {
                return _Glow;
            }
            set
            {
                _Glow = Math.Max(0, value);
            }
        }

        [Category("Glow")]
        [Description("How bright a part has to be to shine, from 0 for everything to nearly 1 for white alone.")]
        [DefaultValue(0.6f)]
        public float GlowFrom
        {
            get
            {
                return _GlowFrom;
            }
            set
            {
                _GlowFrom = Math.Clamp(value, 0, 0.99f);
            }
        }

        [Category("Glow")]
        [Description("How far the shine reaches, from 0 for close around to 1 for most of the picture.")]
        [DefaultValue(0.5f)]
        public float GlowSize
        {
            get
            {
                return _GlowSize;
            }
            set
            {
                _GlowSize = Math.Clamp(value, 0, 1);
            }
        }

        [Category("Glow")]
        [Description("Color the shine is multiplied by, as red, green, blue values. 1, 1, 1 keeps the one of what shines.")]
        [DefaultValue("1, 1, 1")]
        public string GlowTint
        {
            get
            {
                return _GlowTint;
            }
            set
            {
                _GlowTint = string.Empty;
                if (value != null)
                {
                    _GlowTint = value;
                }
            }
        }

        [Category("Edges")]
        [Description("How dark the corners of the picture are. 0 keeps them, 1 makes them black.")]
        [DefaultValue(0f)]
        public float Vignette
        {
            get
            {
                return _Vignette;
            }
            set
            {
                _Vignette = Math.Clamp(value, 0, 1);
            }
        }

        [Category("Edges")]
        [Description("How far the dark edges reach toward the middle, from 0 to 1.")]
        [DefaultValue(0.7f)]
        public float VignetteSize
        {
            get
            {
                return _VignetteSize;
            }
            set
            {
                _VignetteSize = Math.Clamp(value, 0, 1);
            }
        }

        [Category("Grain")]
        [Description("How visible the grain of the film is. 0 is none. Black and white parts have none.")]
        [DefaultValue(0f)]
        public float Grain
        {
            get
            {
                return _Grain;
            }
            set
            {
                _Grain = Math.Clamp(value, 0, 1);
            }
        }

        [Category("Grain")]
        [Description("Size of the grain, 1 for the smallest. It looks the same on a larger screen.")]
        [DefaultValue(1.5f)]
        public float GrainSize
        {
            get
            {
                return _GrainSize;
            }
            set
            {
                _GrainSize = Math.Max(1, value);
            }
        }

        #endregion
    }
}
