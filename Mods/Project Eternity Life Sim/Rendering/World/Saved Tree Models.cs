using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The models of the trees a world saves for its distant forest, which names each one by its number: those that grow in the woods, then those
    /// that are only planted by hand, such as the trees of a village.
    /// </summary>
    public class SavedTreeModels
    {
        // Replaced whole when a model joins it, so what works beside the render thread keeps the one it read.
        public string[] ArrayModel;

        public SavedTreeModels()
        {
            ArrayModel = ForestScatter.ArrayDetailedTrees;
        }

        /// <summary>
        /// Forgets the models of the last world that were only planted by hand.
        /// </summary>
        public void Reset()
        {
            ArrayModel = ForestScatter.ArrayDetailedTrees;
        }

        /// <summary>
        /// Gets the number of a model, or -1 for a model the distant forest does not draw.
        /// </summary>
        public int GetNumber(string Model)
        {
            return Array.IndexOf(ArrayModel, Model);
        }

        /// <summary>
        /// Gets the number of the model of a tree planted by hand, which joins the others with its first tree. Low plants stay out, with -1.
        /// </summary>
        public int AddPlanted(string Model)
        {
            int Number = GetNumber(Model);
            if (Number >= 0 || ForestScatter.IsLow(Model) || !File.Exists(Model))
            {
                return Number;
            }

            string[] ArrayLonger = new string[ArrayModel.Length + 1];
            Array.Copy(ArrayModel, ArrayLonger, ArrayModel.Length);
            ArrayLonger[ArrayModel.Length] = Model;
            ArrayModel = ArrayLonger;
            return ArrayModel.Length - 1;
        }

        public void Write(BinaryWriter Writer)
        {
            string Folder = WorldSlot.ModelsRoot();
            Writer.Write(ArrayModel.Length);
            foreach (string Model in ArrayModel)
            {
                Writer.Write(Model.Substring(Folder.Length + 1));
            }
        }

        /// <summary>
        /// Reads the models of a saved forest. Returns false when its numbers no longer stand for the trees of the woods, or when a model is gone.
        /// </summary>
        public bool Read(BinaryReader Reader)
        {
            string[] ArraySaved = new string[Reader.ReadInt32()];
            for (int M = 0; M < ArraySaved.Length; M++)
            {
                ArraySaved[M] = Path.Combine(WorldSlot.ModelsRoot(), Reader.ReadString());
            }

            string[] ArrayWoods = ForestScatter.ArrayDetailedTrees;
            if (ArraySaved.Length < ArrayWoods.Length)
            {
                return false;
            }

            for (int M = 0; M < ArraySaved.Length; M++)
            {
                if (M < ArrayWoods.Length && ArraySaved[M] != ArrayWoods[M])
                {
                    return false;
                }

                if (!File.Exists(ArraySaved[M]))
                {
                    return false;
                }
            }

            if (ArraySaved.Length > ArrayWoods.Length)
            {
                ArrayModel = ArraySaved;
            }

            return true;
        }
    }
}
