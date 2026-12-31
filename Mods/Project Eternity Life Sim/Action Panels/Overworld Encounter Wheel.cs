using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The shortcuts of the character whose turn it is, on a wheel a pad holds open over the turn menu. The aimed one does what its line of the turn menu does once the button is
    /// let go. The directional pad gives orders, ends the turn or goes back to the whole list.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterWheel : OverworldEncounterPanel
    {
        private const int LogTop = 80;
        private const int LogHeight = 480;
        // From the bottom of the pane, over the bar of the resources.
        private const int PromptBottom = 72;
        private const int CardGap = 14;
        private const int SideChoiceWidth = 150;
        private const int SideChoiceHeight = 30;
        private const int SideChoiceGap = 12;
        private const float ArrowSize = 6f;
        // The space over the wheel for the choices of the directional pad.
        private const int WheelTop = 96;
        // A pane less tall than this one, as half of a split screen, has them on the left of the wheel instead.
        private const int TallPaneHeight = 640;
        private const int ShortPaneMargin = 20;

        private static readonly Color BoxColor = new Color(18, 16, 14, 225);
        private static readonly Color EdgeColor = new Color(200, 160, 90, 255);

        private readonly ActionPanelOverworldEncounter EncounterMenu;
        private readonly TurnShortcutBar Shortcuts;
        private readonly ChoiceWheel Wheel;
        // What each slice holds, null for an empty one.
        private readonly List<TurnShortcut> ListSlot;
        private readonly List<ChoiceWheelSlice> ListSlice;

        public ActionPanelOverworldEncounterWheel(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActionPanelOverworldEncounter EncounterMenu, TurnShortcutBar Shortcuts)
            : base("OverworldEncounterWheel", Owner, MapManager, Panels, Encounter, Character)
        {
            this.EncounterMenu = EncounterMenu;
            this.Shortcuts = Shortcuts;
            Wheel = new ChoiceWheel(ActionShortcuts.SlotCount, 0d);
            ListSlot = new List<TurnShortcut>();
            ListSlice = new List<ChoiceWheelSlice>();
        }

        public override void OnSelect()
        {
            ReadSlots();
        }

        private void ReadSlots()
        {
            ListSlot.Clear();
            ListSlot.AddRange(Shortcuts.GetSlots());
            ListSlice.Clear();
            foreach (TurnShortcut SlotShortcut in ListSlot)
            {
                if (SlotShortcut == null)
                {
                    ListSlice.Add(new ChoiceWheelSlice());
                }
                else
                {
                    ListSlice.Add(SlotShortcut.CreateSlice());
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (EncounterMenu.RefreshChoices())
            {
                ReadSlots();
            }

            Owner.Session.WatchFight(Character);
            ActionPanelOverworldEncounter.AddRanges(Encounter, Character, MapManager, OverworldEncounter.GetEncounterStrikeWeapon(Character));
            WheelInput Input = Owner.ReadWheelInput();
            if (Owner.CancelPressed())
            {
                MapManager.sndCancel.Play();
                ReturnToMenu();
            }
            else if (Owner.ShortcutChoicePressed())
            {
                ReturnToMenu();
                EncounterMenu.OpenWheel();
            }
            else if (Input.PressesRight)
            {
                MapManager.sndSelection.Play();
                ReturnToMenu();
            }
            else if (Input.PressesLeft && CanGiveOrders())
            {
                ReturnToMenu();
                OpenPanel(new ActionPanelOverworldEncounterOrders(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
            }
            else if (Input.PressesDown)
            {
                ReturnToMenu();
                OpenPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.EndTurn));
            }
            else
            {
                AimWheel(Input, gameTime.ElapsedGameTime.TotalSeconds);
            }

            Owner.EndKeys();
        }

        private void AimWheel(WheelInput Input, double Seconds)
        {
            int PreviousSlice = Wheel.GetAimedSlice();
            Wheel.Update(Input, Seconds);
            if (!Input.IsHeld)
            {
                UseChosenSlice();
            }
            else if (Wheel.IsAiming() && Wheel.GetAimedSlice() != PreviousSlice)
            {
                MapManager.sndSelection.Play();
            }
        }

        // The wheel leaves before the chosen panel is selected: a panel that acts at once refreshes the last panel of the list, which must be the turn menu.
        private void UseChosenSlice()
        {
            RemoveFromPanelList(this);
            if (!Wheel.HasChosenSlice())
            {
                return;
            }

            TurnShortcut ChosenShortcut = ListSlot[Wheel.GetChosenSlice()];
            if (ChosenShortcut != null && ChosenShortcut.IsUsable())
            {
                OpenPanel(ChosenShortcut.GetMenuLine());
            }
            else
            {
                MapManager.sndCancel.Play();
            }
        }

        private void OpenPanel(ActionPanel ChosenPanel)
        {
            AddToPanelListAndSelect(ChosenPanel);
            MapManager.sndConfirm.Play();
        }

        // The button is still held: the wheel opens again once it was let go.
        private void ReturnToMenu()
        {
            RemoveFromPanelList(this);
            EncounterMenu.KeepWheelClosed();
        }

        // A minion cannot control other creatures.
        private bool CanGiveOrders()
        {
            return Character.Combat.Owner == null;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            float Radius = ChoiceWheelDrawing.GetRadius(Pane.Width, Pane.Height);
            Vector2 Center = new Vector2(Pane.Width / 2, WheelTop + Radius);
            Point FirstSideChoice = new Point(Pane.Width / 2 - SideChoiceWidth * 3 / 2 - SideChoiceGap, WheelTop - SideChoiceHeight - SideChoiceGap);
            Point SideChoiceStep = new Point(SideChoiceWidth + SideChoiceGap, 0);
            if (Pane.Height < TallPaneHeight)
            {
                FirstSideChoice = new Point(ShortPaneMargin, ShortPaneMargin);
                SideChoiceStep = new Point(0, SideChoiceHeight + SideChoiceGap);
                Center = new Vector2(ShortPaneMargin + SideChoiceWidth + SideChoiceGap * 2 + Radius, ShortPaneMargin + Radius);
            }

            int WheelRight = Convert.ToInt32(Center.X + Radius) + CardGap;
            EncounterResourceBar.Draw(g, Character);
            if (WheelRight < EncounterLogText.GetLeft(Pane.Width))
            {
                EncounterLogText.Draw(g, Encounter.Fight, LogTop, LogHeight);
            }

            DrawSideChoices(g, FirstSideChoice, SideChoiceStep);
            ChoiceWheelDrawing.Draw(g, Wheel, ListSlice, Center, Radius);
            if (Wheel.IsAiming() && ListSlot[Wheel.GetAimedSlice()] != null)
            {
                DrawCard(g, ListSlot[Wheel.GetAimedSlice()], Convert.ToInt32(Center.Y + Radius) + CardGap, WheelRight);
            }
            else
            {
                TextHelper.DrawTextMiddleAligned(g, "Aim with the right stick and let go of RB to use it.    B cancels.    Back chooses what the wheel holds.",
                    new Vector2(Pane.Width / 2, Pane.Height - PromptBottom), Color.LightGray);
            }
        }

        // Under the wheel, or beside it when it wouldn't fit there.
        private static void DrawCard(CustomSpriteBatch g, TurnShortcut AimedShortcut, int WheelBottom, int WheelRight)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            Rectangle CardBounds = AimedShortcut.Card.GetBounds(AimedShortcut.Name, 0, Pane.Width, Pane.Height);
            if (CardBounds.Top < WheelBottom)
            {
                CardBounds = AimedShortcut.Card.GetBounds(AimedShortcut.Name, WheelRight, Pane.Width, Pane.Height);
            }

            AimedShortcut.Card.Draw(g, AimedShortcut.Name, CardBounds);
        }

        // What each direction of the directional pad does.
        private void DrawSideChoices(CustomSpriteBatch g, Point FirstCorner, Point CornerStep)
        {
            Point ChoiceSize = new Point(SideChoiceWidth, SideChoiceHeight);
            if (CanGiveOrders())
            {
                DrawSideChoice(g, "Orders", new Rectangle(FirstCorner, ChoiceSize), new Vector2(-1f, 0f));
            }

            DrawSideChoice(g, "End Turn", new Rectangle(FirstCorner + CornerStep, ChoiceSize), new Vector2(0f, 1f));
            DrawSideChoice(g, "All actions", new Rectangle(FirstCorner + CornerStep + CornerStep, ChoiceSize), new Vector2(1f, 0f));
        }

        // The arrow points as the direction to press.
        private static void DrawSideChoice(CustomSpriteBatch g, string Name, Rectangle Bounds, Vector2 Direction)
        {
            g.Draw(GameScreen.sprPixel, Bounds, BoxColor);
            g.Draw(GameScreen.sprPixel, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 2), EdgeColor);
            Vector2 ArrowCenter = new Vector2(Bounds.X + SideChoiceHeight / 2, Bounds.Center.Y + 1);
            Vector2 ArrowSide = new Vector2(-Direction.Y, Direction.X) * ArrowSize;
            PaneShapes Arrow = new PaneShapes();
            Arrow.AddTriangle(ArrowCenter + Direction * ArrowSize, ArrowCenter - Direction * ArrowSize + ArrowSide, ArrowCenter - Direction * ArrowSize - ArrowSide, EdgeColor);
            Arrow.Draw(g);
            int TextY = Bounds.Y + (Bounds.Height - TextHelper.fntShadowFont.LineSpacing) / 2;
            TextHelper.DrawTextMiddleAligned(g, Name, new Vector2(Bounds.Center.X + SideChoiceHeight / 4, TextY), Color.White);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterWheel(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterMenu, Shortcuts);
        }
    }
}
