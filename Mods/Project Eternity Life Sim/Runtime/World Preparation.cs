using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Reads in the background what every world needs: the rules, the shapes of the building pieces and the tree models. A title screen starts it, so
    /// the world opens sooner.
    /// </summary>
    public sealed class WorldPreparation
    {
        private readonly string PieceFolder;
        private readonly Task RuleReading;
        private readonly Task ShapeReading;
        private readonly Task TreeStart;

        // PieceFolder holds the models a game adds to those of the catalogs.
        public WorldPreparation(string PieceFolder)
        {
            this.PieceFolder = PieceFolder;
            RuleReading = Task.Run(LifeSimCharacterParams.Init);
            ShapeReading = Task.Run(ReadShapes);
            TreeStart = Task.Run(ForestScatter.StartReading);
        }

        private void ReadShapes()
        {
            // Each catalog reads the shapes of its models at its first use.
            RuntimeHelpers.RunClassConstructor(typeof(WallCatalog).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(BuildCatalog).TypeHandle);
            PieceModel.AddFolder(CliffModelFolder.ModelFolder);
            PieceModel.AddFolder(VillageHouseLayout.ModelRoot);
            PieceModel.AddFolder(Shipwreck.ModelFolder);
            PieceModel.AddFolder(HighHall.ModelFolder);
            VillageProps.AddSolidModels();
            PieceModel.AddFolder(PieceFolder);
        }

        /// <summary>
        /// Waits for the rules and the shapes, which a world needs before it opens. The tree models are still being read: each is waited for when it
        /// is created.
        /// </summary>
        public void Finish()
        {
            RuleReading.GetAwaiter().GetResult();
            ShapeReading.GetAwaiter().GetResult();
            TreeStart.GetAwaiter().GetResult();
        }
    }
}
