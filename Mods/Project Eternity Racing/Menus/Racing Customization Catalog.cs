using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The garage's upgrades, paints and emblems, read from the content's customization file, as 11_Customize_Parts lists the categories, FIPaints
    /// the paints and FIDecalSet data the emblems: the upgrade categories in their menu's order, the paint types in the order LB and RB go through
    /// them, each with its palette, and the emblem sets in their menu's order, each with its emblems. The Upgrade Categories, Paint Types and
    /// Emblem Sets headers name each category's, type's and set's section, numbered from 0 until a number is missing.
    /// </summary>
    public class RacingCustomizationCatalog
    {
        private const string CustomizationIniPath = "Content/Racing/Racing Customization.ini";

        public readonly List<RacingUpgradeCategory> ListUpgradeCategory;
        public readonly List<RacingPaintType> ListPaintType;
        public readonly List<RacingEmblemSet> ListEmblemSet;

        public RacingCustomizationCatalog(ContentManager Content)
        {
            ListUpgradeCategory = new List<RacingUpgradeCategory>();
            ListPaintType = new List<RacingPaintType>();
            ListEmblemSet = new List<RacingEmblemSet>();

            IniFile CustomizationIni = IniFile.ReadFromFile(CustomizationIniPath);
            Dictionary<string, string> DicCategoryNameByField = CustomizationIni.ReadHeader("Upgrade Categories");
            for (int C = 0; DicCategoryNameByField.ContainsKey("Category" + C); ++C)
            {
                string CategoryName = DicCategoryNameByField["Category" + C];
                ListUpgradeCategory.Add(new RacingUpgradeCategory(CategoryName, CustomizationIni.ReadHeader(CategoryName)));
            }

            Dictionary<string, string> DicTypeNameByField = CustomizationIni.ReadHeader("Paint Types");
            for (int T = 0; DicTypeNameByField.ContainsKey("Type" + T); ++T)
            {
                string TypeName = DicTypeNameByField["Type" + T];
                ListPaintType.Add(new RacingPaintType(Content, TypeName, CustomizationIni.ReadHeader(TypeName)));
            }

            Dictionary<string, string> DicSetNameByField = CustomizationIni.ReadHeader("Emblem Sets");
            for (int S = 0; DicSetNameByField.ContainsKey("Set" + S); ++S)
            {
                string SetName = DicSetNameByField["Set" + S];
                ListEmblemSet.Add(new RacingEmblemSet(SetName, CustomizationIni.ReadHeader(SetName)));
            }
        }
    }
}
