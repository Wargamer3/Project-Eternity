using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A part of the villages as the editor shows it: once, though each village that has it keeps its own copy.
    /// </summary>
    public class VillagePartEntry
    {
        private readonly List<VillagePart> ListCopy;

        public VillagePartEntry(VillagePart FirstCopy)
        {
            ListCopy = new List<VillagePart> { FirstCopy };
        }

        public bool IsHouse
        {
            get
            {
                return ListCopy[0].IsHouse;
            }
        }

        public int CopyCount
        {
            get
            {
                return ListCopy.Count;
            }
        }

        public void AddCopy(VillagePart Copy)
        {
            ListCopy.Add(Copy);
        }

        /// <summary>
        /// The materials are changed in the first copy only: gives them to the others.
        /// </summary>
        public void ShareMaterials()
        {
            for (int C = 1; C < ListCopy.Count; ++C)
            {
                ListCopy[C].ListMaterial.Clear();
                ListCopy[C].ListMaterial.AddRange(ListCopy[0].ListMaterial);
            }
        }

        #region Properties

        [Category("Part"),
        Description("The number the rules and the first parts of the villages name it by.")]
        public int Number
        {
            get
            {
                return ListCopy[0].Number;
            }
        }

        [Category("Part"),
        Description("Its name in the menus.")]
        public string Name
        {
            get
            {
                return ListCopy[0].Name;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.Name = value;
                }
            }
        }

        [Category("Part"),
        Description("What the menus say of it, under its name.")]
        public string Comment
        {
            get
            {
                return ListCopy[0].Comment;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.Comment = value;
                }
            }
        }

        [Category("Part"),
        Description("The geostone that teaches how to make it: the dungeon times 100, plus the floor. 0 for a part nobody teaches.")]
        public int Geostone
        {
            get
            {
                return ListCopy[0].Geostone;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.Geostone = value;
                }
            }
        }

        [Category("Part"),
        Description("How many of it a village can hold.")]
        public int MaximumCount
        {
            get
            {
                return ListCopy[0].MaximumCount;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.MaximumCount = value;
                }
            }
        }

        [Category("Part"),
        Description("How much of the room of the village it takes. A village holds 4000 or 6000 in all.")]
        public int PolygonCount
        {
            get
            {
                return ListCopy[0].PolygonCount;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.PolygonCount = value;
                }
            }
        }

        [Category("Part"),
        Description("How much it pulls down the ground it stands on in Balance Valley.")]
        public int Weight
        {
            get
            {
                return ListCopy[0].Weight;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.Weight = value;
                }
            }
        }

        [Category("Part"),
        Description("How much paint painting it takes.")]
        public int PaintUsed
        {
            get
            {
                return ListCopy[0].PaintUsed;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.PaintUsed = value;
                }
            }
        }

        [Category("Culture"),
        Description("Whose its culture points are. House: its own. Garden: the house it stands around. OnHouse and OnRoof: the house it is on. Alone: its own, anywhere.")]
        public VillagePart.CultureKinds CultureKind
        {
            get
            {
                return ListCopy[0].CultureKind;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.CultureKind = value;
                }
            }
        }

        [Category("Culture"),
        Description("How many culture points it gives.")]
        public int CulturePoint
        {
            get
            {
                return ListCopy[0].CulturePoint;
            }
            set
            {
                foreach (VillagePart ActivePart in ListCopy)
                {
                    ActivePart.CulturePoint = value;
                }
            }
        }

        [Category("Part"),
        DisplayName("Materials"),
        Description("What one is made from. The menu shows the first four.")]
        public List<VillageMaterial> ListMaterial
        {
            get
            {
                return ListCopy[0].ListMaterial;
            }
        }

        #endregion
    }
}
