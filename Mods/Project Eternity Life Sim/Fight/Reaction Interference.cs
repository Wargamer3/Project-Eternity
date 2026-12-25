using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature foils the reaction a foe beside it begins to use, with a reaction of its own: at once against one of its level or lower, or with an attack roll against the Armor
    // Class of a stronger one.
    public static class ReactionInterference
    {
        private const float ReachFeet = 5f;

        // ReactionUse: the reaction the reactor has just spent.
        public static bool Foils(Skirmish Fight, PlayerCharacter Reactor, string ReactionUse)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (CanInterfere(Fight, Combatant, Reactor) && Fight.SpendReaction(Combatant, Combatant.Combat.InterferingReactionName))
                {
                    return Interfere(Fight, Combatant, Reactor, ReactionUse);
                }
            }

            return false;
        }

        // A player says when its character watches for the reactions of its foes: it may want to keep its own for something else.
        private static bool CanInterfere(Skirmish Fight, PlayerCharacter Combatant, PlayerCharacter Reactor)
        {
            if (Combatant.Combat.InterferingReactionName.Length == 0 || (!Combatant.Combat.IsReadyToInterfere && OverworldEncounter.GetManualUser(Combatant) != null))
            {
                return false;
            }

            return Fight.Relations.IsHostile(Combatant, Reactor) && Fight.HasReaction(Combatant, Combatant.Combat.InterferingReactionName)
                && CombatFrame.Distance(Combatant, Reactor) <= OverworldEncounter.GetReachUnits(Combatant, Reactor, ReachFeet);
        }

        private static bool Interfere(Skirmish Fight, PlayerCharacter Interferer, PlayerCharacter Reactor, string ReactionUse)
        {
            bool IsFoiled = Reactor.Level <= Interferer.Level;
            if (!IsFoiled)
            {
                int AttackBonus = PracticeMath.AttackBonus(Interferer, Interferer.Combat.CurrentWeapon());
                IsFoiled = PracticeMath.Degree(RandomHelper.Next(20) + 1, AttackBonus, 0, Reactor.Combat.GetArmorClass()) >= StrikeDegree.Success;
            }

            string OutcomeText = " fails to foil ";
            if (IsFoiled)
            {
                OutcomeText = " foils ";
            }

            Fight.Report(new CombatLogLine().AddCombatant(Interferer).AddText(OutcomeText).AddAction(ReactionUse).AddText(" of ").AddCombatant(Reactor).AddText("."));
            return IsFoiled;
        }
    }
}
