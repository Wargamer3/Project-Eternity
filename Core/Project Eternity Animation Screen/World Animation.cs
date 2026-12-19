using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class WorldAnimation : AnimationClass
    {
        private static readonly Dictionary<string, Timeline> DicCoreTimeline;
        private int LoopIteration;

        public double Duration
        {
            get
            {
                return LoopEnd / Timeline.FramesPerSeconds;
            }
        }

        static WorldAnimation()
        {
            DicCoreTimeline = LoadTimelines(typeof(CoreTimeline));
        }

        public WorldAnimation(string FilePath, ContentManager Content)
        {
            this.Content = Content;
            DicTimeline = new Dictionary<string, Timeline>(DicCoreTimeline);
            RegisterBuiltInTimelines();
            LoadFromFile(FilePath);
        }

        /// <summary>
        /// Goes back before the first frame, keeping what the tracks loaded, so the animation plays again without reading its files.
        /// </summary>
        public void Restart()
        {
            StopSounds();
            for (int L = 0; L < ListAnimationLayer.Count; L++)
            {
                ListAnimationLayer[L].ResetAnimationLayer();
            }

            ActiveKeyFrame = 0;
            LoopIteration = 0;
        }

        public void AdvanceTo(double Seconds)
        {
            int Frame = Math.Min(LoopEnd - 1, Convert.ToInt32(Math.Floor(Seconds * Timeline.FramesPerSeconds)));
            AdvanceThroughFrame(Frame);
        }

        public void AdvanceLoopTo(double Seconds)
        {
            int Frame = Convert.ToInt32(Math.Floor(Seconds * Timeline.FramesPerSeconds));
            int Iteration = 0;
            int LoopLength = LoopEnd - LoopStart;
            if (Frame >= LoopEnd && LoopLength > 0)
            {
                int FramesAfterEnd = Frame - LoopEnd;
                Iteration = 1 + FramesAfterEnd / LoopLength;
                Frame = LoopStart + FramesAfterEnd % LoopLength;
            }

            if (Iteration != LoopIteration || Frame < ActiveKeyFrame - 1)
            {
                StopSounds();
                for (int L = 0; L < ListAnimationLayer.Count; L++)
                {
                    ListAnimationLayer[L].ResetAnimationLayer();
                }

                ActiveKeyFrame = 0;
                LoopIteration = Iteration;
            }

            AdvanceThroughFrame(Frame);
        }

        private void AdvanceThroughFrame(int Frame)
        {
            while (ActiveKeyFrame <= Frame)
            {
                UpdateKeyFrame(ActiveKeyFrame);
                ActiveKeyFrame++;
            }
        }

        public void Draw(GraphicsDevice Graphics, Matrix World, Matrix View, Matrix Projection, bool SkipQueuedModels = false, float WorldOpacity = 1)
        {
            DrawWorld(Graphics, World, View, Projection, ActiveKeyFrame - 1, SceneLighting.Unlit, SkipQueuedModels, WorldOpacity);
        }

        public void Draw(GraphicsDevice Graphics, Matrix World, Matrix View, Matrix Projection, SceneLighting Lighting, bool SkipQueuedModels, float WorldOpacity)
        {
            DrawWorld(Graphics, World, View, Projection, ActiveKeyFrame - 1, Lighting, SkipQueuedModels, WorldOpacity);
        }

        public void QueueModels(GraphicsDevice Graphics, Matrix World, Matrix View, Matrix Projection, SceneLighting Lighting, AnimatedModelDrawBatch ModelBatch, float WorldOpacity)
        {
            QueueWorldModels(Graphics, World, View, Projection, ActiveKeyFrame - 1, Lighting, ModelBatch, WorldOpacity);
        }

        public bool IsOneShotSoundPlaying()
        {
            foreach (SFX PlayingSound in ListActiveSFX)
            {
                if (!PlayingSound.Loop && PlayingSound.SFXSound.IsPlaying())
                {
                    return true;
                }
            }

            return false;
        }

        public override void Unload()
        {
            StopSounds();
            base.Unload();
        }

        private void StopSounds()
        {
            foreach (SFX PlayingSound in ListActiveSFX)
            {
                PlayingSound.SFXSound.Stop();
            }

            ListActiveSFX.Clear();
        }
    }
}
