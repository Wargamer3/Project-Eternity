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
        public enum Costs { Free, Actions }

        const int MaxCardWidth = 600;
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
            this.Description = Description;
        }

        // A choice with no damage, reach or traits.
        public static EncounterChoiceCard CreatePlain(Costs Cost, int ActionCount, string Description)
        {
            return new EncounterChoiceCard(Cost, ActionCount, string.Empty, string.Empty, string.Empty, Description);
        }

        // A Strike with Attack: one action, the weapon's damage, how far it reaches and its traits.
        public static EncounterChoiceCard CreateStrike(OverworldEncounter Encounter, PlayerCharacter Character, Weapon Attack, string Description)
        {
            if (Attack == null)
            {
                return CreatePlain(Costs.Actions, 1, Description);
            }

            string Reach = Math.Round(Encounter.GetStrikeRange(Character, Attack) / PracticeMath.ToUnits(1f)) + " ft";
            return new EncounterChoiceCard(Costs.Actions, 1, Attack.Damage, Reach, JoinTraits(Attack.ListTraits), Description);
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

        public void Draw(CustomSpriteBatch g, string Title)
        {
            SpriteFont Font = TextHelper.fntShadowFont;
            int LineHeight = Font.LineSpacing;
            int CardWidth = Math.Min(MaxCardWidth, Constants.Width - 40);
            List<string> ListDescriptionLine = new List<string>();
            if (!string.IsNullOrEmpty(Description))
            {
                ListDescriptionLine = TextHelper.FitToWidth(Font, Description, CardWidth - Padding * 2);
            }

            string Details = GetDetails();
            int LineCount = 2 + ListDescriptionLine.Count;
            if (!string.IsNullOrEmpty(Traits))
            {
                LineCount++;
            }

            int Height = Padding * 2 + LineCount * LineHeight;
            int Left = (Constants.Width - CardWidth) / 2;
            int Top = Constants.Height - BottomMargin - Height;
            int CenterX = Constants.Width / 2;
            g.Draw(GameScreen.sprPixel, new Rectangle(Left, Top, CardWidth, Height), new Color(18, 16, 14, 225));
            g.Draw(GameScreen.sprPixel, new Rectangle(Left, Top, CardWidth, 2), new Color(200, 160, 90, 255));
            g.Draw(GameScreen.sprPixel, new Rectangle(Left, Top + Height - 2, CardWidth, 2), new Color(200, 160, 90, 255));

            int Y = Top + Padding;
            TextHelper.DrawTextMiddleAligned(g, Title, new Vector2(CenterX, Y), Color.White);
            Y += LineHeight;
            TextHelper.DrawTextMiddleAligned(g, Details, new Vector2(CenterX, Y), Color.LightGray);
            Y += LineHeight;
            if (!string.IsNullOrEmpty(Traits))
            {
                TextHelper.DrawTextMiddleAligned(g, Traits, new Vector2(CenterX, Y), new Color(150, 150, 150));
                Y += LineHeight;
            }

            foreach (string DescriptionLine in ListDescriptionLine)
            {
                TextHelper.DrawTextMiddleAligned(g, DescriptionLine, new Vector2(CenterX, Y), new Color(220, 190, 130));
                Y += LineHeight;
            }
        }

        // The cost, then the damage and reach when the choice has them.
        string GetDetails()
        {
            string Details = "Cost: Free";
            if (Cost == Costs.Actions && ActionCount == 1)
            {
                Details = "Cost: 1 action";
            }
            else if (Cost == Costs.Actions)
            {
                Details = "Cost: " + ActionCount + " actions";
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
