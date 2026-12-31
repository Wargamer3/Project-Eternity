using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shortcuts of a character at the bottom of its player's pane, what it casts or shoots now, and why something it was asked didn't happen.
    public static class ActionShortcutHud
    {
        private const int SlotWidth = 112;
        private const int SlotHeight = 58;
        private const int SlotGap = 6;
        private const int BottomMargin = 14;
        private const int Padding = 5;
        private const int LongestLineCount = 2;
        private const int ReleaseBarWidth = 260;
        private const int ReleaseBarHeight = 10;
        // The space between the hit point bar of the character and the slots, in a pane too narrow to center them.
        private const int BarGap = 10;

        // The button of a pad that uses each slot, with the one of the wheel held.
        private static readonly string[] ArrayPadButtonName = new string[] { "A", "B", "X", "Y", "D-pad up", "D-pad right", "D-pad down", "D-pad left" };
        private static readonly Color Background = new Color(18, 16, 14, 215);
        private static readonly Color Edge = new Color(200, 160, 90, 255);
        private static readonly Color EmptyEdge = new Color(90, 80, 65, 160);
        private static readonly Color WaitShade = new Color(0, 0, 0, 170);
        private static readonly Color ReleaseColor = new Color(120, 180, 255);

        public static void Draw(CustomSpriteBatch g, OverworldEncounter Encounter, PlayerCharacter Character, ActionShortcutBar Shortcuts)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            int Width = ActionShortcuts.SlotCount * (SlotWidth + SlotGap) - SlotGap;
            int Left = Math.Max(HealthBars.ControlledBarRight + BarGap, (Pane.Width - Width) / 2);
            int Top = Pane.Height - BottomMargin - SlotHeight;
            ActionFighter Fighter = Encounter.Action.GetFighter(Character);
            for (int S = 0; S < ActionShortcuts.SlotCount; S++)
            {
                DrawSlot(g, Fighter, Shortcuts, S, new Rectangle(Left + S * (SlotWidth + SlotGap), Top, SlotWidth, SlotHeight));
            }

            if (Fighter.IsReleasing())
            {
                DrawRelease(g, Fighter, Pane.Width / 2, Top - ReleaseBarHeight - Padding * 2);
            }

            if (Fighter.GetNotice().Length > 0)
            {
                Vector2 NoticePlace = new Vector2(Pane.Width / 2, Top - ReleaseBarHeight - Padding * 4 - TextHelper.fntShadowFont.LineSpacing * 2);
                TextHelper.DrawTextMiddleAligned(g, Fighter.GetNotice(), NoticePlace, Color.Orange);
            }
        }

        // The same slots for the wheel of a pad, from the top and clockwise.
        public static List<ChoiceWheelSlice> CreateSlices(OverworldEncounter Encounter, PlayerCharacter Character, ActionShortcutBar Shortcuts)
        {
            ActionCooldowns Cooldowns = Encounter.Action.GetFighter(Character).Cooldowns;
            List<ChoiceWheelSlice> ListSlice = new List<ChoiceWheelSlice>();
            for (int S = 0; S < ActionShortcuts.SlotCount; S++)
            {
                if (!Shortcuts.HasCapability(S))
                {
                    ListSlice.Add(new ChoiceWheelSlice());
                    continue;
                }

                CharacterCapability SlotCapability = Shortcuts.GetCapability(S);
                string CapabilityKey = ActionShortcuts.GetKey(SlotCapability);
                float WaitShare = 0f;
                if (!Cooldowns.IsReady(CapabilityKey))
                {
                    WaitShare = Convert.ToSingle(Cooldowns.GetRemainingShare(CapabilityKey));
                }

                ListSlice.Add(new ChoiceWheelSlice(SlotCapability.Name, ArrayPadButtonName[S], 0, Shortcuts.IsUsable(S), WaitShare));
            }

            return ListSlice;
        }

        private static void DrawSlot(CustomSpriteBatch g, ActionFighter Fighter, ActionShortcutBar Shortcuts, int Slot, Rectangle Bounds)
        {
            Color SlotEdge = EmptyEdge;
            if (Shortcuts.HasCapability(Slot))
            {
                SlotEdge = Edge;
            }

            g.Draw(GameScreen.sprPixel, Bounds, Background);
            g.Draw(GameScreen.sprPixel, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 2), SlotEdge);
            TextHelper.DrawText(g, (Slot + 1).ToString(), new Vector2(Bounds.X + Padding, Bounds.Y + 2), SlotEdge);
            if (!Shortcuts.HasCapability(Slot))
            {
                return;
            }

            CharacterCapability SlotCapability = Shortcuts.GetCapability(Slot);
            Color NameColor = Color.White;
            if (!Shortcuts.IsUsable(Slot))
            {
                NameColor = Color.Gray;
            }

            List<string> ListLine = TextHelper.FitToWidth(TextHelper.fntShadowFont, SlotCapability.Name, Bounds.Width - Padding * 2);
            int LineCount = Math.Min(LongestLineCount, ListLine.Count);
            float LineTop = Bounds.Bottom - Padding - LineCount * TextHelper.fntShadowFont.LineSpacing;
            for (int L = 0; L < LineCount; L++)
            {
                TextHelper.DrawTextMiddleAligned(g, ListLine[L], new Vector2(Bounds.Center.X, LineTop + L * TextHelper.fntShadowFont.LineSpacing), NameColor);
            }

            DrawWait(g, Fighter.Cooldowns, ActionShortcuts.GetKey(SlotCapability), Bounds);
        }

        // The shade goes down with the time left.
        private static void DrawWait(CustomSpriteBatch g, ActionCooldowns Cooldowns, string CapabilityKey, Rectangle Bounds)
        {
            if (Cooldowns.IsReady(CapabilityKey))
            {
                return;
            }

            int ShadeHeight = Convert.ToInt32(Bounds.Height * Cooldowns.GetRemainingShare(CapabilityKey));
            g.Draw(GameScreen.sprPixel, new Rectangle(Bounds.X, Bounds.Bottom - ShadeHeight, Bounds.Width, ShadeHeight), WaitShade);
            string SecondsText = Cooldowns.GetRemainingSeconds(CapabilityKey).ToString("0.0");
            float TextWidth = TextHelper.fntShadowFont.MeasureString(SecondsText).X;
            TextHelper.DrawText(g, SecondsText, new Vector2(Bounds.Right - Padding - TextWidth, Bounds.Y + 2), Color.Gold);
        }

        private static void DrawRelease(CustomSpriteBatch g, ActionFighter Fighter, int CenterX, int Top)
        {
            Rectangle Bar = new Rectangle(CenterX - ReleaseBarWidth / 2, Top, ReleaseBarWidth, ReleaseBarHeight);
            g.Draw(GameScreen.sprPixel, new Rectangle(Bar.X - 1, Bar.Y - 1, Bar.Width + 2, Bar.Height + 2), Edge);
            g.Draw(GameScreen.sprPixel, Bar, Background);
            g.Draw(GameScreen.sprPixel, new Rectangle(Bar.X, Bar.Y, Convert.ToInt32(Bar.Width * Fighter.GetReleaseShare()), Bar.Height), ReleaseColor);
            TextHelper.DrawTextMiddleAligned(g, Fighter.GetReleaseName(), new Vector2(CenterX, Bar.Y - Padding - TextHelper.fntShadowFont.LineSpacing), Color.White);
        }
    }
}
