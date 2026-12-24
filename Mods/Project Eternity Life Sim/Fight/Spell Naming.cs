using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a spell names as it casts it, besides its target: an action of that target, and creatures, as the one its target must leave alone.
    public sealed class SpellNaming
    {
        // Null for a spell that names none.
        public readonly NamedAction Action;
        public readonly List<PlayerCharacter> ListCreature;

        public SpellNaming()
            : this(null, new List<PlayerCharacter>())
        {
        }

        public SpellNaming(NamedAction Action, List<PlayerCharacter> ListCreature)
        {
            this.Action = Action;
            this.ListCreature = new List<PlayerCharacter>(ListCreature);
        }

        // False until the user of a spell that asks for names gave them, and for the other spells.
        public bool IsMade()
        {
            return Action != null || ListCreature.Count > 0;
        }

        public bool IsActionNamed(CreatureAction StartedAction)
        {
            return Action != null && Action.Names(StartedAction);
        }

        public void Report(Skirmish Fight, PlayerCharacter SpellUser)
        {
            if (Action != null)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" names ").AddAction(Action.Name).AddText("."));
            }

            if (ListCreature.Count > 0)
            {
                CombatLogLine NamedLine = new CombatLogLine().AddCombatant(SpellUser).AddText(" names ").AddCombatant(ListCreature[0]);
                for (int C = 1; C < ListCreature.Count; C++)
                {
                    NamedLine.AddText(", ").AddCombatant(ListCreature[C]);
                }

                Fight.Report(NamedLine.AddText("."));
            }
        }
    }
}
