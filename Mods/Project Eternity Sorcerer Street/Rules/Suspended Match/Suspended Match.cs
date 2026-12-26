using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// File of the match the player suspended. There is only one, and resuming the match removes it.
    /// </summary>
    public static class SuspendedMatch
    {
        private const string FilePath = "User data/Saves/Sorcerer Street Suspended Match.sav";

        public static bool Exists()
        {
            return File.Exists(ContentPaths.GetUserPath(FilePath));
        }

        public static void Save(SorcererStreetMap Map)
        {
            string SavePath = ContentPaths.GetUserPath(FilePath);
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            using (BinaryWriter BW = new BinaryWriter(File.Create(SavePath), Encoding.UTF8))
            {
                BW.Write(Map.BattleMapPath);
                BW.Write(Map.GameRule.Name);
                BW.Write(Map.ListActiveMutator.Count);
                foreach (BoardMutator ActiveMutator in Map.ListActiveMutator)
                {
                    BW.Write(ActiveMutator.Name);
                }

                SuspendedBoard.Save(BW, Map);
                Map.MapEnvironment.SaveClock(BW);
            }
        }

        public static void Resume(List<GameScreen> ListGameScreen)
        {
            string SavePath = ContentPaths.GetUserPath(FilePath);
            using (BinaryReader BR = new BinaryReader(File.OpenRead(SavePath), Encoding.UTF8))
            {
                BattleMap MapTemplate = BattleMap.DicBattmeMapType[SorcererStreetMap.MapType];
                string BattleMapPath = BR.ReadString();
                BattleMap ResumedMap = MapTemplate.GetNewMap(MapTemplate.GetAvailableGameModes()[BR.ReadString()], string.Empty);
                ResumedMap.BattleMapPath = BattleMapPath;
                ResumedMap.ListGameScreen = ListGameScreen;
                ResumedMap.SetMutators(LoadMutators(BR, MapTemplate));

                ResumedMap.Load();
                ResumedMap.LoadTemporaryMap(BR);

                ListGameScreen.Insert(0, ResumedMap);
                ResumedMap.TogglePreview(true);
                MatchMemory.ReleaseLobbyAndLoading();
                // Showing the board starts its clock again.
                ResumedMap.MapEnvironment.LoadClock(BR);
                ResumedMap.MapEnvironment.OnNewPlayerPhase();
            }

            File.Delete(SavePath);
        }

        private static List<Mutator> LoadMutators(BinaryReader BR, BattleMap MapTemplate)
        {
            int MutatorCount = BR.ReadInt32();
            List<Mutator> ListMutator = new List<Mutator>(MutatorCount);
            for (int M = 0; M < MutatorCount; ++M)
            {
                ListMutator.Add(MapTemplate.Params.DicMutator[BR.ReadString()]);
            }

            return ListMutator;
        }
    }
}
