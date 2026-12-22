using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Reads the logs kept in memory: the journal of a character, and the fights of the session.
    /// A fight is shown whole or for one combatant, either the results with every attack roll and damage die, or the decisions of the AI with the weight of each behavior.
    /// </summary>
    public sealed class ActionPanelViewLogs : ActionPanelLifeSimPlayer
    {
        public enum LogViews { Journal, Results, AIDecisions }

        private const string PanelName = "ViewLogs";
        const int Margin = 24;
        const int ChipSpacing = 16;
        const int DetailIndent = 4;
        // The spaces an outcome lies under the action that brought it about.
        const int CombatIndent = 4;

        // The character whose journal is shown and whose last fight is shown first.
        private readonly PlayerCharacter LoggedCharacter;
        private readonly List<FightRecord> ListFightRecord;
        private readonly List<FightLogLine> ListLine;
        // The tabs in the order they are drawn and cycled with Tab.
        private readonly List<LogViews> ListView;
        private readonly List<Rectangle> ListViewBounds;
        // The bounds of the filter choices as drawn: the whole fight first, then each combatant of the shown fight.
        private readonly List<Rectangle> ListFilterBounds;
        // The title and the footer, on as many lines as the pane of the player needs.
        private readonly List<string> ListTitleLine;
        private readonly List<string> ListFooterLine;
        private LogViews ShownView;
        // The shown fight in ListFightRecord, or -1 before the first fight.
        private int FightIndex;
        // The combatant whose part of the fight is shown, or null for the whole fight.
        private PlayerCharacter FilterCombatant;
        private int FirstShownLine;
        private int BodyTop;
        // What the lines were built from, so they are built again when the fight or the journal goes on, or when the pane changes.
        private Rectangle BuiltPane;
        private string BuiltTitle;
        private int BuiltEntryCount;
        private int BuiltDecisionCount;
        private string BuiltLastEntryText;
        private int BuiltJournalCount;
        private string BuiltLastJournalText;

        public ActionPanelViewLogs(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, PlayerCharacter LoggedCharacter, FightRecord ShownFight,
            PlayerCharacter FilterCombatant, LogViews ShownView)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.LoggedCharacter = LoggedCharacter;
            ListFightRecord = MapManager.Encounters.ListFightRecord;
            ListLine = new List<FightLogLine>();
            ListView = new List<LogViews>();
            ListView.Add(LogViews.Journal);
            ListView.Add(LogViews.Results);
            ListView.Add(LogViews.AIDecisions);
            ListViewBounds = new List<Rectangle>();
            ListFilterBounds = new List<Rectangle>();
            ListTitleLine = new List<string>();
            ListFooterLine = new List<string>();
            this.ShownView = ShownView;
            this.FilterCombatant = FilterCombatant;
            FightIndex = ListFightRecord.IndexOf(ShownFight);
            if (FightIndex < 0)
            {
                FightIndex = GetLastFightIndexOf(LoggedCharacter);
            }
        }

        public override string ToString()
        {
            return "Logs";
        }

        public override void OnSelect()
        {
            BuildLines();
            ShowLastLines();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.CancelPressed())
            {
                MapManager.sndCancel.Play();
                CancelPanel();
                Owner.EndKeys();
                return;
            }

            bool ShowsFight = GetShowsFight();
            if (Owner.KeyPressed(Keys.Tab))
            {
                ShowView(ListView[(ListView.IndexOf(ShownView) + 1) % ListView.Count]);
            }
            else if (ShowsFight && Owner.KeyPressed(Keys.PageUp) && FightIndex > 0)
            {
                ShowFight(FightIndex - 1);
            }
            else if (ShowsFight && Owner.KeyPressed(Keys.PageDown) && FightIndex < ListFightRecord.Count - 1)
            {
                ShowFight(FightIndex + 1);
            }
            else if (ShowsFight && ActiveInputManager.InputLeftPressed())
            {
                ShowFilter(GetFilterIndex(ListFightRecord[FightIndex]) - 1);
            }
            else if (ShowsFight && ActiveInputManager.InputRightPressed())
            {
                ShowFilter(GetFilterIndex(ListFightRecord[FightIndex]) + 1);
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                ScrollLines(-1);
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                ScrollLines(1);
            }
            else if (Owner.KeyPressed(Keys.Home))
            {
                FirstShownLine = 0;
            }
            else if (Owner.KeyPressed(Keys.End))
            {
                ShowLastLines();
            }
            else if (Owner.IsPaneClicked())
            {
                ClickAt(MouseHelper.MouseStateCurrent.X - Owner.Pane.X, MouseHelper.MouseStateCurrent.Y - Owner.Pane.Y);
            }

            if (Owner.IsMouseInPane())
            {
                ScrollLines(-MouseHelper.InputMouseWheelValue() / 40);
                Owner.EndWheel();
            }

            // A fight that starts while the logs are open is shown once it exists.
            if (FightIndex < 0 && ListFightRecord.Count > 0)
            {
                FightIndex = ListFightRecord.Count - 1;
                BuildLines();
            }

            if (BuiltPane != Owner.Pane)
            {
                BuildLines();
                ShowLastLines();
            }
            else if (HasNewContent())
            {
                bool FollowsEnd = FirstShownLine >= GetLastFirstLine();
                BuildLines();
                if (FollowsEnd)
                {
                    ShowLastLines();
                }
            }
            Owner.EndKeys();
        }

        private bool GetShowsFight()
        {
            return ShownView != LogViews.Journal && FightIndex >= 0;
        }

        // X and Y are in the pane, like the bounds.
        private void ClickAt(int X, int Y)
        {
            for (int V = 0; V < ListViewBounds.Count; V++)
            {
                if (ListViewBounds[V].Contains(X, Y))
                {
                    ShowView(ListView[V]);
                    return;
                }
            }

            for (int F = 0; F < ListFilterBounds.Count; F++)
            {
                if (ListFilterBounds[F].Contains(X, Y))
                {
                    ShowFilter(F);
                    return;
                }
            }
        }

        private int GetLastFightIndexOf(PlayerCharacter Combatant)
        {
            for (int F = ListFightRecord.Count - 1; F >= 0; F--)
            {
                if (ListFightRecord[F].ListCombatant.Contains(Combatant))
                {
                    return F;
                }
            }

            return ListFightRecord.Count - 1;
        }

        private void ShowFight(int NewFightIndex)
        {
            FightIndex = NewFightIndex;
            if (FilterCombatant != null && !ListFightRecord[FightIndex].ListCombatant.Contains(FilterCombatant))
            {
                FilterCombatant = null;
            }
            BuildLines();
            ShowLastLines();
            MapManager.sndSelection.Play();
        }

        private void ShowView(LogViews NewView)
        {
            ShownView = NewView;
            BuildLines();
            ShowLastLines();
            MapManager.sndSelection.Play();
        }

        // Index 0 is the whole fight, then one per combatant. The choice wraps around.
        private void ShowFilter(int FilterIndex)
        {
            FightRecord ShownFight = ListFightRecord[FightIndex];
            int FilterCount = ShownFight.ListCombatant.Count + 1;
            FilterIndex = (FilterIndex + FilterCount) % FilterCount;
            if (FilterIndex == 0)
            {
                FilterCombatant = null;
            }
            else
            {
                FilterCombatant = ShownFight.ListCombatant[FilterIndex - 1];
            }
            BuildLines();
            ShowLastLines();
            MapManager.sndSelection.Play();
        }

        private int GetFilterIndex(FightRecord ShownFight)
        {
            if (FilterCombatant == null)
            {
                return 0;
            }

            return ShownFight.ListCombatant.IndexOf(FilterCombatant) + 1;
        }

        private void ScrollLines(int LineCount)
        {
            FirstShownLine = MathHelper.Clamp(FirstShownLine + LineCount, 0, GetLastFirstLine());
        }

        private void ShowLastLines()
        {
            FirstShownLine = GetLastFirstLine();
        }

        private int GetLastFirstLine()
        {
            return Math.Max(0, ListLine.Count - GetShownLineCount());
        }

        private int GetShownLineCount()
        {
            int LineHeight = TextHelper.fntShadowFont.LineSpacing;
            return Math.Max(1, (GetFooterTop() - Margin + LineHeight - BodyTop) / LineHeight);
        }

        private int GetFooterTop()
        {
            return Owner.Pane.Height - Margin - ListFooterLine.Count * TextHelper.fntShadowFont.LineSpacing;
        }

        private bool HasNewContent()
        {
            if (GetTitle() != BuiltTitle)
            {
                return true;
            }

            if (ShownView == LogViews.Journal)
            {
                List<ActionLogHolder.ActionLog> ListLog = LoggedCharacter.Logs.ListLog;
                return ListLog.Count != BuiltJournalCount || (ListLog.Count > 0 && ListLog[ListLog.Count - 1].TextLogged != BuiltLastJournalText);
            }

            if (FightIndex < 0)
            {
                return false;
            }

            FightRecord ShownFight = ListFightRecord[FightIndex];
            if (ShownFight.ListEntry.Count != BuiltEntryCount || ShownFight.ListAIDecision.Count != BuiltDecisionCount)
            {
                return true;
            }

            return ShownFight.ListEntry.Count > 0 && ShownFight.ListEntry[ShownFight.ListEntry.Count - 1].Text != BuiltLastEntryText;
        }

        private void BuildLines()
        {
            ListLine.Clear();
            ListFilterBounds.Clear();
            BuiltPane = Owner.Pane;
            BuildTitleAndFooter();
            BuildViewBounds();
            if (ShownView == LogViews.Journal)
            {
                BuildJournalLines();
            }
            else if (FightIndex >= 0)
            {
                FightRecord ShownFight = ListFightRecord[FightIndex];
                BuildFilterBounds(ShownFight);
                BuiltEntryCount = ShownFight.ListEntry.Count;
                BuiltDecisionCount = ShownFight.ListAIDecision.Count;
                BuiltLastEntryText = null;
                if (ShownFight.ListEntry.Count > 0)
                {
                    BuiltLastEntryText = ShownFight.ListEntry[ShownFight.ListEntry.Count - 1].Text;
                }

                if (ShownView == LogViews.AIDecisions)
                {
                    BuildAIDecisionLines(ShownFight);
                }
                else
                {
                    BuildResultLines(ShownFight);
                }
            }
            else
            {
                ListLine.Add(new FightLogLine("No fight yet.", Color.Gray, false));
            }

            if (ListLine.Count == 0)
            {
                ListLine.Add(new FightLogLine("No entries.", Color.Gray, false));
            }
        }

        // The journal from its oldest entry, so the newest is at the bottom as in a fight.
        private void BuildJournalLines()
        {
            List<ActionLogHolder.ActionLog> ListLog = LoggedCharacter.Logs.ListLog;
            BuiltJournalCount = ListLog.Count;
            BuiltLastJournalText = null;
            if (ListLog.Count > 0)
            {
                BuiltLastJournalText = ListLog[ListLog.Count - 1].TextLogged;
            }

            foreach (ActionLogHolder.ActionLog ShownLog in ListLog)
            {
                string Time = ShownLog.TimeLogged.ToString("HH:mm:ss") + "  ";
                if (ShownLog.CombatLine == null)
                {
                    AddWrappedLine(Time + ShownLog.TextLogged, Color.White, 0);
                }
                else
                {
                    AddCombatLine(Time, ShownLog.CombatLine, ShownLog.Indent * CombatIndent);
                }
            }
        }

        private void BuildResultLines(FightRecord ShownFight)
        {
            int ShownRound = -1;
            foreach (FightRecordEntry ShownEntry in ShownFight.ListEntry)
            {
                if (FilterCombatant != null && !ShownEntry.ListInvolved.Contains(FilterCombatant))
                {
                    continue;
                }

                if (ShownEntry.Round != ShownRound)
                {
                    ShownRound = ShownEntry.Round;
                    AddRoundLine(ShownRound);
                }

                int EntryIndent = ShownEntry.Indent * CombatIndent;
                AddCombatLine(ShownEntry.TimeLogged.ToString("HH:mm:ss") + "  ", ShownEntry.Line, EntryIndent);
                foreach (string ShownDetail in ShownEntry.ListDetail)
                {
                    AddWrappedLine(ShownDetail, Color.LightGray, EntryIndent + DetailIndent);
                }
            }
        }

        private void BuildAIDecisionLines(FightRecord ShownFight)
        {
            int ShownRound = -1;
            foreach (FightAIDecisionRecord ShownDecision in ShownFight.ListAIDecision)
            {
                if (FilterCombatant != null && ShownDecision.Decider != FilterCombatant)
                {
                    continue;
                }

                if (ShownDecision.Round != ShownRound)
                {
                    ShownRound = ShownDecision.Round;
                    AddRoundLine(ShownRound);
                }

                AIDecisionTrace Decision = ShownDecision.Decision;
                string Chosen = "nothing, the turn ends";
                if (Decision != null && Decision.ChosenBehaviorName.Length > 0)
                {
                    Chosen = Decision.ChosenBehaviorName;
                }
                AddWrappedLine(ShownDecision.TimeLogged.ToString("HH:mm:ss") + "  " + ShownFight.GetCombatantName(ShownDecision.Decider) + ", " + ShownDecision.ActionsLeft + " actions left: chose " + Chosen, Color.White, 0);
                if (Decision == null)
                {
                    continue;
                }

                if (Decision.Outcome.Length > 0)
                {
                    AddWrappedLine(Decision.Outcome, Color.LightGray, DetailIndent);
                }
                foreach (AIBehaviorEvaluation ConsideredBehavior in Decision.ListBehaviorEvaluation)
                {
                    AddWrappedLine(DescribeAIEvaluation(ConsideredBehavior), GetAIEvaluationColor(ConsideredBehavior), DetailIndent);
                }
                if (ShownDecision.ListPlannedStep.Count > 0)
                {
                    AddWrappedLine("Plan: " + string.Join(", ", ShownDecision.ListPlannedStep), Color.LightGray, DetailIndent);
                }
            }
        }

        private static string DescribeAIEvaluation(AIBehaviorEvaluation ConsideredBehavior)
        {
            string Text = ConsideredBehavior.BehaviorName + ": ";
            if (!ConsideredBehavior.WasEvaluated)
            {
                Text += "not evaluated";
            }
            else
            {
                Text += "weight " + ConsideredBehavior.FinalWeight + " (base " + ConsideredBehavior.BaseWeight + ", personality " + ConsideredBehavior.PersonalityDelta + "), urgency " + ConsideredBehavior.Urgency;
            }

            if (ConsideredBehavior.SuppressionReason.Length > 0)
            {
                Text += ", " + ConsideredBehavior.SuppressionReason;
            }
            if (ConsideredBehavior.Selected)
            {
                Text += "  <- chosen";
            }
            else if (ConsideredBehavior.InSelectionTieSet)
            {
                Text += "  (tied with the chosen one)";
            }
            return Text;
        }

        private static Color GetAIEvaluationColor(AIBehaviorEvaluation ConsideredBehavior)
        {
            if (ConsideredBehavior.Selected)
            {
                return Color.Yellow;
            }
            if (!ConsideredBehavior.WasEvaluated || ConsideredBehavior.FinalWeight <= 0)
            {
                return Color.Gray;
            }

            return Color.LightGray;
        }

        // The title of a round, under a rule that separates it from the previous round.
        private void AddRoundLine(int Round)
        {
            if (ListLine.Count > 0)
            {
                ListLine.Add(new FightLogLine("", Color.Gold, true));
            }

            ListLine.Add(new FightLogLine("Round " + Round, Color.Gold, false));
        }

        // A line of a fight after its time, its combatants colored as allies or foes of the character whose logs these are, Indent spaces in.
        private void AddCombatLine(string Time, CombatLogLine Line, int Indent)
        {
            List<FightLogSegment> ListSegment = new List<FightLogSegment>();
            ListSegment.Add(new FightLogSegment(Time + new string(' ', Indent), Color.White));
            foreach (CombatLogPart ShownPart in Line.ListPart)
            {
                ListSegment.Add(new FightLogSegment(ShownPart.Text, ShownPart.GetColor(LoggedCharacter.Combat.Side)));
            }

            AddWrappedLine(ListSegment, Indent);
        }

        private void AddWrappedLine(string Text, Color TextColor, int Indent)
        {
            List<FightLogSegment> ListSegment = new List<FightLogSegment>();
            ListSegment.Add(new FightLogSegment(new string(' ', Indent) + Text, TextColor));
            AddWrappedLine(ListSegment, Indent);
        }

        // Splits the colored text at spaces so each line fits the pane, the following lines Indent spaces and one more step in.
        private void AddWrappedLine(List<FightLogSegment> ListSegment, int Indent)
        {
            float MaxWidth = Owner.Pane.Width - Margin * 2;
            string Prefix = new string(' ', Indent + 2);
            List<FightLogSegment> ListLineSegment = new List<FightLogSegment>();
            float LineWidth = 0f;
            bool LineHasWord = false;
            foreach (FightLogSegment SourceSegment in ListSegment)
            {
                string[] ArrayWord = SourceSegment.Text.Split(' ');
                for (int W = 0; W < ArrayWord.Length; W++)
                {
                    // Every word but the first of a run keeps the space before it.
                    string Word = ArrayWord[W];
                    if (W > 0)
                    {
                        Word = " " + Word;
                    }

                    float WordWidth = TextHelper.fntShadowFont.MeasureString(Word).X;
                    if (LineHasWord && ArrayWord[W].Length > 0 && LineWidth + WordWidth > MaxWidth)
                    {
                        ListLine.Add(new FightLogLine(ListLineSegment));
                        ListLineSegment = new List<FightLogSegment>();
                        AppendSegment(ListLineSegment, Prefix, SourceSegment.TextColor);
                        Word = Word.TrimStart();
                        LineWidth = TextHelper.fntShadowFont.MeasureString(Prefix + Word).X;
                    }
                    else
                    {
                        LineWidth += WordWidth;
                    }

                    AppendSegment(ListLineSegment, Word, SourceSegment.TextColor);
                    if (Word.Trim().Length > 0)
                    {
                        LineHasWord = true;
                    }
                }
            }

            ListLine.Add(new FightLogLine(ListLineSegment));
        }

        // Adds the text to the last run when it has the same color.
        private static void AppendSegment(List<FightLogSegment> ListLineSegment, string Text, Color TextColor)
        {
            if (ListLineSegment.Count > 0 && ListLineSegment[ListLineSegment.Count - 1].TextColor == TextColor)
            {
                FightLogSegment LastSegment = ListLineSegment[ListLineSegment.Count - 1];
                ListLineSegment[ListLineSegment.Count - 1] = new FightLogSegment(LastSegment.Text + Text, TextColor);
                return;
            }

            ListLineSegment.Add(new FightLogSegment(Text, TextColor));
        }

        private string GetTitle()
        {
            if (ShownView == LogViews.Journal)
            {
                return LoggedCharacter.Name + "'s journal";
            }

            if (FightIndex < 0)
            {
                return "Fights";
            }

            return ListFightRecord[FightIndex].GetTitle();
        }

        private string GetFightCountText()
        {
            return (FightIndex + 1) + " of " + ListFightRecord.Count + "   PgUp/PgDn other fight";
        }

        // The title of a fight leaves the right side of the pane to the fight count.
        private void BuildTitleAndFooter()
        {
            int TextWidth = Owner.Pane.Width - Margin * 2;
            int TitleWidth = TextWidth;
            string Footer = "Tab: next tab.  Up/Down, wheel, Home/End scroll.  Escape returns.";
            if (GetShowsFight())
            {
                TitleWidth -= Convert.ToInt32(TextHelper.fntShadowFont.MeasureString(GetFightCountText()).X) + ChipSpacing;
                Footer = "Tab: next tab.  Left/Right: whole fight or one combatant.  Up/Down, wheel, Home/End scroll.  Escape returns.";
            }

            BuiltTitle = GetTitle();
            ListTitleLine.Clear();
            ListTitleLine.AddRange(TextHelper.FitToWidth(TextHelper.fntShadowFont, BuiltTitle, TitleWidth));
            ListFooterLine.Clear();
            ListFooterLine.AddRange(TextHelper.FitToWidth(TextHelper.fntShadowFont, Footer, TextWidth));
        }

        // The tabs under the title. The log starts under them, or under the filter choices of a fight.
        private void BuildViewBounds()
        {
            int LineHeight = TextHelper.fntShadowFont.LineSpacing;
            int TabTop = Margin + ListTitleLine.Count * LineHeight + 8;
            ListViewBounds.Clear();
            int X = Margin;
            foreach (LogViews OfferedView in ListView)
            {
                Rectangle Bounds = GetTextBounds(GetViewName(OfferedView), X, TabTop);
                ListViewBounds.Add(Bounds);
                X = Bounds.Right + ChipSpacing;
            }

            BodyTop = TabTop + LineHeight + 12;
        }

        // The filter choices flow in rows below the tabs, and the log starts under the last row.
        private void BuildFilterBounds(FightRecord ShownFight)
        {
            int LineHeight = TextHelper.fntShadowFont.LineSpacing;
            int X = Margin;
            int Y = ListViewBounds[0].Y + LineHeight + 10;
            for (int F = 0; F <= ShownFight.ListCombatant.Count; F++)
            {
                Rectangle Bounds = GetTextBounds(GetFilterName(ShownFight, F), X, Y);
                if (Bounds.Right > Owner.Pane.Width - Margin && X > Margin)
                {
                    X = Margin;
                    Y += LineHeight + 4;
                    Bounds = GetTextBounds(GetFilterName(ShownFight, F), X, Y);
                }

                ListFilterBounds.Add(Bounds);
                X = Bounds.Right + ChipSpacing;
            }

            BodyTop = Y + LineHeight + 12;
        }

        private static Rectangle GetTextBounds(string Text, int X, int Y)
        {
            Vector2 TextSize = TextHelper.fntShadowFont.MeasureString(Text);
            return new Rectangle(X - 4, Y - 2, Convert.ToInt32(TextSize.X) + 8, Convert.ToInt32(TextSize.Y) + 4);
        }

        private static string GetViewName(LogViews View)
        {
            switch (View)
            {
                case LogViews.Journal:
                    return "Journal";

                case LogViews.Results:
                    return "Fight results";

                default:
                    return "AI decisions";
            }
        }

        private static string GetFilterName(FightRecord ShownFight, int FilterIndex)
        {
            if (FilterIndex == 0)
            {
                return "Whole fight";
            }

            return ShownFight.GetCombatantName(ShownFight.ListCombatant[FilterIndex - 1]);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            FightRecord ShownFight = null;
            if (FightIndex >= 0)
            {
                ShownFight = ListFightRecord[FightIndex];
            }
            return new ActionPanelViewLogs(Owner, MapManager, ListActionMenuChoice, LoggedCharacter, ShownFight, FilterCombatant, ShownView);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int LineHeight = TextHelper.fntShadowFont.LineSpacing;
            GameScreen.DrawBox(g, new Vector2(Margin / 2, Margin / 2), Owner.Pane.Width - Margin, Owner.Pane.Height - Margin, Color.White);
            for (int T = 0; T < ListTitleLine.Count; T++)
            {
                TextHelper.DrawText(g, ListTitleLine[T], new Vector2(Margin, Margin + T * LineHeight), Color.White);
            }

            bool ShowsFight = GetShowsFight();
            if (ShowsFight)
            {
                TextHelper.DrawTextRightAligned(g, GetFightCountText(), new Vector2(Owner.Pane.Width - Margin, Margin), Color.LightGray);
            }

            for (int V = 0; V < ListView.Count; V++)
            {
                DrawChoice(g, GetViewName(ListView[V]), ListViewBounds[V], ListView[V] == ShownView);
            }
            if (ShowsFight)
            {
                int FilterIndex = GetFilterIndex(ListFightRecord[FightIndex]);
                for (int F = 0; F < ListFilterBounds.Count; F++)
                {
                    DrawChoice(g, GetFilterName(ListFightRecord[FightIndex], F), ListFilterBounds[F], F == FilterIndex);
                }
            }

            int ShownLineCount = GetShownLineCount();
            for (int L = FirstShownLine; L < ListLine.Count && L < FirstShownLine + ShownLineCount; L++)
            {
                int LineTop = BodyTop + (L - FirstShownLine) * LineHeight;
                if (ListLine[L].IsRoundSeparator)
                {
                    g.Draw(GameScreen.sprPixel, new Rectangle(Margin, LineTop + LineHeight / 2 - 1, Owner.Pane.Width - Margin * 2, 2), new Color(200, 170, 60, 200));
                }
                else
                {
                    float SegmentLeft = Margin;
                    foreach (FightLogSegment ShownSegment in ListLine[L].ListSegment)
                    {
                        TextHelper.DrawText(g, ShownSegment.Text, new Vector2(SegmentLeft, LineTop), ShownSegment.TextColor);
                        SegmentLeft += TextHelper.fntShadowFont.MeasureString(ShownSegment.Text).X;
                    }
                }
            }

            for (int F = 0; F < ListFooterLine.Count; F++)
            {
                TextHelper.DrawText(g, ListFooterLine[F], new Vector2(Margin, GetFooterTop() + F * LineHeight), Color.Gray);
            }
        }

        private static void DrawChoice(CustomSpriteBatch g, string Text, Rectangle Bounds, bool IsSelected)
        {
            Color TextColor = Color.Gray;
            if (IsSelected)
            {
                g.Draw(GameScreen.sprPixel, Bounds, new Color(80, 110, 170, 200));
                TextColor = Color.White;
            }
            TextHelper.DrawText(g, Text, new Vector2(Bounds.X + 4, Bounds.Y + 2), TextColor);
        }
    }
}
