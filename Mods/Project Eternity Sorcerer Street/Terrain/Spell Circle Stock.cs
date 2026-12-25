using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spells of a spell circle. It offers one spell of each list.
    /// </summary>
    public class SpellCircleStock
    {
        public readonly int X;
        public readonly int Y;
        private string[] _ArrayFirstSpellPath;
        private string[] _ArraySecondSpellPath;

        public SpellCircleStock(int X, int Y)
        {
            this.X = X;
            this.Y = Y;
            _ArrayFirstSpellPath = new string[0];
            _ArraySecondSpellPath = new string[0];
        }

        public SpellCircleStock(int X, int Y, BinaryReader BR)
        {
            this.X = X;
            this.Y = Y;
            _ArrayFirstSpellPath = ReadPaths(BR);
            _ArraySecondSpellPath = ReadPaths(BR);
        }

        private static string[] ReadPaths(BinaryReader BR)
        {
            string[] ArraySpellPath = new string[BR.ReadByte()];
            for (int S = 0; S < ArraySpellPath.Length; S++)
            {
                ArraySpellPath[S] = BR.ReadString();
            }

            return ArraySpellPath;
        }

        public void Save(BinaryWriter BW)
        {
            WritePaths(BW, _ArrayFirstSpellPath);
            WritePaths(BW, _ArraySecondSpellPath);
        }

        private static void WritePaths(BinaryWriter BW, string[] ArraySpellPath)
        {
            BW.Write(Convert.ToByte(ArraySpellPath.Length));
            foreach (string SpellPath in ArraySpellPath)
            {
                BW.Write(SpellPath);
            }
        }

        public List<string> GetAllSpellPaths()
        {
            List<string> ListSpellPath = new List<string>(_ArrayFirstSpellPath);
            ListSpellPath.AddRange(_ArraySecondSpellPath);
            return ListSpellPath;
        }

        public override string ToString()
        {
            return "Spell Circle " + X + ", " + Y;
        }

        #region Properties

        [Category("Spell Circle")]
        [Description("One spell of this list is offered, for example a helpful one. Write a path inside Spell Cards on each line, such as Saga/Single-Flash/Manna.")]
        public string[] FirstSpells
        {
            get
            {
                return _ArrayFirstSpellPath;
            }
            set
            {
                _ArrayFirstSpellPath = value;
            }
        }

        [Category("Spell Circle")]
        [Description("One spell of this list is offered beside the first one, for example a harmful one. Write a path inside Spell Cards on each line, such as Saga/Single-Flash/Magic Bolt.")]
        public string[] SecondSpells
        {
            get
            {
                return _ArraySecondSpellPath;
            }
            set
            {
                _ArraySecondSpellPath = value;
            }
        }

        #endregion
    }
}
