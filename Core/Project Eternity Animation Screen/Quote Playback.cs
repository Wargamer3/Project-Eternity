using System;
using System.IO;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class QuotePlayback : AnimationClass
    {
        private readonly Texture2D Portrait;
        private readonly bool HasAnimation;
        public readonly string SourcePortraitPath;
        public readonly string SourceAnimationPath;
        private FMODSound Voice;
        private double ElapsedSeconds;

        public bool HasPortrait
        {
            get
            {
                return HasAnimation || Portrait != null;
            }
        }

        public bool IsPlaying
        {
            get
            {
                if (Voice != null && Voice.IsPlaying() || HasAnimation && ActiveKeyFrame < LoopEnd)
                {
                    return true;
                }

                foreach (SFX PlayingSound in ListActiveSFX)
                {
                    if (!PlayingSound.Loop && PlayingSound.SFXSound.IsPlaying())
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public QuotePlayback(ContentManager Content, string PortraitPath, string AnimationPath, Dictionary<string, Timeline> DicTimelineByType, GraphicsDevice AnimationDevice = null)
        {
            this.Content = Content;
            SourcePortraitPath = PortraitPath;
            SourceAnimationPath = AnimationPath;
            if (!string.IsNullOrEmpty(AnimationPath))
            {
                string AnimationFile = ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, AnimationPath));
                if (File.Exists(AnimationFile))
                {
                    DicTimeline = DicTimelineByType;
                    InitMembers(AnimationDevice);
                    LoadFromFile(AnimationFile);
                    HasAnimation = true;
                }
            }

            if (!HasAnimation && !string.IsNullOrEmpty(PortraitPath))
            {
                if (File.Exists(ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, PortraitPath + ".xnb"))))
                {
                    Portrait = Content.Load<Texture2D>(PortraitPath);
                }
            }

            if (HasAnimation && LoopEnd > 0)
            {
                UpdateKeyFrame(ActiveKeyFrame);
                ActiveKeyFrame++;
            }
        }

        public QuotePlayback(ContentManager Content, string AnimationPath, GraphicsDevice AnimationDevice, Dictionary<string, Timeline> DicTimelineByType)
        {
            this.Content = Content;
            SourcePortraitPath = string.Empty;
            SourceAnimationPath = AnimationPath;
            string AnimationFile = ContentPaths.GetReadPath(Path.Combine(Content.RootDirectory, AnimationPath));
            if (File.Exists(AnimationFile))
            {
                DicTimeline = DicTimelineByType;
                InitMembers(AnimationDevice);
                LoadFromFile(AnimationFile);
                HasAnimation = true;
            }

            if (HasAnimation && LoopEnd > 0)
            {
                UpdateKeyFrame(ActiveKeyFrame);
                ActiveKeyFrame++;
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (HasAnimation)
            {
                ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                while (ActiveKeyFrame < LoopEnd && ActiveKeyFrame <= ElapsedSeconds * Timeline.FramesPerSeconds)
                {
                    UpdateKeyFrame(ActiveKeyFrame);
                    ActiveKeyFrame++;
                }

                if (ActiveKeyFrame == LoopEnd)
                {
                    StopUnboundedSoundLoops();
                }
            }
        }

        public void PlayVoice(string VoicePath)
        {
            StopVoice();
            if (string.IsNullOrEmpty(VoicePath) || FMODSystem == null || !SoundSystem.AudioFound)
            {
                return;
            }

            string VoiceFile = ContentPaths.GetReadPath("Content/" + VoicePath);
            if (File.Exists(VoiceFile))
            {
                Voice = new FMODSound(FMODSystem, VoiceFile);
                Voice.SetLoop(false);
                Voice.Play(1f);
            }
        }

        public void StopSounds()
        {
            StopVoice();
            if (HasAnimation)
            {
                StopActiveSounds();
            }
        }

        private void StopVoice()
        {
            if (Voice != null)
            {
                Voice.Stop();
                SoundSystem.ReleaseSound(Voice);
                Voice = null;
            }
        }

        public void Restart()
        {
            if (!HasAnimation)
            {
                return;
            }

            StopActiveSounds();
            for (int L = 0; L < ListAnimationLayer.Count; L++)
            {
                ListAnimationLayer[L].ResetAnimationLayer();
            }

            ElapsedSeconds = 0;
            ActiveKeyFrame = 0;
            if (LoopEnd > 0)
            {
                UpdateKeyFrame(ActiveKeyFrame);
                ActiveKeyFrame++;
            }
        }

        public void DrawPortrait(CustomSpriteBatch g, Rectangle PortraitBounds, SpriteEffects PortraitEffects)
        {
            if (HasAnimation)
            {
                g.End();
                float Scale = Math.Min((float)PortraitBounds.Width / ScreenWidth, (float)PortraitBounds.Height / ScreenHeight);
                float Left = PortraitBounds.Center.X - ScreenWidth * Scale / 2f;
                float Top = PortraitBounds.Center.Y - ScreenHeight * Scale / 2f;
                TransformationMatrix2D = Matrix.CreateScale(Scale, Scale, 1f) * Matrix.CreateTranslation(Left, Top, 0);
                g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
                for (int L = ListAnimationLayer.BasicLayerCount - 1; L >= 0; L--)
                {
                    DrawRuntimeLayer(g, ListAnimationLayer[L], false, false, null, true, ActiveKeyFrame - 1);
                }
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
            }
            else if (Portrait != null)
            {
                float Scale = Math.Min((float)PortraitBounds.Width / Portrait.Width, (float)PortraitBounds.Height / Portrait.Height);
                Vector2 PortraitSize = new Vector2(Portrait.Width, Portrait.Height);
                g.Draw(Portrait, PortraitBounds.Center.ToVector2() - PortraitSize * Scale / 2f, null, Color.White, 0f, Vector2.Zero, Scale, PortraitEffects, 0f);
            }
        }

        public override void Unload()
        {
            StopVoice();

            if (HasAnimation)
            {
                StopActiveSounds();
                base.Unload();
                PolygonEffect.Dispose();
                AlphaEffect.Dispose();
            }
        }
    }
}
