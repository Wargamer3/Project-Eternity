using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Commands the owner's minion at the start of its turn with a capability that commands one, such as Command an Animal,
    /// or else lets a minion that acts without being commanded, such as a mature animal companion, take its action.
    /// </summary>
    public sealed class CombatCommandBehavior : CombatTurnBehavior
    {
        public CombatCommandBehavior()
            : base("Combat Command", 50)
        {
        }

        public override AIBehavior Copy()
        {
            CombatCommandBehavior Clone = new CombatCommandBehavior();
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
            CharacterCapability CommandCapability = GetAICommandCapability();
            if (CommandCapability != null)
            {
                ListSteps.Add(new CombatCommandStep(Owner, Encounter, CommandCapability));
                return ListSteps;
            }

            if (Encounter.GetUncommandedMinion(Owner) != null)
            {
                ListSteps.Add(new CombatMinionActStep(Owner, Encounter));
            }

            return ListSteps;
        }

        // The capability the owner can use now to command its minion, or null.
        private CharacterCapability GetAICommandCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            foreach (CharacterCapability EncounterCapability in Owner.Combat.CombatEncounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
                {
                    if (ActiveEffect is EncounterCommandMinionEffect && ActiveEffect.CanActivate(EncounterCapability))
                    {
                        return EncounterCapability;
                    }
                }
            }

            return null;
        }
    }

    public sealed class CombatCommandStep : CombatTurnStep
    {
        private readonly CharacterCapability CommandCapability;

        public CombatCommandStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability CommandCapability)
            : base("Command", Owner, Encounter)
        {
            this.CommandCapability = CommandCapability;
        }

        protected override bool UseTurnAction()
        {
            LifeSimCharacterParams OwnerParams = Owner.SharedMapContex;
            OwnerParams.ActivationContext.ActivatedAction = CommandCapability;
            OwnerParams.ActivationContext.User = Owner;
            OwnerParams.ActivationContext.Target = null;
            OwnerParams.ActivationContext.Weapon = null;
            CommandCapability.Init(OwnerParams);
            foreach (ActionEffect ActiveEffect in CommandCapability.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            return Encounter.Fight.CommandedMinion != null;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatCommandStep(Owner, Encounter, CommandCapability);
        }
    }

    public sealed class CombatMinionActStep : CombatTurnStep
    {
        public CombatMinionActStep(PlayerCharacter Owner, OverworldEncounter Encounter)
            : base("Let Minion Act", Owner, Encounter)
        {
        }

        protected override bool UseTurnAction()
        {
            return Encounter.LetMinionAct(Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatMinionActStep(Owner, Encounter);
        }
    }
}
