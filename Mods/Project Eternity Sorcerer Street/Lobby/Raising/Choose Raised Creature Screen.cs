using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChooseRaisedCreatureScreen : GameScreen
    {
        #region Ressources

        private readonly CardSymbols Symbols;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        #endregion

        private readonly Player ActivePlayer;

        private LobbyMenuList CreatureList;
        private RaisedCreatureView CreatureView;

        public ChooseRaisedCreatureScreen(CardSymbols Symbols, Player ActivePlayer)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.ActivePlayer = ActivePlayer;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            CreatureList = new LobbyMenuList(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), fntOxanimumRegular);
            CreatureView = new RaisedCreatureView(Content, Symbols, ActivePlayer);
            FillRows();
        }

        private void FillRows()
        {
            CreatureList.ListRow.Clear();
            foreach (RaisedCreature OwnedCreature in ActivePlayer.Inventory.ListRaisedCreature)
            {
                CreatureList.ListRow.Add(OwnedCreature.GetName());
            }

            CreatureList.ListRow.Add("Return");
        }

        private bool IsCreatureSelected()
        {
            return CreatureList.CursorIndex < ActivePlayer.Inventory.ListRaisedCreature.Count;
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            FillRows();
            CreatureList.Update(gameTime);

            List<RaisedCreature> ListRaisedCreature = ActivePlayer.Inventory.ListRaisedCreature;
            if (InputHelper.InputConfirmPressed())
            {
                if (IsCreatureSelected())
                {
                    PushScreen(new RaiseCreatureScreen(Symbols, ActivePlayer, ListRaisedCreature[CreatureList.CursorIndex]));
                }
                else
                {
                    RemoveScreen(this);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "RAISE CREATURE", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            CreatureList.Draw(g);

            string HelpText = "Choose a creature to raise";
            if (ActivePlayer.Inventory.ListRaisedCreature.Count == 0)
            {
                HelpText = "You have no creature to raise yet";
            }

            if (IsCreatureSelected())
            {
                CreatureView.Show(ActivePlayer.Inventory.ListRaisedCreature[CreatureList.CursorIndex]);
                CreatureView.Draw(g);
                CreatureView.DrawSlots(g, null);
            }

            g.DrawString(fntOxanimumRegular, HelpText, new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);
        }
    }
}
