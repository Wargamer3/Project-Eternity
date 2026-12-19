using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A ship class of the craft selection and the garage: its vehicle, its name and logo, the thumbnail its stock crafts' tiles tint with their
    /// paint, the camera's views of its ships, and its stock craft in each league.
    /// </summary>
    public class RacingShipSelectClass
    {
        public readonly string VehiclePath;
        public readonly string Name;
        public readonly Texture2D sprLogo;
        public readonly Texture2D sprThumbnail;
        public readonly Dictionary<RacingShipCameraView.Views, RacingShipCameraView> DicCameraViewByView;
        public readonly Dictionary<BotDifficultyConstants.Difficulties, string> DicStockCraftPathByDifficulty;

        public RacingShipSelectClass(string VehiclePath, string Name, Texture2D sprLogo, Texture2D sprThumbnail)
        {
            this.VehiclePath = VehiclePath;
            this.Name = Name;
            this.sprLogo = sprLogo;
            this.sprThumbnail = sprThumbnail;

            DicCameraViewByView = new Dictionary<RacingShipCameraView.Views, RacingShipCameraView>();
            DicStockCraftPathByDifficulty = new Dictionary<BotDifficultyConstants.Difficulties, string>();
        }
    }
}
