namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An idea a photo gives (PIC_NAME of neta2.lst): its name and its place in the idea book.
    /// </summary>
    public class PhotoIdea
    {
        /// <summary>
        /// The ideas from this number up are scoops.
        /// </summary>
        public const int FirstScoop = 1000;

        public readonly int Number;
        public readonly string Name;
        public readonly int Order;

        public PhotoIdea(int Number, string Name, int Order)
        {
            this.Number = Number;
            this.Name = Name;
            this.Order = Order;
        }
    }
}
