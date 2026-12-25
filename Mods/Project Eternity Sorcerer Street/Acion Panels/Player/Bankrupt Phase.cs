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
    public class ActionPanelBankruptPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "BankruptPhase";
        private const string DepartureAnimation = "Sorcerer Street/Warp Departure";
        private const string ArrivalAnimation = "Sorcerer Street/Warp Arrival";
        private const double MessageSeconds = 3;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private bool ExhaustionEventStarted;
        private bool CastleReturnStarted;
        private bool RestartedAtCastle;

        private SystemMessage ShownMessage;
        private double MessageElapsedSeconds;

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
            SystemMessage ExhaustedMessage = new SystemMessage();
            ExhaustedMessage.AddLine("Insufficient magic and nothing");
            ExhaustedMessage.AddLine("left to give up");
            ShowMessage(ExhaustedMessage);
        }

        private void ShowMessage(SystemMessage NewMessage)
        {
            ShownMessage = NewMessage;
            MessageElapsedSeconds = 0;
        }

        private void StartCastleReturn()
        {
            CastleReturnStarted = true;
            TerrainSorcererStreet Castle = CastleTerrain.FindStartingTerrain(Map);
            Vector3 CastlePosition = Map.GetFinalPosition(Castle.WorldPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
            if (Map.Content != null && !Map.IsServer && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                AddToPanelListAndSelect(new ActionPanelTransportAnimation(Map, ActivePlayerIndex, CastlePosition, DirectionNone, DepartureAnimation, ArrivalAnimation));
                return;
            }

            ActivePlayer.GamePiece.Direction = DirectionNone;
            ActivePlayer.GamePiece.SetPosition(CastlePosition);
        }

        private void RestartAtCastle()
        {
            ActivePlayer.Enchant = null;
            ActivePlayer.ClearAbilities();

            int BasicBonus;
            int TerritoryBonus;
            int SymbolBonus;
            int LapBonus = ActionPanelCastlePhase.GetLapBonus(Map, ActivePlayer, ActivePlayer.CompletedLaps + 1, out BasicBonus, out TerritoryBonus, out SymbolBonus);

            ActivePlayer.Gold = LapBonus + LapBonus / 2;
            ActivePlayer.ListPassedCheckpoint.Clear();
            Map.UpdateTotalMagic();
            RestartedAtCastle = true;

            SystemMessage RecoveryMessage = new SystemMessage();
            RecoveryMessage.AddLine("Managed to recover " + ActivePlayer.Gold + "G");
            ShowMessage(RecoveryMessage);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ShownMessage != null)
            {
                UpdateMessage(gameTime);
                return;
            }

            if (!ExhaustionEventStarted)
            {
                ExhaustionEventStarted = true;
                Map.UpdateMapEvent(SorcererStreetMap.EventTypePlayerExhausted, 0);
                return;
            }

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

            Map.EndPlayerPhase();
        }

        private void UpdateMessage(GameTime gameTime)
        {
            MessageElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ShownMessage = null;
            }
            else if (MessageElapsedSeconds >= MessageSeconds)
            {
                ShownMessage = null;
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
            if (ShownMessage != null)
            {
                ShownMessage.Draw(g, Map.fntMenuText);
            }
        }
    }
}
