using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The player taking the turn has negative magic and nothing left to give up.
    /// When the panel opens, it runs the map's Player Exhausted event, which can show a dialogue over it.
    /// Its update then warps the player back to the castle, removes the curse and abilities,
    /// sets the magic to one and a half times the bonus of the lap in progress, replacing the negative amount, and ends the turn.
    /// </summary>
    public class ActionPanelBankruptPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "BankruptPhase";
        private const string DepartureAnimation = "Warp Departure";
        private const string ArrivalAnimation = "Warp Arrival";
        private const double BonusDisplayTime = 5;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private bool CastleReturnStarted;
        private bool RestartedAtCastle;

        private double BonusDisplayElapsed;

        private int BasicBonus;
        private int TerritoryBonus;
        private int SymbolBonus;
        private int Fluctuation;
        private int ExhaustionBonus;
        private int Total;

        public ActionPanelBankruptPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelBankruptPhase(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            SorcererStreetAudio.PlayMagicExhausted(Map);
            Map.UpdateMapEvent(SorcererStreetMap.EventTypePlayerExhausted, 0);
        }

        // Starts once the panels opened by the Player Exhausted event have closed.
        private void StartCastleReturn()
        {
            CastleReturnStarted = true;
            TerrainSorcererStreet Castle = CastleTerrain.FindCastle(Map);
            Vector3 CastlePosition = Map.GetFinalPosition(Castle.WorldPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
            if (Map.Content != null && !Map.IsServer && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                AddToPanelListAndSelect(new ActionPanelTransportAnimation(Map, ActivePlayerIndex, CastlePosition, DirectionNone, DepartureAnimation, ArrivalAnimation));
                return;
            }

            ActivePlayer.GamePiece.Direction = DirectionNone;
            ActivePlayer.GamePiece.SetPosition(CastlePosition);
        }

        // Runs once the player stands on the castle, after the warp when it plays: the player starts over with the exhaustion bonus.
        private void RestartAtCastle()
        {
            ActivePlayer.Enchant = null;
            ActivePlayer.ClearAbilities();

            int LapBonus = ActionPanelCastlePhase.GetLapBonus(Map, ActivePlayer, ActivePlayer.CompletedLaps + 1, out BasicBonus, out TerritoryBonus, out SymbolBonus);
            Fluctuation = 0;
            ExhaustionBonus = LapBonus / 2;
            Total = LapBonus + ExhaustionBonus;

            ActivePlayer.Gold = Total;
            ActivePlayer.ListPassedCheckpoint.Clear();
            Map.UpdateTotalMagic();
            RestartedAtCastle = true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!CastleReturnStarted)
            {
                StartCastleReturn();
                return;
            }

            if (!RestartedAtCastle)
            {
                RestartAtCastle();
                return;
            }

            BonusDisplayElapsed += gameTime.ElapsedGameTime.TotalSeconds;
            if (BonusDisplayElapsed >= BonusDisplayTime)
            {
                Map.EndPlayerPhase();
                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                Map.EndPlayerPhase();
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
            return new ActionPanelBankruptPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (RestartedAtCastle)
            {
                int BoxWidth = (int)(Constants.Width / 2);
                int BoxHeight = (int)(Constants.Height / 2);
                float InfoBoxX = Constants.Width / 2 - BoxWidth / 2;
                float InfoBoxY = Constants.Height / 4;

                float Ratio = Constants.Height / 720f;
                MenuHelper.DrawNamedBox(g, "Information", new Vector2(InfoBoxX, InfoBoxY), BoxWidth, BoxHeight);

                float CurrentX = (int)(InfoBoxX + 30 * Ratio);
                float CurrentY = InfoBoxY - 10;

                CurrentY += (int)(20 * Ratio);

                g.DrawStringMiddleAligned(Map.fntMenuText, "Out of mana, returning to castle", new Vector2(Constants.Width / 2, CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(20 * Ratio);

                g.DrawString(Map.fntMenuText, "Basic Bonus", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, BasicBonus + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(30 * Ratio);

                g.DrawString(Map.fntMenuText, "Territory Bonus", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, TerritoryBonus + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(30 * Ratio);

                g.DrawString(Map.fntMenuText, "Symbol Bonus", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, SymbolBonus + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(30 * Ratio);

                g.DrawString(Map.fntMenuText, "Fluctuation", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, Fluctuation + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(30 * Ratio);

                g.DrawString(Map.fntMenuText, "Exhaustion Bonus", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, ExhaustionBonus + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(35 * Ratio);
                g.DrawLine(GameScreen.sprPixel, new Vector2(CurrentX, CurrentY), new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(5 * Ratio);
                g.DrawString(Map.fntMenuText, "Total", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, Total + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(60 * Ratio);

                MenuHelper.DrawConfirmIcon(g, new Vector2((int)(InfoBoxX + BoxWidth - 40 * Ratio), (int)(InfoBoxY + BoxHeight - 50 * Ratio)));
            }
        }
    }
}
