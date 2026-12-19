using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class FocusedShotEffect : ActionEffect
    {
        private string _StancePath = "";

        public FocusedShotEffect()
            : base("Focused Shot")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new FocusedShotRules(_StancePath);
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
            BW.Write(_StancePath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new FocusedShotEffect { _StancePath = BR.ReadString() };
        }

        private sealed class FocusedShotRules : EncounterManeuver
        {
            private readonly string StancePath;

            internal FocusedShotRules(string StancePath)
                : base(true)
            {
                this.StancePath = StancePath;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && GetStanceAttack(Character) != null;
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                Weapon Attack = GetStanceAttack(Character);
                return Attack != null && (Attack.Reload <= 0 || Character.Combat.Loaded)
                    && CombatFrame.Distance(Character, Target) <= Fight.GetRangeIncrement(Character, Attack)
                    && Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, Attack);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon Attack = GetStanceAttack(Character);
                Fight.Strikes.StartSubordinateStrike(Character, Target, Attack, Natural, "Focused Shot", new StrikeAugmentation(true, true), false, false);
            }

            private Weapon GetStanceAttack(PlayerCharacter Character)
            {
                if (!Character.Combat.IsInStance(StancePath))
                {
                    return null;
                }
                Weapon Attack = Character.Combat.GetStanceStrikeWeapon(StancePath);
                if (Attack != null && Attack.WeaponType == Weapon.WeaponTypes.Range && Attack.FarRange > 0f)
                {
                    return Attack;
                }
                return null;
            }
        }

        #region Properties

        [Category("Strike")]
        [Description("Capability path of the stance that allows this ranged Strike.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        #endregion
    }
}
