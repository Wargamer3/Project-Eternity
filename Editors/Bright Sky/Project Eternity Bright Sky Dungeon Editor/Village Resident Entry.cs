using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A townsperson who can live in the villages as the editor shows them, with what they say to refuse a house.
    /// </summary>
    public class VillageResidentEntry
    {
        private readonly VillageResident Resident;
        private readonly string _Name;
        private readonly int RefusalNumber;
        private readonly MenuMessageFile Messages;
        private readonly MessageGlyphTable Glyphs;

        public VillageResidentEntry(VillageResident Resident, string Name, MenuMessageFile Messages, MessageGlyphTable Glyphs)
        {
            this.Resident = Resident;
            _Name = Name;
            this.Messages = Messages;
            this.Glyphs = Glyphs;
            RefusalNumber = DarkCloud2Townsperson.GetMessageNumber(Resident.Number, DarkCloud2Townsperson.MessageRefusal);
        }

        #region Properties

        [Category("Resident"),
        Description("The number of the townsperson.")]
        public int Number
        {
            get
            {
                return Resident.Number;
            }
        }

        [Category("Resident"),
        Description("Their name.")]
        public string Name
        {
            get
            {
                return _Name;
            }
        }

        [Category("Resident"),
        Description("Which of the four insides their house gets.")]
        public VillageResident.HouseInsides HouseInside
        {
            get
            {
                return Resident.HouseInside;
            }
            set
            {
                Resident.HouseInside = value;
            }
        }

        [Category("Resident"),
        Description("The chapter of the story from which they can move in, once they joined the party. 0 for no other wait.")]
        public int FirstChapter
        {
            get
            {
                return Resident.FirstChapter;
            }
            set
            {
                Resident.FirstChapter = value;
            }
        }

        [Category("Resident"),
        Description("What they say to refuse a house. Write here what their wishes ask for.")]
        public string Refusal
        {
            get
            {
                return Messages.GetText(RefusalNumber, Glyphs);
            }
            set
            {
                Messages.SetText(RefusalNumber, value, Glyphs);
            }
        }

        [Category("Resident"),
        DisplayName("Wishes"),
        Description("What they want of a house. They live in one that has all of it.")]
        public List<VillageWish> ListWish
        {
            get
            {
                return Resident.ListWish;
            }
        }

        #endregion
    }
}
