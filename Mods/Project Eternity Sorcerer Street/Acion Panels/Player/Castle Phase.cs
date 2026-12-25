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
        private const int LapRecoveryPercent = 20;
        private const float BonusLineHeight = 36;
        private const float LapLightSquaresTowardCamera = 4;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private int MovementRemaining;

        private CheckpointAnimation LapIntro;
        private bool LapRewardAnnounced;
        private TerrainSorcererStreet CastleTerritory;
        private double BonusWindowSeconds;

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
            Fluctuation = Total - BasicBonus - TerritoryBonus - SymbolBonus;
            ActivePlayer.Gold += Total;
            Map.ActivateLapBonusEnchants(ActivePlayer, Total);
            Map.ActivateLapBonusCreatures(ActivePlayer);
            ActivePlayer.ListPassedCheckpoint.Clear();
            Map.UpdateTotalMagic();

            foreach (TerrainSorcererStreet OccupiedTerritory in Map.ListSummonedCreature)
            {
                if (!OccupiedTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LapRegenerationLimit
                    && OccupiedTerritory.PlayerOwner == ActivePlayer)
                {
                    CreatureCard RecoveringCreature = OccupiedTerritory.DefendingCreature;
                    RecoveringCreature.CurrentHP = Math.Min(RecoveringCreature.MaxHP, RecoveringCreature.CurrentHP + RecoveringCreature.MaxHP * LapRecoveryPercent / 100);
                }
            }

            Map.EndCreaturesFatigue(ActivePlayer);
            LapIntro = new CheckpointAnimation(Map, CastleTerrain.LapAnimationName);
            CastleTerritory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            Map.LandEffects.StartEffect(CastleTerritory, LandEffectHelper.CastleLapAsset, LapLightSquaresTowardCamera);
            LapRewardAnnounced = CastleTerrain.CompleteCastleArrival(Map, ActivePlayer, true);
        }

        private bool IsBonusWindowShown()
        {
            return !LapIntro.IsIntro && !Map.LandEffects.HasEffect(CastleTerritory);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            LapIntro.Update(gameTime);
            bool Confirmed = InputHelper.InputConfirmPressed();
            bool ShowsBonusWindow = IsBonusWindowShown();
            if (ShowsBonusWindow)
            {
                BonusWindowSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            }

            if (!LapRewardAnnounced && (ShowsBonusWindow || Confirmed))
            {
                SorcererStreetAudio.PlayCastlePass(Map, true, false);
                LapRewardAnnounced = true;
            }

            if (Confirmed)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
            }

            if (Confirmed || BonusWindowSeconds >= 4)
            {
                LapIntro.Unload();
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
            return new ActionPanelCastlePhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawDiceHolder(g, new Vector2(Constants.Width / 8, Constants.Height / 4), MovementRemaining);

            if (IsBonusWindowShown())
            {
                DrawLapBonusWindow(g);
            }
        }

        private void DrawLapBonusWindow(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float LabelX = 370 * Ratio;
            float ValueX = 910 * Ratio;

            MenuHelper.DrawNamedBox(g, "Information", new Vector2(330 * Ratio, 141 * Ratio), (int)(620 * Ratio), (int)(437 * Ratio));
            g.DrawStringCentered(Map.fntMenuText, "Lap #" + ActivePlayer.CompletedLaps + " Bonus", new Vector2(640 * Ratio, 185 * Ratio), Color.White);

            DrawBonusLine(g, "Basic Bonus", BasicBonus, LabelX, ValueX, 201 * Ratio);
            DrawBonusLine(g, "Territory Bonus", TerritoryBonus, LabelX, ValueX, (201 + BonusLineHeight) * Ratio);
            DrawBonusLine(g, "Symbol Bonus", SymbolBonus, LabelX, ValueX, (201 + BonusLineHeight * 2) * Ratio);
            DrawBonusLine(g, "Fluctuation", Fluctuation, LabelX, ValueX, (201 + BonusLineHeight * 3) * Ratio);

            g.Draw(GameScreen.sprPixel, new Rectangle((int)LabelX, (int)(347 * Ratio), (int)(540 * Ratio), Math.Max(1, (int)(3 * Ratio))), Color.FromNonPremultiplied(170, 170, 170, 255));
            DrawBonusLine(g, "Total", Total, LabelX, ValueX, 354 * Ratio);

            g.DrawString(Map.fntMenuText, ActivePlayer.Name + "'s creatures", new Vector2(LabelX, 417 * Ratio), Color.White);
            g.DrawString(Map.fntMenuText, "recovered " + LapRecoveryPercent + "% of MHP.", new Vector2(LabelX, (417 + BonusLineHeight) * Ratio), Color.White);

            MenuHelper.DrawConfirmIcon(g, new Vector2((int)(910 * Ratio), (int)(528 * Ratio)));
        }

        private void DrawBonusLine(CustomSpriteBatch g, string Label, int Value, float LabelX, float ValueX, float Y)
        {
            g.DrawString(Map.fntMenuText, Label, new Vector2(LabelX, Y), Color.White);
            g.DrawStringRightAligned(Map.fntMenuText, Value + "G", new Vector2(ValueX, Y), Color.White);
        }
    }
}
