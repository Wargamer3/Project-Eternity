namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// One loadable segment of an ELF file: where its bytes are in the file and at which address the console loads them.
    /// </summary>
    public class ExecutableSegment
    {
        public readonly int FileOffset;
        public readonly int Address;
        public readonly int FileSize;

        public ExecutableSegment(int FileOffset, int Address, int FileSize)
        {
            this.FileOffset = FileOffset;
            this.Address = Address;
            this.FileSize = FileSize;
        }
    }
}
