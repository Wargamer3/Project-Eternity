using System;
using System.Globalization;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMatchAnalysisPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "MatchAnalysisPhase";
        private const int ShownRoundCount = 100;
        private const int HighestShownRound = 999;
        private const int HighestShownTotalMagic = 999999;
        private const int GraphLeft = 320;
        private const int GraphRight = 1070;
        private const int GraphTop = 169;
        private const int GraphBottom = 445;
        private const int GraphWidth = 720;
        private const int GraphHeight = 256;
        private const int LegendColumnWidth = 476;
        private const int LegendRowHeight = 36;

        private static readonly Color GoalLineColor = Color.FromNonPremultiplied(68, 255, 255, 255);

        private Player Winner;
        private DateTime MatchEndTime;
        private bool ShowAnalysisWindow;
        private bool CanShowGraph;
        private int FirstShownRound;
        private int RoundAxisMaximum;
        private int RoundAxisStep;
        private int MagicAxisMaximum;
        private int MagicAxisStep;

        public ActionPanelMatchAnalysisPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMatchAnalysisPhase(SorcererStreetMap Map, Player Winner, DateTime MatchEndTime)
            : base(PanelName, Map, false)
        {
            this.Winner = Winner;
            this.MatchEndTime = MatchEndTime;
        }

        public override void OnSelect()
        {
            ShowAnalysisWindow = true;
            SetGraphAxes();
            SorcererStreetAudio.PlayMatchEnd(Map, Winner);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (InputHelper.InputRButtonPressed())
            {
                ShowAnalysisWindow = !ShowAnalysisWindow;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RemoveFromPanelList(this);
            }
        }

        private List<Player> GetGraphPlayers()
        {
            List<Player> ListGraphPlayer = new List<Player>();
            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                if (BoardPlayer.TeamIndex >= 0)
                {
                    ListGraphPlayer.Add(BoardPlayer);
                }
            }

            return ListGraphPlayer;
        }

        private void SetGraphAxes()
        {
            CanShowGraph = Map.GameTurn <= HighestShownRound;
            FirstShownRound = Math.Max(0, Map.GameTurn - ShownRoundCount);

            int HighestTotalMagic = 0;
            foreach (Player GraphPlayer in GetGraphPlayers())
            {
                Team GraphTeam = Map.DicTeam[GraphPlayer.TeamIndex];
                if (GraphTeam.TotalMagic > HighestShownTotalMagic)
                {
                    CanShowGraph = false;
                }

                for (int R = FirstShownRound; R <= Map.GameTurn; ++R)
                {
                    HighestTotalMagic = Math.Max(HighestTotalMagic, GraphTeam.ListTotalMagicByRound[R]);
                }
            }

            HighestTotalMagic = Math.Max(Math.Min(HighestTotalMagic, HighestShownTotalMagic), Map.MagicGoal);
            SetRoundAxis(Map.GameTurn - FirstShownRound);
            SetMagicAxis(HighestTotalMagic);
        }

        private void SetRoundAxis(int ShownRounds)
        {
            if (ShownRounds <= 1)
            {
                RoundAxisMaximum = 1;
                RoundAxisStep = 1;
            }
            else if (ShownRounds <= 5)
            {
                RoundAxisMaximum = ShownRounds;
                RoundAxisStep = 1;
            }
            else
            {
                SetAxisFromLeadingValue(ShownRounds, out RoundAxisMaximum, out RoundAxisStep);
            }
        }

        private void SetMagicAxis(int HighestTotalMagic)
        {
            int Magnitude = 10;
            if (HighestTotalMagic > 100000)
            {
                Magnitude = 10000;
            }
            else if (HighestTotalMagic > 10000)
            {
                Magnitude = 1000;
            }
            else if (HighestTotalMagic > 1000)
            {
                Magnitude = 100;
            }

            int LeadingValue = HighestTotalMagic / Magnitude % 100 + 1;
            if (LeadingValue == 1)
            {
                LeadingValue = 100;
            }

            if (LeadingValue <= 5)
            {
                MagicAxisMaximum = LeadingValue;
                MagicAxisStep = 1;
            }
            else
            {
                SetAxisFromLeadingValue(LeadingValue, out MagicAxisMaximum, out MagicAxisStep);
            }

            MagicAxisMaximum *= Magnitude;
            MagicAxisStep *= Magnitude;
        }

        private static void SetAxisFromLeadingValue(int LeadingValue, out int AxisMaximum, out int AxisStep)
        {
            if (LeadingValue <= 6)
            {
                AxisMaximum = 6;
                AxisStep = 2;
            }
            else if (LeadingValue <= 8)
            {
                AxisMaximum = 8;
                AxisStep = 2;
            }
            else if (LeadingValue <= 10)
            {
                AxisMaximum = 10;
                AxisStep = 2;
            }
            else if (LeadingValue <= 25)
            {
                AxisMaximum = (LeadingValue + 4) / 5 * 5;
                AxisStep = 5;
            }
            else if (LeadingValue <= 30)
            {
                AxisMaximum = 30;
                AxisStep = 10;
            }
            else if (LeadingValue <= 50)
            {
                AxisMaximum = (LeadingValue + 9) / 10 * 10;
                AxisStep = 10;
            }
            else if (LeadingValue <= 60)
            {
                AxisMaximum = 60;
                AxisStep = 20;
            }
            else if (LeadingValue <= 80)
            {
                AxisMaximum = 80;
                AxisStep = 20;
            }
            else
            {
                AxisMaximum = 100;
                AxisStep = 20;
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            Winner = Map.ListPlayer[BR.ReadInt32()];
            MatchEndTime = new DateTime(BR.ReadInt64());
            ShowAnalysisWindow = BR.ReadBoolean();
            SetGraphAxes();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(Map.ListPlayer.IndexOf(Winner));
            BW.AppendInt64(MatchEndTime.Ticks);
            BW.AppendBoolean(ShowAnalysisWindow);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMatchAnalysisPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            MenuHelper.DrawInfoBand(g, (int)(36 * Ratio), (int)(62 * Ratio));
            float TopTextY = 51 * Ratio;
            g.DrawString(Map.fntMenuText, "Game Analysis", new Vector2(115 * Ratio, TopTextY), Color.White);
            g.DrawString(Map.fntMenuText, "Round:", new Vector2(650 * Ratio, TopTextY), Color.White);
            g.DrawStringRightAligned(Map.fntMenuText, Map.GameTurn.ToString(), new Vector2(780 * Ratio, TopTextY), Color.White);
            g.DrawStringRightAligned(Map.fntMenuText, MatchEndTime.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture), new Vector2(960 * Ratio, TopTextY), Color.White);
            string MatchTimeRange = Map.MatchStartTime.ToString("HH:mm", CultureInfo.InvariantCulture) + " - " + MatchEndTime.ToString("HH:mm", CultureInfo.InvariantCulture);
            g.DrawStringRightAligned(Map.fntMenuText, MatchTimeRange, new Vector2(1165 * Ratio, TopTextY), Color.White);

            if (ShowAnalysisWindow)
            {
                MenuHelper.DrawNamedBox(g, "Gain Transition", new Vector2(107 * Ratio, 123 * Ratio), (int)(1066 * Ratio), (int)(494 * Ratio));
                if (CanShowGraph)
                {
                    DrawGraph(g, Ratio);
                }
                else
                {
                    g.DrawStringCentered(Map.fntMenuText, "Display range exceeded.\nUnable to display graph.", new Vector2(639 * Ratio, 300 * Ratio), Color.White);
                }

                DrawLegend(g, Ratio);
            }

            MenuHelper.DrawInfoBand(g, (int)(622 * Ratio), (int)(62 * Ratio));
            float BottomTextY = 637 * Ratio;
            float HintX = MenuHelper.DrawButtonHintRightAligned(g, Map.fntMenuText, MenuHelper.ButtonHints.Confirm, "End", 1165 * Ratio, BottomTextY);
            MenuHelper.DrawButtonHintRightAligned(g, Map.fntMenuText, MenuHelper.ButtonHints.Option, "Toggle Info", HintX - 20 * Ratio, BottomTextY);
        }

        private void DrawGraph(CustomSpriteBatch g, float Ratio)
        {
            int LineWidth = Math.Max(1, (int)Ratio);
            float LabelHeight = Map.fntMenuText.LineSpacing;

            g.DrawLine(GameScreen.sprPixel, new Vector2(GraphLeft * Ratio, GraphTop * Ratio), new Vector2(GraphLeft * Ratio, GraphBottom * Ratio), Color.White, LineWidth);
            g.DrawLine(GameScreen.sprPixel, new Vector2(GraphLeft * Ratio, GraphBottom * Ratio), new Vector2(GraphRight * Ratio, GraphBottom * Ratio), Color.White, LineWidth);

            for (int R = 0; R <= RoundAxisMaximum; R += RoundAxisStep)
            {
                int LineX = GraphLeft + R * GraphWidth / RoundAxisMaximum;
                g.DrawLine(GameScreen.sprPixel, new Vector2(LineX * Ratio, GraphTop * Ratio), new Vector2(LineX * Ratio, (GraphBottom - 1) * Ratio), Color.White, LineWidth);
                g.DrawStringMiddleAligned(Map.fntMenuText, (FirstShownRound + R) + "R", new Vector2(LineX * Ratio, (GraphBottom + 6) * Ratio), Color.White);
            }

            for (int M = 0; M <= MagicAxisMaximum; M += MagicAxisStep)
            {
                int LineY = GraphBottom - M * GraphHeight / MagicAxisMaximum;
                g.DrawLine(GameScreen.sprPixel, new Vector2((GraphLeft + 1) * Ratio, LineY * Ratio), new Vector2(GraphRight * Ratio, LineY * Ratio), Color.White, LineWidth);
                g.DrawStringRightAligned(Map.fntMenuText, M + "G", new Vector2((GraphLeft - 6) * Ratio, LineY * Ratio - LabelHeight / 2), Color.White);
            }

            if (Map.MagicGoal <= MagicAxisMaximum)
            {
                int GoalY = GraphBottom - Map.MagicGoal * GraphHeight / MagicAxisMaximum;
                g.DrawLine(GameScreen.sprPixel, new Vector2((GraphLeft + 1) * Ratio, GoalY * Ratio), new Vector2(GraphRight * Ratio, GoalY * Ratio), GoalLineColor, LineWidth);
            }

            int ShownRounds = Map.GameTurn - FirstShownRound;
            foreach (Player GraphPlayer in GetGraphPlayers())
            {
                List<int> ListTotalMagicByRound = Map.DicTeam[GraphPlayer.TeamIndex].ListTotalMagicByRound;
                Vector2 PreviousPoint = GetGraphPoint(0, ListTotalMagicByRound[FirstShownRound], Ratio);
                for (int R = 1; R <= ShownRounds; ++R)
                {
                    Vector2 NextPoint = GetGraphPoint(R, ListTotalMagicByRound[FirstShownRound + R], Ratio);
                    g.DrawLine(GameScreen.sprPixel, PreviousPoint, NextPoint, GraphPlayer.Color, LineWidth);
                    PreviousPoint = NextPoint;
                }
            }
        }

        private Vector2 GetGraphPoint(int ShownRound, int TotalMagic, float Ratio)
        {
            int ShownTotalMagic = Math.Max(0, Math.Min(TotalMagic, HighestShownTotalMagic));
            int PointX = GraphLeft + ShownRound * GraphWidth / RoundAxisMaximum;
            int PointY = GraphBottom - ShownTotalMagic * GraphHeight / MagicAxisMaximum;

            return new Vector2(PointX * Ratio, PointY * Ratio);
        }

        private void DrawLegend(CustomSpriteBatch g, float Ratio)
        {
            List<Player> ListGraphPlayer = GetGraphPlayers();
            int BadgeSize = (int)(32 * Ratio);
            for (int P = 0; P < ListGraphPlayer.Count; ++P)
            {
                Player GraphPlayer = ListGraphPlayer[P];
                float RowX = (107 + LegendColumnWidth * (P % 2)) * Ratio;
                float RowY = (123 + 385 + LegendRowHeight * (P / 2)) * Ratio;

                g.Draw(Map.sprPlayerBackground, new Rectangle((int)(RowX + 75 * Ratio), (int)RowY, BadgeSize, BadgeSize), GraphPlayer.Color);
                g.DrawStringCentered(Map.fntMenuText, Map.DicTeam[GraphPlayer.TeamIndex].Rank.ToString(), new Vector2(RowX + 75 * Ratio + BadgeSize / 2, RowY + BadgeSize / 2), Color.White);
                g.DrawString(Map.fntMenuText, GraphPlayer.Name, new Vector2(RowX + 106 * Ratio, RowY), Color.White);
            }
        }
    }
}
