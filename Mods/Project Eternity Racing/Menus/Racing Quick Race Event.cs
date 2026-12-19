using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An event of the quick race: the race mode it starts, its name in the event box and its picture.
    /// </summary>
    public class RacingQuickRaceEvent
    {
        public readonly RacingMap.RaceModes RaceMode;
        public readonly string Name;
        public readonly Texture2D sprPicture;

        public RacingQuickRaceEvent(RacingMap.RaceModes RaceMode, string Name, Texture2D sprPicture)
        {
            this.RaceMode = RaceMode;
            this.Name = Name;
            this.sprPicture = sprPicture;
        }
    }
}
