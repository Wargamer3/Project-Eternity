using System.Collections;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// The lists of the monster and character editors' tabs, with the columns of each kind of element.
    /// </summary>
    public static class CharacterLists
    {
        private const int NumberWidth = 40;
        private const int ShortWidth = 62;
        private const int MediumWidth = 75;
        private const int NameWidth = 100;
        private const int LongWidth = 230;

        /// <summary>
        /// The game numbers the motions by their line.
        /// </summary>
        public static ElementList CreateMotionList(string Title)
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Index, string.Empty, NumberWidth));
            ListColumn.Add(new ElementColumn("Start", ElementColumn.ColumnKinds.Property, nameof(MonsterMotion.Start), ShortWidth));
            ListColumn.Add(new ElementColumn("End", ElementColumn.ColumnKinds.Property, nameof(MonsterMotion.End), ShortWidth));
            ListColumn.Add(new ElementColumn("Speed", ElementColumn.ColumnKinds.Property, nameof(MonsterMotion.Speed), ShortWidth));
            return new ElementList(Title, ListColumn, true, false);
        }

        public static ElementList CreateShotList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Index, string.Empty, NumberWidth));
            ListColumn.Add(new ElementColumn("Effect", ElementColumn.ColumnKinds.Property, nameof(MonsterShot.EffectNumber), ShortWidth));
            ListColumn.Add(new ElementColumn("Damage", ElementColumn.ColumnKinds.Property, nameof(MonsterShot.Damage), ShortWidth));
            ListColumn.Add(new ElementColumn("Model", ElementColumn.ColumnKinds.Property, nameof(MonsterShot.ModelPath), LongWidth));
            return new ElementList("Shots", ListColumn, true, false);
        }

        public static ElementList CreateAttachmentList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Motions", ElementColumn.ColumnKinds.Count, nameof(MonsterAttachment.ListMotion), ShortWidth));
            ListColumn.Add(new ElementColumn("Model", ElementColumn.ColumnKinds.Property, nameof(MonsterAttachment.ModelPath), LongWidth));
            return new ElementList("Models", ListColumn, true, false);
        }

        public static ElementList CreateHitList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Motion", ElementColumn.ColumnKinds.Property, nameof(PlayerHit.Motion), ShortWidth));
            ListColumn.Add(new ElementColumn("Level", ElementColumn.ColumnKinds.Property, nameof(PlayerHit.ChargeLevel), ShortWidth));
            ListColumn.Add(new ElementColumn("Start", ElementColumn.ColumnKinds.Property, nameof(PlayerHit.StartKey), ShortWidth));
            ListColumn.Add(new ElementColumn("End", ElementColumn.ColumnKinds.Property, nameof(PlayerHit.EndKey), ShortWidth));
            ListColumn.Add(new ElementColumn("Damage", ElementColumn.ColumnKinds.Property, nameof(PlayerHit.DamageMultiplier), ShortWidth));
            return new ElementList("Hits", ListColumn, true, false);
        }

        public static ElementList CreateShotStepList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Motion", ElementColumn.ColumnKinds.Property, nameof(PlayerShotStep.Motion), ShortWidth));
            ListColumn.Add(new ElementColumn("Level", ElementColumn.ColumnKinds.Property, nameof(PlayerShotStep.ChargeLevel), ShortWidth));
            ListColumn.Add(new ElementColumn("Key", ElementColumn.ColumnKinds.Property, nameof(PlayerShotStep.Key), ShortWidth));
            ListColumn.Add(new ElementColumn("Damage", ElementColumn.ColumnKinds.Property, nameof(PlayerShotStep.DamageMultiplier), ShortWidth));
            ListColumn.Add(new ElementColumn("Shot", ElementColumn.ColumnKinds.Property, nameof(PlayerShotStep.ShotKind), NameWidth));
            return new ElementList("Shot steps", ListColumn, true, false);
        }

        public static ElementList CreateFootStepList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Frame", ElementColumn.ColumnKinds.Property, nameof(PlayerFootStep.Frame), ShortWidth));
            ListColumn.Add(new ElementColumn("Foot", ElementColumn.ColumnKinds.Property, nameof(PlayerFootStep.Foot), ShortWidth));
            ListColumn.Add(new ElementColumn("Foot line", ElementColumn.ColumnKinds.Property, nameof(PlayerFootStep.IsFootLine), ShortWidth));
            return new ElementList("Foot steps", ListColumn, true, false);
        }

        public static ElementList CreateDustKeyList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Motion", ElementColumn.ColumnKinds.Property, nameof(PlayerDustKey.Motion), ShortWidth));
            ListColumn.Add(new ElementColumn("Start", ElementColumn.ColumnKinds.Property, nameof(PlayerDustKey.Start), ShortWidth));
            ListColumn.Add(new ElementColumn("End", ElementColumn.ColumnKinds.Property, nameof(PlayerDustKey.End), ShortWidth));
            ListColumn.Add(new ElementColumn("Least move", ElementColumn.ColumnKinds.Property, nameof(PlayerDustKey.MinimumMove), MediumWidth));
            ListColumn.Add(new ElementColumn("Step", ElementColumn.ColumnKinds.Property, nameof(PlayerDustKey.IsStep), ShortWidth));
            return new ElementList("Dust keys", ListColumn, true, false);
        }

        /// <summary>
        /// Elements named by their own text: the sounds and frames of a hit, which have different properties.
        /// </summary>
        public static ElementList CreateTextList(string Title)
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Element", ElementColumn.ColumnKinds.Text, string.Empty, LongWidth));
            return new ElementList(Title, ListColumn, true, false);
        }

        /// <summary>
        /// A page of the edited file, described as the property that holds its first list.
        /// </summary>
        public static ElementPage CreatePage(string Title, object EditedObject, List<string> ListPropertyName, ElementList MainList, ElementSection MainSection)
        {
            return CreatePage(Title, EditedObject, ListPropertyName, MainList, MainSection, new List<string>(), null, null);
        }

        public static ElementPage CreatePage(string Title, object EditedObject, List<string> ListPropertyName, ElementList MainList, ElementSection MainSection,
            List<string> ListChildProperty, ElementList ChildList, ElementSection ChildSection)
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            foreach (string ActiveName in ListPropertyName)
            {
                PropertyDescriptor ListProperty = TypeDescriptor.GetProperties(EditedObject)[ActiveName];
                ListSource.Add(new ElementSource(ListProperty.DisplayName, (IList)ListProperty.GetValue(EditedObject), false));
            }

            string Description = TypeDescriptor.GetProperties(EditedObject)[ListPropertyName[0]].Description;
            return new ElementPage(Title, Description, MainList, ListSource, MainSection, ListChildProperty, ChildList, ChildSection);
        }

        public static ElementSection CreateSection(FieldPanel pnlFields)
        {
            return new ElementSection(new List<FieldPanel> { pnlFields });
        }
    }
}
