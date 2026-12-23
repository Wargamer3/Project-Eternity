namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// Which element of which list a line of an element list shows.
    /// </summary>
    public class ElementRow
    {
        public readonly ElementSource Source;
        public readonly int ElementIndex;
        public readonly object ShownObject;

        public ElementRow(ElementSource Source, int ElementIndex)
        {
            this.Source = Source;
            this.ElementIndex = ElementIndex;
            ShownObject = Source.GetShownObject(ElementIndex);
        }
    }
}
