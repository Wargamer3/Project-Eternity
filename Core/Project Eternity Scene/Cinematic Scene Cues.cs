using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    public sealed class SceneAudio : SceneEvent
    {
        public enum Operations { Sound, StartMusic, FadeMusic, StopMusic, FadeSound, StopSound }

        private int _Frame;
        private Operations _Operation;
        private string _InstanceName = "";
        private string _SoundPath = "";
        private bool _Loop;
        private float _Volume = 1f;
        private int _Duration;

        public SceneAudio()
            : base("Audio")
        {
        }

        public override void Load(BinaryReader BR)
        {
            InstanceName = BR.ReadString();
            Operation = Enum.Parse<SceneAudio.Operations>(BR.ReadString());
            SoundPath = BR.ReadString();
            Loop = BR.ReadBoolean();
            Volume = BR.ReadSingle();
            Duration = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(InstanceName);
            BW.Write(Operation.ToString());
            BW.Write(SoundPath);
            BW.Write(Loop);
            BW.Write(Volume);
            BW.Write(Duration);
        }

        public override SceneEvent Copy()
        {
            return new SceneAudio();
        }

        /// <summary>
        /// The same cue on another frame.
        /// </summary>
        public SceneAudio CopyTo(int NewFrame)
        {
            SceneAudio MovedAudio = new SceneAudio();
            MovedAudio._Frame = NewFrame;
            MovedAudio._Operation = _Operation;
            MovedAudio._InstanceName = _InstanceName;
            MovedAudio._SoundPath = _SoundPath;
            MovedAudio._Loop = _Loop;
            MovedAudio._Volume = _Volume;
            MovedAudio._Duration = _Duration;
            return MovedAudio;
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListAudio.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when the audio cue starts.")]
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
        [Description("Play a sound or music, fade its volume, or stop it. Use an instance name to target one named sound.")]
        [DefaultValue(Operations.Sound)]
        public Operations Operation
        {
            get
            {
                return _Operation;
            }
            set
            {
                _Operation = value;
            }
        }

        [Category("Scene")]
        [Description("Optional sound instance name. Named starts can overlap; fade and stop cues target this name instead of the filename.")]
        [DefaultValue("")]
        public string InstanceName
        {
            get
            {
                return _InstanceName;
            }
            set
            {
                _InstanceName = string.Empty;
                if (value != null)
                {
                    _InstanceName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Content-relative audio file used when playing a sound or starting music.")]
        [DefaultValue("")]
        public string SoundPath
        {
            get
            {
                return _SoundPath;
            }
            set
            {
                _SoundPath = string.Empty;
                if (value != null)
                {
                    _SoundPath = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Repeat background music or a named sound until stopped.")]
        [DefaultValue(false)]
        public bool Loop
        {
            get
            {
                return _Loop;
            }
            set
            {
                _Loop = value;
            }
        }

        [Category("Scene")]
        [Description("Playback volume for sounds and new music, or target volume for a music fade.")]
        [DefaultValue(1f)]
        public float Volume
        {
            get
            {
                return _Volume;
            }
            set
            {
                _Volume = value;
            }
        }

        [Category("Scene")]
        [Description("Fade duration in frames for volume and stop operations. Zero applies the change immediately.")]
        [DefaultValue(0)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        #endregion
    }

    public sealed class SceneFade : SceneEvent
    {
        public enum FadeStyles { FromBlack, ToBlack, FromWhite, ToWhite }

        private int _Frame = 0;
        private int _Duration = 60;
        private FadeStyles _Fade = FadeStyles.FromBlack;

        public SceneFade()
            : base("Fade")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            Fade = Enum.Parse<SceneFade.FadeStyles>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(Fade.ToString());
        }

        public override SceneEvent Copy()
        {
            return new SceneFade();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListFade.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when the fade starts.")]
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
        [Description("Length of the fade in frames.")]
        [DefaultValue(60)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Scene")]
        [Description("Overlay color and direction.")]
        [DefaultValue(FadeStyles.FromBlack)]
        public FadeStyles Fade
        {
            get
            {
                return _Fade;
            }
            set
            {
                _Fade = value;
            }
        }

        #endregion
    }

    public sealed class SceneShake : SceneEvent
    {
        private int _Frame = 0;
        private int _Duration = -1;
        private float _Strength = 0.05f;

        public SceneShake()
            : base("Shake")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            Strength = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(Strength);
        }

        public override SceneEvent Copy()
        {
            return new SceneShake();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListShake.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when camera shake starts or stops.")]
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
        [Description("Frames of shake. Minus one runs until another cue. Zero stops the shake.")]
        [DefaultValue(-1)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Scene")]
        [Description("Displacement of the camera and target in stage units.")]
        [DefaultValue(0.05f)]
        public float Strength
        {
            get
            {
                return _Strength;
            }
            set
            {
                _Strength = value;
            }
        }

        #endregion
    }

    public sealed class SceneLightingTransition : SceneEvent
    {
        private int _Frame = 0;
        private int _Duration = 60;
        private string _LightingGroup = "";

        public SceneLightingTransition()
            : base("LightingTransition")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Duration = BR.ReadInt32();
            LightingGroup = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Duration);
            BW.Write(LightingGroup);
        }

        public override SceneEvent Copy()
        {
            return new SceneLightingTransition();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListLightingTransition.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when this lighting transition starts.")]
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
        [Description("Frames to dim ambient and directional lighting.")]
        [DefaultValue(60)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [Category("Scene")]
        [Description("Group whose ambient and directional lights dim. Leave empty to affect every group.")]
        [DefaultValue("")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = string.Empty;
                if (value != null)
                {
                    _LightingGroup = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneFog : SceneEvent
    {
        private int _Frame;
        private bool _Enabled;
        private float _StartDistance = 5f;
        private float _EndDistance = 30f;
        private string _Color = "0.6, 0.65, 0.7";

        public SceneFog()
            : base("Fog")
        {
        }

        public bool HasValidDistances()
        {
            return StartDistance >= float.MinValue && EndDistance > StartDistance && EndDistance <= float.MaxValue;
        }

        public override void Load(BinaryReader BR)
        {
            Enabled = BR.ReadBoolean();
            StartDistance = BR.ReadSingle();
            EndDistance = BR.ReadSingle();
            Color = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Enabled);
            BW.Write(StartDistance);
            BW.Write(EndDistance);
            BW.Write(Color);
        }

        public override SceneEvent Copy()
        {
            return new SceneFog();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.Fog = this;
        }

        #region Properties

        [Category("Fog")]
        [Description("Apply distance fog to the scene's stage models.")]
        [DefaultValue(false)]
        public bool Enabled
        {
            get
            {
                return _Enabled;
            }
            set
            {
                _Enabled = value;
            }
        }

        [Category("Fog")]
        [Description("Distance in front of the camera where fog starts. Below 0, what stands next to the camera already has some.")]
        [DefaultValue(5f)]
        public float StartDistance
        {
            get
            {
                return _StartDistance;
            }
            set
            {
                _StartDistance = value;
            }
        }

        [Category("Fog")]
        [Description("Distance in front of the camera where fog reaches full strength.")]
        [DefaultValue(30f)]
        public float EndDistance
        {
            get
            {
                return _EndDistance;
            }
            set
            {
                _EndDistance = value;
            }
        }

        [Category("Fog")]
        [Description("Fog color as red, green, blue values between 0 and 1.")]
        [DefaultValue("0.6, 0.65, 0.7")]
        public string Color
        {
            get
            {
                return _Color;
            }
            set
            {
                _Color = string.Empty;
                if (value != null)
                {
                    _Color = value;
                }
            }
        }

        [Browsable(false)]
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

        #endregion
    }

    public sealed class SceneObjectFog : SceneEvent
    {
        private int _Frame;
        private string _ModelName = "";
        private bool _Enabled = true;

        public SceneObjectFog()
            : base("ObjectFog")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Enabled = BR.ReadBoolean();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Enabled);
        }

        public override SceneEvent Copy()
        {
            return new SceneObjectFog();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListObjectFog.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which this model's fog setting changes.")]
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
        [Description("Name of the model in the Stage tab.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = string.Empty;
                if (value != null)
                {
                    _ModelName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Apply scene fog to this model until its next fog cue.")]
        [DefaultValue(true)]
        public bool Enabled
        {
            get
            {
                return _Enabled;
            }
            set
            {
                _Enabled = value;
            }
        }

        #endregion
    }

    public sealed class SceneOverlay : SceneEvent
    {
        private int _Frame;
        private string _Name = "";
        private string _TexturePath = "";
        private int _CenterX = 640;
        private int _CenterY = 360;
        private int _Width = 320;
        private int _Height = 180;
        private int _Layer;

        public SceneOverlay()
            : base("Overlay")
        {
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            TexturePath = BR.ReadString();
            CenterX = BR.ReadInt32();
            CenterY = BR.ReadInt32();
            Width = BR.ReadInt32();
            Height = BR.ReadInt32();
            Layer = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(TexturePath);
            BW.Write(CenterX);
            BW.Write(CenterY);
            BW.Write(Width);
            BW.Write(Height);
            BW.Write(Layer);
        }

        public override SceneEvent Copy()
        {
            return new SceneOverlay();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListOverlay.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when this placement takes effect.")]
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
        [Description("Overlay name. Use this same name in the Opacity track.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
                if (_Name == null)
                {
                    _Name = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Texture asset under Content, without extension. Leave blank on a later key to hide this overlay.")]
        [DefaultValue("")]
        public string TexturePath
        {
            get
            {
                return _TexturePath;
            }
            set
            {
                _TexturePath = value;
                if (_TexturePath == null)
                {
                    _TexturePath = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Horizontal center on the 1280 × 720 reference canvas, measured from the left.")]
        [DisplayName("Center X")]
        [DefaultValue(640)]
        public int CenterX
        {
            get
            {
                return _CenterX;
            }
            set
            {
                _CenterX = value;
            }
        }

        [Category("Scene")]
        [Description("Vertical center on the 1280 × 720 reference canvas, measured from the top.")]
        [DisplayName("Center Y")]
        [DefaultValue(360)]
        public int CenterY
        {
            get
            {
                return _CenterY;
            }
            set
            {
                _CenterY = value;
            }
        }

        [Category("Scene")]
        [Description("Width on the reference canvas.")]
        [DefaultValue(320)]
        public int Width
        {
            get
            {
                return _Width;
            }
            set
            {
                _Width = value;
            }
        }

        [Category("Scene")]
        [Description("Height on the reference canvas.")]
        [DefaultValue(180)]
        public int Height
        {
            get
            {
                return _Height;
            }
            set
            {
                _Height = value;
            }
        }

        [Category("Scene")]
        [Description("Higher layers draw in front of lower layers.")]
        [DefaultValue(0)]
        public int Layer
        {
            get
            {
                return _Layer;
            }
            set
            {
                _Layer = value;
            }
        }

        #endregion
    }

    public sealed class SceneVideo : SceneEvent
    {
        private int _Frame;
        private string _VideoPath = "";
        private int _CenterX = 640;
        private int _CenterY = 360;
        private int _Width = 1280;
        private int _Height = 720;
        private float _Volume = 1f;

        public SceneVideo()
            : base("Video")
        {
        }

        public override void Load(BinaryReader BR)
        {
            VideoPath = BR.ReadString();
            CenterX = BR.ReadInt32();
            CenterY = BR.ReadInt32();
            Width = BR.ReadInt32();
            Height = BR.ReadInt32();
            Volume = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(VideoPath);
            BW.Write(CenterX);
            BW.Write(CenterY);
            BW.Write(Width);
            BW.Write(Height);
            BW.Write(Volume);
        }

        public override SceneEvent Copy()
        {
            return new SceneVideo();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListVideo.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when the video starts. The scene plays one video at a time, so a later video replaces this one.")]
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
        [Description("Video asset relative to Content, without extension. Leave blank on a later key to stop the video.")]
        [DisplayName("Video path")]
        [DefaultValue("")]
        public string VideoPath
        {
            get
            {
                return _VideoPath;
            }
            set
            {
                _VideoPath = value;
                if (_VideoPath == null)
                {
                    _VideoPath = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Horizontal center on the 1280 × 720 reference canvas, measured from the left.")]
        [DisplayName("Center X")]
        [DefaultValue(640)]
        public int CenterX
        {
            get
            {
                return _CenterX;
            }
            set
            {
                _CenterX = value;
            }
        }

        [Category("Scene")]
        [Description("Vertical center on the 1280 × 720 reference canvas, measured from the top.")]
        [DisplayName("Center Y")]
        [DefaultValue(360)]
        public int CenterY
        {
            get
            {
                return _CenterY;
            }
            set
            {
                _CenterY = value;
            }
        }

        [Category("Scene")]
        [Description("Width on the reference canvas.")]
        [DefaultValue(1280)]
        public int Width
        {
            get
            {
                return _Width;
            }
            set
            {
                _Width = value;
            }
        }

        [Category("Scene")]
        [Description("Height on the reference canvas.")]
        [DefaultValue(720)]
        public int Height
        {
            get
            {
                return _Height;
            }
            set
            {
                _Height = value;
            }
        }

        [Category("Scene")]
        [Description("Volume of the video's own soundtrack, from 0 to 1.")]
        [DefaultValue(1f)]
        public float Volume
        {
            get
            {
                return _Volume;
            }
            set
            {
                _Volume = MathF.Max(0, MathF.Min(1, value));
            }
        }

        #endregion
    }

    public sealed class ScenePointLight : SceneEvent
    {
        public const int SlotCount = 3;

        private int _Frame;
        private string _LightingGroup = "Characters";
        private int _Slot = 1;
        private SceneLight.Hours _Hour = SceneLight.Hours.Always;
        private string _PositionNode = "";
        private string _Position = "0, 2, 0";
        private string _Color = "1, 1, 1";
        private float _Radius = 5f;

        public ScenePointLight()
            : base("PointLight")
        {
        }

        public override void Load(BinaryReader BR)
        {
            LightingGroup = BR.ReadString();
            Slot = BR.ReadInt32();
            Position = BR.ReadString();
            Color = BR.ReadString();
            Radius = BR.ReadSingle();
            PositionNode = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(LightingGroup);
            BW.Write(Slot);
            BW.Write(Position);
            BW.Write(Color);
            BW.Write(Radius);
            BW.Write(PositionNode);
        }

        public override SceneEvent Copy()
        {
            ScenePointLight CopiedLight = new ScenePointLight();
            CopiedLight._Hour = _Hour;
            return CopiedLight;
        }

        /// <summary>
        /// Shines as another cue does, on its own frame and for its own group and slot.
        /// </summary>
        public void TakeLight(ScenePointLight OtherLight)
        {
            _PositionNode = OtherLight._PositionNode;
            _Position = OtherLight._Position;
            _Color = OtherLight._Color;
            _Radius = OtherLight._Radius;
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListPointLight.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame when this slot changes.")]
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
        [Description("Lighting group of the Stage models that receive this light. Use Effects for models inside .pea clips. In a game world, use World Characters, the name one of them has in the scene, or World for the scenery.")]
        [DefaultValue("Characters")]
        public string LightingGroup
        {
            get
            {
                return _LightingGroup;
            }
            set
            {
                _LightingGroup = value;
                if (_LightingGroup == null)
                {
                    _LightingGroup = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("When the light is on: always, or only by day or at night. In a game, it comes on and goes out little by little as its sun sets and rises.")]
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

        [Category("Scene")]
        [Description("Point light slot 1, 2, or 3 in this lighting group.")]
        [DefaultValue(1)]
        public int Slot
        {
            get
            {
                return _Slot;
            }
            set
            {
                _Slot = value;
            }
        }

        [Category("Scene")]
        [Description("Name in the Position track or a Stage object to follow. Leave empty for a fixed world position.")]
        [DefaultValue("")]
        public string PositionNode
        {
            get
            {
                return _PositionNode;
            }
            set
            {
                _PositionNode = value;
                if (_PositionNode == null)
                {
                    _PositionNode = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Position as X, Y, Z. This is a local offset when following a Stage object.")]
        [DefaultValue("0, 2, 0")]
        public string Position
        {
            get
            {
                return _Position;
            }
            set
            {
                _Position = value;
                if (_Position == null)
                {
                    _Position = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Light color as red, green, blue.")]
        [DefaultValue("1, 1, 1")]
        public string Color
        {
            get
            {
                return _Color;
            }
            set
            {
                _Color = value;
                if (_Color == null)
                {
                    _Color = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Distance in scene units where the light reaches zero. Use zero to turn off this slot.")]
        [DefaultValue(5f)]
        public float Radius
        {
            get
            {
                return _Radius;
            }
            set
            {
                _Radius = value;
            }
        }

        #endregion
    }

    public sealed class SceneMaterialUvKey : SceneEvent
    {
        private int _Frame;
        private string _ModelName = "";
        private string _Material = "";
        private float _UOffset;
        private float _VOffset;

        public SceneMaterialUvKey()
            : base("MaterialUV")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ModelName = BR.ReadString();
            Material = BR.ReadString();
            UOffset = BR.ReadSingle();
            VOffset = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ModelName);
            BW.Write(Material);
            BW.Write(UOffset);
            BW.Write(VOffset);
        }

        public override SceneEvent Copy()
        {
            return new SceneMaterialUvKey();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListMaterialUv.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame of this UV offset key.")]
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
        [Description("Name of the Stage model whose texture coordinates move.")]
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
                if (_ModelName == null)
                {
                    _ModelName = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Material name or zero-based slot on that model.")]
        [DefaultValue("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = value;
                if (_Material == null)
                {
                    _Material = string.Empty;
                }
            }
        }

        [Category("Scene")]
        [Description("Horizontal offset in texture units. One unit is a full repeat.")]
        [DefaultValue(0f)]
        public float UOffset
        {
            get
            {
                return _UOffset;
            }
            set
            {
                _UOffset = value;
            }
        }

        [Category("Scene")]
        [Description("Vertical offset in texture units. One unit is a full repeat.")]
        [DefaultValue(0f)]
        public float VOffset
        {
            get
            {
                return _VOffset;
            }
            set
            {
                _VOffset = value;
            }
        }

        #endregion
    }

    public sealed class SceneOpacity : SceneEvent
    {
        private int _Frame;
        private string _ObjectName = "";
        private string _Material = "";
        private int _Percent = 100;

        public SceneOpacity()
            : base("Opacity")
        {
        }

        public override void Load(BinaryReader BR)
        {
            ObjectName = BR.ReadString();
            Material = BR.ReadString();
            Percent = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ObjectName);
            BW.Write(Material);
            BW.Write(Percent);
        }

        public override SceneEvent Copy()
        {
            return new SceneOpacity();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListOpacity.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Scene frame at which this opacity is reached.")]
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
        [Description("Name of the Stage model, .pea instance, or overlay.")]
        [DefaultValue("")]
        public string ObjectName
        {
            get
            {
                return _ObjectName;
            }
            set
            {
                _ObjectName = string.Empty;
                if (value != null)
                {
                    _ObjectName = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Stage model material name or zero-based slot. Leave empty for a whole object or overlay.")]
        [DefaultValue("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = string.Empty;
                if (value != null)
                {
                    _Material = value;
                }
            }
        }

        [Category("Scene")]
        [Description("Opacity percentage. 0 is invisible and 100 is fully visible.")]
        [DefaultValue(100)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }

    public sealed class SceneTransparency : SceneEvent
    {
        private int _Frame;
        private ModelTransparencyModes _TransparencyMode = ModelTransparencyModes.SeparatePasses;

        public SceneTransparency()
            : base("Transparency")
        {
        }

        public override void Load(BinaryReader BR)
        {
            TransparencyMode = Enum.Parse<ModelTransparencyModes>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(TransparencyMode.ToString());
        }

        public override SceneEvent Copy()
        {
            return new SceneTransparency();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListTransparency.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which the model transparency mode changes.")]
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
        [Description("Choose separate passes or sort translucent surfaces with depth writes on or off.")]
        [DefaultValue(ModelTransparencyModes.SeparatePasses)]
        public ModelTransparencyModes TransparencyMode
        {
            get
            {
                return _TransparencyMode;
            }
            set
            {
                _TransparencyMode = value;
            }
        }

        #endregion
    }

    public sealed class SceneSignalWait : SceneEvent
    {
        private int _Frame = 0;
        private string _SignalName = "";

        public SceneSignalWait()
            : base("SignalWait")
        {
        }

        public override void Load(BinaryReader BR)
        {
            SignalName = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(SignalName);
        }

        public override SceneEvent Copy()
        {
            return new SceneSignalWait();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListSignalWait.Add(this);
        }

        #region Properties

        [Category("Scene")]
        [Description("Frame at which to request the signal and pause playback.")]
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
        [Description("Signal the game's script must complete to resume playback.")]
        [DefaultValue("")]
        public string SignalName
        {
            get
            {
                return _SignalName;
            }
            set
            {
                _SignalName = string.Empty;
                if (value != null)
                {
                    _SignalName = value;
                }
            }
        }

        #endregion
    }

    public sealed class SceneNextScene : SceneEvent
    {
        private int _Frame;
        public string ScenePath;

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

        public SceneNextScene()
            : base("NextScene")
        {
            ScenePath = string.Empty;
        }

        public override void Load(BinaryReader BR)
        {
            ScenePath = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ScenePath);
        }

        public override SceneEvent Copy()
        {
            return new SceneNextScene();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.NextScene = this;
        }
    }
}
