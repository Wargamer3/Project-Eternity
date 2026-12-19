using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Language
    {
        public string Name;
        public string Description;

        public List<string> ListSpecialEffect;

        public Language()
        {
            Name = string.Empty;
            Description = string.Empty;

            ListSpecialEffect = new List<string>();
        }

        public Language(string FilePath)
            : this()
        {
            using BinaryReader BR = new BinaryReader(File.OpenRead("Content/Life Sim/Languages/" + FilePath + ".pel"), Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

        }
    }
}
