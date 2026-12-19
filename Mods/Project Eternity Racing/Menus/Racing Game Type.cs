using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A race mode's game type as the pause menu and the loading screen show it, FIGameSettings' localized game type and its image, read from the
    /// content's game types file. The original picks the image by the game type's name (0x82cab4a8): a qualifier shows the combat race's,
    /// and the vampire's material is not in its packages, so it shows no image.
    /// </summary>
    public class RacingGameType
    {
        private const string GameTypesIniPath = "Content/Racing/Racing Game Types.ini";
        private const string MenuFolder = "Racing/Menus/";

        public readonly string Name;
        /// <summary>
        /// Null when the game type shows no image.
        /// </summary>
        public readonly Texture2D sprPicture;

        public RacingGameType(string Name, Texture2D sprPicture)
        {
            this.Name = Name;
            this.sprPicture = sprPicture;
        }

        public static RacingGameType Load(ContentManager Content, RacingMap.RaceModes RaceMode)
        {
            Dictionary<string, string> DicGameTypeValueByField = IniFile.ReadFromFile(GameTypesIniPath).ReadHeader("Game Types");
            int GameTypeIndex = 0;
            while (Enum.Parse<RacingMap.RaceModes>(DicGameTypeValueByField["RaceMode" + GameTypeIndex]) != RaceMode)
            {
                ++GameTypeIndex;
            }

            Texture2D sprPicture = null;
            if (DicGameTypeValueByField.ContainsKey("Picture" + GameTypeIndex))
            {
                sprPicture = Content.Load<Texture2D>(MenuFolder + DicGameTypeValueByField["Picture" + GameTypeIndex]);
            }

            return new RacingGameType(DicGameTypeValueByField["Name" + GameTypeIndex], sprPicture);
        }
    }
}
