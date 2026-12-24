using System.ComponentModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A part a village has from the start as the editor shows it, with its name.
    /// </summary>
    public class VillageStartEntry
    {
        private readonly VillageStartPart StartPart;
        private readonly VillageNames Names;

        public VillageStartEntry(VillageStartPart StartPart, VillageNames Names)
        {
            this.StartPart = StartPart;
            this.Names = Names;
        }

        public override string ToString()
        {
            return Names.Part.ConvertToString(StartPart.PartNumber);
        }

        #region Properties

        [Category("Start"),
        Description("The part. The village has to have it among those the party can place there.")]
        public int PartNumber
        {
            get
            {
                return StartPart.PartNumber;
            }
            set
            {
                StartPart.PartNumber = value;
            }
        }

        [Category("Start"),
        Description("Where it stands, from west to east. 0 is the middle of the village.")]
        public float X
        {
            get
            {
                return StartPart.X;
            }
            set
            {
                StartPart.X = value;
            }
        }

        [Category("Start"),
        Description("How high it stands.")]
        public float Y
        {
            get
            {
                return StartPart.Y;
            }
            set
            {
                StartPart.Y = value;
            }
        }

        [Category("Start"),
        Description("Where it stands, from north to south. 0 is the middle of the village.")]
        public float Z
        {
            get
            {
                return StartPart.Z;
            }
            set
            {
                StartPart.Z = value;
            }
        }

        [Category("Start"),
        Description("How it is turned, in steps of 15 degrees: 6 is a quarter turn.")]
        public int Turn
        {
            get
            {
                return StartPart.Turn;
            }
            set
            {
                StartPart.Turn = value;
            }
        }

        #endregion
    }
}
