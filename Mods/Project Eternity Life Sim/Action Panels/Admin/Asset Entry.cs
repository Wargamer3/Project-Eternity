using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One asset of the browser: the name the editor places it by, and what the filters and the model diagnostics read.
    internal sealed class AssetEntry
    {
        // Model: its model file exists. Missing: its model file is gone, so it draws as a box. Box: it has no model and draws as a colored box.
        // Layout: a house or saved group made of other pieces.
        internal enum ModelStates { Model, Missing, Box, Layout }

        const string ModelsRoot = "Content/Life Sim/Assets/Models/";
        const string NoModelPack = "No model";

        internal readonly string Name;
        internal readonly string Category;
        internal readonly string Pack;
        // The Assets page folders it is listed in, as TagFolders reads them.
        internal readonly string Tags;
        // Characters can use it from an approach area, as with seats, beds and tables.
        internal readonly bool Usable;
        internal readonly string ModelPath;
        internal readonly ModelStates ModelState;

        // A house or saved group. Its category is also its pack and its folder.
        internal AssetEntry(string Name, string Category)
        {
            this.Name = Name;
            this.Category = Category;
            Pack = Category;
            Tags = Category;
            Usable = false;
            ModelPath = "";
            ModelState = ModelStates.Layout;
        }

        // A catalog or wall piece. Its pack is the folder its model comes from.
        internal AssetEntry(string Name, string Category, string Tags, string ModelPath, bool Usable)
        {
            this.Name = Name;
            this.Category = Category;
            this.Tags = Tags;
            this.Usable = Usable;
            if (string.IsNullOrEmpty(ModelPath))
            {
                this.ModelPath = "";
                Pack = NoModelPack;
                ModelState = ModelStates.Box;
                return;
            }

            this.ModelPath = ModelPath;
            Pack = GetPack(ModelPath);
            ModelState = ModelStates.Model;
            if (!File.Exists(ModelPath))
            {
                ModelState = ModelStates.Missing;
            }
        }

        // The first folder under the models root. The Build Mode and Building Mode folders hold one pack per subfolder.
        static string GetPack(string ModelPath)
        {
            string NormalizedPath = ModelPath.Replace('\\', '/');
            if (!NormalizedPath.StartsWith(ModelsRoot, System.StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetFileName(Path.GetDirectoryName(NormalizedPath));
            }

            string[] ArrayFolders = NormalizedPath.Substring(ModelsRoot.Length).Split('/');
            if (ArrayFolders.Length == 1)
            {
                return "Models";
            }
            if (ArrayFolders.Length > 2 && (ArrayFolders[0] == "Build Mode" || ArrayFolders[0] == "Building Mode"))
            {
                return ArrayFolders[1];
            }
            return ArrayFolders[0];
        }

        internal bool HasModelProblem()
        {
            return ModelState == ModelStates.Missing || ModelState == ModelStates.Box;
        }
    }
}
