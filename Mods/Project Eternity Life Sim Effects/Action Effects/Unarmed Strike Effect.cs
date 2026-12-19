using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One Strike with the unarmed attack of the character, such as the fist of a monk, for the cost of the capability.
    /// </summary>
    public sealed class UnarmedStrikeActionEffect : ActionEffect
    {
        public UnarmedStrikeActionEffect()
            : base("Unarmed Strike")
        {
        }

        /// <summary>
        /// The unarmed attack a maneuver strikes with: the one of the active stance, the one in hand, then the one the character always has.
        /// </summary>
        public static Weapon GetManeuverAttack(PlayerCharacter Character)
        {
            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance != null)
            {
                Weapon StanceAttack = Stance.GetStrikeWeapon(Character);
                if (CanUseUnarmedAttack(Character, StanceAttack))
                {
                    return StanceAttack;
                }
            }

            Weapon Equipped = Character.Combat.CurrentWeapon();
            if (CanUseUnarmedAttack(Character, Equipped))
            {
                return Equipped;
            }

            if (CanUseUnarmedAttack(Character, Character.Combat.UnarmedAttack))
            {
                return Character.Combat.UnarmedAttack;
            }

            return null;
        }

        private static bool CanUseUnarmedAttack(PlayerCharacter Character, Weapon Attack)
        {
            return Attack != null && Attack.WeaponCategory == Weapon.WeaponCategories.Unarmed && Character.Combat.AllowsStrike(Attack);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;
            if (Striker.Combat.CombatEncounter == null)
            {
                return false;
            }

            Weapon UnarmedAttack = Striker.Combat.UnarmedAttack;

            return UnarmedAttack != null && Striker.Combat.ActionsLeft >= Capability.ActionCost && Striker.Combat.AllowsStrike(UnarmedAttack);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Striker.Logs.AddLog(Capability.Name + " requires an active turn-based encounter.");
                return;
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterUnarmedStrike(Params.User, Params.RootMapContainer,
                Params.User.ActionHolder, Encounter, Striker, Capability, Striker.Combat.UnarmedAttack));
        }

        /// <summary>
        /// Expects one Strike when the capability can be used now and the unarmed attack reaches the target of the activation context.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter Striker = Params.Owner;
            if (!CanActivate(Params.ActivationContext.ActivatedAction))
            {
                return true;
            }

            if (Striker.Combat.CombatEncounter.IsStrikeTarget(Striker, Params.ActivationContext.Target, Striker.Combat.UnarmedAttack))
            {
                Params.AIActionPreview.ExpectedStrikeCount = 1;
            }

            return true;
        }

        public override void ActivateAutomatedAction()
        {
            PlayerCharacter Striker = Params.Owner;
            Striker.Orders.ListCurrentAIObjectiveStep.Add(new CombatUnarmedStrikeStep(Striker, Striker.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction,
                Striker.Combat.UnarmedAttack, Params.ActivationContext.Target));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new UnarmedStrikeActionEffect();
        }
    }
}
