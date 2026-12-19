using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One line of the combat log, kept as pieces with roles so each reader colors the combatants as its allies or its foes.
    // Its plain text is what the fight's last result and its record read.
    public sealed class CombatLogLine
    {
        public readonly List<CombatLogPart> ListPart;

        public CombatLogLine()
        {
            ListPart = new List<CombatLogPart>();
        }

        // The title that opens a round in the logs.
        public static CombatLogLine CreateRoundHeader(int Round)
        {
            CombatLogLine Header = new CombatLogLine();
            Header.ListPart.Add(new CombatLogPart("Combat Round " + Round, CombatLogPart.Roles.Round, null));
            return Header;
        }

        public CombatLogLine AddText(string Text)
        {
            ListPart.Add(new CombatLogPart(Text, CombatLogPart.Roles.Text, null));
            return this;
        }

        public CombatLogLine AddCombatant(PlayerCharacter Combatant)
        {
            ListPart.Add(new CombatLogPart(Combatant.Name, CombatLogPart.Roles.Combatant, Combatant));
            return this;
        }

        // The name of what a combatant does: a weapon, a spell, a maneuver, a reaction, a check.
        public CombatLogLine AddAction(string Name)
        {
            ListPart.Add(new CombatLogPart(Name, CombatLogPart.Roles.Action, null));
            return this;
        }

        // A condition, a degree of success or a state a combatant takes or leaves.
        public CombatLogLine AddCondition(string Name)
        {
            ListPart.Add(new CombatLogPart(Name, CombatLogPart.Roles.Condition, null));
            return this;
        }

        // How well a roll went: critical success, success, failure or critical failure.
        public CombatLogLine AddDegree(StrikeDegree Degree)
        {
            return AddCondition(FightRoll.DegreeName(Degree));
        }

        public CombatLogLine AddNumber(int Value)
        {
            return AddNumber(Value.ToString());
        }

        // A value written out, such as dice: 3d6.
        public CombatLogLine AddNumber(string Value)
        {
            ListPart.Add(new CombatLogPart(Value, CombatLogPart.Roles.Number, null));
            return this;
        }

        public string GetPlainText()
        {
            StringBuilder Text = new StringBuilder();
            foreach (CombatLogPart ShownPart in ListPart)
            {
                Text.Append(ShownPart.Text);
            }

            return Text.ToString();
        }

        // The line in the text parser's tags, each piece in its color for a reader on ReaderSide.
        public string GetColoredText(SkirmishSide ReaderSide)
        {
            StringBuilder Text = new StringBuilder();
            foreach (CombatLogPart ShownPart in ListPart)
            {
                if (ShownPart.Text.Length == 0)
                {
                    continue;
                }

                Color PartColor = ShownPart.GetColor(ReaderSide);
                Text.Append("{{Text:{Color:" + PartColor.R + "," + PartColor.G + "," + PartColor.B + "," + PartColor.A + "}" + ShownPart.Text + "}}");
            }

            return Text.ToString();
        }
    }
}
