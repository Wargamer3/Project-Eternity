using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The craft selection's ship classes, in the order its stock tiles show them, and its palette of paints, read from the content's craft
    /// selection file with their pictures, and the scenery of its stage. The classes header names each class's section, which gives the class's
    /// camera views as fields named after them, such as FrontView; the paints are numbered fields, from 0 until a number is missing.
    /// </summary>
    public class RacingShipSelectCatalog
    {
        private const string ShipSelectIniPath = "Content/Racing/Racing Ship Select.ini";
        private const string MenuFolder = "Racing/Menus/";
        private const string SceneryFolder = "Content/Racing/Scenery/";
        private const string SceneryExtension = ".glb";

        public readonly List<RacingShipSelectClass> ListClass;
        public readonly List<RacingPaintSwatch> ListPaint;
        /// <summary>
        /// The scenery the ships are shown in.
        /// </summary>
        public readonly string SceneryFilePath;

        public RacingShipSelectCatalog(ContentManager Content)
        {
            ListClass = new List<RacingShipSelectClass>();
            ListPaint = new List<RacingPaintSwatch>();

            IniFile ShipSelectIni = IniFile.ReadFromFile(ShipSelectIniPath);
            SceneryFilePath = SceneryFolder + ShipSelectIni.ReadHeader("Stage")["Scenery"] + SceneryExtension;
            Dictionary<string, string> DicClassKeyByField = ShipSelectIni.ReadHeader("Classes");
            for (int C = 0; DicClassKeyByField.ContainsKey("Class" + C); ++C)
            {
                string ClassKey = DicClassKeyByField["Class" + C];
                ListClass.Add(ReadClass(Content, ClassKey, ShipSelectIni.ReadHeader(ClassKey)));
            }

            Dictionary<string, string> DicPaintValueByField = ShipSelectIni.ReadHeader("Paints");
            for (int P = 0; DicPaintValueByField.ContainsKey("Picture" + P); ++P)
            {
                ListPaint.Add(new RacingPaintSwatch(Content, DicPaintValueByField, P));
            }
        }

        /// <summary>
        /// The class of the craft's vehicle.
        /// </summary>
        public RacingShipSelectClass GetClass(RacingCraft Craft)
        {
            foreach (RacingShipSelectClass CraftClass in ListClass)
            {
                if (CraftClass.VehiclePath == Craft.VehiclePath)
                {
                    return CraftClass;
                }
            }

            return ListClass[0];
        }

        private static RacingShipSelectClass ReadClass(ContentManager Content, string ClassKey, Dictionary<string, string> DicClassValueByField)
        {
            Texture2D sprLogo = Content.Load<Texture2D>(MenuFolder + DicClassValueByField["Logo"]);
            Texture2D sprThumbnail = Content.Load<Texture2D>(MenuFolder + DicClassValueByField["Thumbnail"]);
            RacingShipSelectClass NewClass = new RacingShipSelectClass(ClassKey, DicClassValueByField["Name"], sprLogo, sprThumbnail);
            foreach (RacingShipCameraView.Views View in Enum.GetValues<RacingShipCameraView.Views>())
            {
                NewClass.DicCameraViewByView.Add(View, new RacingShipCameraView(DicClassValueByField[View.ToString() + "View"]));
            }

            foreach (BotDifficultyConstants.Difficulties Difficulty in Enum.GetValues<BotDifficultyConstants.Difficulties>())
            {
                if (DicClassValueByField.ContainsKey(Difficulty.ToString()))
                {
                    NewClass.DicStockCraftPathByDifficulty.Add(Difficulty, DicClassValueByField[Difficulty.ToString()]);
                }
            }

            return NewClass;
        }
    }
}
