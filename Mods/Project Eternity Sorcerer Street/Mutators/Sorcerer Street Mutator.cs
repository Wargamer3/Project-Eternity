using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetMutator : Mutator
    {
        public readonly string CommandCardPath;
        public Texture2D CommandCard { get; private set; }

        protected SorcererStreetMutator(string Name, string Description, string CommandCardPath)
            : base(Name, Description)
        {
            this.CommandCardPath = CommandCardPath;
        }

        public static List<SorcererStreetMutator> LoadAvailableMutators()
        {
            List<SorcererStreetMutator> ListAvailableMutator = new List<SorcererStreetMutator>();
            const string Folder = "Mutators/Sorcerer Street";
#if !WINDOWS_UAP
            if (!Directory.Exists(Folder))
            {
                return ListAvailableMutator;
            }
#endif
            foreach (Assembly PluginAssembly in ReflectionHelper.GetPluginAssemblies(Folder, SearchOption.TopDirectoryOnly))
            {
                ListAvailableMutator.AddRange(ReflectionHelper.GetObjectsFromBaseTypes<SorcererStreetMutator>(typeof(SorcererStreetMutator), PluginAssembly.GetTypes()));
            }
            return ListAvailableMutator;
        }

        public abstract SorcererStreetMutator CreateForMap(SorcererStreetMap Map);

        public virtual void LoadContent(SorcererStreetMap Map)
        {
            CommandCard = Map.Content.Load<Texture2D>(CommandCardPath);
        }

        /// <summary>Writes what the mutator keeps from one turn to the next, for a match that is suspended at the start of a turn.</summary>
        public abstract void Save(BinaryWriter BW);

        /// <summary>Reads what Save wrote. The players and the creatures are already on the board.</summary>
        public abstract void Load(BinaryReader BR);

        public abstract bool CanUseCommand(int ActivePlayerIndex);
        public abstract ActionPanelSorcererStreet OpenCommand(int ActivePlayerIndex);
        public abstract void StartPlayerTurn(int ActivePlayerIndex);
        public abstract void OnCreatureSummoned(TerrainSorcererStreet Territory);
        public abstract void UpdateBoard(GameTime gameTime);
        public virtual void DrawBoardModels(Matrix View, Matrix Projection)
        {
        }

        public abstract void DrawBoard(CustomSpriteBatch g);
    }
}
