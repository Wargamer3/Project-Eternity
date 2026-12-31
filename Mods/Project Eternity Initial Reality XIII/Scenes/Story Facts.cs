using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What the scenes ask the game: whether the extra replies are there, who leads the party... Nothing in this game decides it but the player, once for all the scenes.
    /// The game says yes until the player says no.
    /// </summary>
    public sealed class StoryFacts : ICinematicFacts
    {
        private const string SaveFolder = "User data/Saves/Initial Reality XIII";
        private const string SaveName = "Story.bin";

        private readonly string SavePath;
        private readonly HashSet<string> SetRefusedFact;

        public StoryFacts()
        {
            SavePath = Path.Combine(ContentPaths.GetUserPath(SaveFolder), SaveName);
            SetRefusedFact = new HashSet<string>();
            if (File.Exists(SavePath))
            {
                Read();
            }
        }

        private void Read()
        {
            using (BinaryReader Reader = new BinaryReader(File.OpenRead(SavePath)))
            {
                int FactCount = Reader.ReadInt32();
                for (int F = 0; F < FactCount; F++)
                {
                    SetRefusedFact.Add(Reader.ReadString());
                }
            }
        }

        private void Write()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            using (BinaryWriter Writer = new BinaryWriter(File.Create(SavePath)))
            {
                Writer.Write(SetRefusedFact.Count);
                foreach (string FactName in SetRefusedFact)
                {
                    Writer.Write(FactName);
                }
            }
        }

        public bool IsTrue(string FactName)
        {
            return !SetRefusedFact.Contains(FactName);
        }

        /// <summary>
        /// Says the opposite from now on.
        /// </summary>
        public void Change(string FactName)
        {
            if (!SetRefusedFact.Remove(FactName))
            {
                SetRefusedFact.Add(FactName);
            }

            Write();
        }

        /// <summary>
        /// The names that the scenes of a folder ask the game for.
        /// </summary>
        public static List<string> GetAskedNames(List<string> ListScenePath)
        {
            List<string> ListFactName = new List<string>();
            foreach (string ScenePath in ListScenePath)
            {
                foreach (SceneAnswer AskedAnswer in new CinematicScene(ScenePath).GetAllAnswers())
                {
                    if (AskedAnswer.AsksGame() && !ListFactName.Contains(AskedAnswer.ConditionAnswer))
                    {
                        ListFactName.Add(AskedAnswer.ConditionAnswer);
                    }
                }
            }

            ListFactName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListFactName;
        }
    }
}
