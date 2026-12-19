using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCastlePhase : ActionPanelSorcererStreet
    {
        public const string CastleReached = "Castle Reached";
        private const string PanelName = "CastlePhase";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private int MovementRemaining;

        private CheckpointAnimation LapIntro;
        private bool LapRewardAnnounced;

        private int BasicBonus;
        private int TerritoryBonus;
        private int SymbolBonus;
        private int Fluctuation;
        private int Total;


        public ActionPanelCastlePhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelCastlePhase(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.MovementRemaining = MovementRemaining;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public static int GetLapBonus(SorcererStreetMap Map, Player Player, int Lap, out int BasicBonus, out int TerritoryBonus, out int SymbolBonus)
        {
            BasicBonus = Map.MagicGainPerLap + Map.MagicGainPerLap / 10 * (Lap - 1);
            int NumberOfLandPossessed = 0;
            foreach (byte LandCountForElement in Map.DicTeam[Player.TeamIndex].DicCreatureCountByElementType.Values)
            {
                NumberOfLandPossessed += LandCountForElement;
            }

            TerritoryBonus = NumberOfLandPossessed * 20;
            SymbolBonus = Map.SymbolEconomy.GetLapBonus(Player);
            float Multiplier = Player.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CastleValueMultiplier;

            return Convert.ToInt32(Math.Truncate((BasicBonus + TerritoryBonus + SymbolBonus) * Multiplier));
        }

        public override void OnSelect()
        {
            ++ActivePlayer.CompletedLaps;
            Map.UpdateTotalMagic();
            Total = GetLapBonus(Map, ActivePlayer, ActivePlayer.CompletedLaps, out BasicBonus, out TerritoryBonus, out SymbolBonus);
            Fluctuation = 0;
            ActivePlayer.Gold += Total;
            Map.ActivateLapBonusEnchants(ActivePlayer, Total);
            ActivePlayer.ListPassedCheckpoint.Clear();
            Map.UpdateTotalMagic();

            foreach (TerrainSorcererStreet OccupiedTerritory in Map.ListSummonedCreature)
            {
                if (!OccupiedTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LapRegenerationLimit
                    && OccupiedTerritory.PlayerOwner == ActivePlayer)
                {
                    OccupiedTerritory.DefendingCreature.CurrentHP = Math.Min(OccupiedTerritory.DefendingCreature.MaxHP, (int)(OccupiedTerritory.DefendingCreature.CurrentHP + OccupiedTerritory.DefendingCreature.MaxHP * 0.10f));
                }
            }

            LapIntro = new CheckpointAnimation(Map, "Castle Lap Complete");
            LapRewardAnnounced = CastleTerrain.CompleteCastleArrival(Map, ActivePlayer, true);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            LapIntro.Update(gameTime);
            bool Confirmed = InputHelper.InputConfirmPressed();
            if (!LapRewardAnnounced && (!LapIntro.IsIntro || Confirmed))
            {
                SorcererStreetAudio.PlayCastlePass(Map, true, false);
                LapRewardAnnounced = true;
            }

            if (Confirmed)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
            }

            if (Confirmed || LapIntro.PopupSeconds >= 4)
            {
                LapIntro.Unload();
                RemoveFromPanelList(this);
                if (MovementRemaining <= 0)
                {
                    AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, true));
                    AddToPanelListAndSelect(new ActionPanelAllTerritoryAvailalblePopup(Map, ActivePlayerIndex));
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
            return new ActionPanelCastlePhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawDiceHolder(g, new Vector2(Constants.Width / 8, Constants.Height / 4), MovementRemaining);

            if (LapIntro.IsIntro)
            {
                Color BannerColor = Color.White * (LapIntro.IntroAlpha / 255f);
                g.DrawStringCentered(Map.fntMenuText, "Lap " + ActivePlayer.CompletedLaps + " Complete", new Vector2(Constants.Width / 2f, Constants.Height / 2f), BannerColor);
            }
            else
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

                g.DrawStringMiddleAligned(Map.fntMenuText, "Lap #" + ActivePlayer.CompletedLaps + " Bonus", new Vector2(Constants.Width / 2, CurrentY), SorcererStreetMap.TextColor);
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
                CurrentY += (int)(35 * Ratio);
                g.DrawLine(GameScreen.sprPixel, new Vector2(CurrentX, CurrentY), new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(5 * Ratio);
                g.DrawString(Map.fntMenuText, "Total", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, Total + "G", new Vector2((int)(CurrentX + BoxWidth - 60 * Ratio), CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(60 * Ratio);

                g.DrawString(Map.fntMenuText, ActivePlayer.Name + "'s creatures", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
                CurrentY += (int)(30 * Ratio);
                g.DrawString(Map.fntMenuText, "recovered 10% of MHP.", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);

                MenuHelper.DrawConfirmIcon(g, new Vector2((int)(InfoBoxX + BoxWidth - 40 * Ratio), (int)(InfoBoxY + BoxHeight - 50 * Ratio)));
            }
        }
    }
}
