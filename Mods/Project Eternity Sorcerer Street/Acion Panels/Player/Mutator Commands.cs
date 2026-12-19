using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelMutatorCommands : ActionPanelSorcererStreet
    {
        private int ActivePlayerIndex;
        private float AnimationTime;
        private readonly TextWrapCache DescriptionWrap;

        public ActionPanelMutatorCommands(SorcererStreetMap Map)
            : this(Map, Map.ActivePlayerIndex)
        {
        }

        public ActionPanelMutatorCommands(SorcererStreetMap Map, int ActivePlayerIndex)
            : base("Mutator Commands", Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            DescriptionWrap = new TextWrapCache();
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            AnimationTime = (AnimationTime + Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds)) % MathHelper.Pi;
            int CommandCount = Map.ListActiveMutator.Count;
            if (InputHelper.InputUpPressed() || InputHelper.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelMainMenuPhase(Map, ActivePlayerIndex));
            }
            else if (InputHelper.InputLeftPressed() || InputHelper.InputRightPressed())
            {
                int Direction = 1;
                if (InputHelper.InputLeftPressed())
                {
                    Direction = -1;
                }
                ActionMenuCursor = (ActionMenuCursor + Direction + CommandCount) % CommandCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetMutator SelectedMutator = Map.ListActiveMutator[ActionMenuCursor];
                if (SelectedMutator.CanUseCommand(ActivePlayerIndex))
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(SelectedMutator.OpenCommand(ActivePlayerIndex));
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, Map.ListPlayer[ActivePlayerIndex]);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Command Selection");
            MenuHelper.DrawUpArrow(g);
            const int CardSpacing = 234;
            int FirstCommand = Math.Max(0, ActionMenuCursor - 5);
            for (int C = FirstCommand; C < Map.ListActiveMutator.Count && C < FirstCommand + 6; ++C)
            {
                SorcererStreetMutator DisplayedMutator = Map.ListActiveMutator[C];
                Color CardColor = Color.White;
                if (!DisplayedMutator.CanUseCommand(ActivePlayerIndex))
                {
                    CardColor = Color.Gray;
                }
                ActionPanelMainMenuPhase.DrawCardMiniature(g, DisplayedMutator.CommandCard, CardColor, C == ActionMenuCursor, CardSpacing * (1 + C - FirstCommand) + 27, 0.545f, AnimationTime, 0.05f);
            }
            MenuHelper.DrawFingerIcon(g, new Vector2(CardSpacing / 2 + CardSpacing * (ActionMenuCursor - FirstCommand), Constants.Height - Constants.Height / 6));
            int BoxWidth = Convert.ToInt32(Constants.Width / 2.8);
            Vector2 BoxPosition = new Vector2(Constants.Width - Constants.Width / 12 - BoxWidth, Constants.Height / 10);
            SorcererStreetMutator SelectedMutator = Map.ListActiveMutator[ActionMenuCursor];
            MenuHelper.DrawNamedBox(g, "Command", BoxPosition, BoxWidth, Constants.Height / 2);
            int TextWidth = BoxWidth - 60;
            TextHelper.DrawTextMultiline(g, Map.fntMenuText, DescriptionWrap.WrapToWidth(Map.fntMenuText, SelectedMutator.Description, TextWidth), TextHelper.TextAligns.Left, BoxPosition.X + BoxWidth / 2, BoxPosition.Y + 5, TextWidth, SorcererStreetMap.TextColor);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMutatorCommands(Map, ActivePlayerIndex);
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }
    }
}
