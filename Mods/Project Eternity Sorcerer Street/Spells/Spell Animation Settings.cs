using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;
using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{


    public sealed class SpellAnimationSettings
    {

        public enum TargetMotions { Hit, Depart, HitFirstCreature, SymbolHolders, PlayerSpellReaction }

        private string _Visual;
        private string _Animation = "";
        private string _Announcement = "";
        private string _Sound = "";
        private double _SoundFrame;
        private double _HitFrame = 20d;
        private TargetMotions _TargetMotion;
        private double _FramesPerSecond = 60d;
        private float _Scale = 1f;

        [Browsable(false)]
        public bool UsesWorldAnimation
        {
            get
            {
                return string.Equals(Path.GetExtension(Visual), ".pea", StringComparison.OrdinalIgnoreCase);
            }
        }

        public SpellAnimationSettings Copy()
        {
            return new SpellAnimationSettings
            {
                Visual = Visual,
                Animation = Animation,
                Announcement = Announcement,
                Sound = Sound,
                SoundFrame = SoundFrame,
                HitFrame = HitFrame,
                TargetMotion = TargetMotion,
                FramesPerSecond = FramesPerSecond,
                Scale = Scale,
            };
        }

        public SpellAnimationSettings ResolveAssets()
        {
            SpellAnimationSettings SettingsCopy = Copy();
            SettingsCopy.Visual = ResolveAsset(SettingsCopy.Visual);
            if (!string.IsNullOrEmpty(SettingsCopy.Announcement))
            {
                SettingsCopy.Announcement = ResolveAsset(SettingsCopy.Announcement);
            }

            if (!string.IsNullOrEmpty(SettingsCopy.Sound))
            {
                SettingsCopy.Sound = ResolveAsset(SettingsCopy.Sound);
            }

            return SettingsCopy;
        }

        private static string AssetPath(string RelativePath)
        {
            string ContentRoot = Path.GetFullPath(ProjectEternity.Core.ContentPaths.GetReadPath("Content")) + Path.DirectorySeparatorChar;

            return Path.GetFullPath(Path.Combine(ContentRoot, RelativePath));
        }

        private static string ResolveAsset(string RelativePath)
        {
            string FullPath = AssetPath(RelativePath);
            return FullPath;
        }

        public static SpellAnimationSettings ReadCardData(BinaryReader BR, string Visual)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            return Read(BR, Visual);
        }

        public static void WriteCardData(BinaryWriter BW, SpellAnimationSettings AnimationSettings)
        {
            BW.Write(AnimationSettings != null);
            if (AnimationSettings != null)
            {
                AnimationSettings.Write(BW);
            }
        }

        public static SpellAnimationSettings Read(BinaryReader BR, string Visual)
        {
            SpellAnimationSettings LoadedSettings = new SpellAnimationSettings
            {
                Visual = Visual,
                Animation = BR.ReadString(),
                Announcement = BR.ReadString(),
                Sound = BR.ReadString(),
                SoundFrame = BR.ReadDouble(),
                FramesPerSecond = BR.ReadDouble(),
                Scale = BR.ReadSingle(),
                HitFrame = BR.ReadDouble(),
                TargetMotion = (TargetMotions)BR.ReadByte(),
            };

            return LoadedSettings;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Animation);
            BW.Write(Announcement);
            BW.Write(Sound);
            BW.Write(SoundFrame);
            BW.Write(FramesPerSecond);
            BW.Write(Scale);
            BW.Write(HitFrame);
            BW.Write(Convert.ToByte(TargetMotion));
        }

        #region Properties

        [Browsable(false)]
        [Category("Animation")]
        [Description("The animation asset.")]
        [DefaultValue(null)]
        public string Visual
        {
            get
            {
                return _Visual;
            }
            set
            {
                _Visual = value;
            }
        }

        [Category("Animation")]
        [Description("Animation clip name for a GLB visual. PEA animations use their own timeline.")]
        [DefaultValue("")]
        public string Animation
        {
            get
            {
                return _Animation;
            }
            set
            {
                _Animation = value;
            }
        }

        [Category("Animation")]
        [Description("Card-name audio path, relative to Content.")]
        [DefaultValue("")]
        public string Announcement
        {
            get
            {
                return _Announcement;
            }
            set
            {
                _Announcement = value;
            }
        }

        [Category("Animation")]
        [Description("Effect audio path, relative to Content. Leave empty to use the PEA sound track.")]
        [DefaultValue("")]
        public string Sound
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

        [Category("Animation")]
        [Description("Frame at which the effect audio starts.")]
        [DefaultValue(0d)]
        public double SoundFrame
        {
            get
            {
                return _SoundFrame;
            }
            set
            {
                _SoundFrame = value;
            }
        }

        [DisplayName("Target reaction frame")]
        [Category("Animation")]
        [Description("Effect frame for the target's reaction or group controller rumble. Use -1 to disable the reaction.")]
        [DefaultValue(20d)]
        public double HitFrame
        {
            get
            {
                return _HitFrame;
            }
            set
            {
                _HitFrame = value;
            }
        }

        [Category("Animation")]
        [Description("Reaction at the target frame. PlayerSpellReaction brings the camera closer and plays the targeted player's board reaction.")]
        [DefaultValue(TargetMotions.Hit)]
        public TargetMotions TargetMotion
        {
            get
            {
                return _TargetMotion;
            }
            set
            {
                _TargetMotion = value;
            }
        }

        [Category("Animation")]
        [Description("Playback rate of the presentation in frames per second.")]
        [DefaultValue(60d)]
        public double FramesPerSecond
        {
            get
            {
                return _FramesPerSecond;
            }
            set
            {
                _FramesPerSecond = value;
            }
        }

        [Category("Animation")]
        [Description("Size of the world animation relative to its native size. 1 draws a native effect at the board's scale.")]
        [DefaultValue(1f)]
        public float Scale
        {
            get
            {
                return _Scale;
            }
            set
            {
                _Scale = value;
            }
        }

        #endregion
    }
}
