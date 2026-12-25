using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A feat, spell or trait that a world reads from another file, such as its own version of a printed feat. Everything that names the printed one gets the other.
    // The paths start under Content/Life Sim and have no extension, such as Feats/Pathfinder 2e/Monastic Weaponry.
    public sealed class ContentReplacement
    {
        public readonly string PrintedPath;
        public readonly string ReplacementPath;

        public ContentReplacement(string PrintedPath, string ReplacementPath)
        {
            this.PrintedPath = PrintedPath;
            this.ReplacementPath = ReplacementPath;
        }

        public ContentReplacement(BinaryReader BR)
        {
            PrintedPath = BR.ReadString();
            ReplacementPath = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(PrintedPath);
            BW.Write(ReplacementPath);
        }
    }
}
