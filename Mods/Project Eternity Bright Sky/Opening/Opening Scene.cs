using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the opening's four settings, each with the code the game wrote for it (game/title/op_a.cpp to op_d.cpp): the summoning square,
    /// Norune by day, Norune's festival night and its ruin, and the Fairy King. A setting covers one or more of the script's scenes.
    /// </summary>
    public abstract class OpeningScene
    {
        /// <summary>
        /// The frame shown before is laid over each new one at this, of 128.
        /// </summary>
        private const float DefaultTrailAlpha = 40f;

        protected readonly OpeningStage Stage;

        protected OpeningScene(OpeningStage Stage)
        {
            this.Stage = Stage;
        }

        public virtual float TrailAlpha
        {
            get
            {
                return DefaultTrailAlpha;
            }
        }

        public abstract Color BackgroundColor { get; }

        /// <summary>
        /// The models a scene of the script will need, to load them ahead.
        /// </summary>
        public abstract void AddModelPaths(int SceneNumber, List<string> ListPath);

        /// <summary>
        /// The scene's InitProcess.
        /// </summary>
        public abstract void Enter(int SceneNumber);

        /// <summary>
        /// MotionProcess, once the camera has moved.
        /// </summary>
        public abstract void StepMotion();

        /// <summary>
        /// What DrawProcess moves on as it draws.
        /// </summary>
        public abstract void StepPicture();

        public abstract void StepSounds();

        /// <summary>
        /// The scene into the frame, between the clear and the balloon. Batch is not begun.
        /// </summary>
        public abstract void Draw(CustomSpriteBatch Batch);

        protected void AddPlacePaths(List<OpeningModelPlace> ListPlace, List<string> ListPath)
        {
            foreach (OpeningModelPlace ActivePlace in ListPlace)
            {
                ListPath.Add(ActivePlace.ModelPath);
                if (ActivePlace.ShadowPath.Length > 0)
                {
                    ListPath.Add(ActivePlace.ShadowPath);
                }
            }
        }

        /// <summary>
        /// The point looked at shakes by up to Range tenths of a unit on each axis.
        /// </summary>
        protected void ShakeCamera(int Range)
        {
            Stage.Camera.LookAt += new Vector3(Stage.Randomizer.Next(Range), Stage.Randomizer.Next(Range), Stage.Randomizer.Next(Range)) / 10f;
        }

        /// <summary>
        /// A sprite of the game's 448 line frame on the interface's.
        /// </summary>
        protected static Rectangle ToScreen(int X, int Y, int Width, int Height)
        {
            return new Rectangle(X, OpeningMessage.ToScreenY(Y), Width, OpeningMessage.ToScreenY(Height));
        }
    }
}
