using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the villagers say to an ally who greets them in place of Toan: the talks written by Hiddencastle for the fan patch Dark Cloud Enhanced, one
    /// message file a town in the game's own format. A villager has two for each ally, told in turn. A message's number is the ally's (1 to 5) times 1000,
    /// then the villager's model number times 10, then 0 or 1.
    /// </summary>
    public class AllyTalks
    {
        private const string FolderPath = "gedit/ally_talk/";
        private const string FileNameStart = "town";
        private const string FileExtension = ".mes";
        private const int NumbersPerAlly = 1000;
        private const int NumbersPerVillager = 10;
        private const int NoTown = -1;
        private const int ModelNumberStart = 1;
        private const int ModelNumberLength = 2;

        private readonly List<int> ListToldNumber;
        private int LoadedTown;
        private byte[] ArrayMessage;

        public AllyTalks()
        {
            ListToldNumber = new List<int>();
            LoadedTown = NoTown;
            ArrayMessage = null;
        }

        /// <summary>
        /// What the villager of this model tells the ally now, or null for Toan and for a villager with nothing to say.
        /// </summary>
        public DungeonEventMessage GetTalk(int Town, int AllyNumber, string VillagerModelName, string[] ArrayCharacterName)
        {
            int ModelNumber;
            if (AllyNumber <= 0 || VillagerModelName.Length < ModelNumberStart + ModelNumberLength
                || !int.TryParse(VillagerModelName.Substring(ModelNumberStart, ModelNumberLength), out ModelNumber))
            {
                return null;
            }

            Load(Town);
            if (ArrayMessage == null)
            {
                return null;
            }

            int Number = AllyNumber * NumbersPerAlly + ModelNumber * NumbersPerVillager;
            if (ListToldNumber.Remove(Number))
            {
                ++Number;
            }
            else
            {
                ListToldNumber.Add(Number);
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, Number);
            if (ArrayCode == null)
            {
                return null;
            }

            return new DungeonEventMessage(ArrayCode, string.Empty, ArrayCharacterName);
        }

        /// <summary>
        /// The talks of a town, which start over when the party comes from another.
        /// </summary>
        private void Load(int Town)
        {
            if (Town == LoadedTown)
            {
                return;
            }

            LoadedTown = Town;
            ArrayMessage = null;
            ListToldNumber.Clear();
            string FilePath = BrightSkyContent.DataPath + FolderPath + FileNameStart + Town + FileExtension;
            if (File.Exists(FilePath))
            {
                ArrayMessage = File.ReadAllBytes(FilePath);
            }
        }
    }
}
