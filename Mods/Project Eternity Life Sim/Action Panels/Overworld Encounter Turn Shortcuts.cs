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
    /// Chooses what the wheel of a character holds in its turn, for a player with a pad: letting go of the wheel over a slice puts the highlighted line there.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterTurnShortcuts : OverworldEncounterMenu
    {
        private const int HintLeft = 40;
        private const int HintTop = 36;
        private const int WheelMargin = 24;
        private const int WheelTop = 110;
        private const int CardGap = 12;

        private readonly TurnShortcutBar Shortcuts;
        private readonly ChoiceWheel Wheel;
        private readonly List<ChoiceWheelSlice> ListSlice;

        public ActionPanelOverworldEncounterTurnShortcuts(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, TurnShortcutBar Shortcuts)
            : base("OverworldEncounterTurnShortcuts", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Shortcuts = Shortcuts;
            Wheel = new ChoiceWheel(ActionShortcuts.SlotCount, 0d);
            ListSlice = new List<ChoiceWheelSlice>();
        }

        public override void OnSelect()
        {
            // The slots are filled the first time they are read, before the lines say which one they have.
            ReadSlots();
            ClearChoices();
            foreach (TurnShortcut OfferedShortcut in Shortcuts.GetOfferedShortcuts())
            {
                AddDescribedChoice(new ActionPanelOverworldEncounterTurnShortcut(Owner, MapManager, ListActionMenuChoice, Encounter, Character, OfferedShortcut), OfferedShortcut.Card);
            }

            if (ActionMenuCursor >= ListNextChoice.Count)
            {
                ActionMenuCursor = 0;
            }

            KeepCursorReadable();
        }

        private void ReadSlots()
        {
            ListSlice.Clear();
            foreach (TurnShortcut SlotShortcut in Shortcuts.GetSlots())
            {
                if (SlotShortcut == null)
                {
                    ListSlice.Add(new ChoiceWheelSlice());
                }
                else
                {
                    // Every slice reads as well as the others here, whether it can be used now or not.
                    ListSlice.Add(new ChoiceWheelSlice(SlotShortcut.Name, string.Empty, 0, true, 0f));
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            WheelInput Input = Owner.ReadWheelInput();
            Wheel.Update(Input, gameTime.ElapsedGameTime.TotalSeconds);
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
            }
            else if (Input.Cancels && Wheel.IsAiming())
            {
                Wheel.GiveUp();
            }
            else if (Owner.CancelPressed() || Owner.ShortcutChoicePressed())
            {
                MapManager.sndCancel.Play();
                RemoveFromPanelList(this);
            }
            else if (Wheel.HasChosenSlice())
            {
                PutHighlightedShortcut(Wheel.GetChosenSlice());
            }
            else if (!Input.IsHeld)
            {
                NavigateThroughShownChoices();
            }

            Owner.EndKeys();
        }

        // The slice the line already has lets go of it.
        private void PutHighlightedShortcut(int Slot)
        {
            string Key = Shortcuts.GetOfferedShortcuts()[ActionMenuCursor].Key;
            if (Character.TurnShortcuts.GetSlot(Key) == Slot)
            {
                Character.TurnShortcuts.Clear(Slot);
            }
            else
            {
                Character.TurnShortcuts.Put(Slot, Key);
            }

            ReadSlots();
            MapManager.sndConfirm.Play();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            string Hint = "Hold RB, aim with the right stick and let go to put the highlighted line there, and again to take it off. B goes back to the turn.";
            List<string> ListHintLine = TextHelper.FitToWidth(TextHelper.fntShadowFont, Hint, Pane.Width - HintLeft * 2);
            TextHelper.DrawText(g, "Wheel of " + Character.Name, new Vector2(HintLeft, HintTop), Color.LightGray);
            for (int L = 0; L < ListHintLine.Count; L++)
            {
                TextHelper.DrawText(g, ListHintLine[L], new Vector2(HintLeft, HintTop + (L + 1) * TextHelper.fntShadowFont.LineSpacing), Color.LightGray);
            }

            DrawShownChoices(g);
            float Radius = ChoiceWheelDrawing.GetRadius(Pane.Width, Pane.Height);
            // In the middle of the pane, or as near to it as the list leaves room for.
            float CenterX = Math.Min(Math.Max(Pane.Width / 2f, GetMenuRight() + WheelMargin + Radius), Pane.Width - WheelMargin - Radius);
            Vector2 Center = new Vector2(CenterX, Math.Min(WheelTop + Radius, Pane.Height - Radius));
            ChoiceWheelDrawing.Draw(g, Wheel, ListSlice, Center, Radius);
            if (!HasHighlightedCard())
            {
                return;
            }

            // In a small pane, the card makes way for the wheel while the player aims.
            Rectangle CardBounds = GetHighlightedCard().GetBounds(GetHighlightedName(), GetMenuRight() + CardGap, Pane.Width, Pane.Height);
            if (!Wheel.IsShown() || CardBounds.Top > Center.Y + Radius || CardBounds.Right < Center.X - Radius)
            {
                GetHighlightedCard().Draw(g, GetHighlightedName(), CardBounds);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterTurnShortcuts(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Shortcuts);
        }
    }
}
