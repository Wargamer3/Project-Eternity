using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One player's part of the screen in a race: the whole screen, or with two players one of its halves, the first on top, as the original's
    /// eSST_2P_HORIZONTAL split cuts it. Each view has its camera following the ship it watches, its scene target with the screen materials that
    /// ship sees, and its HUD. The original's race HUD scene draws in its player's view: its widgets move to their split places, and its other
    /// labels keep their size, placed in the view as their shares of the screen's height.
    /// </summary>
    public class RaceView
    {
        public readonly int ViewIndex;
        public readonly int ViewCount;
        /// <summary>
        /// The ship the view follows, null before a race starts. A replay's view follows another ship when the player changes it.
        /// </summary>
        public Vehicule WatchedShip;
        public Camera3D Camera;
        public readonly RacingSceneTarget SceneTarget;
        /// <summary>
        /// Made with the race, null before it starts.
        /// </summary>
        public RaceScreenEffects ScreenEffects;
        public RaceViewHud Hud;

        public RaceView(int ViewIndex, int ViewCount, Vehicule WatchedShip, Camera3D Camera, RacingSceneTarget SceneTarget)
        {
            this.ViewIndex = ViewIndex;
            this.ViewCount = ViewCount;
            this.WatchedShip = WatchedShip;
            this.Camera = Camera;
            this.SceneTarget = SceneTarget;
            ScreenEffects = null;
            Hud = null;
        }

        public bool IsSplit()
        {
            return ViewCount > 1;
        }

        /// <summary>
        /// The view's part of the back buffer, which the scene is drawn into.
        /// </summary>
        public Viewport GetViewport(PresentationParameters Presentation)
        {
            int ViewHeight = Presentation.BackBufferHeight / ViewCount;
            return new Viewport(0, ViewIndex * ViewHeight, Presentation.BackBufferWidth, ViewHeight);
        }

        /// <summary>
        /// The view's part of the screen the HUD draws on.
        /// </summary>
        public Rectangle GetHudBounds()
        {
            int ViewHeight = Constants.Height / ViewCount;
            return new Rectangle(0, ViewIndex * ViewHeight, Constants.Width, ViewHeight);
        }

        /// <summary>
        /// The view's part of the screen in the original's 1280 by 720 pixels, which the split screen's result scenes place their widgets in.
        /// </summary>
        public Rectangle GetReferenceBounds()
        {
            int ViewHeight = (int)RaceHudLayout.ReferenceHeight / ViewCount;
            return new Rectangle(0, ViewIndex * ViewHeight, (int)RaceHudLayout.ReferenceWidth, ViewHeight);
        }

        public Matrix GetWidgetTransform(RaceHudWidgetPlacement Placement)
        {
            if (!IsSplit())
            {
                return Matrix.Identity;
            }

            return Placement.GetSplitTransform(new Rectangle(0, 0, Constants.Width, Constants.Height), GetHudBounds(), ViewCount);
        }

        /// <summary>
        /// Moves a label of the scene drawn about ReferenceAnchorY, in the original's 1280 by 720 pixels, to the same share of the view's height.
        /// </summary>
        public Matrix GetSceneLabelTransform(float ReferenceAnchorY)
        {
            if (!IsSplit())
            {
                return Matrix.Identity;
            }

            Rectangle HudBounds = GetHudBounds();
            float ScreenAnchorY = ReferenceAnchorY * Constants.Height / RaceHudLayout.ReferenceHeight;
            float ViewAnchorY = HudBounds.Y + ReferenceAnchorY * HudBounds.Height / RaceHudLayout.ReferenceHeight;
            return Matrix.CreateTranslation(0f, ViewAnchorY - ScreenAnchorY, 0f);
        }
    }
}
