using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One gain of combat points rising from the combat points display as it fades, in the original's pixels.
    /// </summary>
    public class ScrollingCombatPoints
    {
        public bool IsAwake;
        public string Text;
        public Vector2 ReferenceTopLeft;
        public float Opacity;

        public ScrollingCombatPoints()
        {
            IsAwake = false;
            Text = string.Empty;
            ReferenceTopLeft = Vector2.Zero;
            Opacity = 0f;
        }
    }
}
