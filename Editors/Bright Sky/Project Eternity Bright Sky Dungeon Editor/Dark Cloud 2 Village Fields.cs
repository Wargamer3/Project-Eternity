using System;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The fields of the Dark Cloud 2 village editor. A rule and a wish have a panel for each of their kinds, whose values mean something else each time.
    /// </summary>
    public static class DarkCloud2VillageFields
    {
        private const int ColumnWidth = 330;
        private const int SmallColumnWidth = 230;
        private const int LabelWidth = 100;

        public static FieldPanel CreatePartPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(VillagePartEntry));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbPart = pnlFields.AddGroup("Part", LabelWidth);
            gbPart.AddField("Name", nameof(VillagePartEntry.Name));
            gbPart.AddLongText("Description", nameof(VillagePartEntry.Comment));
            gbPart.AddField("Geostone", nameof(VillagePartEntry.Geostone));

            pnlFields.StartColumn(SmallColumnWidth);
            FieldGroup gbCulture = pnlFields.AddGroup("Culture points", LabelWidth);
            gbCulture.AddField("Counted for", nameof(VillagePartEntry.CultureKind));
            gbCulture.AddField("Points", nameof(VillagePartEntry.CulturePoint));

            FieldGroup gbLimits = pnlFields.AddGroup("In the village", LabelWidth);
            gbLimits.AddField("At most", nameof(VillagePartEntry.MaximumCount));
            gbLimits.AddField("Room taken", nameof(VillagePartEntry.PolygonCount));
            gbLimits.AddField("Weight", nameof(VillagePartEntry.Weight));
            gbLimits.AddField("Paint needed", nameof(VillagePartEntry.PaintUsed));
            return pnlFields;
        }

        public static FieldPanel CreateMaterialPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(VillageMaterial));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbMaterial = pnlFields.AddGroup("Material", LabelWidth);
            gbMaterial.AddField("Item", nameof(VillageMaterial.ItemNumber));
            gbMaterial.AddField("Count", nameof(VillageMaterial.Count));
            return pnlFields;
        }

        public static FieldPanel CreateRequestPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(VillageRequest));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbRequest = pnlFields.AddGroup("Brought back", LabelWidth);
            gbRequest.AddField("Name", nameof(VillageRequest.Name));
            gbRequest.AddField("Geostone", nameof(VillageRequest.Geostone));
            gbRequest.AddField("Percent", nameof(VillageRequest.Percent));

            FieldGroup gbConditions = pnlFields.AddGroup("Numbers of the conditions it needs", LabelWidth);
            gbConditions.AddNumberList(nameof(VillageRequest.ListCondition));
            return pnlFields;
        }

        public static FieldPanel CreateResidentPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(VillageResidentEntry));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbResident = pnlFields.AddGroup("Resident", LabelWidth);
            gbResident.AddLongText("Refusal", nameof(VillageResidentEntry.Refusal));
            gbResident.AddField("House inside", nameof(VillageResidentEntry.HouseInside));
            gbResident.AddField("From chapter", nameof(VillageResidentEntry.FirstChapter));
            return pnlFields;
        }

        public static FieldPanel CreateStartPanel(VillageNames Names)
        {
            FieldPanel pnlFields = new FieldPanel(typeof(VillageStartEntry));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbStart = pnlFields.AddGroup("There from the start", LabelWidth);
            gbStart.AddChoice("Part", nameof(VillageStartEntry.PartNumber), Names.Part);
            gbStart.AddField("X", nameof(VillageStartEntry.X));
            gbStart.AddField("Y", nameof(VillageStartEntry.Y));
            gbStart.AddField("Z", nameof(VillageStartEntry.Z));
            gbStart.AddField("Turn", nameof(VillageStartEntry.Turn));
            return pnlFields;
        }

        public static List<FieldPanel> CreateConditionPanels(VillageNames Names)
        {
            List<FieldPanel> ListPanel = new List<FieldPanel>();
            foreach (VillageRule.Kinds ActiveKind in Enum.GetValues(typeof(VillageRule.Kinds)))
            {
                FieldPanel pnlFields = new FieldPanel(typeof(VillageConditionEntry), ActiveKind.ToString());
                pnlFields.StartColumn(ColumnWidth);
                FieldGroup gbCondition = pnlFields.AddGroup("Condition", LabelWidth);
                gbCondition.AddField("Name", nameof(VillageConditionEntry.Name));
                gbCondition.AddField("Geostone", nameof(VillageConditionEntry.Geostone));
                gbCondition.AddField("True when", nameof(VillageConditionEntry.Kind));
                if (ActiveKind != VillageRule.Kinds.LevelGrounds)
                {
                    AddRuleValues(pnlFields.AddGroup(GetTitle(ActiveKind), LabelWidth), ActiveKind, Names);
                }

                ListPanel.Add(pnlFields);
            }

            return ListPanel;
        }

        private static string GetTitle(VillageRule.Kinds Kind)
        {
            switch (Kind)
            {
                case VillageRule.Kinds.CulturePoints:
                    return "The village has these culture points";

                case VillageRule.Kinds.StoryFlag:
                    return "The story set this flag";

                case VillageRule.Kinds.Requests:
                    return "All these of the Future tab are back (-1 for none)";

                case VillageRule.Kinds.Parts:
                    return "These parts are placed, counted together";

                case VillageRule.Kinds.PartType:
                    return "Parts of this type are placed";

                case VillageRule.Kinds.Houses:
                    return "Houses that are all this are placed (0 for any height)";

                case VillageRule.Kinds.PartBetween:
                    return "A part stands between two others";

                case VillageRule.Kinds.RiverNearParts:
                    return "The river passes near these parts, in cells";

                case VillageRule.Kinds.PartOnPart:
                    return "A part stands on another";

                case VillageRule.Kinds.TypeAroundPart:
                    return "Parts of this type stand around a part";

                case VillageRule.Kinds.GardenMiddle:
                    return "A part stands near the middle of the garden";

                case VillageRule.Kinds.GardenColumns:
                    return "Parts stand on the lines east and west of the middle";

                case VillageRule.Kinds.GardenRow:
                    return "Parts stand on the line across the middle";

                case VillageRule.Kinds.GardenCorner:
                    return "Parts stand in a corner of the garden";

                case VillageRule.Kinds.GardenSides:
                    return "A part stands on both sides of the middle";

                default:
                    return "Parts stand beside the river";
            }
        }

        private static void AddRuleValues(FieldGroup gbValues, VillageRule.Kinds Kind, VillageNames Names)
        {
            switch (Kind)
            {
                case VillageRule.Kinds.CulturePoints:
                    AddValue(gbValues, "Points", 0, null);
                    break;

                case VillageRule.Kinds.StoryFlag:
                    AddValue(gbValues, "Flag", 0, null);
                    break;

                case VillageRule.Kinds.Requests:
                    AddValue(gbValues, "Future", 0, null);
                    AddValue(gbValues, "and", 1, null);
                    AddValue(gbValues, "and", 2, null);
                    AddValue(gbValues, "and", 3, null);
                    break;

                case VillageRule.Kinds.Parts:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Part", 1, Names.Part);
                    AddValue(gbValues, "or", 2, Names.Part);
                    AddValue(gbValues, "or", 3, Names.Part);
                    break;

                case VillageRule.Kinds.PartType:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Type", 1, Names.PartType);
                    break;

                case VillageRule.Kinds.Houses:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "House", 1, Names.House);
                    AddValue(gbValues, "Paint", 2, Names.HousePaint);
                    AddValue(gbValues, "Resident", 3, Names.Resident);
                    AddValue(gbValues, "Height", 4, null);
                    AddValue(gbValues, "Part on it", 5, Names.Part);
                    AddValue(gbValues, "Type on it", 6, Names.PartType);
                    AddValue(gbValues, "Part around", 7, Names.Part);
                    break;

                case VillageRule.Kinds.PartBetween:
                    AddValue(gbValues, "Part", 0, Names.Part);
                    AddValue(gbValues, "between", 1, Names.Part);
                    AddValue(gbValues, "and", 2, Names.Part);
                    AddValue(gbValues, "Most apart", 3, null);
                    AddValue(gbValues, "Most off line", 4, null);
                    break;

                case VillageRule.Kinds.RiverNearParts:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Distance", 1, null);
                    AddValue(gbValues, "Part", 2, Names.Part);
                    AddValue(gbValues, "counts up to", 3, null);
                    AddValue(gbValues, "Part", 4, Names.Part);
                    AddValue(gbValues, "counts up to", 5, null);
                    AddValue(gbValues, "Part", 6, Names.Part);
                    AddValue(gbValues, "counts up to", 7, null);
                    break;

                case VillageRule.Kinds.PartOnPart:
                    AddValue(gbValues, "Part", 0, Names.Part);
                    AddValue(gbValues, "on", 1, Names.Part);
                    break;

                case VillageRule.Kinds.TypeAroundPart:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Type", 1, Names.PartType);
                    AddValue(gbValues, "around", 2, Names.Part);
                    break;

                case VillageRule.Kinds.GardenMiddle:
                    AddValue(gbValues, "Part", 0, Names.Part);
                    AddValue(gbValues, "Distance", 1, null);
                    break;

                case VillageRule.Kinds.GardenColumns:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Part", 1, Names.Part);
                    AddValue(gbValues, "From", 2, null);
                    AddValue(gbValues, "To", 3, null);
                    break;

                case VillageRule.Kinds.GardenRow:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Part", 1, Names.Part);
                    AddValue(gbValues, "Distance", 2, null);
                    break;

                case VillageRule.Kinds.GardenCorner:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Part", 1, Names.Part);
                    AddValue(gbValues, "Corner", 2, Names.Corner);
                    AddValue(gbValues, "Distance", 3, null);
                    break;

                case VillageRule.Kinds.GardenSides:
                    AddValue(gbValues, "Part", 0, Names.Part);
                    AddValue(gbValues, "Off the line", 1, null);
                    AddValue(gbValues, "From middle", 2, null);
                    break;

                case VillageRule.Kinds.PartsByRiver:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Part", 1, Names.Part);
                    AddValue(gbValues, "Distance", 2, null);
                    break;
            }
        }

        public static List<FieldPanel> CreateWishPanels(VillageNames Names)
        {
            List<FieldPanel> ListPanel = new List<FieldPanel>();
            foreach (VillageWish.Kinds ActiveKind in Enum.GetValues(typeof(VillageWish.Kinds)))
            {
                FieldPanel pnlFields = new FieldPanel(typeof(VillageWishEntry), ActiveKind.ToString());
                pnlFields.StartColumn(ColumnWidth);
                FieldGroup gbWish = pnlFields.AddGroup("Wish", LabelWidth);
                gbWish.AddField("Wants", nameof(VillageWishEntry.Kind));
                AddWishValues(gbWish, ActiveKind, Names);
                ListPanel.Add(pnlFields);
            }

            return ListPanel;
        }

        private static void AddWishValues(FieldGroup gbValues, VillageWish.Kinds Kind, VillageNames Names)
        {
            switch (Kind)
            {
                case VillageWish.Kinds.StoryFlag:
                    AddValue(gbValues, "Flag", 0, null);
                    break;

                case VillageWish.Kinds.PartType:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Type", 1, Names.PartType);
                    break;

                case VillageWish.Kinds.Part:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Part", 1, Names.Part);
                    break;

                case VillageWish.Kinds.Paint:
                    AddValue(gbValues, "Paint", 0, Names.WishPaint);
                    AddValue(gbValues, "Where", 1, Names.PaintPlace);
                    break;

                case VillageWish.Kinds.OtherVillage:
                    AddValue(gbValues, "Not in", 0, Names.Village);
                    break;

                case VillageWish.Kinds.House:
                    AddValue(gbValues, "House", 0, Names.House);
                    break;

                case VillageWish.Kinds.OtherHouse:
                    AddValue(gbValues, "Not in", 0, Names.House);
                    break;

                case VillageWish.Kinds.CulturePoints:
                    AddValue(gbValues, "Points", 0, null);
                    break;

                case VillageWish.Kinds.Height:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "In", 1, Names.EveryVillage);
                    break;

                case VillageWish.Kinds.River:
                    AddValue(gbValues, "At least", 0, null);
                    AddValue(gbValues, "Distance", 1, null);
                    break;

                case VillageWish.Kinds.NoRiver:
                    AddValue(gbValues, "Distance", 0, null);
                    break;
            }
        }

        /// <summary>
        /// A value of a rule or of a wish, whose names ValueNames has, null for a plain number.
        /// </summary>
        private static void AddValue(FieldGroup gbValues, string Title, int ValueIndex, NamedNumberConverter ValueNames)
        {
            string ValuePath = nameof(VillageConditionEntry.ArrayValue) + "." + ValueIndex;
            if (ValueNames == null)
            {
                gbValues.AddField(Title, ValuePath);
            }
            else
            {
                gbValues.AddChoice(Title, ValuePath, ValueNames);
            }
        }
    }
}
