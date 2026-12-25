using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelTowerCommands : ActionPanelSorcererStreet
    {
        private const string PanelName = "TowerCommands";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private byte TerrainTypeIndex;
        private int MovementRemaining;
        private int CheckpointBonus;

        private CheckpointAnimation CheckpointIntro;
        private bool CheckpointAnnounced;

        public ActionPanelTowerCommands(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelTowerCommands(SorcererStreetMap Map, int ActivePlayerIndex, byte TerrainTypeIndex, int MovementRemaining)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.TerrainTypeIndex = TerrainTypeIndex;
            this.MovementRemaining = MovementRemaining;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            string TerrainType = Map.TerrainHolder.ListTerrainType[TerrainTypeIndex];
            if (TowerTerrain.TryGetCheckpoint(TerrainType, out SorcererStreetMap.Checkpoints Checkpoint))
            {
                ActivePlayer.ListPassedCheckpoint.Add(Checkpoint);
            }
            CheckpointBonus = TowerTerrain.GetCheckpointBonus(Map, ActivePlayer);
            ActivePlayer.Gold += CheckpointBonus;
            Map.DicTeam[ActivePlayer.TeamIndex].TotalMagic += CheckpointBonus;
            Map.UpdatePlayersRank();
            CheckpointIntro = new CheckpointAnimation(Map, TowerTerrain.CheckpointAnimationName);
            CheckpointAnnounced = TowerTerrain.FinishMatchWithoutCastle(Map, ActivePlayer);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            CheckpointIntro.Update(gameTime);
            bool Confirmed = InputHelper.InputConfirmPressed();
            if (!CheckpointAnnounced && (CheckpointIntro.Seconds >= 20d / 60 || Confirmed))
            {
                SorcererStreetAudio.PlayCheckpoint(Map, ActivePlayer);
                CheckpointAnnounced = true;
            }

            if (Confirmed)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
            }

            if (Confirmed || CheckpointIntro.PopupSeconds >= 3)
            {
                CheckpointIntro.Unload();
                RemoveFromPanelList(this);
                if (MovementRemaining <= 0)
                {
                    ActionPanelTerritoryMenuPhase.EndFatigueAndOpenAllTerritories(Map, ActivePlayerIndex);
                }
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTowerCommands(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawDiceHolder(g, new Vector2(Constants.Width / 8, Constants.Height / 4), MovementRemaining);

            if (CheckpointIntro.IsIntro)
            {
                DrawTowerSymbol(g);
            }
            else
            {
                SystemMessageLine CheckpointLine = new SystemMessageLine();
                CheckpointLine.AddPart(null, "Passed checkpoint ");
                CheckpointLine.AddPart(GetCheckpointIcon(), ".");
                SystemMessage CheckpointMessage = new SystemMessage();
                CheckpointMessage.ListLine.Add(CheckpointLine);
                if (CheckpointBonus > 0)
                {
                    CheckpointMessage.AddLine("Earned fort bonus of " + CheckpointBonus + "G.");
                }
                CheckpointMessage.Draw(g, Map.fntMenuText, new Vector2(Constants.Width * 639f / 1280, Constants.Height * 359f / 720));
            }
        }

        private Texture2D GetCheckpointIcon()
        {
            switch (Map.TerrainHolder.ListTerrainType[TerrainTypeIndex])
            {
                case TerrainSorcererStreet.EastTower:
                    return Map.sprDirectionEastFilled;

                case TerrainSorcererStreet.WestTower:
                    return Map.sprDirectionWestFilled;

                case TerrainSorcererStreet.SouthTower:
                    return Map.sprDirectionSouthFilled;

                default:
                    return Map.sprDirectionNorthFilled;
            }
        }

        private void DrawTowerSymbol(CustomSpriteBatch g)
        {
            int Size = Constants.Width / 4;
            int RingSize = Constants.Width / 5;
            int PosX = Constants.Width / 2;
            int PosY = Constants.Height / 2;

            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.Additive);

            Color FinalColor = Color.FromNonPremultiplied(255, 255, 255, CheckpointIntro.IntroAlpha);

            g.Draw(Map.sprTowerPopupRing, new Rectangle(PosX, PosY, RingSize, RingSize), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupRing.Width, Map.sprTowerPopupRing.Height), SpriteEffects.None, 0f);

            g.Draw(Map.sprTowerPopupRing, new Rectangle(PosX, PosY, RingSize, RingSize), null, FinalColor, 0f, new Vector2(0, Map.sprTowerPopupRing.Height), SpriteEffects.FlipHorizontally, 0f);

            g.Draw(Map.sprTowerPopupRing, new Rectangle(PosX, PosY, RingSize, RingSize), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupRing.Width, 0), SpriteEffects.FlipVertically, 0f);

            g.Draw(Map.sprTowerPopupRing, new Rectangle(PosX, PosY, RingSize, RingSize), null, FinalColor, 0f, new Vector2(0, 0), SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically, 0f);

            g.Draw(Map.sprTowerPopupBackground, new Rectangle(PosX, PosY, Size, Size), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupBackground.Width / 2, Map.sprTowerPopupBackground.Height / 2), SpriteEffects.None, 0f);

            switch (Map.TerrainHolder.ListTerrainType[TerrainTypeIndex])
            {
                case TerrainSorcererStreet.EastTower:
                    g.Draw(Map.sprTowerPopupEast, new Rectangle(PosX, PosY, Size, Size), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupEast.Width / 2, Map.sprTowerPopupEast.Height / 2), SpriteEffects.None, 0f);
                    break;

                case TerrainSorcererStreet.WestTower:
                    g.Draw(Map.sprTowerPopupWest, new Rectangle(PosX, PosY, Size, Size), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupWest.Width / 2, Map.sprTowerPopupWest.Height / 2), SpriteEffects.None, 0f);
                    break;

                case TerrainSorcererStreet.SouthTower:
                    g.Draw(Map.sprTowerPopupSouth, new Rectangle(PosX, PosY, Size, Size), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupSouth.Width / 2, Map.sprTowerPopupSouth.Height / 2), SpriteEffects.None, 0f);
                    break;

                case TerrainSorcererStreet.NorthTower:
                    g.Draw(Map.sprTowerPopupNorth, new Rectangle(PosX, PosY, Size, Size), null, FinalColor, 0f, new Vector2(Map.sprTowerPopupNorth.Width / 2, Map.sprTowerPopupNorth.Height / 2), SpriteEffects.None, 0f);
                    break;
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }
    }
}
