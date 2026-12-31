using System;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The last picture of a camera, that stays still and fades out over the camera that takes its place. The stage is drawn once more for it, when the change comes on screen;
    /// nothing is made for a scene without any.
    /// </summary>
    public sealed class SceneDissolve : IDisposable
    {
        private readonly SceneStagePicture LeavingPicture;
        // The camera change the picture was kept for; null when none is.
        private SceneCameraCut KeptCut;
        // The camera change on screen, and for how long: the picture goes on fading while a dialogue holds the scene.
        private SceneCameraCut PlayedCut;
        private double PlayedFrames;

        /// <param name="ContentFolder">Where the paths of the color tables start.</param>
        public SceneDissolve(GraphicsDevice Device, string ContentFolder)
        {
            LeavingPicture = new SceneStagePicture(Device, ContentFolder);
        }

        /// <summary>
        /// Gets the picture ready while the scene loads.
        /// </summary>
        public void Prepare()
        {
            LeavingPicture.Prepare(false, false, false);
        }

        /// <summary>
        /// Forgets the picture, when the scene goes to another frame or was changed.
        /// </summary>
        public void Clear()
        {
            KeptCut = null;
            PlayedCut = null;
            PlayedFrames = 0;
        }

        /// <summary>
        /// Counts the time that passes, before the story moves on.
        /// </summary>
        /// <param name="StoryFrames">Frames of the story since the camera change on screen.</param>
        public void Update(SceneCameraCut CameraCut, float StoryFrames, double ElapsedFrames)
        {
            if (CameraCut != PlayedCut)
            {
                PlayedCut = CameraCut;
                PlayedFrames = 0;
            }

            PlayedFrames = Math.Max(PlayedFrames, StoryFrames) + ElapsedFrames;
        }

        /// <summary>
        /// How much of the previous camera is left over a camera change, from 1 to 0.
        /// </summary>
        /// <param name="StoryFrames">Frames of the story since the change.</param>
        public float GetOpacity(SceneCameraCut CameraCut, float StoryFrames)
        {
            float ElapsedFrames = StoryFrames;
            if (CameraCut == PlayedCut)
            {
                ElapsedFrames = Math.Max(ElapsedFrames, Convert.ToSingle(PlayedFrames));
            }

            return Math.Clamp(1 - ElapsedFrames / CameraCut.DissolveFrames, 0, 1);
        }

        public bool HasPicture(SceneCameraCut CameraCut)
        {
            return KeptCut == CameraCut && LeavingPicture.FitsViewport();
        }

        /// <summary>
        /// Has the stage drawn into the picture, until Keep.
        /// </summary>
        public void Begin(SceneCameraCut CameraCut)
        {
            KeptCut = CameraCut;
            LeavingPicture.Begin();
        }

        public void Keep()
        {
            LeavingPicture.Keep();
        }

        /// <summary>
        /// Lays the picture over the stage. The sprite batch must be ended.
        /// </summary>
        public void Lay(CustomSpriteBatch g, float Opacity)
        {
            LeavingPicture.Lay(g, Opacity);
        }

        public void Dispose()
        {
            LeavingPicture.Dispose();
        }
    }
}
