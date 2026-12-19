using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Sustains each spell the owner cast that would otherwise end with its turn, or whose effect happens again when Sustained, before the owner strikes.
    /// A spell that can only change the size of its aura is left as it is. A spell whose Sustain chooses its target acts on the nearest hostile it can target.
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

                PlayerCharacter SustainTarget = null;
                if (SustainableSpell.SustainChoosesTarget)
                {
                    SustainTarget = GetAISustainTarget(Encounter, Owner, SustainableSpell);
                    if (SustainTarget == null)
                    {
                        continue;
                    }
                }

                ListSteps.Add(new CombatSustainStep(Owner, Encounter, SustainableSpell, SustainTarget));
                return ListSteps;
            }

            return ListSteps;
        }
        // The nearest hostile a spell whose Sustain chooses its target can act on. Null when none is in reach.
        private static PlayerCharacter GetAISustainTarget(OverworldEncounter Encounter, PlayerCharacter Owner, ActiveSpell SustainedSpell)
        {
            PlayerCharacter NearestTarget = null;
            foreach (PlayerCharacter SustainTarget in Encounter.GetSustainTargets(Owner, SustainedSpell))
            {
                if (!Encounter.Fight.Relations.IsHostile(Owner, SustainTarget))
                {
                    continue;
                }

                if (NearestTarget == null || CombatFrame.Distance(Owner, SustainTarget) < CombatFrame.Distance(Owner, NearestTarget))
                {
                    NearestTarget = SustainTarget;
                }
            }

            return NearestTarget;
        }
    }

    public sealed class CombatSustainStep : CombatTurnStep
    {
        private readonly ActiveSpell SustainedSpell;
        // The creature a spell whose Sustain chooses its target acts on. Null for another spell.
        private readonly PlayerCharacter SustainTarget;

        public CombatSustainStep(PlayerCharacter Owner, OverworldEncounter Encounter, ActiveSpell SustainedSpell, PlayerCharacter SustainTarget)
            : base("Sustain", Owner, Encounter)
        {
            this.SustainedSpell = SustainedSpell;
            this.SustainTarget = SustainTarget;
        }

        protected override bool UseTurnAction()
        {
            if (!Encounter.CanSustainSpell(Owner, SustainedSpell))
            {
                return false;
            }

            Encounter.SustainSpell(Owner, SustainedSpell, SustainTarget);
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatSustainStep(Owner, Encounter, SustainedSpell, SustainTarget);
        }
    }
}
