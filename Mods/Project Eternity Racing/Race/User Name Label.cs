using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The label above one ship: its rank, or the vampire's mark, over its pilot's name, in screen pixels.
    /// After a weapon hit between it and a player, its background flashes the attacker's or the victim's color.
    /// </summary>
    public class UserNameLabel
    {
        public readonly RaceProgress ShownProgress;
        public bool IsHidden;
        /// <summary>
        /// The ship is behind the camera: its label is held at the bottom of the screen, mirrored across it.
        /// </summary>
        public bool IsBehindCamera;
        /// <summary>
        /// The scene's text scale curve at the ship's distance.
        /// </summary>
        public float Scale;
        /// <summary>
        /// The middle of the label's bottom, in screen pixels.
        /// </summary>
        public Vector2 ScreenLocation;
        public int ShownRank;
        public string RankText;
        public bool IsShowingHit;
        /// <summary>
        /// The player was hit by this ship; otherwise the player hit it.
        /// </summary>
        public bool WasVictim;
        public float TimeSinceHit;

        public UserNameLabel(RaceProgress ShownProgress)
        {
            this.ShownProgress = ShownProgress;

            IsHidden = true;
            IsBehindCamera = false;
            Scale = 1f;
            ScreenLocation = Vector2.Zero;
            ShownRank = 0;
            RankText = string.Empty;
            IsShowingHit = false;
            WasVictim = false;
            TimeSinceHit = 0f;
        }
    }
}
