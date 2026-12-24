using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A cast whose target is chosen and whose user still names an action or creatures: what the panels that ask for them pass on, each one opening the next.
    public sealed class SpellNamingChoice
    {
        public readonly CharacterCapability Capability;
        public readonly CastableSpell SpellToCast;
        public readonly int ActionsSpent;
        public readonly int ActionCost;
        public readonly PlayerCharacter Target;
        // Null for a spell that names no action, or until it is named.
        private readonly NamedAction Action;

        public SpellNamingChoice(CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost, PlayerCharacter Target, NamedAction Action)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            this.Target = Target;
            this.Action = Action;
        }

        public SpellNamingChoice CreateWithAction(NamedAction ChosenAction)
        {
            return new SpellNamingChoice(Capability, SpellToCast, ActionsSpent, ActionCost, Target, ChosenAction);
        }

        // The rules are those of the cast being prepared: they are read at once, never kept.
        public SpellNamingRules GetRules()
        {
            return SpellToCast.GetNamingRules(ActionsSpent);
        }

        public void Cast(OverworldEncounter Encounter, PlayerCharacter SpellUser, List<PlayerCharacter> ListCreature)
        {
            CastableSpell NamedSpell = SpellToCast.CreateWithNaming(GetRules().CreateNaming(SpellUser, Action, ListCreature));
            Encounter.UseManeuver(SpellUser, Capability, new CastSpellManeuver(NamedSpell, ActionsSpent), Target, ActionCost);
        }

        public string GetTitle(OverworldEncounter Encounter)
        {
            return Capability.Name + " (" + ActionCost + ")    " + Encounter.GetTurnName(Target) + "    ";
        }
    }
}
