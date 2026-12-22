using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Sustains each spell the owner cast that would otherwise end with its turn, or whose effect happens again when Sustained, before the owner strikes.
    /// A spell that can only change the size of its aura is left as it is. Its options and its target are those that do the most to the
    /// hostiles (SustainOrderAI).
    /// </summary>
    public sealed class CombatSustainBehavior : CombatTurnBehavior
    {
        public CombatSustainBehavior()
            : base("Combat Sustain", 45)
        {
        }

        public override AIBehavior Copy()
        {
            CombatSustainBehavior Clone = new CombatSustainBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter())
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            foreach (ActiveSpell SustainableSpell in Owner.ActiveSpells.GetSustainableSpells())
            {
                if (!(SustainableSpell.CastSpell.IsSustained || SustainableSpell.RepeatsOnSustain) || !Encounter.CanSustainSpell(Owner, SustainableSpell))
                {
                    continue;
                }

                SustainOrder Order = SustainOrderAI.ChooseOrderAI(Encounter, SustainableSpell);
                if (Order == null)
                {
                    continue;
                }

                ListSteps.Add(new CombatSustainStep(Owner, Encounter, SustainableSpell, Order));
                return ListSteps;
            }

            return ListSteps;
        }
    }

    public sealed class CombatSustainStep : CombatTurnStep
    {
        private readonly ActiveSpell SustainedSpell;
        private readonly SustainOrder Order;

        public CombatSustainStep(PlayerCharacter Owner, OverworldEncounter Encounter, ActiveSpell SustainedSpell, SustainOrder Order)
            : base("Sustain", Owner, Encounter)
        {
            this.SustainedSpell = SustainedSpell;
            this.Order = Order;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.SustainSpell(Owner, SustainedSpell, Order);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatSustainStep(Owner, Encounter, SustainedSpell, Order);
        }
    }
}
