using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the bottom of the turn menu says about the highlighted choice: what it costs, its damage and reach, its traits and what it does.
    // The title is read from the choice's own menu line when drawn, so a toggle shows its current state.
    public sealed class EncounterChoiceCard
    {
        // None is for a line that opens a list: it costs nothing by itself, so its card says nothing about a cost.
        public enum Costs { None, Free, Actions, Reaction }

        const int MaxCardWidth = 600;
        const int MinimumCardWidth = 220;
        const int SideMargin = 20;
        const int Padding = 10;
        // The card sits above the resource bar.
        const int BottomMargin = EncounterResourceBar.BarHeight + 20;

        public readonly Costs Cost;
        public readonly int ActionCount;
        public readonly string Damage;
        public readonly string Reach;
        public readonly string Traits;
        public readonly string Description;

        public EncounterChoiceCard(Costs Cost, int ActionCount, string Damage, string Reach, string Traits, string Description)
        {
            this.Cost = Cost;
            this.ActionCount = ActionCount;
            this.Damage = Damage;
            this.Reach = Reach;
            this.Traits = Traits;
            this.Description = LifeSimCharacterParams.Rules.AttributeNames.GetShownText(Description);
        }

        // A choice with no damage, reach or traits.
        public static EncounterChoiceCard CreatePlain(Costs Cost, int ActionCount, string Description)
        {
            return new EncounterChoiceCard(Cost, ActionCount, string.Empty, string.Empty, string.Empty, Description);
        }

        // A Strike with Attack: one action, the weapon's damage, how far it reaches and its traits.
        public static EncounterChoiceCard CreateStrike(OverworldEncounter Encounter, PlayerCharacter Character, Weapon Attack, StrikeChoice Choice, string Description)
        {
            if (Attack == null)
            {
                return CreatePlain(Costs.Actions, 1, Description);
            }

            string Reach = Math.Round(Encounter.GetStrikeRange(Character, Attack, Choice) / PracticeMath.ToUnits(1f)) + " ft";
            string ShotsLeft = Attack.Load.GetDescription();
            if (ShotsLeft.Length > 0)
            {
                ShotsLeft = " " + ShotsLeft;
            }

            return new EncounterChoiceCard(Costs.Actions, 1, GetDamageText(Character, Attack, Choice), Reach, JoinTraits(Attack.ListTraits), Description + ShotsLeft);
        }

        // The damage of the weapon, with the die its traits give it now, as the larger one of a bastard sword held in both hands.
        private static string GetDamageText(PlayerCharacter Character, Weapon Attack, StrikeChoice Choice)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Character, Attack, 0, 0, false, 0f);
            Roll.FiresAllBarrels = Choice.FiresAllBarrels;
            int WeaponDie = Roll.DiceFaces;
            LifeSimCombatOperations.RunTraits(Attack.ListTraits, Roll);
            if (Roll.DiceFaces == WeaponDie)
            {
                return Attack.Damage;
            }

            return Attack.Damage.Replace("d" + WeaponDie, "d" + Roll.DiceFaces);
        }

        public static string JoinTraits(List<Trait> ListTrait)
        {
            if (ListTrait == null)
            {
                return string.Empty;
            }

            List<string> ListTraitName = new List<string>();
            foreach (Trait ShownTrait in ListTrait)
            {
                if (ShownTrait != null && !string.IsNullOrEmpty(ShownTrait.Name))
                {
                    ListTraitName.Add(ShownTrait.Name);
                }
            }

            return string.Join(", ", ListTraitName);
        }

        // Where the card goes in a pane: above the resource bar, in the middle of the pane, or to the right of FreeLeft when the menu reaches the middle.
        public Rectangle GetBounds(string Title, int FreeLeft, int PaneWidth, int PaneHeight)
        {
            int CardWidth = Math.Min(MaxCardWidth, Math.Max(MinimumCardWidth, PaneWidth - SideMargin - FreeLeft));
            int Left = Math.Min(PaneWidth - SideMargin - CardWidth, Math.Max(FreeLeft, (PaneWidth - CardWidth) / 2));
            int TextWidth = CardWidth - Padding * 2;
            int LineCount = GetLines(Title, TextWidth).Count + GetLines(GetDetails(), TextWidth).Count + GetLines(Traits, TextWidth).Count + GetLines(Description, TextWidth).Count;
            int Height = Padding * 2 + LineCount * TextHelper.fntShadowFont.LineSpacing;
            return new Rectangle(Left, PaneHeight - BottomMargin - Height, CardWidth, Height);
        }

        private static List<string> GetLines(string Text, int TextWidth)
        {
            if (string.IsNullOrEmpty(Text))
            {
                return new List<string>();
            }

            return TextHelper.FitToWidth(TextHelper.fntShadowFont, Text, TextWidth);
        }

        public void Draw(CustomSpriteBatch g, string Title, Rectangle Bounds)
        {
            g.Draw(GameScreen.sprPixel, Bounds, new Color(18, 16, 14, 225));
            g.Draw(GameScreen.sprPixel, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 2), new Color(200, 160, 90, 255));
            g.Draw(GameScreen.sprPixel, new Rectangle(Bounds.X, Bounds.Bottom - 2, Bounds.Width, 2), new Color(200, 160, 90, 255));

            int Y = DrawLines(g, Title, Bounds, Bounds.Y + Padding, Color.White);
            Y = DrawLines(g, GetDetails(), Bounds, Y, Color.LightGray);
            Y = DrawLines(g, Traits, Bounds, Y, new Color(150, 150, 150));
            DrawLines(g, Description, Bounds, Y, new Color(220, 190, 130));
        }

        // Returns where the next line starts.
        private static int DrawLines(CustomSpriteBatch g, string Text, Rectangle Bounds, int Top, Color TextColor)
        {
            int Y = Top;
            foreach (string TextLine in GetLines(Text, Bounds.Width - Padding * 2))
            {
                TextHelper.DrawTextMiddleAligned(g, TextLine, new Vector2(Bounds.Center.X, Y), TextColor);
                Y += TextHelper.fntShadowFont.LineSpacing;
            }

            return Y;
        }

        // The cost, then the damage and reach when the choice has them.
        string GetDetails()
        {
            if (Cost == Costs.None)
            {
                return string.Empty;
            }

            string Details = "Cost: Free";
            if (Cost == Costs.Actions && ActionCount == 1)
            {
                Details = "Cost: 1 action";
            }
            else if (Cost == Costs.Actions)
            {
                Details = "Cost: " + ActionCount + " actions";
            }
            else if (Cost == Costs.Reaction)
            {
                Details = "Cost: 1 reaction";
            }

            if (!string.IsNullOrEmpty(Damage))
            {
                Details += "    Damage: " + Damage;
            }
            if (!string.IsNullOrEmpty(Reach))
            {
                Details += "    Reach: " + Reach;
            }

            return Details;
        }
    }
}
