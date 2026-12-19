using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class OneInchPunchEffect : ActionEffect
    {
        private int _ExtraDice = 1;
        private bool _UseEquippedSubstitution;

        public OneInchPunchEffect()
            : base("One-Inch Punch")
        {
        }

        private EncounterManeuver CreateManeuver(int ActionCost)
        {
            return new PunchRules(_ExtraDice, _UseEquippedSubstitution, ActionCost);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver(Capability.ActionCost).CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(Capability.ActionCost), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(Capability.ActionCost), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver(Capability.ActionCost));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ExtraDice);
            BW.Write(_UseEquippedSubstitution);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new OneInchPunchEffect { _ExtraDice = BR.ReadInt32(), _UseEquippedSubstitution = BR.ReadBoolean() };
        }

        private sealed class PunchRules : EncounterManeuver
        {
            private const string ActivityName = "One-Inch Punch";
            private readonly int ExtraDice;
            private readonly int ActivityActionCost;
            private readonly bool UseEquippedSubstitution;

            internal PunchRules(int ExtraDice, bool UseEquippedSubstitution, int ActivityActionCost)
                : base(true)
            {
                this.ExtraDice = ExtraDice;
                this.ActivityActionCost = ActivityActionCost;
                this.UseEquippedSubstitution = UseEquippedSubstitution;
            }

            private Weapon GetAttack(PlayerCharacter Character)
            {
                if (UseEquippedSubstitution)
                {
                    return Character.Combat.GetEquippedMeleeStrikeSubstitution();
                }
                return UnarmedStrikeActionEffect.GetManeuverAttack(Character);
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && GetAttack(Character) != null;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                Weapon Attack = GetAttack(Character);
                return Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, Attack);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int DiceMultiplier = 1;
                if (Character.Level >= 18)
                {
                    DiceMultiplier = 3;
                }
                else if (Character.Level >= 10)
                {
                    DiceMultiplier = 2;
                }

                Weapon Attack = GetAttack(Character);
                Fight.Strikes.StartSubordinateStrike(Character, Target, Attack, Natural, ActivityName, new StrikeAugmentation(ExtraDice * DiceMultiplier, ActivityActionCost), false, false);
            }
        }

        #region Properties

        [Category("Damage")]
        [Description("Extra weapon dice before level scaling. Use 1 for the two-action version and 2 for the three-action version.")]
        [DefaultValue(1)]
        public int ExtraDice
        {
            get
            {
                return _ExtraDice;
            }

            set
            {
                _ExtraDice = value;
            }
        }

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
