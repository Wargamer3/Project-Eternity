using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum OverworldCombatAction { Strike, CastSpell, Stride, }

    public abstract class OverworldCombatBehavior : LifeSimBehavior
    {
        public readonly OverworldCombatAction CombatAction;

        protected OverworldCombatBehavior(string Name, OverworldCombatAction CombatAction)
            : base("Fight", Name)
        {
            this.CombatAction = CombatAction;
            ActionCost = 1;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            throw new NotSupportedException("Combat behaviors execute through their objective plans.");
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Owner;

            if (Params != null)
            {
                Owner = Params.Owner;
            }
            else
            {
                Owner = null;
            }
            if ((Owner == null || Owner.Combat.CombatEncounter == null))
            {
                return new List<AutomatedAction>();
            }
            else
            {
                return Owner.Combat.CombatEncounter.PlanAction(Owner, CombatAction);
            }
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (GetAIExecutionPlan(Map).Count == 0)
            {
                EligibilityWeight = 0;
            }
            else
 if (CombatAction == OverworldCombatAction.CastSpell)
                {
                    EligibilityWeight = 60;
                }
                else
 if (CombatAction == OverworldCombatAction.Strike)
                    {
                        EligibilityWeight = 40;
                    }
                    else
                    {
                        EligibilityWeight = 20;
                    }
        }
    }

    sealed class OverworldCombatStep : LifeSimStep
    {
        readonly OverworldEncounter Encounter;
        readonly OverworldCombatAction CombatAction;
        readonly PlayerCharacter Target;
        readonly SpellCard Spell;
        readonly Vector3 Destination;

        public OverworldCombatStep(PlayerCharacter Owner, OverworldEncounter Encounter, OverworldCombatAction CombatAction, PlayerCharacter Target, SpellCard Spell, Vector3 Destination)
            : base(CombatAction.ToString(), Owner, 0d)
        {
            this.Encounter = Encounter;
            this.CombatAction = CombatAction;
            this.Target = Target;
            this.Spell = Spell;
            this.Destination = Destination;
        }

        protected override void OnFinished()
        {
            bool Succeeded = false;
            if (Owner.Combat.CombatEncounter == Encounter)
            {
                switch (CombatAction)
                {
                    case OverworldCombatAction.Strike:
                        Succeeded = Encounter.TryStrike(Owner, Target);
                        break;

                    case OverworldCombatAction.CastSpell:
                        Succeeded = Encounter.TryCastSpell(Owner, Spell, Target);
                        break;

                    case OverworldCombatAction.Stride:
                        Succeeded = Encounter.TryStride(Owner, Destination);
                        break;
                }
            }

            if (!Succeeded)
            {
                Owner.Logs.AddLog("Could not execute combat " + CombatAction + ": " + Encounter.Fight.LastResult);
                Encounter.EndTurn(Owner);
            }
        }

        protected override AutomatedAction Copy()
        {
            return new OverworldCombatStep(Owner, Encounter, CombatAction, Target, Spell, Destination);
        }
    }
}
