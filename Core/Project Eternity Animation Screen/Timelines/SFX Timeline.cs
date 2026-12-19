using System.IO;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using System.Collections.Generic;
using FMOD;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public class SFXTimeline : FixedTimeline
    {
        public class SFXKeyFrame : AnimationObjectKeyFrame
        {
            private SFX _SFX;

            internal SFXKeyFrame()
            {
                _SFX = new SFX();
            }

            public SFXKeyFrame(AnimationObjectKeyFrame Copy)
            {
                if (Copy is SFXKeyFrame Other)
                {
                    _SFX = new SFX(Other.SFX.SFXPath, Other.Loop) { Volume = Other.Volume, Length = Other.Length };
                }
                else
                {
                    _SFX = new SFX();
                }
            }

            public SFXKeyFrame(BinaryReader BR)
            {
                string Path = BR.ReadString();
                bool Loop = BR.ReadBoolean();
                float Volume = BR.ReadSingle();

                _SFX = new SFX(Path, Loop);
                _SFX.Volume = Volume;
            }

            public override void Save(BinaryWriter BW)
            {
                BW.Write(_SFX.SFXPath);
                BW.Write(_SFX.Loop);
                BW.Write(_SFX.Volume);
            }

            public override AnimationObjectKeyFrame Copy(AnimationClass.AnimationLayer ActiveLayer)
            {
                SFXKeyFrame NewSFXKeyFrame = new SFXKeyFrame(this);
                return NewSFXKeyFrame;
            }

            #region Properties

#if !WINDOWS_UAP
            [Editor(typeof(SFXSelector), typeof(UITypeEditor))]
#endif
            [CategoryAttribute("Spawner Attributes"),
            DescriptionAttribute(".")]
            public SFX SFX
            {
                get
                {
                    return _SFX;
                }
                set
                {
                    _SFX = value;
                }
            }

            [CategoryAttribute("Spawner Attributes"),
            DescriptionAttribute(".")]
            public bool Loop
            {
                get
                {
                    return _SFX.Loop;
                }

                set
                {
                    _SFX.Loop = value;
                }
            }

            [CategoryAttribute("Spawner Attributes"),
            DescriptionAttribute(".")]
            public float Volume
            {
                get
                {
                    return _SFX.Volume;
                }

                set
                {
                    _SFX.Volume = value;
                }
            }

            [CategoryAttribute("Spawner Attributes"),
            DescriptionAttribute("Use -1 to play the full song.")]
            public int Length
            {
                get
                {
                    return _SFX.Length;
                }

                set
                {
                    _SFX.Length = value;
                }
            }

            #endregion
        }

        // Each sound file decoded once; every cue plays its own channel of it.
        private readonly Dictionary<string, FMODSound> DicLoadedSoundByPath;

        public SFXTimeline()
            : base("SFX", "SFX Timeline")
        {
            DicLoadedSoundByPath = new Dictionary<string, FMODSound>();
        }

        public SFXTimeline(BinaryReader BR)
            : this()
        {
            int DicAnimationSpriteKeyFrameCount = BR.ReadInt32();
            DicAnimationKeyFrame = new Dictionary<int, AnimationObjectKeyFrame>();
            for (int K = 0; K < DicAnimationSpriteKeyFrameCount; K++)
            {
                int Key = BR.ReadInt32();
                DicAnimationKeyFrame.Add(Key, new SFXKeyFrame(BR));
            }
        }

        protected override FixedTimeline DoLoadCopy(BinaryReader BR)
        {
            return new SFXTimeline(BR);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SFXTimeline NewSetSFXEvent = new SFXTimeline();

            NewSetSFXEvent.UpdateFrom(this, ActiveLayer);

            return NewSetSFXEvent;
        }

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            SFXKeyFrame Cue = new SFXKeyFrame(DicAnimationKeyFrame[KeyFrame]);
            SFX ActiveSetSFX = Cue.SFX;
            if (!ActiveAnimation.PlaySounds || GameScreen.FMODSystem == null || !SoundSystem.AudioFound || string.IsNullOrEmpty(ActiveSetSFX.SFXPath))
            {
                return;
            }

            FMODSound LoadedSound = GetLoadedSound(ActiveSetSFX.SFXPath);
            if (LoadedSound == null)
            {
                return;
            }
            ActiveSetSFX.SFXSound = new FMODSound(LoadedSound);
            ActiveSetSFX.SFXSound.SetLoop(ActiveSetSFX.Loop);
            ActiveSetSFX.SFXSound.Play(ActiveSetSFX.Volume);
            ActiveSetSFX.DeathFrame = KeyFrame + ActiveSetSFX.Length;
            ActiveAnimation.ListActiveSFX.Add(ActiveSetSFX);
        }

        public override void LoadResources(Microsoft.Xna.Framework.Graphics.GraphicsDevice Graphics)
        {
            if (GameScreen.FMODSystem == null || !SoundSystem.AudioFound)
            {
                return;
            }

            foreach (AnimationObjectKeyFrame SourceKeyFrame in DicAnimationKeyFrame.Values)
            {
                SFXKeyFrame Cue = new SFXKeyFrame(SourceKeyFrame);
                if (!string.IsNullOrEmpty(Cue.SFX.SFXPath))
                {
                    GetLoadedSound(Cue.SFX.SFXPath);
                }
            }
        }

        public override void ReleaseResources()
        {
            foreach (FMODSound LoadedSound in DicLoadedSoundByPath.Values)
            {
                SoundSystem.ReleaseSound(LoadedSound);
            }

            DicLoadedSoundByPath.Clear();
        }

        // The sound decoded from the file under Content/SFX, or null when the file is missing.
        private FMODSound GetLoadedSound(string SFXPath)
        {
            if (DicLoadedSoundByPath.TryGetValue(SFXPath, out FMODSound LoadedSound))
            {
                return LoadedSound;
            }

            string SoundPath = ContentPaths.GetReadPath("Content/SFX/" + SFXPath);
            if (File.Exists(SoundPath))
            {
                LoadedSound = new FMODSound(GameScreen.FMODSystem, SoundPath);
            }

            DicLoadedSoundByPath.Add(SFXPath, LoadedSound);
            return LoadedSound;
        }

        protected override AnimationObjectKeyFrame CreateFirstKeyFrame()
        {
            return new SFXKeyFrame();
        }
    }
}
