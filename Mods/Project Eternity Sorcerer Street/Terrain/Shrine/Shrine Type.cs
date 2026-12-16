using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A type of shrine terrain: the events it draws from, in the order the draw goes through them.</summary>
    public class ShrineType
    {
        public const string FolderPath = "Content/Sorcerer Street/Shrines/";
        public const string FileExtension = ".pesh";

        public readonly string Name;
        public readonly List<string> ListEventPath;

        public ShrineType(string Name)
        {
            this.Name = Name;

            using FileStream FS = File.OpenRead(ContentPaths.GetReadPath(FolderPath + Name + FileExtension));
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            int EventCount = BR.ReadInt32();
            ListEventPath = new List<string>(EventCount);
            for (int E = 0; E < EventCount; E++)
            {
                ListEventPath.Add(BR.ReadString());
            }
        }
    }
}
