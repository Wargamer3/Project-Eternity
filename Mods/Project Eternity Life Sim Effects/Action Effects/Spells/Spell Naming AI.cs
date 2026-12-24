using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI names as it casts a spell that asks for it: the action its target used the most in this fight, a Strike before it used any, and the creature that target last
    // attacked, or the spell user.
    public static class SpellNamingAI
    {
        // The spell as it is when it asks for nothing, or its user already named it.
        public static CastableSpell CreateNamedAI(Skirmish Fight, CastableSpell SpellToCast, PlayerCharacter Target, int ActionsSpent)
        {
            SpellNamingRules Rules = SpellToCast.GetNamingRules(ActionsSpent);
            if (Target == null || !Rules.IsRequested() || SpellToCast.Naming.IsMade())
            {
                return SpellToCast;
            }

            NamedAction AIAction = null;
            if (Rules.NamesAction)
            {
                List<NamedAction> ListActionChoice = Rules.GetActionChoices(Target);
                // A target that did nothing yet the spell could name.
                if (ListActionChoice.Count == 0)
                {
                    return SpellToCast;
                }

                AIAction = GetMostUsedAI(ListActionChoice, Target);
            }

            List<PlayerCharacter> ListAICreature = GetCreaturesAI(Rules.GetCreatureChoices(Fight, SpellToCast.SpellUser, Target), Target, Rules.MaxCreatures);
            return SpellToCast.CreateWithNaming(Rules.CreateNaming(SpellToCast.SpellUser, AIAction, ListAICreature));
        }

        // The first choice, a Strike, wins a tie.
        private static NamedAction GetMostUsedAI(List<NamedAction> ListChoice, PlayerCharacter Target)
        {
            NamedAction MostUsedAction = ListChoice[0];
            foreach (NamedAction OfferedAction in ListChoice)
            {
                if (Target.Combat.ActionHistory.GetUses(OfferedAction) > Target.Combat.ActionHistory.GetUses(MostUsedAction))
                {
                    MostUsedAction = OfferedAction;
                }
            }

            return MostUsedAction;
        }

        private static List<PlayerCharacter> GetCreaturesAI(List<PlayerCharacter> ListChoice, PlayerCharacter Target, int MaxCreatures)
        {
            List<PlayerCharacter> ListAICreature = new List<PlayerCharacter>();
            PlayerCharacter AttackedCreature = Target.Combat.RoundStrikes.LastAttackedCreature;
            if (MaxCreatures > 0 && ListChoice.Contains(AttackedCreature))
            {
                ListAICreature.Add(AttackedCreature);
            }

            foreach (PlayerCharacter OfferedCreature in ListChoice)
            {
                if (ListAICreature.Count < MaxCreatures && !ListAICreature.Contains(OfferedCreature))
                {
                    ListAICreature.Add(OfferedCreature);
                }
            }

            return ListAICreature;
        }
    }
}
