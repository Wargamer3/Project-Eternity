using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a vampire race shows the watched ship: the wait before the vampires start, the ships left to convert,
    /// the ship's vampire status and points, and a message when it is converted or converts a ship.
    /// </summary>
    public class VampireRaceHud
    {
        private const float MessageTime = 5f;
        private const string StartMessage = "- VAMPIRE -";
        private const string ConvertedMessage = "-YOU'RE NOW A VAMPIRE-";
        private const string ConversionMessage = "YOU CONVERTED";
        private const int LineHeight = 30;

        private readonly VampireRace ActiveVampireRace;
        private readonly RaceStandings Standings;
        private readonly RaceWeapons Weapons;
        private string Message = StartMessage;
        private float MessageTimeLeft = MessageTime;

        public VampireRaceHud(VampireRace ActiveVampireRace, RaceStandings Standings, RaceWeapons Weapons)
        {
            this.ActiveVampireRace = ActiveVampireRace;
            this.Standings = Standings;
            this.Weapons = Weapons;
        }

        /// <summary>
        /// Call after the vampire race's update.
        /// </summary>
        public void Update(float DeltaTime, Vehicule WatchedShip)
        {
            MessageTimeLeft -= DeltaTime;

            foreach (Vehicule ConvertedShip in Weapons.ListConvertedShip)
            {
                if (ConvertedShip == WatchedShip)
                {
                    ShowMessage(ConvertedMessage);
                }
                else if (ConvertedShip.Drain.DrainingVampire == WatchedShip)
                {
                    ShowMessage(ConversionMessage);
                }
            }
        }

        private void ShowMessage(string NewMessage)
        {
            Message = NewMessage;
            MessageTimeLeft = MessageTime;
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font, Vehicule WatchedShip)
        {
            float LineY = 30;
            if (!ActiveVampireRace.HasVampireStarted)
            {
                int SecondsLeft = (int)MathF.Ceiling(ActiveVampireRace.VampireStartTimeLeft);
                g.DrawString(Font, "Vampire in " + SecondsLeft, new Vector2(30, LineY), Color.White);
                LineY += LineHeight;
            }

            g.DrawString(Font, "Survivors " + ActiveVampireRace.GetSurvivorCount(), new Vector2(30, LineY), Color.White);
            LineY += LineHeight;

            if (WatchedShip.IsVampire)
            {
                RaceProgress WatchedProgress = Standings.GetRaceProgress(WatchedShip);
                string VampireStatus = "VAMPIRE  Conversions " + WatchedProgress.ConversionCount + "  Points " + WatchedProgress.CombatPoints;
                g.DrawString(Font, VampireStatus, new Vector2(30, LineY), Color.Red);
            }

            if (MessageTimeLeft > 0f)
            {
                Vector2 MessageSize = Font.MeasureString(Message);
                g.DrawString(Font, Message, new Vector2((Constants.Width - MessageSize.X) / 2, Constants.Height / 3), Color.Red);
            }
        }
    }
}
