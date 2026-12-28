using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class RenameRaisedCreatureScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly RaisedCreature RenamedCreature;
        private readonly GameScreen CoveredScreen;

        private LobbyNamePrompt NamePrompt;

        public RenameRaisedCreatureScreen(Player ActivePlayer, RaisedCreature RenamedCreature, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.RenamedCreature = RenamedCreature;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            NamePrompt = new LobbyNamePrompt("Creature Name", "Enter a name for this creature. Your opponents will see it.", "This creature's name will be", new List<string>(), RenamedCreature.GetName(), new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular));
        }

        public override void Update(GameTime gameTime)
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                RenamedCreature.Name = NamePrompt.ChosenName;
                ActivePlayer.Inventory.UpdateRaisedCreatureCard(RenamedCreature, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (NamePrompt.IsCancelled())
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            CoveredScreen.Draw(g);
            NamePrompt.Draw(g);
        }
    }
}
