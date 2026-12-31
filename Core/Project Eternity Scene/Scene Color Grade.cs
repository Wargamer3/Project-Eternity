using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Changes the colors of the whole stage until the next color cue, to give a moment its mood. Dialogues, overlays and videos keep theirs.
    /// </summary>
    public sealed class SceneColorGrade : SceneEvent
    {
        private int _Frame;
        private int _BlendFrames;
        private float _Brightness = 1;
        private float _Contrast = 1;
        private float _Saturation = 1;
        private string _DarkTint = "1, 1, 1";
        private string _LightTint = "1, 1, 1";
        private string _TablePath = "";
        private float _TableStrength = 1;

        public SceneColorGrade()
            : base("ColorGrade")
        {
        }

        public override void Load(BinaryReader BR)
        {
            BlendFrames = BR.ReadInt32();
            Brightness = BR.ReadSingle();
            Contrast = BR.ReadSingle();
            Saturation = BR.ReadSingle();
            DarkTint = BR.ReadString();
            LightTint = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(BlendFrames);
            BW.Write(Brightness);
            BW.Write(Contrast);
            BW.Write(Saturation);
            BW.Write(DarkTint);
            BW.Write(LightTint);
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneColorGrade CopyTo(int NewFrame)
        {
            SceneColorGrade MovedCue = new SceneColorGrade();
            MovedCue.Frame = NewFrame;
            MovedCue.BlendFrames = BlendFrames;
            MovedCue.Brightness = Brightness;
            MovedCue.Contrast = Contrast;
            MovedCue.Saturation = Saturation;
            MovedCue.DarkTint = DarkTint;
            MovedCue.LightTint = LightTint;
            MovedCue.TablePath = TablePath;
            MovedCue.TableStrength = TableStrength;
            return MovedCue;
        }

        public override SceneEvent Copy()
        {
            return new SceneColorGrade();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListColorGrade.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the colors start changing.")]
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
        [Description("Frames the picture takes to go smoothly from the previous colors to these.")]
        [DefaultValue(0)]
        public int BlendFrames
        {
            get
            {
                return _BlendFrames;
            }
            set
            {
                _BlendFrames = value;
            }
        }

        [Category("Colors")]
        [Description("How bright the picture is. 1 keeps it as it is, 0 makes it black.")]
        [DefaultValue(1f)]
        public float Brightness
        {
            get
            {
                return _Brightness;
            }
            set
            {
                _Brightness = value;
            }
        }

        [Category("Colors")]
        [Description("How far dark and bright parts are from each other. 1 keeps them, below 1 the picture is washed out.")]
        [DefaultValue(1f)]
        public float Contrast
        {
            get
            {
                return _Contrast;
            }
            set
            {
                _Contrast = value;
            }
        }

        [Category("Colors")]
        [Description("How strong the colors are. 1 keeps them, 0 gives a black and white picture.")]
        [DefaultValue(1f)]
        public float Saturation
        {
            get
            {
                return _Saturation;
            }
            set
            {
                _Saturation = value;
            }
        }

        [Category("Colors")]
        [Description("Color given to the dark parts, as red, green, blue values. 1, 1, 1 keeps them.")]
        [DefaultValue("1, 1, 1")]
        public string DarkTint
        {
            get
            {
                return _DarkTint;
            }
            set
            {
                _DarkTint = string.Empty;
                if (value != null)
                {
                    _DarkTint = value;
                }
            }
        }

        [Category("Colors")]
        [Description("Color given to the bright parts, as red, green, blue values. 1, 1, 1 keeps them.")]
        [DefaultValue("1, 1, 1")]
        public string LightTint
        {
            get
            {
                return _LightTint;
            }
            set
            {
                _LightTint = string.Empty;
                if (value != null)
                {
                    _LightTint = value;
                }
            }
        }

        [Category("Color table")]
        [Description("Content-relative path of a color table (LUT): a .cube file, or a .png as wide as the square of its height. It is used after the settings above. Leave it empty for none.")]
        [DefaultValue("")]
        public string TablePath
        {
            get
            {
                return _TablePath;
            }
            set
            {
                _TablePath = string.Empty;
                if (value != null)
                {
                    _TablePath = value;
                }
            }
        }

        [Category("Color table")]
        [Description("How much of the color table is seen. 1 shows it whole, 0 nothing of it.")]
        [DefaultValue(1f)]
        public float TableStrength
        {
            get
            {
                return _TableStrength;
            }
            set
            {
                _TableStrength = Math.Clamp(value, 0, 1);
            }
        }

        #endregion
    }
}
