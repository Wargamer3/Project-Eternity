using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// The tabs of the lists that Dark Cloud 2's monsters and characters both have.
    /// </summary>
    public static class DarkCloud2CharacterPages
    {
        private const int NumberWidth = 40;
        private const int ShortWidth = 62;
        private const int MediumWidth = 90;
        private const int NameWidth = 150;
        private const int LongWidth = 230;

        /// <summary>
        /// The motions, hits, sounds, frames and effects of a monster or a character, whose properties have the same names.
        /// </summary>
        public static List<ElementPage> CreateSharedPages(object EditedObject)
        {
            List<ElementPage> ListPage = new List<ElementPage>();
            ListPage.Add(CreatePage("Motions", EditedObject, new List<string> { nameof(Monster.ListMotion) }, CreateMotionList("Motions"),
                CharacterLists.CreateSection(DarkCloud2CharacterFields.CreateMotionPanel())));
            ListPage.Add(CreatePage("Hits", EditedObject, new List<string> { nameof(Monster.ListHit) }, CreateHitList(),
                CharacterLists.CreateSection(DarkCloud2CharacterFields.CreateHitPanel())));
            ListPage.Add(CreatePage("Sounds", EditedObject, new List<string> { nameof(Monster.ListSoundCue) }, CreateSoundCueList(),
                CharacterLists.CreateSection(DarkCloud2CharacterFields.CreateSoundCuePanel())));
            ListPage.Add(CreatePage("Frames", EditedObject, new List<string> { nameof(Monster.ListEntryObject) }, CreateEntryObjectList(),
                CharacterLists.CreateSection(DarkCloud2CharacterFields.CreateEntryObjectPanel())));
            ListPage.Add(CreatePage("Effects", EditedObject, new List<string> { nameof(Monster.ListEffect) }, CreateEffectList(),
                CharacterLists.CreateSection(DarkCloud2CharacterFields.CreateEffectPanel()), new List<string> { nameof(MonsterEffect.ListMotion) },
                CreateMotionList("Motions of the effect"), CharacterLists.CreateSection(DarkCloud2CharacterFields.CreateMotionPanel())));
            return ListPage;
        }

        /// <summary>
        /// The chain of the ridepod's parts, then every piece it can wear.
        /// </summary>
        public static ElementPage CreatePartPage(PlayerCharacter EditedCharacter)
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(PlayerCharacterPart.Name), ShortWidth));
            ListColumn.Add(new ElementColumn("Model", ElementColumn.ColumnKinds.Property, nameof(PlayerCharacterPart.ModelPath), LongWidth));
            ElementSection ChildSection = new ElementSection(new List<FieldPanel>
            {
                DarkCloud2CharacterFields.CreateMotionPanel(), DarkCloud2CharacterFields.CreateSoundCuePanel(), DarkCloud2CharacterFields.CreateEntryObjectPanel(),
            });
            return CreatePage("Parts", EditedCharacter, new List<string> { nameof(PlayerCharacter.ListPart), nameof(PlayerCharacter.ListPartChoice) },
                new ElementList("Parts", ListColumn, true, false), CharacterLists.CreateSection(DarkCloud2CharacterFields.CreatePartPanel()),
                new List<string> { nameof(PlayerCharacterPart.ListMotion), nameof(PlayerCharacterPart.ListSoundCue), nameof(PlayerCharacterPart.ListEntryObject) },
                CharacterLists.CreateTextList("Motions, sounds and frames of the part"), ChildSection);
        }

        private static ElementList CreateMotionList(string Title)
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Index, string.Empty, NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2Motion.Name), NameWidth));
            ListColumn.Add(new ElementColumn("Start", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2Motion.Start), ShortWidth));
            ListColumn.Add(new ElementColumn("End", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2Motion.End), ShortWidth));
            return new ElementList(Title, ListColumn, true, true);
        }

        private static ElementList CreateHitList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(ActionHit.Name), NameWidth));
            ListColumn.Add(new ElementColumn("Damage", ElementColumn.ColumnKinds.Property, nameof(ActionHit.Damage), ShortWidth));
            return new ElementList("Hits", ListColumn, true, false);
        }

        private static ElementList CreateSoundCueList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Motion", ElementColumn.ColumnKinds.Property, nameof(ActionSoundCue.MotionName), NameWidth));
            ListColumn.Add(new ElementColumn("Kind", ElementColumn.ColumnKinds.Property, nameof(ActionSoundCue.Kind), MediumWidth));
            ListColumn.Add(new ElementColumn("Sound", ElementColumn.ColumnKinds.Property, nameof(ActionSoundCue.SoundNumber), ShortWidth));
            ListColumn.Add(new ElementColumn("Key", ElementColumn.ColumnKinds.Property, nameof(ActionSoundCue.Frame), ShortWidth));
            return new ElementList("Sounds", ListColumn, true, false);
        }

        private static ElementList CreateEntryObjectList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Group", ElementColumn.ColumnKinds.Property, nameof(ActionEntryObject.Group), ShortWidth));
            ListColumn.Add(new ElementColumn("Frame", ElementColumn.ColumnKinds.Property, nameof(ActionEntryObject.FrameName), NameWidth));
            ListColumn.Add(new ElementColumn("Size", ElementColumn.ColumnKinds.Property, nameof(ActionEntryObject.Size), ShortWidth));
            return new ElementList("Frames", ListColumn, true, false);
        }

        private static ElementList CreateEffectList()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(MonsterEffect.Name), MediumWidth));
            ListColumn.Add(new ElementColumn("Script", ElementColumn.ColumnKinds.Property, nameof(MonsterEffect.ScriptPath), LongWidth));
            return new ElementList("Effects", ListColumn, true, false);
        }

        private static ElementPage CreatePage(string Title, object EditedObject, List<string> ListPropertyName, ElementList MainList, ElementSection MainSection)
        {
            return CreatePage(Title, EditedObject, ListPropertyName, MainList, MainSection, new List<string>(), null, null);
        }

        /// <summary>
        /// The page is described as the property that holds its first list.
        /// </summary>
        private static ElementPage CreatePage(string Title, object EditedObject, List<string> ListPropertyName, ElementList MainList, ElementSection MainSection,
            List<string> ListChildProperty, ElementList ChildList, ElementSection ChildSection)
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            foreach (string ActiveName in ListPropertyName)
            {
                ListSource.Add(DarkCloud2Source.CreateSource(EditedObject, ActiveName));
            }

            string Description = TypeDescriptor.GetProperties(EditedObject)[ListPropertyName[0]].Description;
            return new ElementPage(Title, Description, MainList, ListSource, MainSection, ListChildProperty, ChildList, ChildSection);
        }
    }
}
