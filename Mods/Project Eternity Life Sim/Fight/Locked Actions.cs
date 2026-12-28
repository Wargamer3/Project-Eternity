using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The actions a creature has to use on its turn, in their order, because of a spell: the first ones of its last turn. It can use nothing else until it is done with them.
    public sealed class LockedActions
    {
        private const string StupefiedName = "Stupefied";

        private readonly ActiveSpell SourceSpell;
        private readonly List<NamedAction> ListRequiredAction;
        private readonly bool Stupefies;
        private int NextIndex;
        // It can't use the next one: it acts as it likes instead, this time.
        private bool IsNextFree;
        // The next one was looked at already.
        private bool IsNextChecked;

        public LockedActions(ActiveSpell SourceSpell, List<NamedAction> ListLastTurnAction, int Count, bool Stupefies)
        {
            this.SourceSpell = SourceSpell;
            this.Stupefies = Stupefies;
            ListRequiredAction = new List<NamedAction>(ListLastTurnAction);
            if (ListRequiredAction.Count == 0)
            {
                // It did nothing yet: it means to attack.
                ListRequiredAction.Add(NamedAction.CreateStrike());
            }

            if (ListRequiredAction.Count > Count)
            {
                ListRequiredAction.RemoveRange(Count, ListRequiredAction.Count - Count);
            }
        }

        private bool IsFree()
        {
            return IsNextFree || NextIndex >= ListRequiredAction.Count;
        }

        public bool AllowsStrike()
        {
            return IsFree() || ListRequiredAction[NextIndex].Kind == NamedAction.Kinds.Strike;
        }

        public bool AllowsMove()
        {
            return IsFree() || ListRequiredAction[NextIndex].Kind == NamedAction.Kinds.Stride;
        }

        public bool Allows(CharacterCapability Capability)
        {
            return IsFree() || Fits(Capability, ListRequiredAction[NextIndex]);
        }

        private static bool Fits(CharacterCapability Capability, NamedAction RequiredAction)
        {
            if (RequiredAction.Kind == NamedAction.Kinds.Strike)
            {
                return Capability.Name.EndsWith(RequiredAction.Name, StringComparison.Ordinal);
            }

            return Capability.Name == RequiredAction.Name;
        }

        // The creature used an action of its turn.
        public void NoteAction()
        {
            NextIndex++;
            IsNextFree = false;
            IsNextChecked = false;
        }

        // Before the creature chooses: an action it can't use now is lost, or leaves it free with its thoughts in disorder.
        public void CheckNext(OverworldEncounter Encounter, PlayerCharacter Creature)
        {
            while (!IsNextChecked && NextIndex < ListRequiredAction.Count && Creature.Combat.ActionsLeft > 0)
            {
                NamedAction RequiredAction = ListRequiredAction[NextIndex];
                if (CanUse(Encounter, Creature, RequiredAction))
                {
                    IsNextChecked = true;
                    return;
                }

                if (Stupefies)
                {
                    IsNextChecked = true;
                    IsNextFree = true;
                    Stupefy(Encounter.Fight, Creature, RequiredAction);
                    return;
                }

                Creature.Combat.ActionsLeft--;
                NextIndex++;
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" can't ").AddAction(RequiredAction.Name).AddText(" and loses an action to ")
                    .AddAction(SourceSpell.CastSpell.Name).AddText("."));
            }
        }

        private bool CanUse(OverworldEncounter Encounter, PlayerCharacter Creature, NamedAction RequiredAction)
        {
            if (RequiredAction.Kind == NamedAction.Kinds.Stride)
            {
                return Encounter.CanUseStride(Creature);
            }

            foreach (CharacterCapability OwnCapability in Encounter.GetCapabilitiesInEncounter(Creature))
            {
                if (Fits(OwnCapability, RequiredAction) && Encounter.CanUseCapabilityNow(Creature, OwnCapability))
                {
                    return true;
                }
            }

            return false;
        }

        private void Stupefy(Skirmish Fight, PlayerCharacter Creature, NamedAction RequiredAction)
        {
            RollCondition Confusion = new RollCondition();
            Confusion.Name = StupefiedName;
            Confusion.Value = 1;
            Confusion.When = "Always";
            Confusion.Clock = "End";
            Confusion.Rounds = 1;
            BattleCondition.Ensure(Confusion);
            Creature.Combat.TakeCondition(Confusion, SourceSpell.SpellUser);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" can't ").AddAction(RequiredAction.Name).AddText(" again: its thoughts are in disorder."));
        }
    }
}
