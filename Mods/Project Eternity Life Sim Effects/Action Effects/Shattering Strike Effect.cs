using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ShatteringStrikeEffect : ActionEffect
    {
        private bool _UseEquippedSubstitution;

        public ShatteringStrikeEffect()
            : base("Shattering Strike")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new ShatteringStrikeRules(_UseEquippedSubstitution);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_UseEquippedSubstitution);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ShatteringStrikeEffect { _UseEquippedSubstitution = BR.ReadBoolean() };
        }

        private sealed class ShatteringStrikeRules : EncounterManeuver
        {
            private readonly bool UseEquippedSubstitution;

            internal ShatteringStrikeRules(bool UseEquippedSubstitution)
                : base(true)
            {
                this.UseEquippedSubstitution = UseEquippedSubstitution;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && GetAttack(Character) != null;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, GetAttack(Character));
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Fight.Strikes.StartSubordinateStrike(Character, Target, GetAttack(Character), Natural, "Shattering Strike", new StrikeAugmentation(true, 2), false, false);
            }

            private Weapon GetAttack(PlayerCharacter Character)
            {
                if (UseEquippedSubstitution)
                {
                    return Character.Combat.GetEquippedMeleeStrikeSubstitution();
                }
                return UnarmedStrikeActionEffect.GetManeuverAttack(Character);
            }
        }

        #region Properties

        [Category("Strike")]
        [Description("Use the equipped melee weapon if a trait allows it to substitute for an unarmed Strike.")]
        [DefaultValue(false)]
        public bool UseEquippedSubstitution
        {
            get
            {
                return _UseEquippedSubstitution;
            }

            set
            {
                _UseEquippedSubstitution = value;
            }
        }

        #endregion
    }
}
