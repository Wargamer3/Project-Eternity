using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a knockout race shows the watched ship, from the native knockout game messages: a message after each knockout,
    /// naming the pilot when only one went out. The warning while the next knockout would take the ship is one of the race alerts.
    /// </summary>
    public class KnockoutRaceHud
    {
        private const float MessageTime = 5f;
        private const string KnockedOutMessage = "-KNOCKED OUT-";
        private const string OnePilotKnockedOutMessage = " has been knocked out";
        private const string PilotsKnockedOutMessage = " pilots have been knocked out";

        private readonly KnockoutRace ActiveKnockoutRace;
        private readonly RaceStandings Standings;
        private string Message = string.Empty;
        private float MessageTimeLeft = 0f;

        public KnockoutRaceHud(KnockoutRace ActiveKnockoutRace, RaceStandings Standings)
        {
            this.ActiveKnockoutRace = ActiveKnockoutRace;
            this.Standings = Standings;
        }

        /// <summary>
        /// Call after the knockout race's update.
        /// </summary>
        public void Update(float DeltaTime, Vehicule WatchedShip)
        {
            MessageTimeLeft -= DeltaTime;

            if (ActiveKnockoutRace.ListLastKnockedOutProgress.Count > 0)
            {
                ShowKnockOutMessage(Standings.GetRaceProgress(WatchedShip));
            }
        }

        private void ShowKnockOutMessage(RaceProgress WatchedProgress)
        {
            if (ActiveKnockoutRace.ListLastKnockedOutProgress.Contains(WatchedProgress))
            {
                Message = KnockedOutMessage;
            }
            else if (ActiveKnockoutRace.ListLastKnockedOutProgress.Count == 1)
            {
                Message = ActiveKnockoutRace.ListLastKnockedOutProgress[0].PilotName + OnePilotKnockedOutMessage;
            }
            else
            {
                Message = ActiveKnockoutRace.ListLastKnockedOutProgress.Count + PilotsKnockedOutMessage;
            }

            MessageTimeLeft = MessageTime;
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font, Vehicule WatchedShip)
        {
            if (MessageTimeLeft > 0f)
            {
                Vector2 MessageSize = Font.MeasureString(Message);
                g.DrawString(Font, Message, new Vector2((Constants.Width - MessageSize.X) / 2, Constants.Height / 3), Color.Red);
            }
        }
    }
}
