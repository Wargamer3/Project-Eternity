using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The texture animations of one character of a scene, such as its eyes and its mouth, brought to the frame the preview shows.
    /// </summary>
    public class SceneFace
    {
        private const int NoFrame = -1;

        /// <summary>
        /// The game's character the scene asked for when this was made.
        /// </summary>
        public readonly string WorldName;
        private readonly DungeonEventTextures Textures;
        private readonly string[] ArrayMaterialName;
        private readonly List<SceneOpacity> ListCue;
        private readonly EditedSceneFaces Faces;
        private readonly EditedScenePageClock PageClock;
        private int StoryFrame;
        private int PageFrame;

        /// <summary>
        /// Textures is null for a model without texture animations.
        /// </summary>
        public SceneFace(string WorldName, DungeonEventTextures Textures, string[] ArrayMaterialName)
        {
            this.WorldName = WorldName;
            this.Textures = Textures;
            this.ArrayMaterialName = ArrayMaterialName;
            ListCue = new List<SceneOpacity>();
            Faces = new EditedSceneFaces();
            PageClock = new EditedScenePageClock();
            StoryFrame = NoFrame;
            PageFrame = 0;
        }

        /// <summary>
        /// Plays the animations up to a frame, from the start of the scene again when it lies before the last one.
        /// While a page holds the story, they go on with the time the page has been on screen.
        /// </summary>
        public void PlayTo(CinematicPlayback Playback, string ModelName, int NewStoryFrame, int NewPageFrame)
        {
            if (Textures == null)
            {
                return;
            }

            if (NewStoryFrame == StoryFrame && NewPageFrame == PageFrame)
            {
                return;
            }

            ReadCues(Playback.PlayingRoute, ModelName);
            bool IsTextWriting = EditedSceneFaces.IsTextWriting(Playback);
            if (NewStoryFrame == StoryFrame)
            {
                for (int F = PageFrame; F < NewPageFrame; ++F)
                {
                    PageClock.SetPage(Playback, F + 1);
                    Step(ModelName, Playback.Frame, IsTextWriting);
                }
            }
            else
            {
                if (NewStoryFrame < StoryFrame)
                {
                    Textures.Restart();
                    StoryFrame = NoFrame;
                }

                PageClock.SetPage(Playback, NewPageFrame);
                for (int F = StoryFrame + 1; F <= NewStoryFrame; ++F)
                {
                    Step(ModelName, Math.Min(F, Playback.Frame), IsTextWriting);
                }
            }

            StoryFrame = NewStoryFrame;
            PageFrame = NewPageFrame;
        }

        /// <summary>
        /// The pictures the model wears, by material index; null while nothing plays on it.
        /// </summary>
        public Dictionary<int, Texture2D> GetTextures(GraphicsDevice Device)
        {
            if (Textures == null)
            {
                return null;
            }

            return Textures.GetTextures(Device, ArrayMaterialName);
        }

        public void Release()
        {
            if (Textures != null)
            {
                Textures.Release();
            }
        }

        private void ReadCues(CinematicScene Scene, string ModelName)
        {
            string FaceStart = ModelName + EditedSceneFaces.PartSeparator + EditedSceneFaces.FaceName;
            ListCue.Clear();
            foreach (SceneOpacity ActiveCue in Scene.ListOpacity)
            {
                if (ActiveCue.ObjectName.StartsWith(FaceStart, StringComparison.Ordinal))
                {
                    ListCue.Add(ActiveCue);
                }
            }
        }

        private void Step(string ModelName, int SceneFrame, bool IsTextWriting)
        {
            if (ListCue.Count > 0)
            {
                Faces.ReadCues(ListCue, ModelName, SceneFrame, PageClock);
                for (int F = 0; F < MonsterTextureGroup.GroupCount; ++F)
                {
                    bool IsPlaying = Textures.IsEnabled(F);
                    bool IsPlayed = Faces.IsPlayed(F, IsPlaying, IsTextWriting);
                    if (IsPlaying != IsPlayed)
                    {
                        Textures.SetEnabled(F, IsPlayed);
                    }
                }
            }

            Textures.Step();
        }
    }
}
