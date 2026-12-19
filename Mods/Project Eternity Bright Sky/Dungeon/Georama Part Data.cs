namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A georama plot's line of the game's part table (EDIT_PARTS_ATRA, EditPartsData): how many copies the town can hold and whether each
    /// Atla pickup gives five of them, the cell of its picture and its name message, its kind (2: a story building whose plot starts its
    /// completion event when walked on) and its six elements.
    /// </summary>
    public class GeoramaPartData
    {
        public const int ElementCount = 6;
        public const int StoryBuildingKind = 2;

        public readonly int Maximum;
        public readonly int Stackable;
        public readonly int PictureNumber;
        public readonly int MessageNumber;
        public readonly int Kind;
        public readonly GeoramaElement[] ArrayElement;

        public GeoramaPartData(int Maximum, int Stackable, int PictureNumber, int MessageNumber, int Kind, GeoramaElement[] ArrayElement)
        {
            this.Maximum = Maximum;
            this.Stackable = Stackable;
            this.PictureNumber = PictureNumber;
            this.MessageNumber = MessageNumber;
            this.Kind = Kind;
            this.ArrayElement = new GeoramaElement[ElementCount];
            for (int E = 0; E < ElementCount; ++E)
            {
                this.ArrayElement[E] = GeoramaElement.CreateEmpty();
                if (ArrayElement != null && E < ArrayElement.Length)
                {
                    this.ArrayElement[E] = ArrayElement[E];
                }
            }
        }

        /// <summary>
        /// An unused line, as the table's last ones: nothing to hold.
        /// </summary>
        public static GeoramaPartData CreateEmpty()
        {
            return new GeoramaPartData(0, 0, -1, -1, 0, null);
        }
    }
}
