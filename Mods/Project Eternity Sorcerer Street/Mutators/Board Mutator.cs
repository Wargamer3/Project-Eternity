using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A mutator that adds a command to the players and acts on the board during the match.
    /// </summary>
    public abstract class BoardMutator : SorcererStreetMutator
    {
        public readonly string CommandCardPath;
        public Texture2D CommandCard { get; private set; }

        protected BoardMutator(string Name, string Description, string CommandCardPath)
            : base(Name, Description)
        {
            this.CommandCardPath = CommandCardPath;
        }

        public override void AddToMap(SorcererStreetMap Map)
        {
            Map.ListActiveMutator.Add(CreateForMap(Map));
        }

        public abstract BoardMutator CreateForMap(SorcererStreetMap Map);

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
