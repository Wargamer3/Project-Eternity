using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race mode's name, shown for MessageTime seconds once the race is set up, from the start message of each native game info.
    /// </summary>
    public class RaceStartMessageHud
    {
        private const float MessageTime = 5f;

        private readonly string StartMessage;
        private float MessageTimeLeft;

        public RaceStartMessageHud(RacingMap.RaceModes RaceMode)
        {
            StartMessage = GetStartMessage(RaceMode);
            MessageTimeLeft = MessageTime;
        }

        public void Update(float DeltaTime)
        {
            MessageTimeLeft -= DeltaTime;
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font)
        {
            if (MessageTimeLeft <= 0f)
            {
                return;
            }

            Vector2 MessageSize = Font.MeasureString(StartMessage);
            g.DrawString(Font, StartMessage, new Vector2((Constants.Width - MessageSize.X) / 2, Constants.Height / 5), Color.White);
        }

        private static string GetStartMessage(RacingMap.RaceModes RaceMode)
        {
            switch (RaceMode)
            {
                case RacingMap.RaceModes.Vampire:
                    return "- VAMPIRE -";

                case RacingMap.RaceModes.Knockout:
                    return "- KNOCKOUT -";

                case RacingMap.RaceModes.Magnet:
                    return "- MAGNET MAYHEM -";

                case RacingMap.RaceModes.Qualifier:
                    return "- QUALIFIER -";

                case RacingMap.RaceModes.TimeAttack:
                    return "- TIME ATTACK -";

                default:
                    return "- COMBAT RACE -";
            }
        }
    }
}
