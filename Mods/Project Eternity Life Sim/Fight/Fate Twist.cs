using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A fortune or a misfortune that is about to change the roll of a creature. In a fight, the creatures that can disrupt it, itself first, are asked before it does
    /// (Fate Twisted). The rules read a roll at once: they use their reaction without being asked, as for the reroll of a check.
    /// </summary>
    public sealed class FateTwist
    {
        public readonly PlayerCharacter Creature;
        public readonly bool IsMisfortune;
        // A reaction disrupted it: the first roll stands, and nothing else changes it.
        public bool IsDisrupted;
        // The circumstance bonus that reaction gives the roll, 0 for none.
        public int CircumstanceBonus;

        private FateTwist(PlayerCharacter Creature, bool IsMisfortune)
        {
            this.Creature = Creature;
            this.IsMisfortune = IsMisfortune;
        }

        public static FateTwist Offer(PlayerCharacter Creature, bool IsMisfortune)
        {
            FateTwist Twist = new FateTwist(Creature, IsMisfortune);
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter == null || Encounter.HasEnded)
            {
                return Twist;
            }

            Twist.OfferTo(Encounter.Fight, Creature);
            foreach (PlayerCharacter Body in new List<PlayerCharacter>(Encounter.Fight.Bodies))
            {
                if (Body != Creature)
                {
                    Twist.OfferTo(Encounter.Fight, Body);
                }
            }

            return Twist;
        }

        // The first reaction of the creature that disrupts it is used.
        private void OfferTo(Skirmish Fight, PlayerCharacter Reactor)
        {
            if (IsDisrupted || Reactor.CurrentHP <= 0)
            {
                return;
            }

            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            PlayerCharacter PlayedSelf = BattleContext.Self;
            PlayerCharacter PlayedOpponent = BattleContext.Opponent;
            StrikeRoll PlayedRoll = BattleContext.Roll;
            Skirmish PlayedFight = BattleContext.Fight;
            ReactionTrigger Trigger = new ReactionTrigger(this);
            foreach (CharacterReaction OwnedReaction in Reactor.GetReactions())
            {
                BattleContext.Self = Reactor;
                BattleContext.Opponent = Creature;
                BattleContext.Roll = null;
                BattleContext.Fight = Fight;
                if (!IsDisrupted && OwnedReaction.IsAvailable(Fight) && OwnedReaction.CanUse(Fight, LifeSimRequirement.FateTwistedRequirementName, Trigger) && OwnedReaction.Spend(Fight))
                {
                    OwnedReaction.Activate(Fight, LifeSimRequirement.FateTwistedRequirementName, Trigger, OwnedReaction.GetCastTarget(Fight, Trigger));
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reactor).AddText(" uses ").AddAction(OwnedReaction.ReactionName).AddText(": the roll of ").AddCombatant(Creature)
                        .AddText(" stands."));
                }
            }

            BattleContext.Self = PlayedSelf;
            BattleContext.Opponent = PlayedOpponent;
            BattleContext.Roll = PlayedRoll;
            BattleContext.Fight = PlayedFight;
        }
    }
}
