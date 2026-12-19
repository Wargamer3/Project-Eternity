using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A piece of a combat log line. Its role gives its color: a combatant is green to its allies and red to its foes.
    public sealed class CombatLogPart
    {
        public enum Roles { Text, Combatant, Action, Condition, Number, Round }

        static readonly Color TextColor = new Color(200, 186, 160);
        static readonly Color AllyColor = new Color(120, 215, 150);
        static readonly Color FoeColor = new Color(235, 85, 95);
        static readonly Color ActionColor = new Color(245, 225, 165);
        static readonly Color NumberColor = new Color(240, 240, 240);
        static readonly Color RoundColor = new Color(150, 140, 120);

        public readonly string Text;
        public readonly Roles Role;
        // The combatant a Combatant part names. Null for the other roles.
        public readonly PlayerCharacter Combatant;

        public CombatLogPart(string Text, Roles Role, PlayerCharacter Combatant)
        {
            this.Text = Text;
            this.Role = Role;
            this.Combatant = Combatant;
        }

        // The color of the part for a reader on ReaderSide.
        public Color GetColor(SkirmishSide ReaderSide)
        {
            switch (Role)
            {
                case Roles.Combatant:
                    if (Combatant.Combat.Side == ReaderSide)
                    {
                        return AllyColor;
                    }
                    return FoeColor;

                case Roles.Action:
                case Roles.Condition:
                    return ActionColor;

                case Roles.Number:
                    return NumberColor;

                case Roles.Round:
                    return RoundColor;

                default:
                    return TextColor;
            }
        }
    }
}
